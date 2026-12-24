using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using PrivacyGuardian.Models;
using System.Diagnostics;

namespace PrivacyGuardian.Services;

public class PrivacyScannerService
{
    private readonly RegistryService _registryService = new();
    private readonly WindowsApiService _windowsApiService = new();

    public List<PrivacySetting> ScanAll()
    {
        var settings = new List<PrivacySetting>
    {
        // Advertising
        ExecuteScan(
            ScanAdvertisingId,
            "windows.advertising_id",
            "Advertising ID",
            "Advertising"
        ),

        // Clipboard
        ExecuteScan(
            ScanClipboardHistory,
            "windows.clipboard_history",
            "Clipboard History",
            "Clipboard"
        ),

        ExecuteScan(
            ScanClipboardSync,
            "windows.cloud_clipboard",
            "Clipboard Cloud Sync",
            "Clipboard"
        ),

        // Device permissions
        ExecuteScan(
            ScanCameraDeviceAccess,
            "windows.camera_device_access",
            "Camera Device Access",
            "Device Permissions"
        ),

        ExecuteScan(
            ScanMicrophoneDeviceAccess,
            "windows.microphone_device_access",
            "Microphone Device Access",
            "Device Permissions"
        ),

        ExecuteScan(
            ScanLocationServices,
            "windows.location_services",
            "Location Services",
            "Device Permissions"
        ),

        // App permissions
        ExecuteScan(
            ScanCameraAccess,
            "windows.camera_access",
            "Camera App Access",
            "App Permissions"
        ),

        ExecuteScan(
            ScanMicrophoneAccess,
            "windows.microphone_access",
            "Microphone App Access",
            "App Permissions"
        ),

        ExecuteScan(
            ScanLocationAccess,
            "windows.location_access",
            "Location App Access",
            "App Permissions"
        ),

        // Speech
        ExecuteScan(
            ScanOnlineSpeechRecognition,
            "windows.online_speech_recognition",
            "Online Speech Recognition",
            "Speech"
        ),

        // Diagnostics
        ExecuteScan(
            ScanDiagnosticData,
            "windows.diagnostic_data",
            "Diagnostic Data (Configured)",
            "Diagnostics"
        ),

        ExecuteScan(
            ScanTailoredExperiences,
            "windows.tailored_experiences",
            "Personalized Offers",
            "Diagnostics"
        ),

        // Activity history
        ExecuteScan(
            ScanActivityFeedPolicy,
            "windows.activity_feed_policy",
            "Activity Feed Policy",
            "Activity History"
        )
    };

        foreach (var setting in settings)
        {
            ValidateScanResult(setting);

            setting.SettingsUri = GetSettingsUri(setting.Id);
        }

        return settings;
    }

    private static PrivacySetting ExecuteScan(
    Func<PrivacySetting> scanMethod,
    string id,
    string name,
    string category)
    {
        try
        {
            return scanMethod();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Debug.WriteLine(
                $"[Privacy Scanner] Failed to scan {id}: " +
                $"{ex.GetType().Name}: {ex.Message}"
            );

            return new PrivacySetting
            {
                Id = id,
                Name = name,
                Category = category,
                Description = "An unexpected error occurred while checking this setting.",
                CurrentValue = "Unavailable",
                RecommendedValue = "Unknown",
                Status = PrivacyStatus.Error
            };
        }
    }

    private static void ValidateScanResult(PrivacySetting setting)
    {
        if (!string.IsNullOrWhiteSpace(setting.Id)
            && !string.IsNullOrWhiteSpace(setting.CurrentValue))
        {
            return;
        }

        Debug.WriteLine(
            "[Privacy Scanner] Invalid scan result detected.");

        setting.Status = PrivacyStatus.Error;
        setting.CurrentValue = "Unavailable";
        setting.Description =
            "The scanner returned invalid or incomplete data.";
    }

    private static string? GetSettingsUri(string id)
    {
        return id switch
        {
            // Advertising
            "windows.advertising_id"
                => "ms-settings:privacy-general",

            // Clipboard
            "windows.clipboard_history"
                => "ms-settings:clipboard",

            "windows.cloud_clipboard"
                => "ms-settings:clipboard",

            // Device permissions
            "windows.camera_device_access"
                => "ms-settings:privacy-webcam",

            "windows.microphone_device_access"
                => "ms-settings:privacy-microphone",

            "windows.location_services"
                => "ms-settings:privacy-location",

            // App permissions
            "windows.camera_access"
                => "ms-settings:privacy-webcam",

            "windows.microphone_access"
                => "ms-settings:privacy-microphone",

            "windows.location_access"
                => "ms-settings:privacy-location",

            // Speech
            "windows.online_speech_recognition"
                => "ms-settings:privacy-speech",

            // Diagnostics
            "windows.diagnostic_data"
                => "ms-settings:privacy-feedback",

            "windows.tailored_experiences"
                => "ms-settings:privacy-general",

            // Unknown or unsupported settings
            _ => null
        };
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

    private PrivacySetting ScanTailoredExperiences()
    {
        var result = _registryService.ReadDword(
            Registry.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Privacy",
            "TailoredExperiencesWithDiagnosticDataEnabled"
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
            id: "windows.tailored_experiences",
            name: "Personalized Offers",
            description: "Allows Microsoft to use diagnostic data to personalize offers and recommendations.",
            category: "Diagnostics",
            currentValue: value,
            recommendedValue: false,
            unavailableStatus: MapRegistryStatus(result.Status)
        );
    }

    private PrivacySetting ScanDiagnosticData()
    {
        var result = _registryService.ReadDword(
            Registry.LocalMachine,
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection",
            "AllowTelemetry"
        );

        int? value = result.IsSuccess
            ? result.Value
            : null;

        return new PrivacySetting
        {
            Id = "windows.diagnostic_data",
            Name = "Diagnostic Data (Configured)",
            Description = "Configured level of diagnostic data collection by Windows.",
            Category = "Diagnostics",

            CurrentValue = value switch
            {
                0 => "Off (configured)",
                1 => "Required",
                2 => "Enhanced (legacy)",
                3 => "Optional",
                _ => "Unknown"
            },

            RecommendedValue = "Required",

            Status = value switch
            {
                1 => PrivacyStatus.Recommended,
                3 => PrivacyStatus.NotRecommended,
                _ => MapRegistryStatus(result.Status)
            }
        };
    }

    private PrivacySetting ScanOnlineSpeechRecognition()
    {
        var policy = _registryService.ReadDword(
            Registry.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\InputPersonalization",
            "AllowInputPersonalization"
        );

        var preference = _registryService.ReadDword(
            Registry.CurrentUser,
            @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy",
            "HasAccepted"
        );

        bool? value = null;
        PrivacyStatus unavailableStatus = PrivacyStatus.Unknown;

        if (policy.IsSuccess && policy.Value == 0)
        {
            value = false;
        }
        else if (!policy.IsSuccess &&
                 MapRegistryStatus(policy.Status) == PrivacyStatus.Error)
        {
            unavailableStatus = PrivacyStatus.Error;
        }
        else if (policy.IsSuccess && policy.Value != 1)
        {
            unavailableStatus = PrivacyStatus.Unknown;
        }
        else if (preference.IsSuccess)
        {
            value = preference.Value switch
            {
                0 => false,
                1 => true,
                _ => null
            };
        }
        else
        {
            unavailableStatus = MapRegistryStatus(preference.Status);
        }

        return CreateBooleanSetting(
            id: "windows.online_speech_recognition",
            name: "Online Speech Recognition",
            description: "Allows Windows to use Microsoft's cloud-based speech recognition services.",
            category: "Speech",
            currentValue: value,
            recommendedValue: false,
            unavailableStatus: unavailableStatus
        );
    }

    private PrivacySetting ScanActivityFeedPolicy()
    {
        var result = _registryService.ReadDword(
            Registry.LocalMachine,
            @"SOFTWARE\Policies\Microsoft\Windows\System",
            "EnableActivityFeed"
        );

        string currentValue;
        PrivacyStatus status;

        if (result.IsSuccess)
        {
            currentValue = result.Value switch
            {
                0 => "Disabled by policy",
                1 => "Enabled by policy",
                _ => "Unknown"
            };

            status = result.Value switch
            {
                0 => PrivacyStatus.Recommended,
                1 => PrivacyStatus.NotRecommended,
                _ => PrivacyStatus.Unknown
            };
        }
        else if (result.Status == RegistryReadStatus.KeyNotFound ||
                 result.Status == RegistryReadStatus.ValueNotFound)
        {
            currentValue = "Not configured";
            status = PrivacyStatus.Unknown;
        }
        else
        {
            currentValue = "Unknown";
            status = PrivacyStatus.Error;
        }

        return new PrivacySetting
        {
            Id = "windows.activity_feed_policy",
            Name = "Activity Feed Policy",
            Description = "Controls the Windows Activity Feed through system policy.",
            Category = "Activity History",
            CurrentValue = currentValue,
            RecommendedValue = "Disabled by policy",
            Status = status
        };
    }
}