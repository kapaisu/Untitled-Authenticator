using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using UntitedAuthenticator.App.Models;
using UntitedAuthenticator.App.Services;
using UntitedAuthenticator.App.Views;

namespace UntitedAuthenticator.App;

public partial class MainWindow : Window
{
    private readonly Vault _vault;
    private string _filter = "all";
    private string _query = "";
    private DispatcherTimer? _tick;

    public MainWindow()
    {
        InitializeComponent();
        _vault = new Vault(Vault.DefaultPath());
        try
        {
            _vault.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Vault load failed", MessageBoxButton.OK, MessageBoxImage.Error);
            Application.Current.Shutdown();
            return;
        }

        if (!_vault.EncryptionAvailable)
        {
            FooterStatus.Text = "Unencrypted (DPAPI unavailable)";
            SecureDot.Fill = new SolidColorBrush(Color.FromRgb(0xD1, 0x9A, 0x2A));
            SecureTitle.Text = "Local, unencrypted";
            SecureSub.Text = "DPAPI not available on this platform";
        }

        Loaded += (_, _) => { Rebuild(); StartTicker(); };
        PreviewKeyDown += OnKey;
    }

    private void StartTicker()
    {
        _tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _tick.Tick += (_, _) => RefreshCodes();
        _tick.Start();
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaxRestore(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            RootGrid.Margin = new Thickness(7);
            BtnMaxRestore.Content = char.ConvertFromUtf32(0xE923);
            BtnMaxRestore.ToolTip = "Restore";
        }
        else
        {
            RootGrid.Margin = new Thickness(0);
            BtnMaxRestore.Content = char.ConvertFromUtf32(0xE922);
            BtnMaxRestore.ToolTip = "Maximize";
        }
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            SearchWrap.Visibility = Visibility.Visible;
            SearchInput.Focus();
            e.Handled = true;
        }
        if (e.Key == Key.Escape)
        {
            SearchWrap.Visibility = Visibility.Collapsed;
            SearchInput.Text = "";
            _query = "";
            RenderAccounts();
        }
    }

    private void OnSearchToggle(object sender, RoutedEventArgs e)
    {
        SearchWrap.Visibility = SearchWrap.Visibility == Visibility.Visible
            ? Visibility.Collapsed : Visibility.Visible;
        if (SearchWrap.Visibility == Visibility.Visible) SearchInput.Focus();
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _query = SearchInput.Text ?? "";
        RenderAccounts();
    }

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.DataContext is string tag)
        {
            _filter = tag;
            HighlightFilter();
            RenderAccounts();
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var choice = MessageBox.Show(this,
            $"Vault path:\n{_vault.FilePath}\n\n" +
            $"Encryption: {(_vault.EncryptionAvailable ? "DPAPI (CurrentUser)" : "Unencrypted")}\n" +
            $"Accounts: {_vault.Accounts.Count}\n\n" +
            "Click Yes to export an encrypted backup, No to import one, or Cancel to close.",
            "Settings", MessageBoxButton.YesNoCancel, MessageBoxImage.Information);
        if (choice == MessageBoxResult.Yes) ExportBackup();
        else if (choice == MessageBoxResult.No) ImportBackup();
    }

    private void ExportBackup()
    {
        if (_vault.Accounts.Count == 0)
        {
            MessageBox.Show(this, "Nothing to export - the vault is empty.",
                "Export backup", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var pw = new PassphraseDialog(
            "Create backup passphrase",
            "Choose a passphrase to encrypt this backup. You will need it to restore. If you lose it, the backup is unrecoverable.",
            confirm: true) { Owner = this };
        if (pw.ShowDialog() != true) return;

        var save = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save encrypted backup",
            Filter = "Untited Authenticator backup (*.uabackup)|*.uabackup",
            FileName = $"untited-authenticator-{DateTime.Now:yyyyMMdd-HHmmss}.uabackup"
        };
        if (save.ShowDialog(this) != true) return;

        try
        {
            VaultBackup.ExportEncrypted(_vault.Accounts, pw.Passphrase, save.FileName);
            MessageBox.Show(this, $"Backup written to:\n{save.FileName}",
                "Export backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ImportBackup()
    {
        var open = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Open encrypted backup",
            Filter = "Untited Authenticator backup (*.uabackup)|*.uabackup|All files (*.*)|*.*"
        };
        if (open.ShowDialog(this) != true) return;

        var pw = new PassphraseDialog(
            "Enter backup passphrase",
            "Enter the passphrase used when the backup was created.",
            confirm: false) { Owner = this };
        if (pw.ShowDialog() != true) return;

        try
        {
            var incoming = VaultBackup.ImportEncrypted(open.FileName, pw.Passphrase);
            var added = _vault.MergeImport(incoming);
            Rebuild();
            MessageBox.Show(this,
                $"Imported {added} new account(s). ({incoming.Count - added} already existed and were skipped.)",
                "Import backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Import failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnSecurityClick(object sender, RoutedEventArgs e)
    {
        var encMsg = _vault.EncryptionAvailable
            ? "Vault is encrypted with Windows DPAPI (CurrentUser scope)."
            : "DPAPI unavailable. Vault is stored as plain JSON.";
        var now = DateTimeOffset.UtcNow;
        var msg =
            encMsg + "\n\n" +
            "System UTC time: " + now.ToString("yyyy-MM-dd HH:mm:ss") + " UTC\n" +
            "If a service reports \"invalid code\", check that this time is correct " +
            "(compare against time.is or another device). TOTP codes are time-based and " +
            "will fail if the local clock is more than ~30 seconds off.";
        MessageBox.Show(this, msg, "Security", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        var dlg = new AddAccountDialog { Owner = this };
        if (dlg.ShowDialog() == true && dlg.Result is { } payload)
        {
            try
            {
                _vault.Add(payload.Service, payload.Account, payload.Secret,
                    payload.Digits, payload.Period, payload.Algorithm);
                Rebuild();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Add account failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Rebuild()
    {
        BuildServiceFilters();
        RenderAccounts();
    }

    private void BuildServiceFilters()
    {
        CountAll.Text = _vault.Accounts.Count.ToString();
        ServiceFilters.Children.Clear();
        var services = _vault.Accounts.Select(a => a.Service).Distinct().OrderBy(s => s);
        foreach (var svc in services)
        {
            var count = _vault.Accounts.Count(a => a.Service == svc);
            var btn = new Button
            {
                Style = (Style)FindResource("NavButton"),
                DataContext = svc
            };
            btn.Click += OnFilterClick;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = new TextBlock
            {
                Text = svc,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 13
            };
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);

            var countTxt = new TextBlock
            {
                Text = count.ToString(),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA0, 0xA4, 0xA9)),
                FontSize = 11
            };
            Grid.SetColumn(countTxt, 1);
            grid.Children.Add(countTxt);

            btn.Content = grid;
            ServiceFilters.Children.Add(btn);
        }
        HighlightFilter();
    }

    private void HighlightFilter()
    {
        BtnAll.Tag = _filter == "all" ? "active" : null;
        foreach (var child in ServiceFilters.Children)
        {
            if (child is Button b && b.DataContext is string tag)
                b.Tag = tag == _filter ? "active" : null;
        }
    }

    private IEnumerable<Account> VisibleAccounts()
    {
        var q = (_query ?? "").Trim();
        return _vault.Accounts.Where(a =>
        {
            if (_filter != "all" && a.Service != _filter) return false;
            if (q.Length == 0) return true;
            return a.Service.Contains(q, StringComparison.OrdinalIgnoreCase)
                   || a.AccountName.Contains(q, StringComparison.OrdinalIgnoreCase);
        });
    }

    private void RenderAccounts()
    {
        var visible = VisibleAccounts().ToList();
        AccountsList.Items.Clear();
        foreach (var a in visible) AccountsList.Items.Add(BuildAccountCard(a));

        var anyStored = _vault.Accounts.Count > 0;
        EmptyState.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (anyStored && visible.Count == 0)
        {
            EmptyTitle.Text = "No accounts found";
            EmptySub.Text = "Try another search.";
        }
        else
        {
            EmptyTitle.Text = "No accounts yet";
            EmptySub.Text = "Click \"+ Add account\" to get started.";
        }
    }

    private sealed class CardParts
    {
        public required Account Account;
        public required TextBlock CodeText;
        public required TextBlock Remaining;
        public required Border Fill;
        public required Border Track;
    }

    private void RefreshCodes()
    {
        foreach (var item in AccountsList.Items)
        {
            if (item is Border card && card.Tag is CardParts p) UpdateCardCode(card, p);
        }
    }

    private Border BuildAccountCard(Account a)
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Colors.White),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE2, 0xE5)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 16, 18, 14),
            Margin = new Thickness(0, 0, 0, 10)
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var headGrid = new Grid();
        headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = new Border
        {
            Width = 40, Height = 40,
            CornerRadius = new CornerRadius(9),
            Background = ChipBrushFor(a.Service),
            Child = new TextBlock
            {
                Text = InitialOf(a.Service),
                Foreground = new SolidColorBrush(Colors.White),
                FontWeight = FontWeights.SemiBold,
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Grid.SetColumn(icon, 0);
        headGrid.Children.Add(icon);

        var names = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(new TextBlock { Text = a.Service, FontSize = 13, FontWeight = FontWeights.SemiBold });
        names.Children.Add(new TextBlock { Text = a.AccountName, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x90, 0x96)), Margin = new Thickness(0, 3, 0, 0) });
        Grid.SetColumn(names, 1);
        headGrid.Children.Add(names);

        var removeBtn = new Button
        {
            Content = "Remove",
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            Foreground = new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x2B)),
            Cursor = Cursors.Hand,
            FontSize = 11
        };
        removeBtn.Click += (_, _) =>
        {
            var yes = MessageBox.Show(this, $"Remove {a.Service} ({a.AccountName})?",
                "Remove account", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (yes == MessageBoxResult.Yes)
            {
                _vault.Remove(a.Id);
                Rebuild();
            }
        };
        Grid.SetColumn(removeBtn, 2);
        headGrid.Children.Add(removeBtn);

        Grid.SetRow(headGrid, 0);
        grid.Children.Add(headGrid);

        var codeGrid = new Grid { Margin = new Thickness(0, 16, 0, 0) };
        codeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        codeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var codeText = new TextBlock
        {
            FontSize = 30,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x18, 0x1A, 0x1D))
        };
        TextOptions.SetTextFormattingMode(codeText, TextFormattingMode.Ideal);
        Grid.SetColumn(codeText, 0);
        codeGrid.Children.Add(codeText);

        var copyBtn = new Button
        {
            Style = (Style)FindResource("GhostButton"),
            Content = "Copy code",
            Height = 32,
            Padding = new Thickness(12, 0, 12, 0),
            FontSize = 11
        };
        copyBtn.Click += (_, _) =>
        {
            var code = ComputeCode(a);
            try { Clipboard.SetText(code); } catch { }
            copyBtn.Content = "Copied";
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            t.Tick += (_, _) => { copyBtn.Content = "Copy code"; t.Stop(); };
            t.Start();
        };
        Grid.SetColumn(copyBtn, 1);
        codeGrid.Children.Add(copyBtn);

        Grid.SetRow(codeGrid, 1);
        grid.Children.Add(codeGrid);

        var track = new Border
        {
            Height = 4,
            Background = new SolidColorBrush(Color.FromRgb(0xEE, 0xF0, 0xF2)),
            CornerRadius = new CornerRadius(2),
            Margin = new Thickness(0, 13, 0, 0),
            SnapsToDevicePixels = true
        };
        var fillGrid = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        var fill = new Border
        {
            Height = 4,
            Background = new SolidColorBrush(Color.FromRgb(0x26, 0x28, 0x2B)),
            CornerRadius = new CornerRadius(2),
            Width = 0
        };
        fillGrid.Children.Add(fill);
        track.Child = fillGrid;
        Grid.SetRow(track, 2);
        grid.Children.Add(track);

        var footGrid = new Grid { Margin = new Thickness(0, 7, 0, 0) };
        footGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new TextBlock
        {
            Text = $"{a.Algorithm} · {a.Digits} digits · {a.Period}s",
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x9E, 0xA4))
        };
        Grid.SetColumn(left, 0);
        footGrid.Children.Add(left);
        var right = new TextBlock
        {
            FontSize = 10,
            Foreground = new SolidColorBrush(Color.FromRgb(0x9A, 0x9E, 0xA4))
        };
        Grid.SetColumn(right, 1);
        footGrid.Children.Add(right);
        Grid.SetRow(footGrid, 3);
        grid.Children.Add(footGrid);

        card.Child = grid;
        var parts = new CardParts
        {
            Account = a,
            CodeText = codeText,
            Remaining = right,
            Fill = fill,
            Track = track
        };
        card.Tag = parts;
        UpdateCardCode(card, parts);
        return card;
    }

    private static string ComputeCode(Account a) =>
        Totp.ComputeFromBase32(a.Secret, DateTimeOffset.UtcNow, a.Period, a.Digits, Totp.ParseAlgorithm(a.Algorithm));

    private void UpdateCardCode(Border card, CardParts p)
    {
        var a = p.Account;
        var code = ComputeCode(a);
        var half = (int)Math.Ceiling(code.Length / 2.0);
        p.CodeText.Text = code.Substring(0, half) + " " + code.Substring(half);

        var rem = Totp.RemainingSeconds(a.Period, DateTimeOffset.UtcNow);
        p.Remaining.Text = $"{rem}s";

        var trackWidth = p.Track.ActualWidth;
        if (trackWidth <= 0)
            trackWidth = Math.Max(0, card.ActualWidth - card.Padding.Left - card.Padding.Right);
        p.Fill.Width = Math.Max(0, trackWidth * ((double)rem / a.Period));
    }

    private static string InitialOf(string s) =>
        string.IsNullOrWhiteSpace(s) ? "?" : s.Trim().Substring(0, 1).ToUpperInvariant();

    private static readonly Color[] ChipPalette =
    {
        Color.FromRgb(0x1F, 0x6F, 0xEB),
        Color.FromRgb(0x8E, 0x3E, 0xFF),
        Color.FromRgb(0x1F, 0xA8, 0x7A),
        Color.FromRgb(0xE0, 0x6C, 0x00),
        Color.FromRgb(0xD5, 0x2A, 0x6A),
        Color.FromRgb(0x0E, 0x8B, 0xA6),
        Color.FromRgb(0x5A, 0x5E, 0x66)
    };

    private static SolidColorBrush ChipBrushFor(string s)
    {
        if (string.IsNullOrEmpty(s)) return new SolidColorBrush(ChipPalette[^1]);
        unchecked
        {
            int h = (int)2166136261u;
            foreach (var c in s) { h = (h ^ c) * 16777619; }
            var idx = (h & 0x7fffffff) % ChipPalette.Length;
            return new SolidColorBrush(ChipPalette[idx]);
        }
    }
}
