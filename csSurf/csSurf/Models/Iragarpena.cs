namespace csSurf.Models;

/*
 * Iragarpena klasea
 * ---------------------------------------------------------------
 * Leku baten iragarpen osoa: orduz orduko datuak, kalkulatutako mareak eta
 * datuen jatorriari buruzko informazioa (noiz lortu ziren eta cachetik
 * datozen ala ez). EguraldiaService-k sortzen du eta MainPage-k erakusten du.
 */
public class Iragarpena
{
    /// <summary>
    /// Iragarpenari dagokion lekua.
    /// </summary>
    public Kokapena Kokapena { get; set; } = new();

    /// <summary>
    /// Ordu guztietako datuak, gaurko 00:00etatik hasita.
    /// </summary>
    public List<OrdukoDatua> Orduak { get; set; } = new();

    /// <summary>
    /// Kalkulatutako itsasgora eta itsasbehera guztiak, ordenatuta.
    /// </summary>
    public List<MareaGertaera> MareaGuztiak { get; set; } = new();

    /// <summary>
    /// Mareak egunka taldekatuta (gaurtik aurrera).
    /// </summary>
    public List<EgunekoMarea> MareakEgunka { get; set; } = new();

    /// <summary>
    /// Orduak zerrendan uneko orduari dagokion indizea.
    /// </summary>
    public int OraingoIndizea { get; set; }

    /// <summary>
    /// Datuak WebAPItik noiz lortu ziren (gailuaren ordu lokalean).
    /// </summary>
    public DateTime LortzeData { get; set; }

    /// <summary>
    /// True datuak cachetik hartu badira, false WebAPIari galdetu bazaio.
    /// </summary>
    public bool CachetikDator { get; set; }

    /// <summary>
    /// True itsasoko daturik ez badago (adib. lehorreko leku bat aukeratu bada).
    /// </summary>
    public bool ItsasoDaturikEz { get; set; }

    /// <summary>
    /// Uneko orduaren datua (uneko itsas egoera).
    /// </summary>
    public OrdukoDatua? Oraingoa => Orduak.Count > 0 ? Orduak[OraingoIndizea] : null;

    /// <summary>
    /// Uneko ordutik aurrerako datuak (orduz orduko taularako).
    /// </summary>
    public List<OrdukoDatua> OrduakAurrera => Orduak.Skip(OraingoIndizea).ToList();
}
