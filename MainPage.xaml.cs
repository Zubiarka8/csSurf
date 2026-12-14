using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace csSurf;

public partial class MainPage : ContentPage
{
	const string Itsasoa = "https://marine-api.open-meteo.com/v1/marine";
	const string Iragarpena = "https://api.open-meteo.com/v1/forecast";

	static readonly HttpClient Http = new();

	public MainPage()
	{
		InitializeComponent();
	}

	private async void OnBilatuClicked(object? sender, EventArgs e)
	{
		// "43.37" eta "43,37" onartzen dira, gailuaren kulturari begiratu gabe.
		if (!IrakurriZenbakia(EntryLatitudea.Text, -90, 90, out var latitudea) || !IrakurriZenbakia(EntryLongitudea.Text, -180, 180, out var longitudea))
		{
			LblOlatuak.Text = "Koordenatu baliogabeak";
			LblHaizea.Text = "Latitudea -90 eta 90 artean, longitudea -180 eta 180 artean.";
			return;
		}

		LblOlatuak.Text = "Olatuak: kargatzen...";
		LblHaizea.Text = "Haizea: kargatzen...";
		var koordenatuak = FormattableString.Invariant($"latitude={latitudea}&longitude={longitudea}");

		try
		{
			var olatuak = (await Http.GetFromJsonAsync<JsonElement>($"{Itsasoa}?{koordenatuak}&current=wave_height,wave_period")).GetProperty("current");
			var haizea = (await Http.GetFromJsonAsync<JsonElement>($"{Iragarpena}?{koordenatuak}&current=wind_speed_10m")).GetProperty("current");

			LblOlatuak.Text = $"Olatuak: {olatuak.GetProperty("wave_height")} m, {olatuak.GetProperty("wave_period")} s";
			LblHaizea.Text = $"Haizea: {haizea.GetProperty("wind_speed_10m")} km/h";
		}
		catch (Exception ex)
		{
			// Barnealdeko puntuetan itsas APIak huts egiten du: errorea erakutsi, ez itxi aplikazioa.
			LblOlatuak.Text = "Errorea datuak lortzean";
			LblHaizea.Text = ex.Message;
		}
	}

	static bool IrakurriZenbakia(string? testua, double gutxienekoa, double gehienekoa, out double balioa) =>
		double.TryParse(testua?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out balioa) && balioa >= gutxienekoa && balioa <= gehienekoa;
}
