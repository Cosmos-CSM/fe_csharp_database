using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Disposing;
using CSharp_Database_Extension_Testing.Disposing.Abstractions.Bases;
using CSharp_Database_Extension_Testing.Disposing.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension_Testing.Managers;

/// <summary>
///     Represents a testing data storing methods manager.
/// </summary>
public class TestingStoreManager
    : IDisposable {

    /// <summary>
    ///     Entity utilities.
    /// </summary>
    readonly IEntityUtils _entityUtils;

    /// <summary>
    ///     Randomization utilities.
    /// </summary>
    readonly IRandomUtils _randomUtils;

    /// <summary>
    ///     Testing data disposer.
    /// </summary>
    readonly ITestingDisposer _disposer;

    /// <summary>
    ///     Database factories available for Samples Storing/Disposing.
    /// </summary>
    readonly Dictionary<Type, DatabaseFactory> _dbFactories = [];

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="entityUtils">
    ///     Entity utils dependency.
    /// </param>
    /// <param name="randomUtils">
    ///     Randomization utilities.
    /// </param>
    /// <param name="disposer">
    ///     Testing data disposition manager.
    /// </param>
    /// <param name="dbFactories">
    ///     Storing manager context factories..
    /// </param>
    public TestingStoreManager(IEntityUtils entityUtils, IRandomUtils randomUtils, ITestingDisposer? disposer, params DatabaseFactory[] dbFactories) {
        _entityUtils = entityUtils;
        _randomUtils = randomUtils;

        foreach (DatabaseFactory factory in dbFactories) {
            using DbContext dbContext = factory();
            Type dbType = dbContext.GetType();

            _dbFactories.Add(dbType, factory);
        }

        _disposer = disposer ?? new TestingDisposer(dbFactories);
    }

    /// <inheritdoc/>
    public void Dispose() {
        _disposer.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     Stores the given <paramref name="entity"/>.
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the <see cref="IEntity"/> to store.
    /// </typeparam>
    /// <param name="entity">
    ///     Entity to store.
    /// </param>
    /// <returns>
    ///     Stored <paramref name="entity"/>.
    /// </returns>
    public async Task<TEntity2> Store<TEntity2>(TEntity2 entity)
        where TEntity2 : class, IEntity {

        DbContext db = GetDatabase(entity.Database);

        entity = await _entityUtils.Sanitize(db, entity);
        db.Set<TEntity2>().Add(entity);
        await db.SaveChangesAsync();

        _disposer.Push(entity);

        return entity;
    }

    /// <summary>
    ///     Stores the given <paramref name="entities"/>.
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the <see cref="IEntity"/> to store.
    /// </typeparam>
    /// <param name="entities">
    ///     Entities to store.
    /// </param>
    /// <returns>
    ///     Stored <paramref name="entities"/>.
    /// </returns>
    public async Task<TEntity2[]> Store<TEntity2>(TEntity2[] entities)
        where TEntity2 : class, IEntity {

        DbContext db = GetDatabase(entities[0].Database);
        List<TEntity2> refs = [];

        foreach (TEntity2 entity in entities) {
            refs.Add(
                    await _entityUtils.Sanitize(db, entity)
                );
        }

        await db.Set<TEntity2>().AddRangeAsync(refs);
        await db.SaveChangesAsync();

        _disposer.Push([.. refs]);

        return [.. refs];
    }

    /// <summary>
    ///     Stores the given <paramref name="entityFactory"/> built <typeparamref name="TEntity2"/>.
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the <see cref="IEntity"/> to store.
    /// </typeparam>
    /// <param name="entityFactory">
    ///     Entity factory method.
    /// </param>
    /// <returns>
    ///     Stored <paramref name="entityFactory"/> built <typeparamref name="TEntity2"/>.
    /// </returns>
    public async Task<TEntity2> Store<TEntity2>(Func<string, Task<TEntity2>> entityFactory)
        where TEntity2 : class, IEntity {

        TEntity2 toStore = await RunEntityFactory(entityFactory);
        toStore = await Store(toStore);

        return toStore;
    }

    /// <summary>
    ///     Iterates based on <paramref name="quantity"/> to generate [Entities] to store based on <paramref name="entityFactory"/>.
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the [Entity] to store.
    /// </typeparam>
    /// <param name="quantity">
    ///     Quantity of iterations to call <paramref name="entityFactory"/> and store the factory result.
    /// </param>
    /// <param name="entityFactory">
    ///     Factory to build the [Entity] to store.
    /// </param>
    /// <returns>
    ///     The stored and updated [Entities] stored.
    /// </returns>
    public async Task<TEntity2[]> Store<TEntity2>(int quantity, Func<string, Task<TEntity2>> entityFactory)
        where TEntity2 : class, IEntity, new() {

        List<TEntity2> entities = [];

        using DbContext database = GetDatabase(new TEntity2().Database);
        for (int i = 0; i < quantity; i++) {

            TEntity2 entity = await RunEntityFactory(entityFactory);
            entity = await _entityUtils.Sanitize(database, entity);
            entities.Add(entity);
        }

        await database.Set<TEntity2>().AddRangeAsync(entities);
        await database.SaveChangesAsync();
        _disposer.Push([.. entities]);

        return [.. entities];
    }

    /// <summary>
    ///     Internal runner for given <paramref name="factory"/>, automatically sends the [entropy] parameter. 
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the [Entity] build by the <paramref name="factory"/>.
    /// </typeparam>
    /// <param name="factory">
    ///     [Entity] factory function.
    /// </param>
    /// <returns>
    ///     The generated [Entity] object.
    /// </returns>
    public async Task<TEntity2> RunEntityFactory<TEntity2>(Func<string, Task<TEntity2>> factory)
        where TEntity2 : class, IEntity {

        return await factory(_randomUtils.String(50));
    }

    /// <summary>
    ///    Retrieves the database instance for the given <paramref name="databaseType"/> based on the subscribed DatabaseFactories.
    /// </summary>
    /// <param name="databaseType">
    ///     <see cref="Type"/> of the database requested.
    /// </param>
    /// <returns>
    ///     The matched <see cref="Type"/> database context instance.
    /// </returns>
    /// <exception cref="Exception">
    ///     Thrown when the requested database <see cref="Type"/> isn't found in the subcribed database factories.
    /// </exception>
    DbContext GetDatabase(Type databaseType) {
        return !_dbFactories.TryGetValue(databaseType, out DatabaseFactory? factory)
            ? throw new Exception($"No factory subscribed for [({databaseType.Name})]")
            : factory();
    }

    /// <summary>
    ///     Retrieves the stored <typeparamref name="TEntity2"/> instances that match the given <paramref name="entities"/>.
    /// </summary>
    /// <typeparam name="TEntity2">
    ///     Type of the <see cref="IEntity"/> to retrieve.
    /// </typeparam>
    /// <param name="entities">
    ///     Collection of <see cref="IEntity"/> instances to look up.
    /// </param>
    /// <returns>
    ///     A list of <typeparamref name="TEntity2"/> instances whose <see cref="IEntity.Id"/> is contained in <paramref name="entities"/>.
    ///     Only the IDs that exist in the database are included.
    /// </returns>
    public async Task<List<TEntity2>> Get<TEntity2>(TEntity2[] entities)
        where TEntity2 : class, IEntity, new() {

        using DbContext database = GetDatabase(new TEntity2().Database);

        object[] ids = [.. entities.Select(entity => entity.Id)];
        List<TEntity2> found = await database.Set<TEntity2>()
            .Where(entity => ids.Contains(entity.Id))
            .ToListAsync();

        return found;
    }
}
