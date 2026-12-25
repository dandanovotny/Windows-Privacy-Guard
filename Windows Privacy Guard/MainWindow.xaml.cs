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
using System.Threading.Tasks;

namespace PrivacyGuardian;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly ChangeHistoryService _historyService = new();
    private readonly PrivacyScannerService _scannerService = new();
    private readonly ChangeDetectionService _changeDetectionService = new();

    private bool _closeRequested;

    // ==============================
    // DATABASE OPERATION STATE
    // ==============================

    public static readonly DependencyProperty
        IsDatabaseAvailableProperty =
            DependencyProperty.Register(
                nameof(IsDatabaseAvailable),
                typeof(bool),
                typeof(MainWindow),
                new PropertyMetadata(true));

    public bool IsDatabaseAvailable
    {
        get => (bool)GetValue(IsDatabaseAvailableProperty);

        private set =>
            SetValue(IsDatabaseAvailableProperty, value);
    }

    public MainWindow()
    {
        InitializeComponent();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Loaded(
    object sender,
    RoutedEventArgs e)
    {
        Loaded -= MainWindow_Loaded;

        SetDatabaseBusy(true);

        try
        {
            await LoadLastScanTimeAsync();

            await LoadChangesAsync();
        }
        finally
        {
            SetDatabaseBusy(false);
        }
    }

    private void MainWindow_Closing(
    object? sender,
    CancelEventArgs e)
    {
        if (IsDatabaseAvailable)
            return;

        e.Cancel = true;

        if (_closeRequested)
            return;

        _closeRequested = true;

        Title = "Windows Privacy Guardian - Closing...";

        Debug.WriteLine(
            "[Shutdown] Waiting for database operation to complete.");
    }

    private void SetDatabaseBusy(bool isBusy)
    {
        IsDatabaseAvailable = !isBusy;

        RunScanButton.IsEnabled = !isBusy;
        RefreshButton.IsEnabled = !isBusy;
        ShowIgnoredCheckBox.IsEnabled = !isBusy;

        if (!isBusy && _closeRequested)
        {
            Debug.WriteLine(
                "[Shutdown] Database operation completed. Closing application.");

            Close();
        }
    }

    // ==============================
    // PRIVACY SCANNER
    // ==============================

    private async void RunScan_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!IsDatabaseAvailable)
            return;

        SetDatabaseBusy(true);

        try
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
                int detectedChanges = await Task.Run(() =>
                    _changeDetectionService.DetectChanges(settings));

                Debug.WriteLine(
                    $"[Change Detection] Detected changes: " +
                    $"{detectedChanges}");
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

            await LoadChangesAsync();
        }
        finally
        {
            SetDatabaseBusy(false);
        }
    }

    private async Task LoadLastScanTimeAsync()
    {
        try
        {
            DateTime? lastScan = await Task.Run(() =>
                _changeDetectionService.GetLastScanTime());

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
                $"[Last Scan] Failed to load last scan time: " +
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

    private async Task LoadChangesAsync()
    {
        try
        {
            bool showIgnored =
                ShowIgnoredCheckBox.IsChecked == true;

            var changes = await Task.Run(() =>
                _historyService.GetChanges(showIgnored));

            ChangesGrid.ItemsSource = changes;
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

    private async void Refresh_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!IsDatabaseAvailable)
            return;

        SetDatabaseBusy(true);

        try
        {
            await LoadChangesAsync();
        }
        finally
        {
            SetDatabaseBusy(false);
        }
    }

    private async void ToggleIgnore_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!IsDatabaseAvailable)
            return;

        if (sender is not Button button)
            return;

        if (button.DataContext is not ChangeRecord record)
            return;

        int changeId = record.Id;
        bool isIgnored = record.IsIgnored;

        SetDatabaseBusy(true);

        try
        {
            try
            {
                bool success = await Task.Run(() =>
                {
                    if (isIgnored)
                    {
                        return _historyService
                            .UnignoreChange(changeId);
                    }

                    return _historyService
                        .IgnoreChange(changeId);
                });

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

            await LoadChangesAsync();
        }
        finally
        {
            SetDatabaseBusy(false);
        }
    }

    private async void ShowIgnoredCheckBox_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!IsDatabaseAvailable)
            return;

        SetDatabaseBusy(true);

        try
        {
            await LoadChangesAsync();
        }
        finally
        {
            SetDatabaseBusy(false);
        }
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