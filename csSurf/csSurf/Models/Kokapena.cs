using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace csSurf.Models;

/// <summary>
/// Erabiltzaileak gordetako leku bat (herria, hondartza edo koordenatu zehatzak).
/// Ezkerreko zerrendan erakusten da eta Preferences-en gordetzen da, aplikazioa berriz irekitzean berreskuratzeko.
/// </summary>
public class Kokapena : INotifyPropertyChanged
{
    private bool _lehenetsia;

    /// <summary>
    /// Propietate baten balioa aldatzean UI-ari abisatzeko gertaera.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Lekuaren izena (adib. "Mundaka").
    /// </summary>
    public string Izena { get; set; } = string.Empty;

    /// <summary>
    /// Lekuaren eskualdea eta herrialdea (adib. "Euskadi, Espainia").
    /// </summary>
    public string Herrialdea { get; set; } = string.Empty;

    /// <summary>
    /// Latitudea gradu hamartarretan.
    /// </summary>
    public double Latitudea { get; set; }

    /// <summary>
    /// Longitudea gradu hamartarretan.
    /// </summary>
    public double Longitudea { get; set; }

    /// <summary>
    /// Lekua defektuzkoa den ala ez. Aldatzean ⭐ ikonoa eguneratzen da.
    /// </summary>
    public bool Lehenetsia
    {
        get => _lehenetsia;
        set
        {
            // Balio bera bada ez dago zer jakinarazi
            if (_lehenetsia == value) return;
            _lehenetsia = value;
            JakinaraziAldaketa();
            JakinaraziAldaketa(nameof(IzenaIkonoarekin));
        }
    }

    /// <summary>
    /// Zerrendan erakusteko izena; defektuzkoa bada izarra gehitzen zaio.
    /// </summary>
    [JsonIgnore]
    public string IzenaIkonoarekin => Lehenetsia ? $"⭐ {Izena}" : Izena;

    /// <summary>
    /// Koordenatuak testu labur gisa (adib. "43.41, -2.70").
    /// </summary>
    [JsonIgnore]
    public string Koordenatuak =>
        $"{Latitudea.ToString("0.00", CultureInfo.InvariantCulture)}, {Longitudea.ToString("0.00", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Lekua modu bakarrean identifikatzen duen gakoa (cachean eta bikoiztuak
    /// saihesteko erabiltzen da). Fitxategi-izen gisa ere balio du.
    /// </summary>
    [JsonIgnore]
    public string Gakoa =>
        $"{Latitudea.ToString("0.000", CultureInfo.InvariantCulture)}_{Longitudea.ToString("0.000", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// PropertyChanged gertaera jaurtitzen du emandako propietatearentzat.
    /// </summary>
    /// <param name="izena">Aldatu den propietatearen izena (automatikoki betetzen da).</param>
    private void JakinaraziAldaketa([CallerMemberName] string? izena = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(izena));
    }
}
