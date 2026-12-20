using System;
using System.Collections.Generic;
using System.Text;

namespace PrivacyGuardian.Models;

public class RegistryReadResult<T>
{
    public T? Value { get; set; }

    public RegistryReadStatus Status { get; set; }
        = RegistryReadStatus.Error;

    public bool IsSuccess =>
        Status == RegistryReadStatus.Success;
}
