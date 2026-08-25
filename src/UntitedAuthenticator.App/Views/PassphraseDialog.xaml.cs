using System.Windows;

namespace UntitedAuthenticator.App.Views;

public partial class PassphraseDialog : Window
{
    public string Passphrase { get; private set; } = "";
    public bool ConfirmMode { get; }

    public PassphraseDialog(string title, string subtext, bool confirm)
    {
        InitializeComponent();
        TitleText.Text = title;
        SubText.Text = subtext;
        ConfirmMode = confirm;
        ConfirmRow.Visibility = confirm ? Visibility.Visible : Visibility.Collapsed;
        Loaded += (_, _) => PwInput.Focus();
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var pw = PwInput.Password;
        if (pw.Length < 8)
        {
            ErrorText.Text = "Passphrase must be at least 8 characters.";
            return;
        }
        if (ConfirmMode && pw != PwConfirm.Password)
        {
            ErrorText.Text = "Passphrases do not match.";
            return;
        }
        Passphrase = pw;
        DialogResult = true;
    }
}
