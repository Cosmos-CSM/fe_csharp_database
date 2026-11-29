using System.Reflection;

using CSharp_Database_Extension.Common.Enums;

namespace CSharp_Database_Extension_Testing.Models;

/// <summary>
///     Represents a database testing metadata configurationm, for common testing execution.
/// </summary>
public record DatabaseTestingMetadata {

    /// <summary>
    ///     Database siganture.
    /// </summary>
    public required string Siganture { get; init; }

    /// <summary>
    ///     Database provider.
    /// </summary>
    public required DatabaseProviders Provider { get; init; }

    /// <summary>
    ///     Custom migrations assembly.
    /// </summary>
    public Assembly? Migrations { get; init; }
}
