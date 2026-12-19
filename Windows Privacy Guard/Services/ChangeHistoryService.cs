using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PrivacyGuardian.Data;
using PrivacyGuardian.Models;

namespace PrivacyGuardian.Services;

public class ChangeHistoryService
{
    // Přidání nové změny
    public void AddChange(ChangeRecord record)
    {
        using var db = new PrivacyDbContext();

        record.DetectedAt = DateTime.Now;

        db.Changes.Add(record);
        db.SaveChanges();
    }

    // Načtení celé historie
    public List<ChangeRecord> GetAllChanges()
    {
        using var db = new PrivacyDbContext();

        return db.Changes
            .OrderByDescending(r => r.DetectedAt)
            .ToList();
    }

    // Ignorování změny
    public bool IgnoreChange(int id)
    {
        using var db = new PrivacyDbContext();

        var record = db.Changes.Find(id);

        if (record == null)
            return false;

        record.IsIgnored = true;
        db.SaveChanges();

        return true;
    }

    // Zrušení ignorování
    public bool UnignoreChange(int id)
    {
        using var db = new PrivacyDbContext();

        var record = db.Changes.Find(id);

        if (record == null)
            return false;

        record.IsIgnored = false;
        db.SaveChanges();

        return true;
    }
}
