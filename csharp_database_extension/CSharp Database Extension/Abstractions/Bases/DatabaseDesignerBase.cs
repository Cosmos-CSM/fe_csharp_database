using CSharp_Database_Extension.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils;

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

    /// <inheritdoc/>
    public TDatabase CreateDbContext(string[] args) {
        ConsoleUtils.Warning(
            "Designing database using a design factory",
            new Dictionary<string, object?> {
                { "DesignFactory", GetType().FullName },
                { "Database", typeof(TDatabase).FullName  },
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
