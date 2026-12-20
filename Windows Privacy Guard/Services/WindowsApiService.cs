using System;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
using WindowsClipboard = Windows.ApplicationModel.DataTransfer.Clipboard;

namespace PrivacyGuardian.Services;

public class WindowsApiService
{
    public bool? IsClipboardHistoryEnabled()
    {
        try
        {
            return WindowsClipboard.IsHistoryEnabled();
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (COMException)
        {
            return null;
        }
    }

    // Check whether clipboard synchronization is enabled
    public bool? IsClipboardSyncEnabled()
    {
        try
        {
            return WindowsClipboard.IsRoamingEnabled();
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (COMException)
        {
            return null;
        }
    }
}
