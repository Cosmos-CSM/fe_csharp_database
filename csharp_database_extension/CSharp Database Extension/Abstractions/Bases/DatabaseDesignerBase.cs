using CSharp_Database_Extension.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CSharp_Database_Extension.Abstractions.Bases;

/// <summary>
///     Represents a <see cref="IDatabase"/> design time factory.
/// </summary>
/// <typeparam name="TDatabase">
///     Type of the <see cref="IDatabase"/> to build.
/// </typeparam>
public abstract class DatabaseDesignerBase<TDatabase>
    : IDesignTimeDbContextFactory<TDatabase>
    where TDatabase : DbContext, IDatabase {

    /// <summary>
    ///     Console utilities.
    /// </summary>
    protected readonly IConsoleUtils _consoleUtils;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="consoleUtils">
    ///     Console utilities.
    /// </param>
    public DatabaseDesignerBase(IConsoleUtils consoleUtils) {
        _consoleUtils = consoleUtils;
    }

    /// <inheritdoc/>
    public virtual TDatabase CreateDbContext(string[] args) {
        _consoleUtils.Warning(
            "Designing database",
            new Dictionary<string, object?> {
                { "DesignFactory", GetType()?.FullName },
                { "Database", typeof(TDatabase)?.FullName  },
            }
        );

        return CreateDatabase(args);
    }

    /// <summary>
    ///     Creates the database instance.
    /// </summary>
    /// <param name="args">
    ///     Execution arguments.
    /// </param>
    /// <returns>
    ///     Database instance.
    /// </returns>
    public abstract TDatabase CreateDatabase(string[] args);
}
