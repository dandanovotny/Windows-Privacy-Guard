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
    public MainWindow()
    {
        InitializeComponent();
        LoadChanges();
    }

    private void LoadChanges()
    {
        ChangesGrid.ItemsSource = _historyService.GetAllChanges();
    }

    // Přidání testovací změny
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

    // Obnovení tabulky
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadChanges();
    }
}