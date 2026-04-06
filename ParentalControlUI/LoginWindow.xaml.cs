using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging.Abstractions;

namespace ParentalControlUI;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        PasswordBox.Focus();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        AttemptLogin();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            AttemptLogin();
    }

    private void AttemptLogin()
    {
        string password = PasswordBox.Password;

        if (string.IsNullOrEmpty(password))
        {
            ShowError("Please enter a password.");
            return;
        }

        // Load the expected password hash from config
        var configManager = new ParentalControlService.ConfigManager(
            NullLogger<ParentalControlService.ConfigManager>.Instance);
        var config = configManager.LoadConfig();

        string enteredHash = HashPassword(password);

        if (string.Equals(enteredHash, config.PasswordHash, StringComparison.OrdinalIgnoreCase))
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            Close();
        }
        else
        {
            ShowError("Incorrect password. Please try again.");
            PasswordBox.Clear();
            PasswordBox.Focus();
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private static string HashPassword(string password)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
