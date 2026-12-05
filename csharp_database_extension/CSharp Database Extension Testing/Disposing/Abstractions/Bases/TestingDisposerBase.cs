using System.Collections.Concurrent;

using CSharp_Database_Extension;
using CSharp_Database_Extension.Entities.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Disposing.Abstractions.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CSharp_Database_Extension_Testing.Disposing.Abstractions.Bases;

/// <summary>
///     databaseQueue context factory delegate.
/// </summary>
/// <returns>
///     databaseQueue context.
/// </returns>
public delegate DbContext DatabaseFactory();


/// <inheritdoc cref="ITestingDisposer"/>
public abstract class TestingDisposerBase
    : ITestingDisposer {

    /// <summary>
    ///     Entities databases context factories.  
    /// </summary>
    protected readonly Dictionary<Type, DatabaseFactory> _dbFactories = [];

    /// <summary>
    ///     Current disposition queue order and context.
    /// </summary>
    protected readonly ConcurrentDictionary<Type, IEntity[]> _queue = [];

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="dbFactories">
    ///     databaseQueue contexts used during testing data creation for disposition.
    /// </param>
    public TestingDisposerBase(params DatabaseFactory[] dbFactories) {
        foreach (DatabaseFactory factory in dbFactories) {
            using DbContext instance = factory();

            Type dbType = instance.GetType();
            _dbFactories.Add(dbType, factory);
            _queue.AddOrUpdate(
                    dbType,
                    (_) => [],
                    (_, prev) => [.. prev]
                );
        }
    }

    /// <inheritdoc/>
    public void Push(IEntity entity) {
        if (_dbFactories.ContainsKey(entity.Database)) {
            _queue.AddOrUpdate(
                    entity.Database,
                    (_) => [entity],
                    (_, prev) => [.. prev, entity]
                );

        } else {
            throw new Exception($"Tried to push a record for Disposition with no subscribed database owning factory ({entity.Database.Name}).");
        }
    }

    /// <inheritdoc/>
    public void Push(IEntity[] entities) {
        foreach (IEntity Record in entities) {
            Push(Record);
        }
    }

    /// <inheritdoc/>
    public void Dispose() {
        foreach (KeyValuePair<Type, IEntity[]> databaseQueue in _queue) {
            Type dbType = databaseQueue.Key;
            DatabaseFactory factory = _dbFactories[dbType];

            using DbContext database = factory();
            IEnumerable<IEntity> committedEntities = databaseQueue.Value.Where(i => i.Id > 0).Distinct().Reverse();

            foreach (IEntity committedEntity in committedEntities) {
                object? resolvedEntity = database.Find(committedEntity.GetType(), committedEntity.Id);
                if (resolvedEntity == null) 
                    continue;

                EntityEntry entry = database.Entry(resolvedEntity);
                if (entry.GetDatabaseValues() is null) {
                    continue;
                }

                // Delete ICollection Entities before deleting the main entity.
                foreach (var property in committedEntity.GetType().GetProperties()) {
                    if (typeof(IEnumerable<IEntity>).IsAssignableFrom(property.PropertyType)) {
                        if (property.GetValue(committedEntity) is IEnumerable<IEntity> collection) {
                            foreach (var item in collection) {
                                object? resolvedSubEntry = database.Find(committedEntity.GetType(), committedEntity.Id);
                                if(resolvedSubEntry is null)
                                    continue;

                                EntityEntry subEntry = database.Entry(resolvedSubEntry);
                                if (subEntry.GetDatabaseValues() is null) {
                                    continue;
                                }

                                subEntry.State = EntityState.Deleted;
                            }
                        }
                    }
                }
                entry.State = EntityState.Deleted;
            }

            database.SaveChanges(); 
        }
    }
}
