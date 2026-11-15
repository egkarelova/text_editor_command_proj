using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TextEditor.Core.Models;

public sealed record DocumentVersion(
    Guid Id,
    Guid DocumentId,
    int VersionNumber,
    int ByteSize,
    DateTimeOffset CreatedAt,
    Guid CreatedBy,
    byte[]? Content = null);