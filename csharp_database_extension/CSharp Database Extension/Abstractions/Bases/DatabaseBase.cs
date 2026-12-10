using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using CSharp_Database_Extension.Abstractions.Interfaces;
using CSharp_Database_Extension.Common;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Errors;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Database_Extension.Entities.Validation.Models;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CSharp_Database_Extension;

/// <inheritdoc cref="IDatabase{TDatabase}"/>
public abstract partial class DatabaseBase<TDatabase>
    : DbContext, IDatabase<TDatabase>
    where TDatabase : DbContext, IDatabase {

    /// <summary>
    ///     System utils dependency.
    /// </summary>
    readonly ISystemUtils _systemUtils;

    /// <summary>
    ///     Database utils dependency.
    /// </summary>
    readonly IDatabaseUtils _databaseUtils;


    /// <inheritdoc/>
    public DatabaseOptions<TDatabase> DatabaseOptions { get; init; }

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="databaseOptions">
    ///     EF Database context DatabaseOptions.
    /// </param>
    /// <param name="databaseUtils">
    ///     Database utils dependency.
    /// </param>
    /// <param name="systemUtils">
    ///     System utils dependency.
    /// </param>
    public DatabaseBase(DatabaseOptions<TDatabase> databaseOptions, IDatabaseUtils databaseUtils, ISystemUtils systemUtils)
        : base(databaseOptions.DbContextOptions ?? new()) {
        if (string.IsNullOrWhiteSpace(databaseOptions.Signature))
            throw new SystemError(
                    Constants.ErrorMessages.DbSignatureMantadory,
                    data: new Dictionary<string, object?> {
                        { nameof(Type), GetType().Name }
                    }
                );

        _systemUtils = systemUtils;
        _databaseUtils = databaseUtils;

        DatabaseOptions = databaseOptions;
        CompleteOptions();
    }

    /// <inheritdoc/>
    public bool Validate(bool strict = true) {
        bool logsOn = DatabaseOptions.EnableLogging;

        if (logsOn) {
            ConsoleUtils.Announce(
                    $"Setting up ORM",
                    new() {
                        { "Database", GetType()?.Namespace ?? "---" },
                        { "Base", nameof(DatabaseBase<>) }
                    }
                );
        }

        if (Database.CanConnect()) {
            if (logsOn)
                ConsoleUtils.Success($"[{GetType().FullName}] ORM Set");

            IEnumerable<string> pendingMigrations = Database.GetPendingMigrations();
            if (pendingMigrations.Any()) {

                if (strict)
                    throw new Exception($"ORM ({GetType().FullName}) has pending migrations ({pendingMigrations.Count()})");

                return false;
            }
            return ValidateEntityModels(strict);
        }

        try {
            Database.OpenConnection();
            return true;
        } catch (Exception ex) {

            if (strict)
                throw new Exception($"Invalid connection with Database ({GetType().FullName}) | {ex.InnerException?.Message}");

            return false;
        }
    }

    /// <summary>
    ///     Gets database entity models.
    /// </summary>
    /// <returns>
    ///     Database entity instances as models.
    /// </returns>
    protected EntityBase[] GetEntityModels() {
        Type dbType = GetType();

        List<EntityBase> entityModels = [];
        IEnumerable<PropertyInfo> dbSets = dbType
           .GetProperties()
           .Where(
               (propInfo) => {
                   Type propType = propInfo.PropertyType;

                   return propType.IsGenericType && propType.GetGenericTypeDefinition() == typeof(DbSet<>);
               }
           );

        foreach (PropertyInfo dbSet in dbSets) {
            Type generic = dbSet.PropertyType.GetGenericArguments()[0]
                ?? throw new DatabaseError(
                        DatabaseErrorEvents.WRONG_DBSET_ENTITY,
                        new Dictionary<string, object?> {
                                { "DbSet", dbSet.Name }
                            }
                    );

            if (!generic.IsInterface) {
                EntityBase instance = (EntityBase)Activator.CreateInstance(generic)!;
                entityModels.Add(instance);
                continue;
            }
        }

        return [.. entityModels];
    }

    /// <inheritdoc/>
    [SuppressMessage("Usage", "EF1001:Internal EF Core API usage.", Justification = "We use it as a contract bwtween each provider builder")]
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
        string connectionString = DatabaseOptions.ConnectionOptions!.GetConnectionString(DatabaseOptions.Provider);
        Assembly? migrationsAsm = DatabaseOptions.Migrations;

        if (DatabaseOptions.IsTesting) {
            optionsBuilder
                .EnableSensitiveDataLogging()
                .LogTo(
                    (string query) => {
                        if (!query.Contains("20101"))
                            return;

                        string logDir = Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                                DatabaseOptions.Signature
                            );
                        Directory.CreateDirectory(logDir);
                        string logFilePath = Path.Combine(
                                logDir,
                                $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss.fff}.log"
                            );

                        using FileStream fileStream = new(logFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                        using StreamWriter writerStream = new(fileStream);

                        writerStream.WriteLine(
                                $"{query}"
                            );
                    }
                );
        }

        switch (DatabaseOptions.Provider) {
            case DatabaseProviders.SQLServer:
                optionsBuilder.UseSqlServer(
                        connectionString,
                        builder => {
                            ResolveMigrationsAssembly(builder, migrationsAsm, DatabaseProviders.SQLServer);
                        }
                    );
                break;
            case DatabaseProviders.PostgresSQL:
                optionsBuilder.UseNpgsql(
                        connectionString,
                        builder => {
                            ResolveMigrationsAssembly(builder, migrationsAsm, DatabaseProviders.PostgresSQL);
                        }
                    );
                break;
        }

        // We catch when the execution context is an Entity Framework design runtime.
        if (AppDomain.CurrentDomain.FriendlyName.Contains("ef")) {

            //TODO: Replace when constants get created. REF: https://github.com/Cosmos-CSM/fe_csharp/issues/25
            string envValue = _systemUtils.GetVar("ASPNETCORE_ENVIRONMENT") ?? _systemUtils.GetVar("DOTNET_ENVIRONMENT") ?? "---";
            if (DatabaseOptions.EnableLogging) {
                ConsoleUtils.Warning(
                        $"Running EF Design Time Execution",
                        new Dictionary<string, object?> {
                            { "Environment", envValue },
                            { "Connection", connectionString },
                        }
                    );
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder mBuilder) {

        DesignDatabase(mBuilder);

        IEnumerable<IMutableEntityType> entityTypes = mBuilder.Model.GetEntityTypes();
        foreach (IMutableEntityType entityType in entityTypes) {

            IEnumerable<IMutableForeignKey> foreignKeys = [.. entityType.GetForeignKeys()];
            foreach (IMutableForeignKey foreignKey in foreignKeys) {

                if (foreignKey.DependentToPrincipal is null) {
                    continue;
                }

                mBuilder.Entity(entityType.ClrType).Ignore(foreignKey.DependentToPrincipal.Name);
            }
        }

        EntityBase[] entityModels = GetEntityModels();

        foreach (EntityBase entity in entityModels) {
            Type entityModelType = entity.GetType();
            mBuilder.Entity(
                entityModelType,
                (etBuilder) => {
                    DesignEntityModelInterfaces(etBuilder, entity);
                    DesignEntity(entity, etBuilder);

                    entity.DesignEntity(etBuilder);
                }
            );
        }

        base.OnModelCreating(mBuilder);
    }

    /// <summary>
    ///     Designs the database entity models type, in order to be translated to database provider language.
    /// </summary>
    /// <param name="entity">
    ///     Entity Model to be designed.
    /// </param>
    /// <param name="mBuilder">
    ///     Global database entity model builder.
    /// </param>
    protected virtual void DesignEntity(EntityBase entity, EntityTypeBuilder mBuilder) { }

    /// <summary>
    ///     Designs the current <paramref name="mBuilder"/> instance for the database, overriding the current behavior.
    /// </summary>
    /// <param name="mBuilder">
    ///     Global database model builder instance.
    /// </param>
    protected virtual void DesignDatabase(ModelBuilder mBuilder) { }

    /// <summary>
    ///     Resolves the migrations assembly reference to use for the database instance.
    /// </summary>
    /// <param name="optionsBuilder">
    ///     Engine options builder.
    /// </param>
    /// <param name="assembly">
    ///     Assembly reference.
    /// </param>
    /// <param name="provider">
    ///     Provider to calculate fallback when no assembly given.
    /// </param>
    /// <typeparam name="TBuilder">
    ///     Type of the engine options builder by provider.
    /// </typeparam>
    /// <typeparam name="TExtension">
    ///     Type of the engine options builder extension by provider.
    /// </typeparam>
    void ResolveMigrationsAssembly<TBuilder, TExtension>(RelationalDbContextOptionsBuilder<TBuilder, TExtension> optionsBuilder, Assembly? assembly, DatabaseProviders provider)
        where TBuilder : RelationalDbContextOptionsBuilder<TBuilder, TExtension>
        where TExtension : RelationalOptionsExtension, new() {

        if (assembly != null) {
            optionsBuilder.MigrationsAssembly(assembly);
            return;
        }

        Type dbType = GetType();
        string fallbackAsmName = $"{dbType.Name}.{provider}";
        Assembly fallbackAsm;

        // Determinating if the fallback asm is enabled for usage at appplication asms.
        try {
            fallbackAsm = Assembly.Load(
                    new AssemblyName(fallbackAsmName)
                );
        } catch (Exception x) {
            throw new SystemError(
                    $"Fallback database migrations assembly not located.",
                    x,
                    data: new Dictionary<string, object?> {
                        { nameof(fallbackAsmName), fallbackAsmName }
                    }
                );
        }

        optionsBuilder.MigrationsAssembly(fallbackAsm);
    }

    /// <summary>
    ///     Validate database entity models.
    /// </summary>
    /// <param name="strict">
    ///     Whether the engines should be stopped on invalid entities.
    /// </param>
    bool ValidateEntityModels(bool strict = true) {

        bool logsOn = DatabaseOptions.EnableLogging;
        EntityBase[] defs = GetEntityModels();

        if (logsOn) {
            ConsoleUtils.Announce(
                $"[{GetType().Name}] Validatig Entity Models...",
                new() {
                    { "Count", defs.Length }
                }
            );
        }

        EntityEvaluationFailure[] evResults = [];
        foreach (EntityBase entity in defs) {
            EntityEvaluationFailure[] modelFailures = entity.EvaluateModel();
            if (modelFailures.Length > 0 && logsOn) {
                ConsoleUtils.Warning(
                    "Wrong [Entity Model] definition",
                    new() {
                        { "Entity Model", entity.GetType().Name },
                        { "Result", modelFailures },
                    }
                );
            }

            evResults = [.. evResults, .. modelFailures];
        }

        if (evResults.Length > 0) {
            if (strict)
                throw new Exception("Database [Entity Models] validation failed");

            return false;
        }

        if (logsOn)
            ConsoleUtils.Success($"[{GetType().Name}] Set validation succeeded");

        return true;
    }

    /// <summary>
    ///     Completes missing <see cref="DatabaseOptions"/> values that are auto-loaded
    ///     by system properties or values calculated at runtime.
    /// </summary>
    /// <remarks>
    ///     Important process, is required to be called in each constructor of this class.
    /// </remarks>
    void CompleteOptions() {
        DatabaseOptions.ConnectionOptions ??= _databaseUtils.GetConnection(DatabaseOptions);
    }

    /// <summary>
    ///     Design business interfacing for business entities with their defined properties and behavior.
    /// </summary>
    /// <param name="etBuilder">
    ///     Entity model builder.
    /// </param>
    /// <param name="entity">
    ///     Entity instance modeled.
    /// </param>
    void DesignEntityModelInterfaces(EntityTypeBuilder etBuilder, EntityBase entity) {
        etBuilder.HasKey(nameof(IEntity.Id));
        etBuilder.Property<long>(nameof(IEntity.Id))
            .IsRequired();

        PropertyInfo nameProperty = entity.GetProperty(nameof(IEntity.Name));
        PropertyInfo descriptionProperty = entity.GetProperty(nameof(IEntity.Description));

        etBuilder
            .HasIndex(nameProperty.Name)
            .IsUnique();
        etBuilder
            .Property(nameProperty.Name)
            .HasMaxLength(200)
            .IsRequired();

        etBuilder
            .Property(descriptionProperty.Name);

        // Configuring dynamically [Timestamp] for each provider configuration.
        switch (DatabaseOptions.Provider) {
            case DatabaseProviders.SQLServer:
                etBuilder.Property(nameof(IEntity.Timestamp))
                    .HasColumnType("datetime2(7)")
                    .HasDefaultValueSql("GETUTCDATE()")
                    .IsRowVersion();
                break;
            case DatabaseProviders.PostgresSQL:
                etBuilder.Property(nameof(IEntity.Timestamp))
                   .HasColumnType("timestamp with time zone")
                   .HasDefaultValueSql("CURRENT_TIMESTAMP")
                   .IsRowVersion();
                break;
        }
    }
}

/// <inheritdoc cref="EntityBase{TStatus, TUser}"/>
public abstract partial class EntityBase {

    /// <summary>
    ///     Describe to the Entity Framework manager how to handle the [Entity] object, its proeprties and relations, instructing
    ///     the <see cref="EntityTypeBuilder"/> how to handle them.
    /// </summary>
    /// <param name="etBuilder">
    ///     Proxy object to configure Entity Model to Entity Framework Core.
    /// </param>
    /// <remarks>
    ///     Don't describe <see cref="IEntity"/> properties they are being auto-described by the [CSM] engine, <see cref="IEntity.Id"/>, <see cref="IEntity.Timestamp"/> and <see cref="IEntity.Name"/>.
    /// </remarks>
    protected internal virtual void DesignEntity(EntityTypeBuilder etBuilder) { }
}
