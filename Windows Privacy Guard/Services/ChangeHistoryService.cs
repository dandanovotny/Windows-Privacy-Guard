using PrivacyGuardian.Data;
using PrivacyGuardian.Models;
using Microsoft.EntityFrameworkCore;

namespace PrivacyGuardian.Services;

public class ChangeHistoryService
{
    public List<ChangeRecord> GetChanges(bool showIgnored = true)
    {
        using var db = new PrivacyDbContext();

        var query = db.Changes
            .AsNoTracking();

        // Apply filtering at the database level
        if (!showIgnored)
        {
            query = query.Where(change => !change.IsIgnored);
        }

        return query
            .OrderByDescending(change => change.DetectedAt)
            .ThenByDescending(change => change.Id)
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
