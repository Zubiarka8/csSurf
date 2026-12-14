using System.Net.Http.Json;
using System.Text.Json;

namespace csSurf;

public partial class MainPage : ContentPage
{
	// Fixed point (Bilbao coast) for the hello-world demo.
	const string Coords = "latitude=43.37&longitude=-2.5";
	const string Marine = "https://marine-api.open-meteo.com/v1/marine";
	const string Forecast = "https://api.open-meteo.com/v1/forecast";

	static readonly HttpClient Http = new();

	public MainPage()
	{
		InitializeComponent();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		try
		{
			var wave = (await Http.GetFromJsonAsync<JsonElement>($"{Marine}?{Coords}&current=wave_height,wave_period")).GetProperty("current");
			var wind = (await Http.GetFromJsonAsync<JsonElement>($"{Forecast}?{Coords}&current=wind_speed_10m")).GetProperty("current");

			WaveLabel.Text = $"Olatuak: {wave.GetProperty("wave_height")} m, {wave.GetProperty("wave_period")} s";
			WindLabel.Text = $"Haizea: {wind.GetProperty("wind_speed_10m")} km/h";
		}
		catch (Exception ex)
		{
			WaveLabel.Text = "Errorea datuak lortzean";
			WindLabel.Text = ex.Message;
		}
	}
}
