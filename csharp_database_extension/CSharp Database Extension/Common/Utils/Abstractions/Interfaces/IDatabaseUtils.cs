using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Models.Abstractions.Interfaces;

using CSharp_Extension.Errors;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

/// <summary>
///     Represents utilities provider for [Database] scoped operations.
/// </summary>
public interface IDatabaseUtils {
    /// <summary>
    ///     Gets the <see cref="DbSet{TEntity}"/> query set from the given <paramref name="dbContext"/> for the given <paramref name="entityType"/>.
    /// </summary>
    /// <param name="dbContext">
    ///     Database where to locate <see cref="DbSet{TEntity}"/>
    /// </param>
    /// <param name="entityType">
    ///     Entity type to get the <see cref="DbSet{TEntity}"/>
    /// </param>
    /// <returns>
    ///     <see cref="DbSet{TEntity}"/> queryable object.
    /// </returns>
    IQueryable<IEntity> GetDbSet(DbContext dbContext, Type entityType);

    /// <summary>
    ///     Gets database connection options from context file based <see cref="IDatabaseMetadata.Signature"/>. Based on whether 
    ///     <see cref="IDatabaseMetadata.IsTesting"/> is enabled, logic will determinate the format and expected locations to get connection
    ///     file.
    /// </summary>
    /// <param name="dbMetadata">
    ///     Database metadata.
    /// </param>
    /// <returns>
    ///     Database connection options.
    /// </returns>
    DatabaseConnection GetConnection(IDatabaseMetadata dbMetadata);

    /// <summary>
    ///     Gets database connection options from context file as testing purpose guidelines.
    /// </summary>
    /// <param name="dbMetadata">
    ///     Database metadata.
    /// </param>
    /// <returns>
    ///     Database connection options (testing format).
    /// </returns>
    /// <exception cref="SystemError"></exception>
    DatabaseConnection GetTestingConnection(IDatabaseMetadata dbMetadata);
}
