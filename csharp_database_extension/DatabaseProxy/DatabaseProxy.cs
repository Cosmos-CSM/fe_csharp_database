using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

using DatabaseProxy.Entities;

using Microsoft.EntityFrameworkCore;

namespace DatabaseProxy;

/// <summary>
///     Represents a proxy database implementation.
/// </summary>
public class DatabaseProxy
    : DatabaseBase<DatabaseProxy> {


    /// <inheritdoc/>
    public DatabaseProxy(DatabaseOptions<DatabaseProxy> options, IDatabaseUtils dbUtils, ISystemUtils systemUtils)
        : base(options, dbUtils, systemUtils) {

    }

    /// <summary>
    ///     [EntityProxy] table set.
    /// </summary>
    public DbSet<EntityProxy> EntityProxies { get; set; } = default!;

    /// <summary>
    ///     [EntityDependantProxy] table set.
    /// </summary>
    public DbSet<EntityDependantProxy> EntityDependantProxies { get; set; } = default!;

    /// <summary>
    ///     [EntityDependencyProxy] table set.
    /// </summary>
    public DbSet<EntityDependencyProxy> EntityDependencyProxies { get; set; } = default!;
}
