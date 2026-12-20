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
            ScanClipboardSync(),
            ScanCameraAccess(),
            ScanMicrophoneAccess(),
            ScanLocationAccess()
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

        return CreateBooleanSetting(
            id: "windows.advertising_id",
            name: "Advertising ID",
            description: "Allows apps to use an advertising identifier.",
            category: "Advertising",
            currentValue: value switch
            {
                0 => false,
                1 => true,
                _ => null
            },
            recommendedValue: false
        );
    }

    private PrivacySetting ScanClipboardHistory()
    {
        return CreateBooleanSetting(
            id: "windows.clipboard_history",
            name: "Clipboard History",
            description: "Stores previously copied items for later use.",
            category: "Clipboard",
            currentValue: _windowsApiService.IsClipboardHistoryEnabled(),
            recommendedValue: false,
            unavailableStatus: PrivacyStatus.Error
        );
    }

    private PrivacySetting ScanClipboardSync()
    {
        return CreateBooleanSetting(
            id: "windows.cloud_clipboard",
            name: "Clipboard Cloud Sync",
            description: "Synchronizes clipboard data across devices.",
            category: "Clipboard",
            currentValue: _windowsApiService.IsClipboardSyncEnabled(),
            recommendedValue: false,
            unavailableStatus: PrivacyStatus.Error
        );
    }

    private static PrivacySetting CreateBooleanSetting(
    string id,
    string name,
    string description,
    string category,
    bool? currentValue,
    bool recommendedValue,
    PrivacyStatus unavailableStatus = PrivacyStatus.Unknown)
    {
        return new PrivacySetting
        {
            Id = id,
            Name = name,
            Description = description,
            Category = category,

            CurrentValue = currentValue switch
            {
                true => "Enabled",
                false => "Disabled",
                null => "Unknown"
            },

            RecommendedValue = recommendedValue
                ? "Enabled"
                : "Disabled",

            Status = currentValue switch
            {
                null => unavailableStatus,
                _ when currentValue == recommendedValue
                    => PrivacyStatus.Recommended,
                _ => PrivacyStatus.NotRecommended
            }
        };
    }

    private bool? ReadCapabilityPermission(string capability)
    {
        string? value = _registryService.ReadString(
            Registry.CurrentUser,
            $@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\{capability}",
            "Value"
        );

        return value switch
        {
            "Allow" => true,
            "Deny" => false,
            _ => null
        };
    }

    private PrivacySetting ScanCameraAccess()
    {
        return CreateBooleanSetting(
            id: "windows.camera_access",
            name: "Camera App Access",
            description: "Allows apps to access the camera for the current user.",
            category: "App Permissions",
            currentValue: ReadCapabilityPermission("webcam"),
            recommendedValue: false
        );
    }

    private PrivacySetting ScanMicrophoneAccess()
    {
        return CreateBooleanSetting(
            id: "windows.microphone_access",
            name: "Microphone App Access",
            description: "Allows apps to access the microphone for the current user.",
            category: "App Permissions",
            currentValue: ReadCapabilityPermission("microphone"),
            recommendedValue: false
        );
    }

    private PrivacySetting ScanLocationAccess()
    {
        return CreateBooleanSetting(
            id: "windows.location_access",
            name: "Location App Access",
            description: "Allows apps to access location information for the current user.",
            category: "App Permissions",
            currentValue: ReadCapabilityPermission("location"),
            recommendedValue: false
        );
    }
}