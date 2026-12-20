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
            ScanCameraDeviceAccess(),
            ScanMicrophoneDeviceAccess(),
            ScanLocationServices(),
            ScanCameraAccess(),
            ScanMicrophoneAccess(),
            ScanLocationAccess()
        };

        return settings;
    }

    private PrivacySetting ScanAdvertisingId()
    {
        var result = _registryService.ReadDword(
            Registry.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo",
            "Enabled"
        );

        bool? value = result.IsSuccess
            ? result.Value switch
            {
                0 => false,
                1 => true,
                _ => null
            }
            : null;

        return CreateBooleanSetting(
            id: "windows.advertising_id",
            name: "Advertising ID",
            description: "Allows apps to use an advertising identifier.",
            category: "Advertising",
            currentValue: value,
            recommendedValue: false,
            unavailableStatus: MapRegistryStatus(result.Status)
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

    private (bool? Value, PrivacyStatus UnavailableStatus)
    ReadCapabilityPermission(
        RegistryKey rootKey,
        string capability)
    {
        var result = _registryService.ReadString(
            rootKey,
            $@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\{capability}",
            "Value"
        );

        bool? value = result.IsSuccess
            ? result.Value switch
            {
                "Allow" => true,
                "Deny" => false,
                _ => null
            }
            : null;

        return (value, MapRegistryStatus(result.Status));
    }

    private PrivacySetting ScanCameraDeviceAccess()
    {
        var result = ReadCapabilityPermission(
            Registry.LocalMachine, "webcam");

        return CreateBooleanSetting(
            id: "windows.camera_device_access",
            name: "Camera Device Access",
            description: "Controls camera access at the device level.",
            category: "Device Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private PrivacySetting ScanMicrophoneDeviceAccess()
    {
        var result = ReadCapabilityPermission(
            Registry.LocalMachine, "microphone");

        return CreateBooleanSetting(
            id: "windows.microphone_device_access",
            name: "Microphone Device Access",
            description: "Controls microphone access at the device level.",
            category: "Device Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private PrivacySetting ScanLocationServices()
    {
        var result = ReadCapabilityPermission(
            Registry.LocalMachine, "location");

        return CreateBooleanSetting(
            id: "windows.location_services",
            name: "Location Services",
            description: "Controls location services for the entire device.",
            category: "Device Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private PrivacySetting ScanCameraAccess()
    {
        var result = ReadCapabilityPermission(
            Registry.CurrentUser, "webcam");

        return CreateBooleanSetting(
            id: "windows.camera_access",
            name: "Camera App Access",
            description: "Allows apps to access the camera for the current user.",
            category: "App Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private PrivacySetting ScanMicrophoneAccess()
    {
        var result = ReadCapabilityPermission(
            Registry.CurrentUser, "microphone");

        return CreateBooleanSetting(
            id: "windows.microphone_access",
            name: "Microphone App Access",
            description: "Allows apps to access the microphone for the current user.",
            category: "App Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private PrivacySetting ScanLocationAccess()
    {
        var result = ReadCapabilityPermission(
            Registry.CurrentUser, "location");

        return CreateBooleanSetting(
            id: "windows.location_access",
            name: "Location App Access",
            description: "Allows apps to access location information for the current user.",
            category: "App Permissions",
            currentValue: result.Value,
            recommendedValue: false,
            unavailableStatus: result.UnavailableStatus
        );
    }

    private static PrivacyStatus MapRegistryStatus(
    RegistryReadStatus status)
    {
        return status switch
        {
            RegistryReadStatus.KeyNotFound
                => PrivacyStatus.Unknown,

            RegistryReadStatus.ValueNotFound
                => PrivacyStatus.Unknown,

            RegistryReadStatus.Success
                => PrivacyStatus.Unknown,

            _ => PrivacyStatus.Error
        };
    }
}