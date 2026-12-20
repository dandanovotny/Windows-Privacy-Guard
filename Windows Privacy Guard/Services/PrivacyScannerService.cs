using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using PrivacyGuardian.Models;

namespace PrivacyGuardian.Services;

public class PrivacyScannerService
{
    private readonly RegistryService _registryService = new();

    public List<PrivacySetting> ScanAll()
    {
        var settings = new List<PrivacySetting>
        {
            ScanAdvertisingId()
        };

        return settings;
    }

    private PrivacySetting ScanAdvertisingId()
    {
        int? value = _registryService.ReadDword(
            Registry.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo",
            "Enabled"
        );

        return new PrivacySetting
        {
            Id = "windows.advertising_id",
            Name = "Advertising ID",
            Description = "Allows apps to use an advertising identifier.",
            Category = "Advertising",

            CurrentValue = value switch
            {
                0 => "Disabled",
                1 => "Enabled",
                _ => "Unknown"
            },

            RecommendedValue = "Disabled",

            Status = value switch
            {
                0 => PrivacyStatus.Recommended,
                1 => PrivacyStatus.NotRecommended,
                _ => PrivacyStatus.Unknown
            }
        };
    }
}
