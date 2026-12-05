namespace CSharp_Database_Extension.Common;

/// <summary>
///     Provides constants definitions.
/// </summary>
public struct Constants {

    /// <summary>
    ///     Stores environment variables names.
    /// </summary>
    public struct EnvironmentVariables {

        /// <summary>
        ///     Environment variable name for a database connection file location.
        /// </summary>
        /// <remarks>
        ///     Tokens:
        ///     <list type="bullet">
        ///         <item>
        ///             <b> {0} </b>: Database Signature
        ///         </item>
        ///     </list>
        /// </remarks>
        public const string DbConnection = "{0}.Connection";

        /// <summary>
        ///     Environment variable name for a database testing connection file location.
        /// </summary>
        /// <remarks>
        ///     Tokens:
        ///     <list type="bullet">
        ///         <item>
        ///             <b> {0} </b>: Database Signature
        ///         </item>
        ///         <item>
        ///             <b> {1} </b>: Database Provider
        ///         </item>
        ///     </list>
        /// </remarks>
        public const string DbTestingConnection = $"{DbConnection}.Testing";
    }

    /// <summary>
    ///     Stores developer scoped error messages, thrown by system runtime errors (always english). 
    /// </summary>
    public struct ErrorMessages {

        /// <summary>
        ///     Error message thrown wheen a database instance is meant to be created with no siganture.
        /// </summary>
        public const string DbSignatureMantadory = "Database signature is mandatory, cannot be null nor empty";

        /// <summary>
        ///     Error message thrown when relations are tried to be createed through main Entity instance members, when the Entity itself
        ///     is being created
        /// </summary>
        public const string EntityRelationsCreationNotSupported = "Entity relations can't be created at Entity creation";

        /// <summary>
        ///     Error message thrown when an entity that does not belong to <see cref="IEntity"/> neither <see cref="ICollection{IEntity}"/> is found, 
        ///     meaning Engine doesn't have ownership.
        /// </summary>
        public const string EntityUnhandled = "Entity out of engine, it is not IEntity neither ICollection<IEntity>";

        /// <summary>
        ///     Error message thrown when database scoped connection file was correctly calcualted but for some reason, framework
        ///     file system couldn´t trace it.
        /// </summary>
        public const string DbScopedConnectionSchrodinger = "Database scoped connection calculated but deallocated.";

        /// <summary>
        ///     Error message thrown when database scoped connection file was not found in app assemblies encapsulation.
        /// </summary>
        public const string DbScopedConnectionUncapsulated = "Database scoped connection not encapsulated in assemblies";

        /// <summary>
        ///     Error message thrown when database testing connection file location environment variable was not found.
        /// </summary>
        public const string TestingConnectionEnvVarNotFound = "Database testing connection environment vairable not found";

        /// <summary>
        ///     Error message thrown when the database testing connection file content has a wrong format for interpretation.
        /// </summary>
        public const string TestingConnectionFileWrongFormat = "Database testing connection file has a wrong format";
    }

    /// <summary>
    ///     Stores file names.
    /// </summary>
    public struct FileNames {

        /// <summary>
        ///     File name for a database environment scoped connection, used when connection files
        ///     are organized by scoped environments (Lab, QA, Prod, etc.).
        /// </summary>
        /// <remarks>
        ///     <list type="bullet">
        ///         <item> 
        ///             <b> {0} </b>: Database signature 
        ///         </item>
        ///         <item>
        ///             <b> {1} </b>: Environment scope
        ///         </item>
        ///     </list>
        /// </remarks>
        public const string DbScopedConnection = "{0}.{1}.Connection.json";
    }
}
