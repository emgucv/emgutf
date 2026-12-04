namespace Emgu.TF.Maui.Demo
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // The demo's pages are drawn in fixed light colours (Theme.cs).
            UserAppTheme = AppTheme.Light;

            Emgu.CV.Platform.Maui.MauiInvoke.Init();
            Emgu.TF.Platform.Maui.MauiInvoke.Init();

        }
		
		protected override Window CreateWindow(IActivationState? activationState)
		{
			return new Window(new AppShell());
		}
    }
}