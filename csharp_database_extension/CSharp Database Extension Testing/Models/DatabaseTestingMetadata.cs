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

    /// <summary>
    ///     Crossed referenced databases that main database entities needs for relational purposes.
    /// </summary>
    /// <remarks>
    ///     This is mandatory when there're crossed database references, since we need the database activation reference to dispose created data during testing.
    /// </remarks>
    public DatabaseTestingMetadata[] CrossedDatabases { get; init; } = [];
}
