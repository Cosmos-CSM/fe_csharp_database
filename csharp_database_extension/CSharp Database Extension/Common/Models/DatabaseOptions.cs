using System.Reflection;

using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models.Abstractions.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension.Common.Models;

/// <summary>
///     Represents a <see cref="DatabaseBase{TDatabases}"/> runtime options.
/// </summary>
public partial record DatabaseOptions<TDatabase>
    : IDatabaseMetadata
    where TDatabase : DbContext {

    ///Gets or initializes the signature.
    public required string Signature { get; init; }

    /// <inheritdoc/>
    public DatabaseProviders Provider { get; init; } = DatabaseProviders.PostgresSQL;

    /// <summary>
    ///     Migrations assembly to use.
    /// </summary>
    public Assembly? Migrations { get; init; }

    /// <summary>
    ///     Whether the logging service is enabled.
    /// </summary>
    public bool EnableLogging { get; set; } = true;

    /// <inheritdoc/>
    public bool IsTesting { get; init; } = false;

    /// <summary>
    ///     Database connection options.
    /// </summary>
    public DatabaseConnection? ConnectionOptions { get; set; }

    /// <summary>
    ///     Native EntityFrameworkCore <see cref="DbContext"/> implementation options.
    /// </summary>
    public DbContextOptions<TDatabase>? DbContextOptions { get; set; }
}
