using System.Globalization;
using System.Text.Json;
using csSurf.Models;

namespace csSurf.Services;

/// <summary>
/// Kanpoko APIekin hitz egiten du: Open-Meteo (geocoding, marine eta forecast) eta
/// OpenStreetMap Nominatim (koordenatuetatik leku-izena).
/// Cache bat ere badu: leku bati <see cref="CacheIraupena"/> barruan berriz galdetzen bazaio,
/// gordetako erantzunak erabiltzen dira memoriatik edo diskotik, APIari deitu gabe.
/// </summary>
public class EguraldiaService
{
    /// <summary>Leku-izenetik koordenatuak lortzeko APIa.</summary>
    private const string GeocodingUrl = "https://geocoding-api.open-meteo.com/v1/search";
    /// <summary>Koordenatuetatik leku-izena lortzeko APIa.</summary>
    private const string ReverseUrl = "https://nominatim.openstreetmap.org/reverse";
    /// <summary>Olatuen eta itsas mailaren APIa.</summary>
    private const string MarineUrl = "https://marine-api.open-meteo.com/v1/marine";
    /// <summary>Haizearen eta eguraldiaren APIa.</summary>
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";
    /// <summary>Eskatzen diren iragarpen-egunak.</summary>
    private const int IragarpenEgunak = 7;

    /// <summary>HttpClient bakarra aplikazio osoarentzat, konexioak berrerabiltzeko.</summary>
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    /// <summary>Zenbakiak puntuarekin idazteko, APIek hala eskatzen dutelako.</summary>
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Memoriako cachea: lekuaren gakoa eta APIen erantzun gordinak.</summary>
    private readonly Dictionary<string, CacheSarrera> _memoriaCache = new();

    /// <summary>
    /// Cacheko datuak baliozkotzat hartzen diren denbora-tartea.
    /// </summary>
    public static readonly TimeSpan CacheIraupena = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Leku-izen bat Open-Meteo Geocoding APIan bilatu eta bat datozen
    /// kokapenen zerrenda itzultzen du (gehienez 10).
    /// </summary>
    /// <param name="izena">Bilatu beharreko lekuaren izena.</param>
    /// <returns>Aurkitutako kokapenak (hutsik, ezer aurkitu ez bada).</returns>
    public async Task<List<Kokapena>> BilatuKokapenakAsync(string izena)
    {
        var emaitzak = new List<Kokapena>();
        string url = $"{GeocodingUrl}?name={Uri.EscapeDataString(izena)}&count=10&language=eu&format=json";

        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));

        // Emaitzarik ez badago APIak ez du "results" eremua itzultzen
        if (!doc.RootElement.TryGetProperty("results", out var results))
            return emaitzak;

        // Emaitza bakoitza kokapen bihurtu
        foreach (var r in results.EnumerateArray())
        {
            // Eskualdea eta herrialdea batu (biak aukerakoak dira)
            var zatiak = new List<string>();
            // Eskualdea eta herrialdea aukerakoak dira, daudenean bakarrik gehitu
            if (r.TryGetProperty("admin1", out var admin1)) zatiak.Add(admin1.GetString() ?? "");
            if (r.TryGetProperty("country", out var herrialdea)) zatiak.Add(herrialdea.GetString() ?? "");

            emaitzak.Add(new Kokapena
            {
                Izena = r.GetProperty("name").GetString() ?? "?",
                Herrialdea = string.Join(", ", zatiak.Where(z => !string.IsNullOrWhiteSpace(z))),
                Latitudea = r.GetProperty("latitude").GetDouble(),
                Longitudea = r.GetProperty("longitude").GetDouble()
            });
        }
        return emaitzak;
    }

    /// <summary>
    /// Koordenatu batzuen lekuaren izena (herria, eskualdea, herrialdea) euskaraz lortzen du
    /// OpenStreetMap Nominatim-ekin (doakoa, gakorik gabe). Huts egiten badu, kokapena ez da aldatzen.
    /// </summary>
    /// <param name="kokapena">Izena eguneratu behar zaion kokapena.</param>
    public async Task EzarriLekuIzenaAsync(Kokapena kokapena)
    {
        try
        {
            string url = $"{ReverseUrl}?format=jsonv2&zoom=12&accept-language=eu&lat={kokapena.Latitudea.ToString(Inv)}&lon={kokapena.Longitudea.ToString(Inv)}";
            using var eskaera = new HttpRequestMessage(HttpMethod.Get, url);
            eskaera.Headers.UserAgent.ParseAdd("csSurf/1.0"); // Nominatim-ek eskatzen du
            using var erantzuna = await Http.SendAsync(eskaera);
            erantzuna.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await erantzuna.Content.ReadAsStringAsync());
            // Helbiderik ez badago (itsasoa, basamortua...), kokapena ez da aldatzen
            if (!doc.RootElement.TryGetProperty("address", out var helbidea)) return;

            // Gakoen zerrendan lehen balio betea itzultzen du (APIak herri-mota desberdinak erabiltzen ditu)
            string? Hartu(params string[] gakoak)
            {
                // Gako bakoitza probatu, balioa duen lehena itzultzeko
                foreach (var g in gakoak)
                    if (helbidea.TryGetProperty(g, out var v) && !string.IsNullOrWhiteSpace(v.GetString())) return v.GetString();
                return null;
            }

            // Herri-izenik ez badago, ez dugu ezer aldatzen
            string? izena = Hartu("city", "town", "village", "municipality", "hamlet", "suburb", "county");
            // Herri-izenik ez badago, lehengo izena mantendu
            if (izena == null) return;

            var zatiak = new[] { Hartu("state", "region"), Hartu("country") }.Where(z => !string.IsNullOrWhiteSpace(z));
            kokapena.Izena = izena;
            kokapena.Herrialdea = string.Join(", ", zatiak);
        }
        catch
        {
            // Izena lortzen ez bada, lehengo izena (koordenatuak) mantentzen da
        }
    }

    /// <summary>
    /// Leku baten iragarpena itzultzen du. Lehenik cachean begiratzen du eta,
    /// datu freskorik ez badago (edo eguneratzea behartu bada), WebAPIei deitzen die.
    /// </summary>
    /// <param name="kokapena">Iragarpena behar duen lekua.</param>
    /// <param name="behartu">True bada, cachea alde batera utzi eta WebAPIari galdetzen zaio.</param>
    /// <returns>Iragarpen osoa, mareak barne.</returns>
    public async Task<Iragarpena> LortuIragarpenaAsync(Kokapena kokapena, bool behartu = false)
    {
        string gakoa = kokapena.Gakoa;
        CacheSarrera? sarrera = behartu ? null : BilatuCachean(gakoa);
        bool cachetik = sarrera != null;

        // Cachean ez badago (edo zaharkituta badago), APIei deitu
        if (sarrera == null)
        {
            // Cachean ez dago (edo zaharkituta dago): bi WebAPIei aldi berean galdetu
            string lat = kokapena.Latitudea.ToString(Inv);
            string lon = kokapena.Longitudea.ToString(Inv);

            string marineUrl = $"{MarineUrl}?latitude={lat}&longitude={lon}" +
                "&hourly=wave_height,wave_direction,wave_period,swell_wave_height,swell_wave_direction,swell_wave_period,sea_level_height_msl" +
                $"&timezone=auto&forecast_days={IragarpenEgunak}";

            string forecastUrl = $"{ForecastUrl}?latitude={lat}&longitude={lon}" +
                "&hourly=temperature_2m,precipitation,weather_code,wind_speed_10m,wind_direction_10m,wind_gusts_10m" +
                $"&wind_speed_unit=kn&timezone=auto&forecast_days={IragarpenEgunak}";

            var marineTask = LortuAukerakoaAsync(marineUrl);
            var forecastTask = Http.GetStringAsync(forecastUrl);
            await Task.WhenAll((Task)marineTask, forecastTask);

            sarrera = new CacheSarrera
            {
                Data = DateTime.Now,
                MarineJson = marineTask.Result,
                ForecastJson = forecastTask.Result
            };
            GordeCachean(gakoa, sarrera);
        }

        // Erantzun gordinak modelo bihurtu
        var iragarpena = Analizatu(kokapena, sarrera.MarineJson, sarrera.ForecastJson);
        iragarpena.LortzeData = sarrera.Data;
        iragarpena.CachetikDator = cachetik;
        return iragarpena;
    }

    /// <summary>
    /// URL bati deitzen dio baina, errorea badago, null itzultzen du salbuespena
    /// jaurti beharrean. MARINE APIak lehorreko lekuetan errorea eman dezake eta
    /// kasu horretan eguraldiko datuak behintzat erakutsi nahi ditugu.
    /// </summary>
    /// <param name="url">Deitu beharreko URLa.</param>
    /// <returns>Erantzunaren JSON testua edo null.</returns>
    private static async Task<string?> LortuAukerakoaAsync(string url)
    {
        try
        {
            return await Http.GetStringAsync(url);
        }
        catch (HttpRequestException)
        {
            // Lehorreko lekuetan MARINE APIak errorea ematen du: ez da hutsegitea, itsasoko daturik ez dagoela esan nahi du
            return null;
        }
    }

    /// <summary>
    /// Gako baten sarrera freskoa bilatzen du, lehenik memorian eta gero diskoan.
    /// </summary>
    /// <param name="gakoa">Lekuaren gakoa.</param>
    /// <returns>Sarrera freskoa edo null (ez badago edo zaharkituta badago).</returns>
    private CacheSarrera? BilatuCachean(string gakoa)
    {
        // 1. Memorian begiratu
        if (_memoriaCache.TryGetValue(gakoa, out var sarrera) && sarrera.Freskoa)
            return sarrera;

        // 2. Diskoan begiratu
        try
        {
            string fitxategia = CacheFitxategia(gakoa);
            // Diskoko fitxategirik ez badago, ez dago cacherik
            if (!File.Exists(fitxategia)) return null;

            sarrera = JsonSerializer.Deserialize<CacheSarrera>(File.ReadAllText(fitxategia));
            // Fitxategia irakurri ezin bada edo zaharkituta badago, ez da baliozkoa
            if (sarrera == null || !sarrera.Freskoa) return null;

            // Diskotik irakurritakoa memorian ere gorde hurrengo aldirako
            _memoriaCache[gakoa] = sarrera;
            return sarrera;
        }
        catch
        {
            // Fitxategia hondatuta badago, cachea ez dagoela jo
            return null;
        }
    }

    /// <summary>
    /// Sarrera bat memorian eta diskoan gordetzen du.
    /// </summary>
    /// <param name="gakoa">Lekuaren gakoa.</param>
    /// <param name="sarrera">Gorde beharreko WebAPI erantzunak.</param>
    private void GordeCachean(string gakoa, CacheSarrera sarrera)
    {
        _memoriaCache[gakoa] = sarrera;
        try
        {
            File.WriteAllText(CacheFitxategia(gakoa), JsonSerializer.Serialize(sarrera));
        }
        catch
        {
            // Diskoan gordetzeak huts egiten badu, memoriako cachearekin jarraitu
        }
    }

    /// <summary>
    /// Cache osoa husten du: memoriakoa eta diskoko fitxategi guztiak.
    /// </summary>
    public void HustuCachea()
    {
        _memoriaCache.Clear();
        try
        {
            // Aplikazioaren cache-fitxategi guztiak ezabatu
            foreach (var fitxategia in Directory.GetFiles(FileSystem.CacheDirectory, "cssurf_*.json"))
                File.Delete(fitxategia);
        }
        catch
        {
            // Fitxategiren bat ezin bada ezabatu, memoria hustuta geratzen da
        }
    }

    /// <summary>
    /// Leku baten cache-fitxategiaren bide osoa itzultzen du.
    /// </summary>
    /// <param name="gakoa">Lekuaren gakoa.</param>
    /// <returns>Fitxategiaren bidea aplikazioaren cache-karpetan.</returns>
    private static string CacheFitxategia(string gakoa) =>
        Path.Combine(FileSystem.CacheDirectory, $"cssurf_{gakoa}.json");

    /// <summary>
    /// MARINE eta FORECAST APIen JSON erantzunak Iragarpena objektu bihurtzen ditu:
    /// orduak lotu, uneko ordua aurkitu eta mareak kalkulatu.
    /// </summary>
    /// <param name="kokapena">Iragarpenari dagokion lekua.</param>
    /// <param name="marineJson">MARINE APIaren erantzuna (null izan daiteke).</param>
    /// <param name="forecastJson">FORECAST APIaren erantzuna.</param>
    /// <returns>Iragarpen osoa.</returns>
    private static Iragarpena Analizatu(Kokapena kokapena, string? marineJson, string forecastJson)
    {
        var iragarpena = new Iragarpena { Kokapena = kokapena };

        using var fDoc = JsonDocument.Parse(forecastJson);
        var fRoot = fDoc.RootElement;
        var fOrduak = fRoot.GetProperty("hourly");
        int utcDesfasea = fRoot.TryGetProperty("utc_offset_seconds", out var off) ? off.GetInt32() : 0;

        // MARINE erantzunaren orduak indexatu (orduaren testua -> posizioa)
        using var mDoc = marineJson != null ? JsonDocument.Parse(marineJson) : null;
        JsonElement mOrduak = default;
        var mIndizeak = new Dictionary<string, int>();
        // MARINE erantzunak ordu-zerrenda badu, ordu bakoitzaren posizioa gorde
        if (mDoc != null && mDoc.RootElement.TryGetProperty("hourly", out mOrduak))
        {
            int j = 0;
            // Ordu bakoitzaren testua eta bere posizioa
            foreach (var t in mOrduak.GetProperty("time").EnumerateArray())
                mIndizeak[t.GetString() ?? ""] = j++;
        }

        // FORECAST-eko ordu bakoitzeko datu-objektu bat sortu
        int i = 0;
        // FORECAST-eko ordu bakoitzeko
        foreach (var t in fOrduak.GetProperty("time").EnumerateArray())
        {
            string orduTestua = t.GetString() ?? "";
            var datua = new OrdukoDatua
            {
                Ordua = DateTime.ParseExact(orduTestua, "yyyy-MM-dd'T'HH:mm", Inv),
                Tenperatura = Balioa(fOrduak, "temperature_2m", i) ?? 0,
                Prezipitazioa = Balioa(fOrduak, "precipitation", i) ?? 0,
                EguraldiKodea = (int)(Balioa(fOrduak, "weather_code", i) ?? 3),
                HaizeAbiadura = Balioa(fOrduak, "wind_speed_10m", i) ?? 0,
                HaizeNorabidea = Balioa(fOrduak, "wind_direction_10m", i) ?? 0,
                HaizeBolada = Balioa(fOrduak, "wind_gusts_10m", i) ?? 0
            };

            // Ordu bera MARINE erantzunean badago, itsasoko datuak gehitu
            if (mIndizeak.TryGetValue(orduTestua, out int m))
            {
                datua.OlatuAltuera = Balioa(mOrduak, "wave_height", m);
                datua.OlatuNorabidea = Balioa(mOrduak, "wave_direction", m);
                datua.OlatuPeriodoa = Balioa(mOrduak, "wave_period", m);
                datua.OlatuLuzeAltuera = Balioa(mOrduak, "swell_wave_height", m);
                datua.OlatuLuzeNorabidea = Balioa(mOrduak, "swell_wave_direction", m);
                datua.OlatuLuzePeriodoa = Balioa(mOrduak, "swell_wave_period", m);
                datua.ItsasMaila = Balioa(mOrduak, "sea_level_height_msl", m);
            }

            iragarpena.Orduak.Add(datua);
            i++;
        }

        // Itsasoko daturik batere ez badago, erabiltzaileari abisatzeko markatu
        iragarpena.ItsasoDaturikEz = iragarpena.Orduak.All(o => o.OlatuAltuera == null);

        // Lekuaren uneko ordua kalkulatu (UTC + lekuaren desfasea)
        var orainLekuan = DateTime.SpecifyKind(DateTime.UtcNow.AddSeconds(utcDesfasea), DateTimeKind.Unspecified);
        // Uneko ordua = "orain" baino handiagoa den lehen orduaren aurrekoa
        int hurrengoa = iragarpena.Orduak.FindIndex(o => o.Ordua > orainLekuan);
        // Uneko ordua: "orain" baino lehenagoko azkena. Ez badago orduren bat geroagokoa, azkena; lehena bada, lehena
        iragarpena.OraingoIndizea = hurrengoa switch
        {
            -1 => Math.Max(0, iragarpena.Orduak.Count - 1),
            0 => 0,
            _ => hurrengoa - 1
        };

        // Orduz orduko taulan egun bakoitzaren lehen zutabea markatu
        for (int k = 0; k < iragarpena.Orduak.Count; k++)
        {
            var o = iragarpena.Orduak[k];
            o.EgunBerria = k == iragarpena.OraingoIndizea || o.Ordua.Hour == 0;
        }

        // Mareak kalkulatu eta egunka taldekatu
        iragarpena.MareaGuztiak = KalkulatuMareak(iragarpena.Orduak);
        iragarpena.MareakEgunka = iragarpena.MareaGuztiak
            .Where(g => g.Ordua.Date >= orainLekuan.Date)
            .GroupBy(g => g.Ordua.Date)
            .Select(talde => new EgunekoMarea { Eguna = talde.Key, Gertaerak = talde.ToList() })
            .ToList();

        return iragarpena;
    }

    /// <summary>
    /// JSONeko "hourly" objektutik aldagai baten i-garren balioa irakurtzen du.
    /// </summary>
    /// <param name="orduak">"hourly" JSON objektua.</param>
    /// <param name="izena">Aldagaiaren izena (adib. "wave_height").</param>
    /// <param name="i">Orduaren indizea.</param>
    /// <returns>Balioa, edo null ez badago edo null bada.</returns>
    private static double? Balioa(JsonElement orduak, string izena, int i)
    {
        // Aldagairik ez badago edo indizea tartetik kanpo badago, ez dago balioa
        if (!orduak.TryGetProperty(izena, out var zerrenda) || i >= zerrenda.GetArrayLength())
            return null;

        var elementua = zerrenda[i];
        return elementua.ValueKind == JsonValueKind.Number ? elementua.GetDouble() : null;
    }

    /// <summary>
    /// Itsas mailaren orduz orduko kurban maximo lokalak (itsasgorak) eta
    /// minimo lokalak (itsasbeherak) bilatzen ditu. Ordu zehatzagoa lortzeko,
    /// hiru puntuen arteko parabola bidezko interpolazioa egiten da.
    /// </summary>
    /// <param name="orduak">Orduz orduko datuak, ordenatuta.</param>
    /// <returns>Aurkitutako marea-gertaerak.</returns>
    public static List<MareaGertaera> KalkulatuMareak(List<OrdukoDatua> orduak)
    {
        var mareak = new List<MareaGertaera>();

        // Lehen eta azken orduak ez dira begiratzen, bi aldeetako ondokoak behar direlako
        for (int i = 1; i < orduak.Count - 1; i++)
        {
            double? a = orduak[i - 1].ItsasMaila, b = orduak[i].ItsasMaila, c = orduak[i + 1].ItsasMaila;
            // Hiru mailetatik bat falta bada, ezin da muturrik zehaztu
            if (a == null || b == null || c == null) continue;

            // Muturra: ondokoak baino altuagoa (itsasgora) edo baxuagoa (itsasbehera)
            bool gora = b > a && b >= c;
            bool behera = b < a && b <= c;
            // Ez da ez gora ez behera: ez da marea-gertaerarik
            if (!gora && !behera) continue;

            // Parabola-interpolazioa: muturraren desplazamendua orduetan (-1..1)
            double izendatzailea = a.Value - 2 * b.Value + c.Value;
            double desplazamendua = izendatzailea == 0 ? 0 : 0.5 * (a.Value - c.Value) / izendatzailea;
            desplazamendua = Math.Clamp(desplazamendua, -1, 1);
            double altuera = b.Value - 0.25 * (a.Value - c.Value) * desplazamendua;

            mareak.Add(new MareaGertaera
            {
                Ordua = orduak[i].Ordua.AddHours(desplazamendua),
                Altuera = altuera,
                Gora = gora
            });
        }
        return mareak;
    }

    /// <summary>
    /// Leku baten API erantzun gordinak eta lortu ziren data. Gordinak gordetzen dira modeloa
    /// ez, berriz analizatzean "orain" ordua ondo kalkulatzeko.
    /// </summary>
    private class CacheSarrera
    {
        /// <summary>
        /// Datuak WebAPItik lortu ziren unea.
        /// </summary>
        public DateTime Data { get; set; }

        /// <summary>
        /// MARINE APIaren erantzuna (null itsasoko daturik ez badago).
        /// </summary>
        public string? MarineJson { get; set; }

        /// <summary>
        /// FORECAST APIaren erantzuna.
        /// </summary>
        public string ForecastJson { get; set; } = string.Empty;

        /// <summary>
        /// Sarrera oraindik baliozkoa den ala ez (CacheIraupena baino berriagoa).
        /// </summary>
        public bool Freskoa => DateTime.Now - Data < CacheIraupena;
    }
}
