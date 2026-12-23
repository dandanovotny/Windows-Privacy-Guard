using PrivacyGuardian.Data;
using PrivacyGuardian.Models;

namespace PrivacyGuardian.Services;

public class ChangeHistoryService
{
    public List<ChangeRecord> GetAllChanges()
    {
        using var db = new PrivacyDbContext();

        return db.Changes
            .OrderByDescending(r => r.DetectedAt)
            .ToList();
    }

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
