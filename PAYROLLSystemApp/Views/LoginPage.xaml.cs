using PAYROLLSystemApp.ViewModels;

namespace PAYROLLSystemApp.Views;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _viewModel;

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Only decides whether to show the first-run hint. If the database
        // cannot be read here, Sign in reports it properly; the app must not
        // close over a hint.
        try
        {
            await _viewModel.LoadAsync();
        }
        catch (Exception ex)
        {
            Services.ErrorLog.Write("Sign-in screen", ex);
        }
    }

    /// <summary>Collapse the brand panel when the window is too narrow for it.</summary>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        BrandPanel.IsVisible = width >= 820;
    }

    /// <summary>The hardware back button must not bypass the sign-in screen.</summary>
    protected override bool OnBackButtonPressed() => true;
}
