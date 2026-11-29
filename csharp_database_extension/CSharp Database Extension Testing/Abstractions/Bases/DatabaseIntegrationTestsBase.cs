using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Abstractions.Interfaces;
using CSharp_Database_Extension_Testing.Models;

using CSharp_Extension.Errors;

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
    : ITestingDatabase
    where TDatabase : DatabaseBase<TDatabase> {

    /// <summary>
    ///     Database utils dependency.
    /// </summary>
    protected readonly IDatabaseUtils _dbUtils;

    /// <summary>
    ///     Database metadata testings configurations.
    /// </summary>
    protected readonly DatabaseTestingMetadata[] _testingMetadata;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="dbUtils">
    ///     Database utils dependency.
    /// </param>
    public DatabaseIntegrationTestsBase(
            IDatabaseUtils dbUtils
        ) {

        _dbUtils = dbUtils;
        _testingMetadata = ComposeMetadata();

        // Validate that providers are unique.
        if (
            _testingMetadata.GroupBy(testingData => testingData.Provider)
            .Any(
                    testingDataGroup => testingDataGroup.Count() > 1
                )
        ) {
            throw new SystemError("Database testing metadata configuration cannot support duplicated providers.");
        }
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
        Assert.All(
                _testingMetadata,
                testingMetadata => {

                    //Setup
                    TDatabase db = CreateDatabase(testingMetadata);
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

    /// <summary>
    ///     Composes database testing metadata configurations to execute thorugh the common testing engine.
    /// </summary>
    /// <returns>
    ///     Database testings to execute.
    /// </returns>
    abstract protected DatabaseTestingMetadata[] ComposeMetadata();

    /// <summary>
    ///     Creates a database instance.
    /// </summary>
    /// <param name="dbTestingData">
    ///     Database testing metadata.
    /// </param>
    /// <returns>
    ///     Database instance.
    /// </returns>
    protected TDatabase CreateDatabase(DatabaseTestingMetadata dbTestingData) {
        return (TDatabase)Activator.CreateInstance(
                typeof(TDatabase),
                new DatabaseOptions<TDatabase> {
                    IsTesting = true,
                    Provider = dbTestingData.Provider,
                    Signature = dbTestingData.Siganture,
                    Migrations = dbTestingData.Migrations,
                },
                _dbUtils
            )!;
    }
}
