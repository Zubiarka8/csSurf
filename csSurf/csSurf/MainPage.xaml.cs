using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using csSurf.Grafikoak;
using csSurf.Laguntzaileak;
using csSurf.Models;
using csSurf.Services;

namespace csSurf;

/*
 * MainPage klasea
 * ---------------------------------------------------------------
 * Aplikazioaren pantaila nagusia (Master-Detail egitura):
 *  - Ezkerrean: bilatzailea, "Nire kokapena" botoia eta gordetako lekuen
 *    zerrenda (defektuzkoa ⭐ ikonoarekin).
 *  - Eskuinean: hautatutako lekuaren uneko itsas egoera, orduz orduko taula
 *    koloreztatua, Canvas grafikoa eta datozen egunetako mareak.
 *  - Overlay modala: bilaketak emaitza bat baino gehiago dituenean.
 *
 * Egoera-aldagaiak:
 *  - _zerbitzua: WebAPI deiak eta cachea kudeatzen dituen zerbitzua.
 *  - listaKokapenak: gordetako lekuak (Preferences-en gordetzen dira).
 *  - listaEmaitzak: bilaketaren emaitzak (modalean erakusten dira).
 *  - _kokapenaHautatua: ezkerreko zerrendan hautatutako lekua.
 *  - _iragarpena: erakusten ari den iragarpena.
 *  - _grafikoa: GraphicsView-k erabiltzen duen marrazkia.
 *  - _kargatzen: WebAPIari galdetzen ari den ala ez (botoiak blokeatzeko).
 *  - _eskaeraZenbakia: eskaera zaharren erantzunak baztertzeko kontagailua.
 *  - _hasieratuta: OnAppearing behin bakarrik hasieratzeko.
 *  - _hautapenaAldatzen: kodetik hautapena aldatzean gertaerak ez errepikatzeko.
 */
public partial class MainPage : ContentPage
{
    private const string PrefKokapenak = "kokapenak_eu"; // gako berria: gordetako lekuen testu zaharrak (gaztelaniaz) baztertzeko

    private readonly EguraldiaService _zerbitzua = new();
    private readonly ObservableCollection<Kokapena> listaKokapenak = new();
    private readonly ObservableCollection<Kokapena> listaEmaitzak = new();
    private readonly IragarpenGrafikoa _grafikoa = new();

    private Kokapena? _kokapenaHautatua;
    private Iragarpena? _iragarpena;
    private bool _kargatzen;
    private int _eskaeraZenbakia;
    private bool _hasieratuta;
    private bool _hautapenaAldatzen;

    /// <summary>
    /// Orria sortzen du, zerrendak eta grafikoa kontrolei lotuz.
    /// </summary>
    public MainPage()
    {
        InitializeComponent();

        cvKokapenak.ItemsSource = listaKokapenak;
        cvEmaitzak.ItemsSource = listaEmaitzak;
        grafikoaView.Drawable = _grafikoa;

        EguneratuBotoienEgoera();
    }

    /// <summary>
    /// Orria lehen aldiz agertzean gordetako lekuak kargatu eta defektuzko
    /// lekuaren iragarpena erakusten du.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_hasieratuta) return;
        _hasieratuta = true;

        KargatuKokapenGordeak();

        // Defektuzko lekua hautatu (SelectionChanged-ek iragarpena kargatzen du)
        var lehenetsia = listaKokapenak.FirstOrDefault(k => k.Lehenetsia) ?? listaKokapenak.FirstOrDefault();
        if (lehenetsia != null)
            cvKokapenak.SelectedItem = lehenetsia;
    }

    // ==========================================
    // LEKU GORDEAK (PREFERENCES)
    // ==========================================

    /// <summary>
    /// Gailuan gordetako lekuen zerrenda kargatzen du (hutsik hasten da lehen aldian).
    /// </summary>
    private void KargatuKokapenGordeak()
    {
        listaKokapenak.Clear();
        List<Kokapena>? gordeak = null;

        try
        {
            string json = Preferences.Default.Get(PrefKokapenak, string.Empty);
            if (!string.IsNullOrEmpty(json))
                gordeak = JsonSerializer.Deserialize<List<Kokapena>>(json);
        }
        catch
        {
            // Datu hondatuak badaude, hasierako zerrendarekin jarraitu
            gordeak = null;
        }

        gordeak ??= new List<Kokapena>();

        // Defektuzkorik ez badago, lehenengoa defektuzko bihurtu
        if (gordeak.Count > 0 && !gordeak.Any(k => k.Lehenetsia))
            gordeak[0].Lehenetsia = true;

        foreach (var k in gordeak)
            listaKokapenak.Add(k);

        GordeKokapenak();
    }

    /// <summary>
    /// Lekuen zerrenda JSON gisa gordetzen du Preferences-en.
    /// </summary>
    private void GordeKokapenak()
    {
        Preferences.Default.Set(PrefKokapenak, JsonSerializer.Serialize(listaKokapenak.ToList()));
    }

    /// <summary>
    /// Leku bat zerrendara gehitzen du (ez badago lehendik) eta hautatzen du,
    /// bere iragarpena kargatzeko. Aurreko lekuak zerrendan gordeta geratzen dira.
    /// </summary>
    /// <param name="berria">Gehitu edo hautatu beharreko lekua.</param>
    private async Task GehituEtaHautatuAsync(Kokapena berria)
    {
        // Koordenatu berdinak dituen lekurik badago, hori berrerabili
        var lehendik = listaKokapenak.FirstOrDefault(k => k.Gakoa == berria.Gakoa);
        var helburua = lehendik ?? berria;

        if (lehendik == null)
        {
            listaKokapenak.Add(berria);
            GordeKokapenak();
        }

        if (ReferenceEquals(cvKokapenak.SelectedItem, helburua))
        {
            // Dagoeneko hautatuta: SelectionChanged ez da jaurtiko, beraz zuzenean kargatu
            await KargatuIragarpenaAsync(helburua, false);
        }
        else
        {
            cvKokapenak.SelectedItem = helburua;
        }
        cvKokapenak.ScrollTo(helburua, position: ScrollToPosition.MakeVisible, animate: true);
    }

    // ==========================================
    // BOTOIEN EGOERA
    // ==========================================

    /// <summary>
    /// Botoiak gaitu edo desgaitzen ditu hautapenaren eta kargaren arabera,
    /// eta desgaituta daudenean itxura gardenagoa ematen die.
    /// </summary>
    private void EguneratuBotoienEgoera()
    {
        bool hautatuta = _kokapenaHautatua != null;

        btnBilatu.IsEnabled = !_kargatzen;
        btnNireKokapena.IsEnabled = !_kargatzen;
        btnEguneratu.IsEnabled = hautatuta && !_kargatzen;
        btnLehenetsi.IsEnabled = hautatuta && !_kargatzen && !_kokapenaHautatua!.Lehenetsia;
        // Gutxienez leku bat geratu behar da zerrendan
        btnEzabatu.IsEnabled = hautatuta && !_kargatzen && listaKokapenak.Count > 1;

        foreach (var botoia in new[] { btnBilatu, btnNireKokapena, btnEguneratu, btnLehenetsi, btnEzabatu })
            botoia.Opacity = botoia.IsEnabled ? 1.0 : 0.5;
    }

    /// <summary>
    /// Kargatze-egoera aldatzen du: adierazlea erakutsi/ezkutatu eta botoiak eguneratu.
    /// </summary>
    /// <param name="kargatzen">True WebAPIari galdetzen hasten denean.</param>
    private void EzarriKargatzen(bool kargatzen)
    {
        _kargatzen = kargatzen;
        actKargatzen.IsVisible = kargatzen;
        actKargatzen.IsRunning = kargatzen;
        EguneratuBotoienEgoera();
    }

    // ==========================================
    // IRAGARPENA KARGATU ETA ERAKUTSI
    // ==========================================

    /// <summary>
    /// Leku baten iragarpena zerbitzutik (cachetik edo WebAPItik) lortu eta
    /// pantailan erakusten du. Bitartean beste leku bat hautatu bada, emaitza
    /// zaharra baztertu egiten da.
    /// </summary>
    /// <param name="kokapena">Kargatu beharreko lekua.</param>
    /// <param name="behartu">True bada, cachea alde batera utzi.</param>
    private async Task KargatuIragarpenaAsync(Kokapena kokapena, bool behartu)
    {
        int eskaera = ++_eskaeraZenbakia;
        EzarriKargatzen(true);

        lblLekua.Text = kokapena.Izena;
        lblLekuXehetasuna.Text = $"{kokapena.Herrialdea} · {kokapena.Koordenatuak}";
        lblIturria.Text = "Datuak lortzen...";

        try
        {
            var iragarpena = await _zerbitzua.LortuIragarpenaAsync(kokapena, behartu);

            // Bitartean beste eskaera bat egin bada, hau baztertu
            if (eskaera != _eskaeraZenbakia) return;

            ErakutsiIragarpena(iragarpena);
        }
        catch (Exception ex)
        {
            if (eskaera != _eskaeraZenbakia) return;
            lblIturria.Text = "Ezin izan dira datuak lortu.";
            await DisplayAlert("Errorea", $"Ezin izan da iragarpena lortu. Egiaztatu Interneteko konexioa.\n\n{ex.Message}", "Ados");
        }
        finally
        {
            if (eskaera == _eskaeraZenbakia)
                EzarriKargatzen(false);
        }
    }

    /// <summary>
    /// Iragarpen oso bat pantailako atal guztietan erakusten du: goiburua,
    /// datuen jatorria, orduz orduko taula, grafikoa eta mareak.
    /// </summary>
    /// <param name="iragarpena">Erakutsi beharreko iragarpena.</param>
    private void ErakutsiIragarpena(Iragarpena iragarpena)
    {
        _iragarpena = iragarpena;

        // Datuen jatorria: WebAPI edo cachea
        if (iragarpena.CachetikDator)
        {
            int minutuak = Math.Max(0, (int)(DateTime.Now - iragarpena.LortzeData).TotalMinutes);
            lblIturria.Text = $"🗄 Cachetik hartuta (duela {minutuak} min lortuak, WebAPIari deitu gabe)";
        }
        else
        {
            lblIturria.Text = $"🌐 WebAPItik lortuak orain ({iragarpena.LortzeData:HH:mm})";
        }

        lblItsasoAbisua.IsVisible = iragarpena.ItsasoDaturikEz;

        // Grafikoa: gaurko 00:00etatik aurrera, "orain" lerroarekin
        _grafikoa.Datuak = iragarpena.Orduak;
        _grafikoa.Mareak = iragarpena.MareaGuztiak;
        _grafikoa.OraingoIndizea = iragarpena.OraingoIndizea;

        // Orduz orduko taula: uneko ordutik aurrera (ItemsSource berriz kargatu)
        var aurrera = iragarpena.OrduakAurrera;
        cvOrduak.ItemsSource = null;
        cvOrduak.ItemsSource = aurrera;

        // Datozen egunetako mareak
        cvMareak.ItemsSource = null;
        cvMareak.ItemsSource = iragarpena.MareakEgunka;
        lblMareaHutsik.IsVisible = iragarpena.MareakEgunka.Count == 0;

        // Uneko ordua hautatu (SelectionChanged-ek uneko egoera erakusten du)
        if (aurrera.Count > 0)
        {
            cvOrduak.SelectedItem = aurrera[0];
            cvOrduak.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
        }
        else
        {
            ErakutsiOrdua(iragarpena.OraingoIndizea);
        }
    }

    /// <summary>
    /// Ordu jakin baten datuak "Uneko itsas egoera" txartelean erakusten ditu,
    /// parametro bakoitza bere kolorearekin, eta grafikoan ordu hori markatzen du.
    /// </summary>
    /// <param name="indizea">Orduaren indizea iragarpenaren Orduak zerrendan.</param>
    private void ErakutsiOrdua(int indizea)
    {
        if (_iragarpena == null || indizea < 0 || indizea >= _iragarpena.Orduak.Count) return;

        var datua = _iragarpena.Orduak[indizea];
        bool orain = indizea == _iragarpena.OraingoIndizea;

        lblEgoeraIzenburua.Text = orain
            ? $"Uneko itsas egoera ({datua.DataOsoa})"
            : $"Hautatutako ordua: {datua.DataOsoa}";

        // Eguraldia
        lblIkonoa.Text = datua.Ikonoa;
        lblDeskribapena.Text = datua.EguraldiDeskribapena;
        lblTenperatura.Text = $"{datua.TenperaturaTestua}C";
        MargotuTxartela(brdEguraldia, datua.TenperaturaKolorea, lblTenperatura);

        // Olatua (pilularen kolorea altueraren arabera)
        lblOlatua.Text = $"{datua.OlatuTestua} m";
        lblOlatuGezia.Rotation = datua.OlatuGeziaBiraketa;
        lblOlatuXehetasuna.Text = $"{datua.OlatuNorabideIzena} · {datua.PeriodoTestua} s";
        MargotuTxartela(brdOlatua, datua.OlatuKolorea, lblOlatua);

        // Swell-a
        lblSwell.Text = $"{datua.SwellTestua} m";
        lblSwellGezia.Rotation = datua.SwellNorabidea ?? 0;
        string swellNorabidea = datua.SwellNorabidea.HasValue ? OrdukoDatua.NorabideIzena(datua.SwellNorabidea.Value) : "-";
        lblSwellXehetasuna.Text = $"{swellNorabidea} · {datua.SwellPeriodoTestua} s";
        MargotuTxartela(brdSwell, datua.SwellKolorea, lblSwell);

        // Haizea (kolorea abiaduraren arabera)
        lblHaizea.Text = $"{datua.HaizeTestua} kt";
        lblHaizeGezia.Rotation = datua.HaizeGeziaBiraketa;
        lblHaizeXehetasuna.Text = $"{datua.HaizeNorabideIzena} · boladak {datua.BoladaTestua} kt";
        MargotuTxartela(brdHaizea, datua.HaizeKolorea, lblHaizea);

        // Marea: uneko maila, joera eta hurrengo itsasgora/itsasbehera
        lblMarea.Text = datua.ItsasMaila.HasValue ? $"{datua.MareaTestua} m" : "-";
        lblMareaJoera.Text = KalkulatuMareaJoera(indizea);
        var hurrengoa = _iragarpena.MareaGuztiak.FirstOrDefault(m => m.Ordua > datua.Ordua);
        lblHurrengoMarea.Text = hurrengoa != null
            ? $"{hurrengoa.Ikonoa} {hurrengoa.Mota} {hurrengoa.OrduTestua}"
            : "-";

        // Egunez eguneko mareen zerrenda hautatutako orduaren egunera eraman (iragana bada, lehen egunera)
        int eguna = _iragarpena.MareakEgunka.FindIndex(e => e.Eguna == datua.Ordua.Date);
        if (_iragarpena.MareakEgunka.Count > 0)
            cvMareak.ScrollTo(Math.Max(0, eguna), position: ScrollToPosition.Start, animate: true);

        // Grafikoan ordua markatu
        _grafikoa.HautatutakoIndizea = indizea;
        grafikoaView.Invalidate();
    }

    /// <summary>
    /// Balioaren pilula (Border txikia) parametroaren kolorez margotzen du eta
    /// barruko testuari kolore irakurgarria ematen dio.
    /// </summary>
    /// <param name="txartela">Margotu beharreko pilula (Border-a).</param>
    /// <param name="kolorea">Parametroaren kolorea.</param>
    /// <param name="testuak">Txartelaren barruko testuak.</param>
    private static void MargotuTxartela(Border txartela, Color kolorea, params Label[] testuak)
    {
        txartela.BackgroundColor = kolorea;
        var testuKolorea = KoloreEskala.TestuKolorea(kolorea);
        foreach (var testua in testuak)
            testua.TextColor = testuKolorea;
    }

    /// <summary>
    /// Itsas maila igotzen ala jaisten ari den kalkulatzen du hurrengo
    /// orduarekin alderatuz.
    /// </summary>
    /// <param name="indizea">Orduaren indizea.</param>
    /// <returns>Joeraren testua ("↗ Igotzen" / "↘ Jaisten") edo hutsik.</returns>
    private string KalkulatuMareaJoera(int indizea)
    {
        if (_iragarpena == null || indizea + 1 >= _iragarpena.Orduak.Count) return string.Empty;

        double? orain = _iragarpena.Orduak[indizea].ItsasMaila;
        double? hurrengoa = _iragarpena.Orduak[indizea + 1].ItsasMaila;
        if (orain == null || hurrengoa == null) return string.Empty;

        return hurrengoa > orain ? "↗ Igotzen" : "↘ Jaisten";
    }

    // ==========================================
    // LEKUEN ZERRENDA (HAUTAPENA)
    // ==========================================

    /// <summary>
    /// Ezkerreko zerrendan leku bat hautatzean bere iragarpena kargatzen du
    /// (cachean badago, WebAPIari deitu gabe).
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen CollectionView-a.</param>
    /// <param name="e">Hautapen berria eta aurrekoa.</param>
    private async void OnKokapenaSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        _kokapenaHautatua = e.CurrentSelection.FirstOrDefault() as Kokapena;
        EguneratuBotoienEgoera();

        if (_kokapenaHautatua != null)
            await KargatuIragarpenaAsync(_kokapenaHautatua, false);
    }

    /// <summary>
    /// Hautatutako lekua defektuzko bihurtzen du (aplikazioa irekitzean
    /// lehenbizi kargatuko dena).
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnLehenetsiClicked(object? sender, EventArgs e)
    {
        if (_kokapenaHautatua == null) return;

        // Defektuzko bakarra egon dadin, besteei marka kendu
        foreach (var k in listaKokapenak)
            k.Lehenetsia = ReferenceEquals(k, _kokapenaHautatua);

        GordeKokapenak();
        EguneratuBotoienEgoera();
        await DisplayAlert("Ondo", $"\"{_kokapenaHautatua.Izena}\" da orain defektuzko lekua.", "Ados");
    }

    /// <summary>
    /// Hautatutako lekua zerrendatik ezabatzen du, berrespena eskatu ondoren.
    /// Defektuzkoa ezabatzen bada, lehenengoa bihurtzen da defektuzko.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnEzabatuClicked(object? sender, EventArgs e)
    {
        if (_kokapenaHautatua == null || listaKokapenak.Count <= 1) return;

        bool baieztatu = await DisplayAlert("Ezabatu", $"Ziur zaude \"{_kokapenaHautatua.Izena}\" ezabatu nahi duzula?", "Bai", "Ez");
        if (!baieztatu) return;

        bool lehenetsiaZen = _kokapenaHautatua.Lehenetsia;
        listaKokapenak.Remove(_kokapenaHautatua);

        // Defektuzkoa ezabatu bada, lehenengoari eman marka
        if (lehenetsiaZen)
            listaKokapenak[0].Lehenetsia = true;

        GordeKokapenak();

        // Defektuzko lekua hautatu (bere iragarpena kargatzeko)
        cvKokapenak.SelectedItem = listaKokapenak.First(k => k.Lehenetsia);
    }

    /// <summary>
    /// Iragarpenen cachea eta gordetako lekuak ezabatzen ditu, berrespena eskatu
    /// ondoren, eta hasierako lekuekin berriz kargatzen du.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnHustuCacheaClicked(object? sender, EventArgs e)
    {
        bool baieztatu = await DisplayAlert("Cachea hustu",
            "Iragarpenen cachea eta gordetako leku guztiak ezabatuko dira. Jarraitu?",
            "Bai", "Ez");
        if (!baieztatu) return;

        _zerbitzua.HustuCachea();
        Preferences.Default.Remove(PrefKokapenak);

        cvKokapenak.SelectedItem = null;
        KargatuKokapenGordeak();
        await DisplayAlert("Ondo", "Cachea hustu da.", "Ados");
    }

    // ==========================================
    // LEKU BERRIA BILATU
    // ==========================================

    /// <summary>
    /// Bilatzailearen testua aztertzen du: koordenatuak badira zuzenean
    /// gehitzen ditu; bestela leku-izena WebAPIan bilatzen du. Emaitza bat
    /// baino gehiago badaude, modala erakusten da aukeratzeko.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia edo Entry-a.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnBilatuClicked(object? sender, EventArgs e)
    {
        string testua = entBilatu.Text?.Trim() ?? string.Empty;

        // Testu hutsa ez onartu
        if (string.IsNullOrEmpty(testua))
        {
            await DisplayAlert("Abisua", "Idatzi leku baten izena edo koordenatuak (adib. 43.40, -2.70).", "Ados");
            return;
        }

        // Koordenatuak idatzi badira, ez da bilaketarik behar
        if (SaiatuKoordenatuakIrakurtzen(testua, out double lat, out double lon))
        {
            entBilatu.Text = string.Empty;
            await GehituEtaHautatuAsync(new Kokapena
            {
                Izena = $"Kokapena {lat.ToString("0.00", CultureInfo.InvariantCulture)}, {lon.ToString("0.00", CultureInfo.InvariantCulture)}",
                Herrialdea = "Eskuz sartutako koordenatuak",
                Latitudea = lat,
                Longitudea = lon
            });
            return;
        }

        // Leku-izena WebAPIan bilatu (bitartean botoiak blokeatuta)
        List<Kokapena> emaitzak;
        EzarriKargatzen(true);
        try
        {
            emaitzak = await _zerbitzua.BilatuKokapenakAsync(testua);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Errorea", $"Ezin izan da lekua bilatu. Egiaztatu Interneteko konexioa.\n\n{ex.Message}", "Ados");
            return;
        }
        finally
        {
            EzarriKargatzen(false);
        }

        if (emaitzak.Count == 0)
        {
            await DisplayAlert("Abisua", $"Ez da \"{testua}\" izeneko lekurik aurkitu.", "Ados");
            return;
        }

        entBilatu.Text = string.Empty;

        // Emaitza bakarra: zuzenean gehitu
        if (emaitzak.Count == 1)
        {
            await GehituEtaHautatuAsync(emaitzak[0]);
            return;
        }

        // Hainbat emaitza: modalean aukeratzeko erakutsi
        listaEmaitzak.Clear();
        foreach (var emaitza in emaitzak)
            listaEmaitzak.Add(emaitza);

        lblEmaitzaKopurua.Text = $"{emaitzak.Count} emaitza aurkitu dira \"{testua}\" bilatzean.";
        cvEmaitzak.SelectedItem = null;
        vistaEmaitzak.IsVisible = true;
    }

    /// <summary>
    /// Testu bat "latitudea, longitudea" formatuko koordenatuak diren aztertzen du.
    /// </summary>
    /// <param name="testua">Erabiltzaileak idatzitako testua.</param>
    /// <param name="lat">Irakurritako latitudea.</param>
    /// <param name="lon">Irakurritako longitudea.</param>
    /// <returns>True koordenatu zuzenak badira.</returns>
    private static bool SaiatuKoordenatuakIrakurtzen(string testua, out double lat, out double lon)
    {
        lat = lon = 0;
        // Bi zenbaki hamartar (puntuarekin), koma, puntu eta koma edo zuriunez bereizita
        var bat = Regex.Match(testua, @"^\s*(-?\d+(?:\.\d+)?)\s*[,;\s]\s*(-?\d+(?:\.\d+)?)\s*$");
        if (!bat.Success) return false;

        lat = double.Parse(bat.Groups[1].Value, CultureInfo.InvariantCulture);
        lon = double.Parse(bat.Groups[2].Value, CultureInfo.InvariantCulture);

        // Tarte baliozkoak egiaztatu
        return lat is >= -90 and <= 90 && lon is >= -180 and <= 180;
    }

    /// <summary>
    /// Gailuaren kokapena (GPS / Windows-eko kokapen-zerbitzua) lortu eta
    /// leku berri gisa gehitzen du.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnNireKokapenaClicked(object? sender, EventArgs e)
    {
        Location? kokapena;
        EzarriKargatzen(true);
        try
        {
            // Kokapena erabiltzeko baimena eskatu
            var baimena = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (baimena != PermissionStatus.Granted)
            {
                await DisplayAlert("Abisua", "Kokapena erabiltzeko baimena behar da. Gaitu sistemaren ezarpenetan.", "Ados");
                return;
            }

            // Uneko kokapena eskatu; lortzen ez bada, ezagutzen den azkena erabili
            kokapena = await Geolocation.Default.GetLocationAsync(
                           new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)))
                       ?? await Geolocation.Default.GetLastKnownLocationAsync();
        }
        catch (FeatureNotEnabledException)
        {
            await DisplayAlert("Abisua", "Kokapen-zerbitzua desgaituta dago. Gaitu sistemaren ezarpenetan.", "Ados");
            return;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Errorea", $"Ezin izan da kokapena lortu.\n\n{ex.Message}", "Ados");
            return;
        }
        finally
        {
            EzarriKargatzen(false);
        }

        if (kokapena == null)
        {
            await DisplayAlert("Abisua", "Ezin izan da gailuaren kokapena lortu.", "Ados");
            return;
        }

        await GehituEtaHautatuAsync(new Kokapena
        {
            Izena = "📍 Nire kokapena",
            Herrialdea = "Gailuaren kokapena",
            Latitudea = kokapena.Latitude,
            Longitudea = kokapena.Longitude
        });
    }

    // ==========================================
    // MODALA: BILAKETAREN EMAITZAK
    // ==========================================

    /// <summary>
    /// Modalean emaitza bat aukeratzean, modala itxi eta lekua gehitu/hautatzen du.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen CollectionView-a.</param>
    /// <param name="e">Hautapen berria eta aurrekoa.</param>
    private async void OnEmaitzaSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Kokapena aukeratua) return;

        vistaEmaitzak.IsVisible = false;
        await GehituEtaHautatuAsync(aukeratua);
    }

    /// <summary>
    /// Bilaketaren modala ixten du ezer aukeratu gabe.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private void OnUtziEmaitzakClicked(object? sender, EventArgs e)
    {
        vistaEmaitzak.IsVisible = false;
        listaEmaitzak.Clear();
    }

    // ==========================================
    // EGUNERATU (CACHEA ALDE BATERA UTZITA)
    // ==========================================

    /// <summary>
    /// Hautatutako lekuaren datuak WebAPIari berriz eskatzen dizkio, cachea
    /// erabili gabe.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnEguneratuClicked(object? sender, EventArgs e)
    {
        if (_kokapenaHautatua == null) return;
        await KargatuIragarpenaAsync(_kokapenaHautatua, true);
    }

    // ==========================================
    // ORDU BAT HAUTATU (TAULA ETA GRAFIKOA)
    // ==========================================

    /// <summary>
    /// Orduz orduko taulan zutabe bat hautatzean, ordu horren datuak
    /// txartel nagusian eta grafikoan erakusten ditu.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen CollectionView-a.</param>
    /// <param name="e">Hautapen berria eta aurrekoa.</param>
    private void OnOrduaSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_hautapenaAldatzen || _iragarpena == null) return;
        if (e.CurrentSelection.FirstOrDefault() is not OrdukoDatua datua) return;

        ErakutsiOrdua(_iragarpena.Orduak.IndexOf(datua));
    }

    /// <summary>
    /// Grafikoa ukitzean (edo klik egitean), posizio horri dagokion ordua
    /// hautatzen du eta taula ordu horretara mugitzen du.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen GraphicsView-a.</param>
    /// <param name="e">Ukipenaren puntuak.</param>
    private void OnGrafikoaUkitu(object? sender, TouchEventArgs e)
    {
        if (_iragarpena == null || e.Touches.Length == 0) return;

        int indizea = _grafikoa.IndizeaPosiziotik(e.Touches[0].X);
        if (indizea < 0) return;

        if (indizea >= _iragarpena.OraingoIndizea)
        {
            // Taulan dagoen ordua: hautatu eta bistara ekarri (SelectionChanged-ek erakusten du)
            var datua = _iragarpena.Orduak[indizea];
            cvOrduak.SelectedItem = datua;
            cvOrduak.ScrollTo(datua, position: ScrollToPosition.Center, animate: true);
        }
        else
        {
            // Iraganeko ordua: taulan ez dago, beraz hautapena kendu eta zuzenean erakutsi
            _hautapenaAldatzen = true;
            cvOrduak.SelectedItem = null;
            _hautapenaAldatzen = false;
            ErakutsiOrdua(indizea);
        }
    }
}
