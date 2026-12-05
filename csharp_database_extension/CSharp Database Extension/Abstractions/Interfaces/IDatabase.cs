using CSharp_Database_Extension.Common.Models;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension.Abstractions.Interfaces;

/// <summary>
///     Represents a database model.
/// </summary>
/// <typeparam name="TDatabase">
///     Type of database model.
/// </typeparam>
public interface IDatabase<TDatabase>
    : IDatabase
    where TDatabase : DbContext, IDatabase {

    /// <summary>
    ///     Database runtime options.
    /// </summary>
    DatabaseOptions<TDatabase> DatabaseOptions { get; }
}

/// <summary>
///     Represents a Database model.
/// </summary>
public interface IDatabase {

    /// <summary>
    ///     Validates database connection and configuration health.
    /// </summary>
    /// <param name="strict">
    ///     Whether the validation process is strict, breaking execution on error.
    /// </param>
    /// <returns>
    ///     Whether the validation process was sucessful or not.
    /// </returns>
    bool Validate(bool strict = true);
}
