using System.Globalization;
using csSurf.Laguntzaileak;

namespace csSurf.Models;

/// <summary>
/// Iragarpeneko ordu bakar baten datuak: itsasoa (olatua, olatu luzea, periodoa, marea) eta
/// eguraldia (haizea, tenperatura, prezipitazioa, eguraldi-kodea).
/// Itsasoko datuak nullable dira, APIak ez baitu daturik ematen lehorreko lekuetan.
/// Gainerako propietateak kalkulatuak dira (testuak, koloreak, ikonoak) eta XAML-etik zuzenean lotzen dira.
/// </summary>
public class OrdukoDatua
{
    /// <summary>
    /// Haizetsutzat hartzen den gutxieneko abiadura (korapilotan).
    /// </summary>
    public const double HaizetsuMuga = 20;

    /// <summary>
    /// Asteko egunen izen laburrak euskaraz (igandetik hasita, DayOfWeek-en ordena).
    /// </summary>
    public static readonly string[] EgunLaburrak = { "Ig", "Al", "Ar", "Az", "Og", "Ol", "Lr" };

    /// <summary>
    /// Asteko egunen izen osoak euskaraz (igandetik hasita, DayOfWeek-en ordena).
    /// </summary>
    public static readonly string[] EgunOsoak = { "Igandea", "Astelehena", "Asteartea", "Asteazkena", "Osteguna", "Ostirala", "Larunbata" };

    /// <summary>
    /// Datuari dagokion ordua (lekuaren ordu lokalean).
    /// </summary>
    public DateTime Ordua { get; set; }

    /// <summary>
    /// Olatuaren altuera esanguratsua metrotan.
    /// </summary>
    public double? OlatuAltuera { get; set; }

    /// <summary>
    /// Olatua datorren norabidea graduetan (0 = iparraldetik).
    /// </summary>
    public double? OlatuNorabidea { get; set; }

    /// <summary>
    /// Olatuaren periodoa segundotan.
    /// </summary>
    public double? OlatuPeriodoa { get; set; }

    /// <summary>
    /// Olatu luzearen (hondoko olatuaren) altuera metrotan.
    /// </summary>
    public double? OlatuLuzeAltuera { get; set; }

    /// <summary>
    /// Olatu luzea datorren norabidea graduetan.
    /// </summary>
    public double? OlatuLuzeNorabidea { get; set; }

    /// <summary>
    /// Olatu luzearen periodoa segundotan.
    /// </summary>
    public double? OlatuLuzePeriodoa { get; set; }

    /// <summary>
    /// Itsasoaren maila metrotan batez besteko mailarekiko (mareak barne).
    /// </summary>
    public double? ItsasMaila { get; set; }

    /// <summary>
    /// Haizearen abiadura 10 m-tara, korapilotan.
    /// </summary>
    public double HaizeAbiadura { get; set; }

    /// <summary>
    /// Haizea datorren norabidea graduetan.
    /// </summary>
    public double HaizeNorabidea { get; set; }

    /// <summary>
    /// Haize-boladen abiadura maximoa korapilotan.
    /// </summary>
    public double HaizeBolada { get; set; }

    /// <summary>
    /// Airearen tenperatura gradu zentigradutan.
    /// </summary>
    public double Tenperatura { get; set; }

    /// <summary>
    /// Orduko prezipitazioa milimetrotan.
    /// </summary>
    public double Prezipitazioa { get; set; }

    /// <summary>
    /// WMO eguraldi-kodea (0 = oskarbi, 61 = euria, 71 = elurra...).
    /// </summary>
    public int EguraldiKodea { get; set; }

    /// <summary>
    /// Orduz orduko taulan egun berri baten lehen zutabea den ala ez.
    /// </summary>
    public bool EgunBerria { get; set; }

    /// <summary>
    /// Ordua "14h" formatuan.
    /// </summary>
    public string OrduTestua => Ordua.ToString("HH") + "h";

    /// <summary>
    /// Eguna formatu laburrean (adib. "Al 14").
    /// </summary>
    public string EgunTestua => $"{EgunLaburrak[(int)Ordua.DayOfWeek]} {Ordua.Day}";

    /// <summary>
    /// Taulako goiburuan erakusten den eguna (egun berriko lehen zutabean bakarrik).
    /// </summary>
    public string EgunGoiburua => EgunBerria ? EgunTestua : string.Empty;

    /// <summary>
    /// Data eta ordua osorik (adib. "Astelehena 14, 18:00").
    /// </summary>
    public string DataOsoa => $"{EgunOsoak[(int)Ordua.DayOfWeek]} {Ordua.Day}, {Ordua:HH:mm}";

    /// <summary>
    /// Olatuaren altuera testu gisa.
    /// </summary>
    public string OlatuTestua => Formatu(OlatuAltuera, "0.0");

    /// <summary>
    /// Olatuaren periodoa testu gisa.
    /// </summary>
    public string PeriodoTestua => Formatu(OlatuPeriodoa, "0");

    /// <summary>
    /// Olatu luzearen altuera testu gisa.
    /// </summary>
    public string OlatuLuzeTestua => Formatu(OlatuLuzeAltuera, "0.0");

    /// <summary>
    /// Olatu luzearen periodoa testu gisa.
    /// </summary>
    public string OlatuLuzePeriodoTestua => Formatu(OlatuLuzePeriodoa, "0");

    /// <summary>
    /// Haizearen abiadura testu gisa.
    /// </summary>
    public string HaizeTestua => Formatu(HaizeAbiadura, "0");

    /// <summary>
    /// Haize-boladak testu gisa.
    /// </summary>
    public string BoladaTestua => Formatu(HaizeBolada, "0");

    /// <summary>
    /// Tenperatura testu gisa (adib. "14°").
    /// </summary>
    public string TenperaturaTestua => Formatu(Tenperatura, "0") + "°";

    /// <summary>
    /// Itsas maila testu gisa (adib. "+1.2").
    /// </summary>
    public string MareaTestua => ItsasMaila.HasValue ? ItsasMaila.Value.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) : "-";

    /// <summary>
    /// Olatuaren norabidea iparrorratzeko izen laburrarekin (adib. "IM").
    /// </summary>
    public string OlatuNorabideIzena => OlatuNorabidea.HasValue ? NorabideIzena(OlatuNorabidea.Value) : "-";

    /// <summary>
    /// Haizearen norabidea iparrorratzeko izen laburrarekin.
    /// </summary>
    public string HaizeNorabideIzena => NorabideIzena(HaizeNorabidea);

    /// <summary>
    /// Olatuaren altuerari dagokion atzealde-kolorea.
    /// </summary>
    public Color OlatuKolorea => KoloreEskala.OlatuKolorea(OlatuAltuera);

    /// <summary>
    /// Olatuaren gelaxkako testuaren kolorea (kontrasterako).
    /// </summary>
    public Color OlatuTestuKolorea => KoloreEskala.TestuKolorea(OlatuKolorea);

    /// <summary>
    /// Olatu luzearen altuerari dagokion atzealde-kolorea.
    /// </summary>
    public Color OlatuLuzeKolorea => KoloreEskala.OlatuKolorea(OlatuLuzeAltuera);

    /// <summary>
    /// Olatu luzearen gelaxkako testuaren kolorea.
    /// </summary>
    public Color OlatuLuzeTestuKolorea => KoloreEskala.TestuKolorea(OlatuLuzeKolorea);

    /// <summary>
    /// Olatuaren periodoari dagokion atzealde-kolorea.
    /// </summary>
    public Color PeriodoKolorea => KoloreEskala.PeriodoKolorea(OlatuPeriodoa);

    /// <summary>
    /// Olatu luzearen periodoari dagokion atzealde-kolorea.
    /// </summary>
    public Color OlatuLuzePeriodoKolorea => KoloreEskala.PeriodoKolorea(OlatuLuzePeriodoa);

    /// <summary>
    /// Haizearen abiadurari dagokion atzealde-kolorea.
    /// </summary>
    public Color HaizeKolorea => KoloreEskala.HaizeKolorea(HaizeAbiadura);

    /// <summary>
    /// Haize-boladei dagokion atzealde-kolorea.
    /// </summary>
    public Color BoladaKolorea => KoloreEskala.HaizeKolorea(HaizeBolada);

    /// <summary>
    /// Haizearen gelaxkako testuaren kolorea.
    /// </summary>
    public Color HaizeTestuKolorea => KoloreEskala.TestuKolorea(HaizeKolorea);

    /// <summary>
    /// Boladen gelaxkako testuaren kolorea.
    /// </summary>
    public Color BoladaTestuKolorea => KoloreEskala.TestuKolorea(BoladaKolorea);

    /// <summary>
    /// Tenperaturari dagokion atzealde-kolorea.
    /// </summary>
    public Color TenperaturaKolorea => KoloreEskala.TenperaturaKolorea(Tenperatura);

    /// <summary>
    /// Olatuaren gezia biratzeko angelua. "↓" geziak iparraldetik datorrela
    /// adierazten du; norabidearen graduak biratuz nora doan erakusten da.
    /// </summary>
    public double OlatuGeziaBiraketa => OlatuNorabidea ?? 0;

    /// <summary>
    /// Haizearen gezia biratzeko angelua (olatuarenaren irizpide bera).
    /// </summary>
    public double HaizeGeziaBiraketa => HaizeNorabidea;

    /// <summary>
    /// Haizea indartsua den ala ez (ikono gehigarria erakusteko).
    /// </summary>
    public bool Haizetsua => HaizeAbiadura >= HaizetsuMuga || HaizeBolada >= HaizetsuMuga + 10;

    /// <summary>
    /// Eguraldi-kodearen araberako ikonoa: oskarbi, lainotuta, euria, elurra...
    /// Haizetsu badago 💨 ikonoa gehitzen zaio.
    /// </summary>
    public string Ikonoa
    {
        get
        {
            // WMO kodeak taldeka sailkatu
            string ikonoa = EguraldiKodea switch
            {
                0 => "☀️",
                1 or 2 => "⛅",
                3 => "☁️",
                45 or 48 => "🌫️",
                >= 51 and <= 67 => "🌧️",
                >= 71 and <= 77 => "❄️",
                >= 80 and <= 82 => "🌧️",
                85 or 86 => "❄️",
                >= 95 => "⛈️",
                _ => "☁️"
            };
            return Haizetsua ? ikonoa + "💨" : ikonoa;
        }
    }

    /// <summary>
    /// Eguraldiaren deskribapen laburra euskaraz.
    /// </summary>
    public string EguraldiDeskribapena
    {
        get
        {
            // WMO eguraldi-kodea euskarazko testu bihurtzen du (taldeka: 51-67 euria, 71-77 elurra...)
            string deskribapena = EguraldiKodea switch
            {
                0 => "Oskarbi",
                1 or 2 => "Hodei batzuk",
                3 => "Lainotuta",
                45 or 48 => "Lanbroa",
                >= 51 and <= 57 => "Zirimiria",
                >= 61 and <= 67 => "Euria",
                >= 71 and <= 77 => "Elurra",
                >= 80 and <= 82 => "Euri-zaparradak",
                85 or 86 => "Elur-zaparradak",
                >= 95 => "Ekaitza",
                _ => "Lainotuta"
            };
            return Haizetsua ? deskribapena + " eta haizetsu" : deskribapena;
        }
    }

    /// <summary>
    /// Graduak iparrorratzeko 8 norabideetako izen labur bihurtzen ditu
    /// (I = Ipar, E = Ekialde, H = Hego, M = Mendebal).
    /// </summary>
    /// <param name="graduak">Norabidea graduetan (0-360).</param>
    /// <returns>Norabidearen izen laburra.</returns>
    public static string NorabideIzena(double graduak)
    {
        string[] izenak = { "I", "IE", "E", "HE", "H", "HM", "M", "IM" };
        // 45 graduko sektoreetan banatu, iparra 0 sektorean zentratuta egon dadin
        int sektorea = (int)Math.Round(((graduak % 360) + 360) % 360 / 45.0) % 8;
        return izenak[sektorea];
    }

    /// <summary>
    /// Balio nullable bat formatu jakin batekin testu bihurtzen du;
    /// daturik ez badago marratxo bat itzultzen du.
    /// </summary>
    /// <param name="balioa">Formateatu beharreko balioa.</param>
    /// <param name="formatua">Zenbaki-formatua (adib. "0.0").</param>
    /// <returns>Balioa testu gisa edo "-".</returns>
    private static string Formatu(double? balioa, string formatua) =>
        balioa.HasValue ? balioa.Value.ToString(formatua, CultureInfo.InvariantCulture) : "-";
}
