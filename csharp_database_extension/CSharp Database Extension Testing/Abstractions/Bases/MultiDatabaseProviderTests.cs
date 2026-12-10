using CSharp_Database_Extension.Abstractions.Interfaces;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Models;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace CSharp_Database_Extension_Testing.Abstractions.Bases;

/// <summary>
///     Represents a dynamic database provider purposes testing class.
/// </summary>
/// <typeparam name="TDatabase">
///     Type of the database handled.
/// </typeparam>
public abstract class MultiDatabaseProviderTests<TDatabase>
    where TDatabase : DbContext, IDatabase {

    /// <summary>
    ///     System utils dependency.
    /// </summary>
    protected readonly ISystemUtils _systemUtils;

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
    /// <param name="systemUtils">
    ///     System utils dependency.
    /// </param>
    /// <exception cref="SystemError">
    ///     Thrown if siganture is invalid.
    /// </exception>
    public MultiDatabaseProviderTests(IDatabaseUtils dbUtils, ISystemUtils systemUtils) {
        _dbUtils = dbUtils;
        _systemUtils = systemUtils;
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
    ///     Runs given <paramref name="testExecution"/> over configured supported testing database provides metadata configurations.
    /// </summary>
    /// <param name="testExecution">
    ///     Test execution.
    /// </param>
    protected virtual void TestOver(Action<DatabaseTestingMetadata> testExecution) {
        Assert.All(
                _testingMetadata,
                testingData => testExecution(testingData)
            );
    }

    /// <summary>
    ///     Runs given <paramref name="testExecution"/> over configured supported testing database provides metadata configurations.
    /// </summary>
    /// <param name="testExecution">
    ///     Test execution.
    /// </param>
    protected virtual async Task TestOver(Func<DatabaseTestingMetadata, Task> testExecution) {
        await Assert.AllAsync(
                _testingMetadata,
                async testingData => await testExecution(testingData)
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
                    Signature = dbTestingData.Signature,
                    Migrations = dbTestingData.Migrations,
                },
                _dbUtils,
                _systemUtils
            )!;
    }
}
