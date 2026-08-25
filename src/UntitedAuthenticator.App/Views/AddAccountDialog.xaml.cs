using System;
using System.Windows;
using System.Windows.Controls;
using UntitedAuthenticator.App.Services;

namespace UntitedAuthenticator.App.Views;

public partial class AddAccountDialog : Window
{
    public sealed record AddPayload(string Service, string Account, string Secret, int Digits, int Period, string Algorithm);

    public AddPayload? Result { get; private set; }

    private OtpAuthDetails? _detected;

    public AddAccountDialog()
    {
        InitializeComponent();
        Loaded += (_, _) => SecretInput.Focus();
    }

    private void OnClose(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnSecretChanged(object sender, TextChangedEventArgs e)
    {
        var text = SecretInput.Text?.Trim() ?? "";
        if (!OtpAuthUri.IsOtpAuthUri(text))
        {
            _detected = null;
            DetectedInfo.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            var parsed = OtpAuthUri.Parse(text);
            _detected = parsed;
            if (string.IsNullOrWhiteSpace(ServiceInput.Text)) ServiceInput.Text = parsed.Service;
            if (string.IsNullOrWhiteSpace(AccountInput.Text)) AccountInput.Text = parsed.AccountName;
            DetectedInfo.Text = $"Detected: {parsed.Algorithm}, {parsed.Digits} digits, {parsed.Period}s period.";
            DetectedInfo.Visibility = Visibility.Visible;
            ErrorText.Text = "";
        }
        catch (Exception ex)
        {
            _detected = null;
            DetectedInfo.Visibility = Visibility.Collapsed;
            ErrorText.Text = ex.Message;
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var svc = ServiceInput.Text?.Trim() ?? "";
        var acc = AccountInput.Text?.Trim() ?? "";
        var raw = SecretInput.Text?.Trim() ?? "";

        string secret;
        int digits;
        int period;
        string algorithm;

        if (OtpAuthUri.IsOtpAuthUri(raw))
        {
            OtpAuthDetails parsed;
            try { parsed = OtpAuthUri.Parse(raw); }
            catch (Exception ex) { ErrorText.Text = ex.Message; return; }

            secret = parsed.Secret;
            digits = parsed.Digits;
            period = parsed.Period;
            algorithm = parsed.Algorithm;
            if (svc.Length == 0) svc = parsed.Service;
            if (acc.Length == 0) acc = parsed.AccountName;
        }
        else
        {
            secret = raw;
            digits = 6;
            period = 30;
            algorithm = "SHA1";
        }

        if (svc.Length == 0 || acc.Length == 0 || secret.Length == 0)
        {
            ErrorText.Text = "Service, account, and secret are required.";
            return;
        }
        if (!Base32.IsValid(secret))
        {
            ErrorText.Text = "Secret must be a valid Base32 string (A-Z, 2-7).";
            return;
        }

        Result = new AddPayload(svc, acc, secret, digits, period, algorithm);
        DialogResult = true;
    }
}
