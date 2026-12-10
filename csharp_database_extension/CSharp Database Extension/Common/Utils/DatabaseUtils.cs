using System.Text.Json;

using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Models.Abstractions.Interfaces;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using Microsoft.EntityFrameworkCore;

namespace CSharp_Database_Extension.Common.Utils;

/// <inheritdoc cref="IDatabaseUtils"/>
public class DatabaseUtils
    : IDatabaseUtils {

    /// <summary>
    ///     System utils dependency.
    /// </summary>
    readonly ISystemUtils _systemUtils;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="systemUtils">
    ///     System utils dependency.
    /// </param>
    public DatabaseUtils(ISystemUtils systemUtils) {
        _systemUtils = systemUtils;
    }

    /// <inheritdoc/>
    public DatabaseConnection GetConnection(IDatabaseMetadata dbMetadata) {
        string dbSignature = dbMetadata.Signature;

        if (dbMetadata.IsTesting)
            return GetTestingConnection(dbMetadata);

        string envVarName = string.Format(Constants.EnvironmentVariables.DbConnection, dbSignature);
        EnvironmentVariableTarget[] envTargetSequence = [
                EnvironmentVariableTarget.Machine,
                EnvironmentVariableTarget.User,
                EnvironmentVariableTarget.Process,
            ];

        string filePath = "";
        string? envVarValue = null;
        EnvironmentVariableTarget? usedEnvTarget = null;
        foreach (EnvironmentVariableTarget envTargetSeq in envTargetSequence) {
            if (!string.IsNullOrWhiteSpace(filePath))
                break;

            envVarValue = _systemUtils.GetVar(envVarName, envTargetSeq);
            if (!string.IsNullOrWhiteSpace(envVarValue)) {
                filePath = envVarValue;
                usedEnvTarget = envTargetSeq;
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(filePath)) {
            string appDir = AppContext.BaseDirectory;
            string envPrefix = _systemUtils.GetEnv().ToString();

            string fileName = string.Format(Constants.FileNames.DbScopedConnection, dbSignature, envPrefix);
            string[] appDirFiles = Directory.GetFiles(appDir);
            string? appDirConnFile = appDirFiles.FirstOrDefault(file => file.Contains(fileName))
                ?? throw new SystemError(
                        Constants.ErrorMessages.DbScopedConnectionUncapsulated,
                        new FileNotFoundException(null, fileName),
                        data: new Dictionary<string, object?> {
                            { nameof(envVarName), envVarName },
                            { nameof(envVarValue), envVarValue },
                            { nameof(usedEnvTarget), usedEnvTarget },
                            { nameof(AppContext.BaseDirectory), AppContext.BaseDirectory },
                            { nameof(dbSignature), dbSignature },
                            { nameof(fileName), fileName },
                        }
                    );

            filePath = appDirConnFile;
        }

        if (string.IsNullOrWhiteSpace(filePath)) {
            throw new SystemError(
                    Constants.ErrorMessages.DbScopedConnectionSchrodinger,
                    new ArgumentNullException(filePath),
                    data: new Dictionary<string, object?> {
                        { nameof(filePath), filePath },
                        { nameof(envVarName), envVarName },
                        { nameof(dbSignature), dbSignature },
                        { nameof(envVarValue), envVarValue },
                        { nameof(usedEnvTarget), usedEnvTarget },
                        { nameof(AppContext.BaseDirectory), AppContext.BaseDirectory },
                    }
                );
        }

        using FileStream pfs = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        DatabaseConnection? m = JsonSerializer.Deserialize<DatabaseConnection>(pfs);
        pfs.Dispose();

        return m is null ? throw new Exception() : m;
    }

    /// <inheritdoc/>
    public DatabaseConnection GetTestingConnection(IDatabaseMetadata dbMetadata) {
        string dbSignature = dbMetadata.Signature;
        string envVarName = string.Format(Constants.EnvironmentVariables.DbTestingConnection, dbSignature);

        string connPath = _systemUtils.GetVar(envVarName, out string? targetVarHost)
            ?? throw new SystemError(
                Constants.ErrorMessages.TestingConnectionEnvVarNotFound,
                data: new Dictionary<string, object?> {
                    { nameof(dbSignature), dbSignature },
                    { nameof(envVarName), envVarName }
                }
            );

        using FileStream fileReader = new(connPath, FileMode.Open, FileAccess.Read);

        DatabaseConnection dbConnection = JsonSerializer.Deserialize<DatabaseConnection>(fileReader)
            ?? throw new SystemError(
                    Constants.ErrorMessages.TestingConnectionFileWrongFormat,
                    data: new Dictionary<string, object?> {
                        { nameof(connPath), connPath },
                        { nameof(targetVarHost), targetVarHost },
                    }
                );

        return dbConnection;
    }

    /// <inheritdoc/>
    public IQueryable<IEntity> GetDbSet(DbContext database, Type entityType) {
        object objectDbSet = typeof(DbContext)
            .GetMethods()
            .FirstOrDefault(
                m => m.Name == nameof(DbContext.Set) && m.IsGenericMethod && m.GetGenericArguments().Length == 1
            )
            ?.MakeGenericMethod(entityType)
            .Invoke(database, null)
            ?? throw new($"DbContext({database.GetType().Name}) doesn´t have the neccesary DbSet({entityType.Name}) method", null); // TODO: Please revisit this, a ticket got opened for CSharp.Extension, see: https://github.com/Cosmos-CSM/fe_csharp/issues/24

        return (IQueryable<IEntity>)objectDbSet;
    }
}
