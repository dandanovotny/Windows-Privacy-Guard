using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PrivacyGuardian.Models;
using PrivacyGuardian.Services;
using System.Diagnostics;
using System.ComponentModel;
using Microsoft.Data.Sqlite;
using System.IO;
using Microsoft.EntityFrameworkCore;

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

        LoadLastScanTime();
        LoadChanges();
    }

    // ==============================
    // PRIVACY SCANNER
    // ==============================

    private void RunScan_Click(object sender, RoutedEventArgs e)
    {
        List<PrivacySetting> settings;

        try
        {
            settings = _scannerService.ScanAll();
        }
        catch (Exception ex) when (
            ex is UnauthorizedAccessException
            or IOException
            or System.Security.SecurityException
            or System.Runtime.InteropServices.COMException)
        {
            Debug.WriteLine(
                $"[Privacy Scanner] Scan failed: " +
                $"{ex.GetType().Name}");

            MessageBox.Show(
                "Unable to complete the privacy scan. " +
                "Previously displayed results may be outdated. " +
                "Please try again.",
                "Privacy Scan Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        if (settings.Count == 0)
        {
            Debug.WriteLine(
                "[Privacy Scanner] Scan returned no results.");

            MessageBox.Show(
                "The privacy scan returned no results.\n\n" +
                "Previously displayed results may be outdated. " +
                "Please try again.",
                "Privacy Scan Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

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
        catch (Exception ex) when (
            ex is DbUpdateException
            or SqliteException
            or IOException
            or UnauthorizedAccessException
            or InvalidOperationException)
        {
            Debug.WriteLine(
                $"[Change Detection] Failed: " +
                $"{ex.GetType().Name}");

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

    private void LoadLastScanTime()
    {
        try
        {
            DateTime? lastScan =
                _changeDetectionService.GetLastScanTime();

            LastScanText.Text = lastScan.HasValue
                ? $"Last scan: {lastScan.Value:dd.MM.yyyy HH:mm:ss}"
                : "Last scan: Never";
        }
        catch (Exception ex) when (
            ex is SqliteException
            or IOException
            or UnauthorizedAccessException)
        {
            Debug.WriteLine(
                $"[Privacy Scanner] Failed to load last scan time: " +
                $"{ex.GetType().Name}");

            LastScanText.Text = "Last scan: Unavailable";
        }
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
        try
        {
            bool showIgnored =
                ShowIgnoredCheckBox.IsChecked == true;

            ChangesGrid.ItemsSource =
                _historyService.GetChanges(showIgnored);
        }
        catch (Exception ex) when (
            ex is SqliteException
            or IOException
            or UnauthorizedAccessException)
        {
            Debug.WriteLine(
                $"[Change History] Failed to load changes: " +
                $"{ex.GetType().Name}");

            MessageBox.Show(
                "Unable to load change history. " +
                "Previously displayed records may be outdated. " +
                "Please try again.",
                "Change History Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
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

        try
        {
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
        }
        catch (Exception ex) when (
            ex is DbUpdateException
            or SqliteException
            or IOException
            or UnauthorizedAccessException)
        {
            Debug.WriteLine(
                $"[Change History] Failed to update ignore status: " +
                $"{ex.GetType().Name}");

            MessageBox.Show(
                "Unable to update the ignore status of the selected change. " +
                "Please try again.",
                "Change History Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        LoadChanges();
    }

    private void ShowIgnoredCheckBox_Click(
        object sender,
        RoutedEventArgs e)
    {
        LoadChanges();
    }

    // ==============================
    // WINDOWS SETTINGS NAVIGATION
    // ==============================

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
        catch (Exception ex) when (
            ex is Win32Exception
            or InvalidOperationException)
        {
            Debug.WriteLine(
                $"[Settings Navigation] Failed to open {setting.Id}: " +
                $"{ex.GetType().Name}");

            MessageBox.Show(
                "Unable to open Windows Settings.",
                "Privacy Guardian",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}