using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PrivacyGuardian.Models;
using PrivacyGuardian.Services;
using System.Diagnostics;
using System.ComponentModel;

namespace PrivacyGuardian;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly ChangeHistoryService _historyService = new();
    private readonly PrivacyScannerService _scannerService = new();
    private readonly ChangeDetectionService _changeDetectionService = new();

    public MainWindow()
    {
        InitializeComponent();

        LoadChanges();
    }

    // ==============================
    // PRIVACY SCANNER
    // ==============================

    private void RunScan_Click(object sender, RoutedEventArgs e)
    {
        var settings = _scannerService.ScanAll();

        // Display scan results
        ScannerGrid.ItemsSource = settings;

        UpdateScanSummary(settings);

        LastScanText.Text =
            $"Last scan: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";

        try
        {
            int detectedChanges =
                _changeDetectionService.DetectChanges(settings);

            Debug.WriteLine(
                $"[Change Detection] Detected changes: {detectedChanges}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"[Change Detection] Failed: {ex}");

            MessageBox.Show(
                "The privacy scan completed successfully, but changes " +
                "could not be processed or saved.",
                "Change Detection Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        LoadChanges();
    }

    private void UpdateScanSummary(List<PrivacySetting> settings)
    {
        int total = settings.Count;

        int recommended = settings.Count(
            setting => setting.Status == PrivacyStatus.Recommended);

        int notRecommended = settings.Count(
            setting => setting.Status == PrivacyStatus.NotRecommended);

        int unknown = settings.Count(
            setting => setting.Status == PrivacyStatus.Unknown);

        int errors = settings.Count(
            setting => setting.Status == PrivacyStatus.Error);

        int notSupported = settings.Count(
            setting => setting.Status == PrivacyStatus.NotSupported);

        TotalSettingsText.Text = $"Total: {total}";

        RecommendedText.Text =
            $"Recommended: {recommended}";

        NotRecommendedText.Text =
            $"Not Recommended: {notRecommended}";

        UnknownText.Text =
            $"Unknown: {unknown}";

        ErrorsText.Text =
            $"Errors: {errors}";

        NotSupportedText.Text =
            $"Not Supported: {notSupported}";
    }

    // ==============================
    // CHANGE HISTORY
    // ==============================

    private void LoadChanges()
    {
        var changes = _historyService.GetAllChanges();

        if (ShowIgnoredCheckBox.IsChecked != true)
        {
            changes = changes
                .Where(change => !change.IsIgnored)
                .ToList();
        }

        ChangesGrid.ItemsSource = changes;
    }

    private void AddTestChange_Click(object sender, RoutedEventArgs e)
    {
        var change = new ChangeRecord
        {
            SettingName = "Windows Telemetry",
            PreviousValue = "Disabled",
            CurrentValue = "Enabled",
            Description = "Test change detected.",
            IsIgnored = false,
            WasAutomaticallyFixed = false
        };

        _historyService.AddChange(change);

        LoadChanges();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadChanges();
    }

    private void ToggleIgnore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not ChangeRecord record)
            return;

        bool success;

        if (record.IsIgnored)
        {
            success = _historyService.UnignoreChange(record.Id);
        }
        else
        {
            success = _historyService.IgnoreChange(record.Id);
        }

        if (!success)
        {
            MessageBox.Show(
                "The selected change could not be found.",
                "Privacy Guardian",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        LoadChanges();
    }

    private void ShowIgnoredCheckBox_Click(
        object sender,
        RoutedEventArgs e)
    {
        LoadChanges();
    }

    private void OpenSettings_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.DataContext is not PrivacySetting setting)
            return;

        var uri = setting.SettingsUri;

        if (string.IsNullOrWhiteSpace(uri))
            return;

        // Only allow Windows Settings URIs
        if (!uri.StartsWith(
            "ms-settings:",
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri,
                UseShellExecute = true
            });
        }
        catch (Win32Exception ex)
        {
            Debug.WriteLine(
                $"[Settings Navigation] Failed to open {setting.Id}: " +
                $"{ex.GetType().Name}"
            );

            MessageBox.Show(
                "Unable to open Windows Settings.",
                "Privacy Guardian",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
        }
        catch (InvalidOperationException ex)
        {
            Debug.WriteLine(
                $"[Settings Navigation] Failed to open {setting.Id}: " +
                $"{ex.GetType().Name}"
            );

            MessageBox.Show(
                "Unable to open Windows Settings.",
                "Privacy Guardian",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
        }
    }
}