namespace csSurf;

/// <summary>
/// Aplikazioaren sarrera-puntua: gai argia behartzen du eta leiho nagusia sortzen du.
/// </summary>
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
			MinimumWidth = 360,
			MinimumHeight = 500
		};
	}
}
