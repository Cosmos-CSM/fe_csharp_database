using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

using Xunit;

namespace CSharp_Database_Extension_Testing.Abstractions.Bases;

/// <summary>
///     Represents a testing class for a Database context.
/// </summary>
/// <typeparam name="TDatabase">
///     Database context type to be tested.
/// </typeparam>
public abstract class DatabaseIntegrationTestsBase<TDatabase>
    : MultiDatabaseProviderTests<TDatabase>, ITestingDatabase
    where TDatabase : DatabaseBase<TDatabase> {

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="dbUtils">
    ///     Database utils dependency.
    /// </param>
    /// <param name="systemUtils">
    ///     System utils dependency.
    /// </param>
    public DatabaseIntegrationTestsBase(IDatabaseUtils dbUtils, ISystemUtils systemUtils)
        : base(dbUtils, systemUtils) {
    }

    /// <summary>
    ///     Tests the connection health for all configured testing metadatas providers.
    /// </summary>
    /// <expectations>
    ///     - Database engine can connect.
    ///     - Database context has no pending migrations to synchronize.
    ///     - Database context has no pending model changes to migrate.
    /// </expectations>
    [Fact]
    public void Providers_IntegrationHealth() {
        TestOver(
                testingData => {
                    //Setup
                    TDatabase db = CreateDatabase(testingData);
                    DatabaseFacade dbFacade = db.Database;

                    //Act
                    bool canConnect = dbFacade.CanConnect();
                    bool isMigrated = !dbFacade.HasPendingModelChanges();
                    bool isSynchronized = !dbFacade.GetPendingMigrations().Any();

                    //Assert
                    Assert.True(canConnect, "Couldn't stablish database connection");
                    Assert.True(isMigrated, $"Database has pending model changes");
                    Assert.True(isSynchronized, $"Database is not fully synchronized");
                }
            );
    }
}
