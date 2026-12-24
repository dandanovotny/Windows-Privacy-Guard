using System;
using System.Collections.Generic;
using System.Text;
using PrivacyGuardian.Data;
using PrivacyGuardian.Models;
using System.Linq;

namespace PrivacyGuardian.Services;

public class ChangeDetectionService
{
    public int DetectChanges(List<PrivacySetting> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        using var db = new PrivacyDbContext();

        var baselines = db.Baselines.ToDictionary(
            baseline => baseline.SettingId);

        var processedIds = new HashSet<string>();

        int detectedChanges = 0;
        DateTime checkedAt = DateTime.Now;

        foreach (var setting in settings)
        {
            if (string.IsNullOrWhiteSpace(setting.Id))
                continue;

            if (!processedIds.Add(setting.Id))
            {
                throw new InvalidOperationException(
                    $"Duplicate setting ID detected: {setting.Id}");
            }

            if (!IsValidForDetection(setting))
                continue;

            if (!baselines.TryGetValue(setting.Id, out var baseline))
            {
                db.Baselines.Add(new SettingBaseline
                {
                    SettingId = setting.Id,
                    LastKnownValue = setting.CurrentValue,
                    LastCheckedAt = checkedAt
                });

                continue;
            }

            if (baseline.LastKnownValue != setting.CurrentValue)
            {
                db.Changes.Add(new ChangeRecord
                {
                    SettingName = setting.Name,
                    PreviousValue = baseline.LastKnownValue,
                    CurrentValue = setting.CurrentValue,
                    Description = setting.Description,
                    DetectedAt = checkedAt,
                    IsIgnored = false,
                    WasAutomaticallyFixed = false
                });

                baseline.LastKnownValue = setting.CurrentValue;

                detectedChanges++;
            }

            baseline.LastCheckedAt = checkedAt;
        }

        db.SaveChanges();

        return detectedChanges;
    }

    public DateTime? GetLastScanTime()
    {
        using var db = new PrivacyDbContext();

        return db.Baselines
            .Max(baseline => (DateTime?)baseline.LastCheckedAt);
    }

    private static bool IsValidForDetection(PrivacySetting setting)
    {
        return !string.IsNullOrWhiteSpace(setting.Id)
            && !string.IsNullOrWhiteSpace(setting.CurrentValue)
            && (setting.Status == PrivacyStatus.Recommended
                || setting.Status == PrivacyStatus.NotRecommended);
    }
}
