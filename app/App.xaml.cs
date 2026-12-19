namespace app;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        AppServices.Initialize(this);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
