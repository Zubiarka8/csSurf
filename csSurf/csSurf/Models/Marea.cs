using System.Globalization;

namespace csSurf.Models;

/*
 * MareaGertaera klasea
 * ---------------------------------------------------------------
 * Itsasgora edo itsasbehera bakar bat adierazten du: noiz gertatzen den,
 * zein altueratan eta zein motatakoa den. Itsas mailaren orduz orduko
 * kurbaren maximo eta minimo lokaletatik kalkulatzen da (ez du WebAPIak
 * zuzenean ematen).
 */
public class MareaGertaera
{
    /// <summary>
    /// Itsasgora edo itsasbehera gertatzen den ordua (interpolatua).
    /// </summary>
    public DateTime Ordua { get; set; }

    /// <summary>
    /// Itsasoaren maila une horretan metrotan.
    /// </summary>
    public double Altuera { get; set; }

    /// <summary>
    /// True itsasgora bada, false itsasbehera bada.
    /// </summary>
    public bool Gora { get; set; }

    /// <summary>
    /// Mareamotaren izena euskaraz.
    /// </summary>
    public string Mota => Gora ? "Itsasgora" : "Itsasbehera";

    /// <summary>
    /// Mareamota adierazten duen ikonoa.
    /// </summary>
    public string Ikonoa => Gora ? "▲" : "▼";

    /// <summary>
    /// Ordua "HH:mm" formatuan.
    /// </summary>
    public string OrduTestua => Ordua.ToString("HH:mm");

    /// <summary>
    /// Altuera testu gisa, zeinuarekin (adib. "+1.85 m").
    /// </summary>
    public string AltueraTestua => Altuera.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + " m";

    /// <summary>
    /// Mareamotaren kolorea: itsasgora urdinez, itsasbehera hondar-kolorez.
    /// </summary>
    public Color Kolorea => Gora ? Color.FromArgb("#1C7ED6") : Color.FromArgb("#B08968");
}

/*
 * EgunekoMarea klasea
 * ---------------------------------------------------------------
 * Egun bateko marea guztiak taldekatzen ditu, "Datozen egunetako mareak"
 * atalean egun bakoitzeko txartel bat erakusteko.
 */
public class EgunekoMarea
{
    /// <summary>
    /// Taldeari dagokion eguna (ordurik gabe).
    /// </summary>
    public DateTime Eguna { get; set; }

    /// <summary>
    /// Egun horretako itsasgora eta itsasbeherak, ordenatuta.
    /// </summary>
    public List<MareaGertaera> Gertaerak { get; set; } = new();

    /// <summary>
    /// Egunaren izena eta zenbakia (adib. "Astelehena 14").
    /// </summary>
    public string EgunTestua => $"{OrdukoDatua.EgunOsoak[(int)Eguna.DayOfWeek]} {Eguna.Day}";
}
