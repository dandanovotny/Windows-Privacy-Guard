using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using PrivacyGuardian.Models;
using System.IO;
using System.Security;

namespace PrivacyGuardian.Services;

public class RegistryService
{
    public RegistryReadResult<int> ReadDword(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName)
    {
        return ReadValue<int>(
            rootKey,
            subKeyPath,
            valueName,
            RegistryValueKind.DWord
        );
    }

    public RegistryReadResult<string> ReadString(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName)
    {
        return ReadValue<string>(
            rootKey,
            subKeyPath,
            valueName,
            RegistryValueKind.String
        );
    }

    private static RegistryReadResult<T> ReadValue<T>(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName,
        RegistryValueKind expectedKind)
    {
        try
        {
            using var key = rootKey.OpenSubKey(
                subKeyPath, writable: false);

            if (key == null)
            {
                return new RegistryReadResult<T>
                {
                    Status = RegistryReadStatus.KeyNotFound
                };
            }

            if (!key.GetValueNames().Contains(
                valueName, StringComparer.OrdinalIgnoreCase))
            {
                return new RegistryReadResult<T>
                {
                    Status = RegistryReadStatus.ValueNotFound
                };
            }

            var valueKind = key.GetValueKind(valueName);

            if (valueKind != expectedKind)
            {
                return new RegistryReadResult<T>
                {
                    Status = RegistryReadStatus.InvalidType
                };
            }

            var value = key.GetValue(
                valueName,
                null,
                RegistryValueOptions.DoNotExpandEnvironmentNames
            );

            if (value is T typedValue)
            {
                return new RegistryReadResult<T>
                {
                    Value = typedValue,
                    Status = RegistryReadStatus.Success
                };
            }

            return new RegistryReadResult<T>
            {
                Status = RegistryReadStatus.Error
            };
        }
        catch (UnauthorizedAccessException)
        {
            return new RegistryReadResult<T>
            {
                Status = RegistryReadStatus.AccessDenied
            };
        }
        catch (SecurityException)
        {
            return new RegistryReadResult<T>
            {
                Status = RegistryReadStatus.AccessDenied
            };
        }
        catch (IOException)
        {
            return new RegistryReadResult<T>
            {
                Status = RegistryReadStatus.Error
            };
        }
    }
}
