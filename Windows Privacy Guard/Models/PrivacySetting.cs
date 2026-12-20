using System;
using System.Collections.Generic;
using System.Text;

namespace PrivacyGuardian.Models;

public class PrivacySetting
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string CurrentValue { get; set; } = string.Empty;

    public string RecommendedValue { get; set; } = string.Empty;

    public PrivacyStatus Status { get; set; } = PrivacyStatus.Unknown;

    public string? SettingsUri { get; set; }
}
