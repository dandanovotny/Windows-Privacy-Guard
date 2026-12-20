using Microsoft.EntityFrameworkCore;
using PrivacyGuardian.Data;
using System;
using System.Diagnostics;
using System.Windows;

namespace PrivacyGuardian;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            InitializeDatabase();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"[Database] Initialization failed: {ex}");

            MessageBox.Show(
                "Windows Privacy Guardian could not initialize " +
                "the database.\n\n" +
                "The application will now close.",
                "Database Initialization Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
            return;
        }
    }

    private static void InitializeDatabase()
    {
        using var db = new PrivacyDbContext();

        db.Database.Migrate();
    }
}