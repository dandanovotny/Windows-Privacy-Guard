using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;

namespace PrivacyGuardian.Services;

public class RegistryService
{
    public int? ReadDword(
        RegistryKey rootKey,
        string subKeyPath,
        string valueName)
    {
        using var key = rootKey.OpenSubKey(subKeyPath, writable: false);

        if (key == null)
            return null;

        var value = key.GetValue(valueName);

        if (value is int intValue)
            return intValue;

        return null;
    }
}
