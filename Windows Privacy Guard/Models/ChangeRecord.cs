using System;
using System.Collections.Generic;
using System.Text;

namespace PrivacyGuardian.Models;
public class ChangeRecord
{
    public int Id { get; set; }

    public string SettingName { get; set; } = string.Empty;

    public string PreviousValue { get; set; } = string.Empty;

    public string CurrentValue { get; set; } = string.Empty;

    public DateTime DetectedAt { get; set; }

    public string Description { get; set; } = string.Empty;

    public bool IsIgnored { get; set; }

    public bool WasAutomaticallyFixed { get; set; }
}
