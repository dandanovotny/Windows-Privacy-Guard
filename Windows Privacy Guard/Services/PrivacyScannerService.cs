using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using PrivacyGuardian.Models;

namespace PrivacyGuardian.Services;

public class PrivacyScannerService
{
    private readonly RegistryService _registryService = new();
    private readonly WindowsApiService _windowsApiService = new();

    public List<PrivacySetting> ScanAll()
    {
        var settings = new List<PrivacySetting>
        {
            ScanAdvertisingId(),
            ScanClipboardHistory(),
            ScanClipboardSync()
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

    private PrivacySetting ScanClipboardHistory()
    {
        bool? value = _windowsApiService.IsClipboardHistoryEnabled();

        return new PrivacySetting
        {
            Id = "windows.clipboard_history",
            Name = "Clipboard History",
            Description = "Stores previously copied items for later use.",
            Category = "Clipboard",

            CurrentValue = value switch
            {
                true => "Enabled",
                false => "Disabled",
                null => "Unknown"
            },

            RecommendedValue = "Disabled",

            Status = value switch
            {
                true => PrivacyStatus.NotRecommended,
                false => PrivacyStatus.Recommended,
                null => PrivacyStatus.Error
            }
        };
    }

    private PrivacySetting ScanClipboardSync()
    {
        bool? value = _windowsApiService.IsClipboardSyncEnabled();

        return new PrivacySetting
        {
            Id = "windows.cloud_clipboard",
            Name = "Clipboard Cloud Sync",
            Description = "Synchronizes clipboard data across devices.",
            Category = "Clipboard",

            CurrentValue = value switch
            {
                true => "Enabled",
                false => "Disabled",
                null => "Unknown"
            },

            RecommendedValue = "Disabled",

            Status = value switch
            {
                true => PrivacyStatus.NotRecommended,
                false => PrivacyStatus.Recommended,
                null => PrivacyStatus.Error
            }
        };
    }
}
