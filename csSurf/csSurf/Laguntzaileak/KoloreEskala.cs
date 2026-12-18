namespace csSurf.Laguntzaileak;

/*
 * KoloreEskala klasea
 * ---------------------------------------------------------------
 * Iragarpeneko parametroak (olatuaren altuera, periodoa, haizea...)
 * balioez gain koloreekin ere erakusteko eskala estatikoak biltzen ditu.
 * Taulako gelaxkek eta Canvas grafikoak klase hau bera erabiltzen dute,
 * aplikazio osoan kolore-irizpide bera izan dadin.
 * Ez du egoera-aldagairik: metodo estatikoak bakarrik ditu.
 */
public static class KoloreEskala
{
    /// <summary>
    /// Daturik ez dagoenean gelaxkek erabiltzen duten kolore grisa.
    /// </summary>
    public static readonly Color DaturikEz = Color.FromArgb("#E9ECEF");

    // ==========================================
    // PARAMETROEN KOLORE-ESKALAK
    // ==========================================

    /// <summary>
    /// Olatuaren (edo swell-aren) altueraren arabera kolore bat itzultzen du:
    /// urdin argitik (olatu txikiak) more ilunera (olatu handiak).
    /// </summary>
    /// <param name="metroak">Olatuaren altuera metrotan (null daturik ez badago).</param>
    /// <returns>Altuerari dagokion kolorea.</returns>
    public static Color OlatuKolorea(double? metroak) => metroak switch
    {
        null => DaturikEz,
        < 0.5 => Color.FromArgb("#E7F5FF"),
        < 1.0 => Color.FromArgb("#A5D8FF"),
        < 1.5 => Color.FromArgb("#4DABF7"),
        < 2.0 => Color.FromArgb("#1C7ED6"),
        < 3.0 => Color.FromArgb("#364FC7"),
        _ => Color.FromArgb("#5F3DC4")
    };

    /// <summary>
    /// Olatuaren periodoaren arabera kolore bat itzultzen du.
    /// Periodo luzeak (olatu ordenatuak) berde ilunez markatzen dira.
    /// </summary>
    /// <param name="segundoak">Periodoa segundotan (null daturik ez badago).</param>
    /// <returns>Periodoari dagokion kolorea.</returns>
    public static Color PeriodoKolorea(double? segundoak) => segundoak switch
    {
        null => DaturikEz,
        < 6 => Color.FromArgb("#FFE3E3"),
        < 9 => Color.FromArgb("#FFF3BF"),
        < 12 => Color.FromArgb("#C0EB75"),
        < 15 => Color.FromArgb("#69DB7C"),
        _ => Color.FromArgb("#2B8A3E")
    };

    /// <summary>
    /// Haizearen abiaduraren (korapiloetan) arabera kolore bat itzultzen du:
    /// berdetik (haize ahula) gorri eta morera (haize oso indartsua).
    /// </summary>
    /// <param name="korapiloak">Haizearen abiadura korapilotan.</param>
    /// <returns>Abiadurari dagokion kolorea.</returns>
    public static Color HaizeKolorea(double korapiloak) => korapiloak switch
    {
        < 5 => Color.FromArgb("#F8F9FA"),
        < 8 => Color.FromArgb("#D3F9D8"),
        < 12 => Color.FromArgb("#8CE99A"),
        < 16 => Color.FromArgb("#FFE066"),
        < 20 => Color.FromArgb("#FFA94D"),
        < 25 => Color.FromArgb("#FA5252"),
        _ => Color.FromArgb("#AE3EC9")
    };

    /// <summary>
    /// Tenperaturaren arabera kolore bat itzultzen du (hotza urdinez, beroa laranjaz).
    /// </summary>
    /// <param name="graduak">Tenperatura gradu zentigradutan.</param>
    /// <returns>Tenperaturari dagokion kolorea.</returns>
    public static Color TenperaturaKolorea(double graduak) => graduak switch
    {
        < 5 => Color.FromArgb("#D0EBFF"),
        < 12 => Color.FromArgb("#E7F5FF"),
        < 20 => Color.FromArgb("#FFF9DB"),
        < 27 => Color.FromArgb("#FFE8CC"),
        _ => Color.FromArgb("#FFC9C9")
    };

    // ==========================================
    // TESTUAREN KONTRASTEA
    // ==========================================

    /// <summary>
    /// Atzealdeko kolorearen argitasuna kalkulatu eta gainean irakurgarri
    /// izango den testu-kolorea (beltza edo zuria) itzultzen du.
    /// </summary>
    /// <param name="atzealdea">Gelaxkaren atzealdeko kolorea.</param>
    /// <returns>Testuarentzako kolore egokia.</returns>
    public static Color TestuKolorea(Color atzealdea)
    {
        // Luminantzia erlatiboa kalkulatu (giza begiaren pisuak erabiliz)
        double argitasuna = 0.299 * atzealdea.Red + 0.587 * atzealdea.Green + 0.114 * atzealdea.Blue;
        return argitasuna > 0.55 ? Color.FromArgb("#1D3557") : Colors.White;
    }
}
