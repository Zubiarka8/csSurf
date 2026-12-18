namespace csSurf;

/*
 * App klasea
 * ---------------------------------------------------------------
 * Aplikazioaren sarrera-puntua: gai argia ezartzen du eta leiho nagusia
 * sortzen du (Windows-en hasierako tamaina eta gutxieneko tamaina finkatuta,
 * panel guztiak ondo ikusteko).
 */
public partial class App : Application
{
	/// <summary>
	/// Aplikazioa hasieratzen du eta gai argia behartzen du.
	/// </summary>
	public App()
	{
		InitializeComponent();
		UserAppTheme = AppTheme.Light;
	}

	/// <summary>
	/// Leiho nagusia sortzen du, izenburua eta hasierako tamaina ezarrita.
	/// </summary>
	/// <param name="activationState">Aktibazio-egoera (plataformak emandakoa).</param>
	/// <returns>Aplikazioaren leiho nagusia.</returns>
	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell())
		{
			Title = "csSurf",
			Width = 1440,
			Height = 920,
			MinimumWidth = 1100,
			MinimumHeight = 700
		};
	}
}
