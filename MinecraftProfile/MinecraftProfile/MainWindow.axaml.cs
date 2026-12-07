
using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MinecraftProfile;

public partial class MainWindow : Window
{
    private readonly AuthenticationService _authenticationService = new();
    private readonly MinecraftService _minecraftService = new();

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void SignInButton_Click(object? sender, RoutedEventArgs e)
    {
        SignInButton.IsEnabled = false;
        SignInButton.Content = "SIGNING IN...";
        StatusText.Text = "AUTHENTICATING";

        try
        {
            // Microsoft authentication
            string microsoftToken =
                await _authenticationService.SignInAsync();

            // Xbox Live authentication
            var (xboxToken, userHash) =
                await _minecraftService.GetXboxTokenAsync(microsoftToken);

            // Xbox XSTS authentication
            string xstsToken =
                await _minecraftService.GetXstsTokenAsync(xboxToken);

            // Minecraft authentication
            string minecraftToken =
                await _minecraftService.GetMinecraftAccessTokenAsync(
                    xstsToken, userHash);

            // Check Java Edition ownership
            bool ownsJava =
                await _minecraftService.HasJavaEditionAsync(minecraftToken);

            if (!ownsJava)
            {
                throw new Exception(
                    "This account does not appear to own Minecraft Java Edition.");
            }

            // Retrieve Java profile
            var profile =
                await _minecraftService.GetJavaProfileAsync(minecraftToken);

            // Update the interface
            WelcomeText.Text = profile.Name;
            DescriptionText.Text = $"UUID: {profile.Id}";
            StatusText.Text = "JAVA EDITION";

            SignInButton.Content = "SIGNED IN";
        }
        catch (Exception ex)
        {
            StatusText.Text = "NOT SIGNED IN";
            SignInButton.Content = "SIGN IN WITH MICROSOFT";

            await ShowErrorAsync(ex.Message);
        }
        finally
        {
            SignInButton.IsEnabled = true;
        }
    }

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new Window
        {
            Title = "Sign-in Error",
            Width = 400,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new TextBlock
            {
                Text = message,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                Margin = new Avalonia.Thickness(15)
            }
        };

        await dialog.ShowDialog(this);
    }
}
