using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using System.IO;
using System.Security;

namespace PrivacyGuardian.Services;

public class RegistryService
{
    public int? ReadDword(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName)
    {
        try
        {
            using var key = rootKey.OpenSubKey(
                subKeyPath, writable: false);

            if (key == null)
                return null;

            var value = key.GetValue(valueName);

            if (value is int intValue)
                return intValue;

            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (SecurityException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    // Read a string value from the Windows Registry
    public string? ReadString(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName)
    {
        try
        {
            using var key = rootKey.OpenSubKey(
                subKeyPath, writable: false);

            if (key == null)
                return null;

            var value = key.GetValue(
                valueName,
                null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);

            if (value is string stringValue)
                return stringValue;

            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (SecurityException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }
}
