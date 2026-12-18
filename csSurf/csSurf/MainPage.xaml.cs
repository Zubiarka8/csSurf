using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using csSurf.Grafikoak;
using csSurf.Laguntzaileak;
using csSurf.Models;
using csSurf.Services;

namespace csSurf;

/// <summary>
/// Aplikazioaren pantaila bakarra. Ezkerrean bilatzailea eta gordetako lekuak daude;
/// eskuinean hautatutako lekuaren itsas egoera, orduko taula, grafikoa eta mareak.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>Gordetako lekuen gakoa Preferences-en. "_eu" gehitu zaio gaztelaniazko gordetako datu zaharrak ez irakurtzeko.</summary>
    private const string PrefKokapenak = "kokapenak_eu";

    /// <summary>WebAPI deiak eta cachea kudeatzen ditu.</summary>
    private readonly EguraldiaService _zerbitzua = new();

    /// <summary>Ezkerreko zerrendako lekuak. Aldatzean Preferences-en gordetzen dira.</summary>
    private readonly ObservableCollection<Kokapena> listaKokapenak = new();

    /// <summary>Bilaketaren emaitzak, modalean aukeratzeko.</summary>
    private readonly ObservableCollection<Kokapena> listaEmaitzak = new();

    /// <summary>GraphicsView-ak marrazten duen grafikoa.</summary>
    private readonly IragarpenGrafikoa _grafikoa = new();

    /// <summary>Ezkerreko zerrendan hautatuta dagoen lekua.</summary>
    private Kokapena? _kokapenaHautatua;

    /// <summary>Pantailan erakusten ari den iragarpena.</summary>
    private Iragarpena? _iragarpena;

    /// <summary>WebAPIri galdetzen ari den bitartean true; botoiak blokeatzeko.</summary>
    private bool _kargatzen;

    /// <summary>Eskaera bakoitzak zenbaki bat hartzen du; zaharkitutako erantzunak baztertzeko.</summary>
    private int _eskaeraZenbakia;

    /// <summary>OnAppearing behin bakarrik exekutatzeko.</summary>
    private bool _hasieratuta;

    /// <summary>Kodetik hautapena aldatzean, SelectionChanged-ek ezer ez egiteko.</summary>
    private bool _hautapenaAldatzen;

    /// <summary>EgokituInterfazea behin gutxienez exekutatu den.</summary>
    private bool _diseinuaEzarrita;

    /// <summary>Pantaila estua da (&lt; 900 px): alboko panela gainjarrita erabiltzen da.</summary>
    private bool _estua;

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

        SizeChanged += (_, _) => EgokituInterfazea();
    }

    /// <summary>
    /// Orria lehen aldiz agertzean gordetako lekuak kargatu eta defektuzko
    /// lekuaren iragarpena erakusten du.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Behin bakarrik hasieratu, orria berriz agertzean hautapena ez galtzeko
        if (_hasieratuta) return;
        _hasieratuta = true;

        KargatuKokapenGordeak();

        // Defektuzko lekua hautatu (SelectionChanged-ek iragarpena kargatzen du)
        var lehenetsia = listaKokapenak.FirstOrDefault(k => k.Lehenetsia) ?? listaKokapenak.FirstOrDefault();
        if (lehenetsia != null)
            cvKokapenak.SelectedItem = lehenetsia;
    }

    /// <summary>
    /// Gailuan gordetako lekuen zerrenda kargatzen du (lehen aldian Zarautz jartzen da hasierako kokapen gisa).
    /// </summary>
    private void KargatuKokapenGordeak()
    {
        listaKokapenak.Clear();
        List<Kokapena>? gordeak = null;

        try
        {
            string json = Preferences.Default.Get(PrefKokapenak, string.Empty);
            // Gordetako daturik badago, irakurri
            if (!string.IsNullOrEmpty(json))
                gordeak = JsonSerializer.Deserialize<List<Kokapena>>(json);
        }
        catch
        {
            // Datu hondatuak badaude, hasierako zerrendarekin jarraitu
            gordeak = null;
        }

        gordeak ??= new List<Kokapena>();

        // Lehen aldian (edo zerrenda hutsik) hasierako kokapena: enuntziatuak lehenbizi ikusiko dena eskatzen du
        if (gordeak.Count == 0)
            gordeak.Add(new Kokapena { Izena = "Zarautz", Herrialdea = "Gipuzkoa, Euskadi", Latitudea = 43.2833, Longitudea = -2.1717, Lehenetsia = true });

        // Defektuzkorik ez badago, lehenengoa defektuzko bihurtu
        if (gordeak.Count > 0 && !gordeak.Any(k => k.Lehenetsia))
            gordeak[0].Lehenetsia = true;

        // Gordetako lekuak zerrendara pasa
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
    /// Koordenatu soilak dituen lekuari bere izen erreala jartzen dio. Botoiak blokeatuta
    /// daude itxaroten den bitartean.
    /// </summary>
    /// <param name="kokapena">Izena jarri behar zaion lekua.</param>
    private async Task IzenaEzarriAsync(Kokapena kokapena)
    {
        EzarriKargatzen(true);
        try { await _zerbitzua.EzarriLekuIzenaAsync(kokapena); }
        finally { EzarriKargatzen(false); }
    }

    /// <summary>
    /// Lekua zerrendara gehitzen du (koordenatu berdinekoa ez badago) eta hautatzen du.
    /// Aurreko lekuak zerrendan geratzen dira.
    /// </summary>
    /// <param name="berria">Gehitu edo hautatu beharreko lekua.</param>
    private async Task GehituEtaHautatuAsync(Kokapena berria)
    {
        // Koordenatu berdinak dituen lekurik badago, hori berrerabili
        var lehendik = listaKokapenak.FirstOrDefault(k => k.Gakoa == berria.Gakoa);
        var helburua = lehendik ?? berria;

        // Leku berria bada, zerrendara gehitu eta gorde
        if (lehendik == null)
        {
            listaKokapenak.Add(berria);
            GordeKokapenak();
        }

        // Lekua hautatuta badago, SelectionChanged ez da jaurtiko: iragarpena zuzenean kargatu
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

        // Desgaituta dauden botoiak gardenago ikusi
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
            // Konexiorik gabe edo APIak huts eginda: erabiltzaileari abisatu. Eskaera zaharra bada, ez ezer erakutsi
            if (eskaera != _eskaeraZenbakia) return;
            lblIturria.Text = "Ezin izan dira datuak lortu.";
            await DisplayAlert("Errorea", $"Ezin izan da iragarpena lortu. Egiaztatu Interneteko konexioa.\n\n{ex.Message}", "Ados");
        }
        finally
        {
            // Eskaera berriagorik ez bada, botoiak berriz gaitu; bestela hark amaituko du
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
        // Iragarpenik edo ordu baliozkorik ez badago, ez dago zer erakutsirik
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

        // Olatu luzea
        lblOlatuLuze.Text = $"{datua.OlatuLuzeTestua} m";
        lblOlatuLuzeGezia.Rotation = datua.OlatuLuzeNorabidea ?? 0;
        string olatuLuzeNorabidea = datua.OlatuLuzeNorabidea.HasValue ? OrdukoDatua.NorabideIzena(datua.OlatuLuzeNorabidea.Value) : "-";
        lblOlatuLuzeXehetasuna.Text = $"{olatuLuzeNorabidea} · {datua.OlatuLuzePeriodoTestua} s";
        MargotuTxartela(brdOlatuLuze, datua.OlatuLuzeKolorea, lblOlatuLuze);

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
        // Mareen daturik badago, zerrenda hautatutako egunera eraman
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
        // Testu guztiei kolore irakurgarria ezarri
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
        // Azken orduan ez dago hurrengoarekin alderatzerik
        if (_iragarpena == null || indizea + 1 >= _iragarpena.Orduak.Count) return string.Empty;

        double? orain = _iragarpena.Orduak[indizea].ItsasMaila;
        double? hurrengoa = _iragarpena.Orduak[indizea + 1].ItsasMaila;
        // Maila falta bada, ezin da joera zehaztu
        if (orain == null || hurrengoa == null) return string.Empty;

        return hurrengoa > orain ? "↗ Igotzen" : "↘ Jaisten";
    }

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
        // Pantaila estuan, lekua hautatzean alboko panela itxi
        if (_estua && _kokapenaHautatua != null) albopanela.IsVisible = false;

        // Lekurik hautatuta badago, bere iragarpena kargatu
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
        // Lekurik hautatuta ez badago, ez dago zer egin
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
        // Gutxienez leku bat geratu behar da zerrendan
        if (_kokapenaHautatua == null || listaKokapenak.Count <= 1) return;

        bool baieztatu = await DisplayAlert("Ezabatu", $"Ziur zaude \"{_kokapenaHautatua.Izena}\" ezabatu nahi duzula?", "Bai", "Ez");
        // Erabiltzaileak ezetz esan badu, ez ezabatu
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
        // Erabiltzaileak ezetz esan badu, ez hustu
        if (!baieztatu) return;

        _zerbitzua.HustuCachea();
        Preferences.Default.Remove(PrefKokapenak);

        cvKokapenak.SelectedItem = null;
        KargatuKokapenGordeak();
        await DisplayAlert("Ondo", "Cachea hustu da.", "Ados");
    }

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
            var eskuzkoa = new Kokapena
            {
                Izena = $"Kokapena {lat.ToString("0.00", CultureInfo.InvariantCulture)}, {lon.ToString("0.00", CultureInfo.InvariantCulture)}",
                Herrialdea = "Eskuz sartutako koordenatuak",
                Latitudea = lat,
                Longitudea = lon
            };
            await IzenaEzarriAsync(eskuzkoa);
            await GehituEtaHautatuAsync(eskuzkoa);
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
            // Bilaketak huts egin du (normalean Interneterik ez dagoelako): abisua eta atera, ez dago emaitzarik erakusteko
            await DisplayAlert("Errorea", $"Ezin izan da lekua bilatu. Egiaztatu Interneteko konexioa.\n\n{ex.Message}", "Ados");
            return;
        }
        finally
        {
            EzarriKargatzen(false);
        }

        // Ez da lekurik aurkitu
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
        // Emaitzak modalaren zerrendara pasa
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
        // Testua ez da "zenbakia, zenbakia" formatukoa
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
            // Baimenik ez bada eman, ezin da kokapena lortu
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
            // Gailuak kokapen-zerbitzua itzalita dauka (baimena ematea ez da nahikoa)
            await DisplayAlert("Abisua", "Kokapen-zerbitzua desgaituta dago. Gaitu sistemaren ezarpenetan.", "Ados");
            return;
        }
        catch (Exception ex)
        {
            // Beste edozein errore (GPS seinalerik ez, denbora-muga...): abisatu eta kokapenik gabe jarraitu
            await DisplayAlert("Errorea", $"Ezin izan da kokapena lortu.\n\n{ex.Message}", "Ados");
            return;
        }
        finally
        {
            EzarriKargatzen(false);
        }

        // Kokapenik lortu ez bada, abisatu eta atera
        if (kokapena == null)
        {
            await DisplayAlert("Abisua", "Ezin izan da gailuaren kokapena lortu.", "Ados");
            return;
        }

        var nireKokapena = new Kokapena
        {
            Izena = "Nire kokapena",
            Herrialdea = "Gailuaren kokapena",
            Latitudea = kokapena.Latitude,
            Longitudea = kokapena.Longitude
        };
        await IzenaEzarriAsync(nireKokapena);
        await GehituEtaHautatuAsync(nireKokapena);
    }

    /// <summary>
    /// Modalean emaitza bat aukeratzean, modala itxi eta lekua gehitu/hautatzen du.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen CollectionView-a.</param>
    /// <param name="e">Hautapen berria eta aurrekoa.</param>
    private async void OnEmaitzaSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Hautapena kentzean (null) ez da ezer egin behar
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

    /// <summary>
    /// Hautatutako lekuaren datuak WebAPIari berriz eskatzen dizkio, cachea
    /// erabili gabe.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private async void OnEguneratuClicked(object? sender, EventArgs e)
    {
        // Lekurik hautatuta ez badago, ez dago zer berritu
        if (_kokapenaHautatua == null) return;
        await KargatuIragarpenaAsync(_kokapenaHautatua, true);
    }

    /// <summary>
    /// Orduz orduko taulan zutabe bat hautatzean, ordu horren datuak
    /// txartel nagusian eta grafikoan erakusten ditu.
    /// </summary>
    /// <param name="sender">Gertaera abiarazi duen CollectionView-a.</param>
    /// <param name="e">Hautapen berria eta aurrekoa.</param>
    private void OnOrduaSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Kodetik aldatzen ari bada edo iragarpenik ez badago, ez egin ezer
        if (_hautapenaAldatzen || _iragarpena == null) return;
        // Hautapena ezabatu bada, ez dago ordurik erakusteko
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
        // Iragarpenik edo ukipenik ez badago, ez egin ezer
        if (_iragarpena == null || e.Touches.Length == 0) return;

        int indizea = _grafikoa.IndizeaPosiziotik(e.Touches[0].X);
        // Grafikoaren eremutik kanpo ukitu da
        if (indizea < 0) return;

        // Gaurtik aurrerako ordua taulan dago; lehenagokoa ez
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

    /// <summary>
    /// Alboko panela irekitzen edo ixten du. ☰ eta ✕ botoiak pantaila estuetan bakarrik ageri dira.
    /// </summary>
    /// <param name="sender">Sakatutako botoia.</param>
    /// <param name="e">Gertaeraren argumentuak.</param>
    private void OnAlboaToggleClicked(object? sender, EventArgs e) =>
        albopanela.IsVisible = !albopanela.IsVisible;

    /// <summary>
    /// Leihoaren zabalerara egokitzen du diseinua. Pantaila estuetan alboko panela
    /// gainjarri egiten da (☰ botoiarekin) eta parametro-txartelak lerro anitzetan jartzen dira.
    /// Leihoaren tamaina aldatzen den bakoitzean exekutatzen da.
    /// </summary>
    private void EgokituInterfazea()
    {
        double w = Width;
        // Orria oraindik neurtu gabe badago, ez dago zer egokitu
        if (w <= 0) return;

        bool estua = w < 900;
        double edukiZabalera = estua ? w : w - 320;
        bool txikia = edukiZabalera < 520;

        // Alboko panela bakarrik ukitu estua/zabala aldatzen denean, erabiltzaileak irekita utzitakoa ez galtzeko
        if (!_diseinuaEzarrita || estua != _estua)
        {
            _diseinuaEzarrita = true;
            _estua = estua;
            gridNagusia.ColumnDefinitions[0].Width = estua ? new GridLength(0) : new GridLength(320);
            Grid.SetColumnSpan(albopanela, estua ? 2 : 1);
            albopanela.IsVisible = !estua;
            btnMenua.IsVisible = estua;
            btnAlboaItxi.IsVisible = estua;
        }

        // Parametro-txartelak: 5 zutabe zabaletan; olatua lerro osoan + 4 edo 2 zutabe estuetan
        var txartelak = gridParametroak.Children.Cast<View>().ToList();
        gridParametroak.ColumnDefinitions.Clear();
        gridParametroak.RowDefinitions.Clear();
        // Zabal: txartelak lerro bakarrean
        if (edukiZabalera >= 900)
        {
            // Zabala: txartel guztiak lerro bakarrean, olatuak zabalera pixka bat gehiagorekin
            gridParametroak.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.4, GridUnitType.Star)));
            for (int i = 1; i < txartelak.Count; i++) gridParametroak.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (int i = 0; i < txartelak.Count; i++) { Grid.SetRow(txartelak[i], 0); Grid.SetColumn(txartelak[i], i); Grid.SetColumnSpan(txartelak[i], 1); }
        }
        else
        {
            // Estua: olatua lerro osoan eta gainerakoak k zutabetan (4 tabletan, 2 telefonoan)
            int k = edukiZabalera >= 520 ? 4 : 2;
            for (int i = 0; i < k; i++) gridParametroak.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            for (int i = 0; i <= (txartelak.Count - 1 + k - 1) / k; i++) gridParametroak.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            // Ordena: olatua, olatu luzea, marea, haizea, eguraldia
            var ordena = new[] { txartelak[0], txartelak[1], txartelak[3], txartelak[2], txartelak[4] };
            Grid.SetRow(ordena[0], 0); Grid.SetColumn(ordena[0], 0); Grid.SetColumnSpan(ordena[0], k);
            for (int i = 1; i < ordena.Length; i++) { Grid.SetRow(ordena[i], 1 + (i - 1) / k); Grid.SetColumn(ordena[i], (i - 1) % k); Grid.SetColumnSpan(ordena[i], 1); }
        }

        vslEdukia.Padding = txikia ? new Thickness(10) : edukiZabalera < 700 ? new Thickness(16) : new Thickness(28, 24);
        vslEdukia.Spacing = txikia ? 12 : 20;
        lblLekua.FontSize = txikia ? 26 : edukiZabalera < 700 ? 32 : 38;
        // Atal guztien barne-marjina berdina izan dadin
        foreach (var txartela in vslEdukia.Children.OfType<Border>())
            txartela.Padding = txikia ? new Thickness(12) : new Thickness(20);
        // Letra handiagoak telefonoan: balio nagusiak eta xehetasunak errazago irakurtzeko
        lblOlatua.FontSize = txikia ? 44 : 36;
        foreach (var l in new[] { lblOlatuLuze, lblHaizea, lblMarea })
            l.FontSize = txikia ? 30 : 24;
        lblTenperatura.FontSize = txikia ? 24 : 20;
        foreach (var l in new[] { lblOlatuXehetasuna, lblOlatuLuzeXehetasuna, lblHaizeXehetasuna, lblHurrengoMarea, lblDeskribapena })
            l.FontSize = txikia ? 14 : 12;
        gridParametroak.ColumnSpacing = gridParametroak.RowSpacing = txikia ? 10 : 12;
        gridTaula.ColumnDefinitions[0].Width = new GridLength(txikia ? 88 : 110);

        // Grafikoa: 840 px (egun bakoitzeko ~120 px) eta alboetara korritu; pantaila zabalean eremu osoa betetzen du
        double grafikoZabalera = Math.Max(640, edukiZabalera - 2 * vslEdukia.Padding.Left - 40);
        grafikoaView.WidthRequest = estua || txikia ? 840 : grafikoZabalera;
        grafikoaView.HeightRequest = txikia ? 360 : 320;
    }
}
