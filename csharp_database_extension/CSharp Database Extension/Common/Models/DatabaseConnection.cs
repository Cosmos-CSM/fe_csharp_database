using CSharp_Database_Extension.Common.Enums;

namespace CSharp_Database_Extension.Common.Models;

/// <summary>
///     Represents a database server connection options.
/// </summary>
public record DatabaseConnection {

    /// <summary>
    ///     Server host address.
    /// </summary>
    public required string Host { get; init; }

    /// <summary>
    ///     Database name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Database server user.
    /// </summary>
    public required string User { get; init; }

    /// <summary>
    ///     Database server password.
    /// </summary>
    public required string Password { get; init; }

    /// <summary>
    ///     Whether the connection is encrypted.
    /// </summary>
    public bool Encrypt { get; init; } = false;

    /// <summary>
    ///     Whether connection use integrated security (windows).
    /// </summary>
    public bool IntegratedSecurity { get; init; } = false;

    /// <summary>
    ///     Whether connection certificate is trusted.
    /// </summary>
    public bool Trust { get; init; } = false;

    /// <summary>
    ///     Wheter MARS is enabled.
    /// </summary>
    public bool MARS { get; init; } = false;

    /// <summary>
    ///    Database connection formatted string.
    /// </summary>
    /// <param name="provider">
    ///     Provider supported connection string.
    /// </param>
    public string GetConnectionString(DatabaseProviders provider) {

        switch (provider) {
            case DatabaseProviders.SQLServer:
                string connString = $"Server={Host};Database={Name};";

                if (IntegratedSecurity) {
                    connString += $"Integrated Security={IntegratedSecurity};";
                } else {
                    connString += $"User={User};Password={Password};";
                }

                return connString + $"Encrypt={Encrypt};TrustServerCertificate={Trust};MultipleActiveResultSets={MARS};";
            case DatabaseProviders.PostgresSQL:
                string host = Host;
                string port = "";

                // Host value contains port
                if (host.Contains(':') || host.Contains(',')) {
                    string[] hostSegments = host.Split(',', ':');

                    host = hostSegments[0];
                    port = hostSegments[1];
                }

                string psqConnString = $"Host={host};";
                if (!string.IsNullOrWhiteSpace(port)) {
                    psqConnString += $"Port={port};";
                }
                psqConnString += $"Database={Name};";
                if (string.IsNullOrWhiteSpace(User))
                    throw new ArgumentException(nameof(User));
                if (string.IsNullOrWhiteSpace(Password))
                    throw new ArgumentException(nameof(Password));

                psqConnString += $"Username={User};Password={Password};SSL Mode={(Trust == true ? "Require" : "Disable")};Include Error Detail=true;";

                return psqConnString;
        }

        throw new ArgumentOutOfRangeException(nameof(provider));
    }
}
