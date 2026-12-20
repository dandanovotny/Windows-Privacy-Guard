using System;
using System.Collections.Generic;
using System.Text;

namespace PrivacyGuardian.Models;

public enum RegistryReadStatus
{
    Success,
    KeyNotFound,
    ValueNotFound,
    AccessDenied,
    InvalidType,
    Error
}
