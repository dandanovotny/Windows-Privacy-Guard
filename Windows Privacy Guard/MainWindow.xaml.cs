using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using PrivacyGuardian.Models;
using PrivacyGuardian.Services;

namespace PrivacyGuardian;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly ChangeHistoryService _historyService = new();
    private readonly PrivacyScannerService _scannerService = new();
    public MainWindow()
    {
        InitializeComponent();
        LoadChanges();
    }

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

    private void ShowIgnoredCheckBox_Click(object sender, RoutedEventArgs e)
    {
        LoadChanges();
    }

    private void TestRegistry_Click(object sender, RoutedEventArgs e)
    {
        var settings = _scannerService.ScanAll();

        string results = string.Empty;

        foreach (var setting in settings)
        {
            results += $"Name: {setting.Name}\n";
            results += $"Category: {setting.Category}\n";
            results += $"Current: {setting.CurrentValue}\n";
            results += $"Recommended: {setting.RecommendedValue}\n";
            results += $"Status: {setting.Status}\n\n";
        }

        MessageBox.Show(
            results,
            "Windows Privacy Guardian - Scan Results",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}