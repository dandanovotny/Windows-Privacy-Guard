using Microsoft.EntityFrameworkCore;
using PrivacyGuardian.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PrivacyGuardian.Data;

public class PrivacyDbContext : DbContext
{
    public DbSet<ChangeRecord> Changes => Set<ChangeRecord>();
    public DbSet<SettingBaseline> Baselines => Set<SettingBaseline>();

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        string databasePath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "PrivacyGuardian",
            "privacy.db");

        Directory.CreateDirectory(
            Path.GetDirectoryName(databasePath)!);

        optionsBuilder.UseSqlite($"Data Source={databasePath}");
    }
}