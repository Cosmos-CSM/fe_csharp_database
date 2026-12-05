using CSharp_Database_Extension.Common.Enums;

namespace CSharp_Database_Extension.Common.Models.Abstractions.Interfaces;

/// <summary>
///     Represents core metadata information for Database models.
/// </summary>
public interface IDatabaseMetadata {

    /// <summary>
    ///     Database signature.
    /// </summary>
    string Signature { get; }

    /// <summary>
    ///     Whether the database context building is for testing purposes.
    /// </summary>
    bool IsTesting { get; }

    /// <summary>
    ///     Database provider.
    /// </summary>
    DatabaseProviders Provider { get; }
}
