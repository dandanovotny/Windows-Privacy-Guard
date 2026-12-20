using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace PrivacyGuardian.Models;

public class SettingBaseline
{
    [Key]
    public string SettingId { get; set; } = string.Empty;

    public string LastKnownValue { get; set; } = string.Empty;

    public DateTime LastCheckedAt { get; set; }
}