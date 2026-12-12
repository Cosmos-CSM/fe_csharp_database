using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;

using CSharp_Database_Extension_Testing.Abstractions.Bases;
using CSharp_Database_Extension_Testing.Models;

using CSharp_Extension.Common.Utils;

namespace Integration_Tests.Tests;

public class DatabaseBaseTests
    : DatabaseIntegrationTestsBase<DatabaseProxy.DatabaseProxy> {

    static readonly SystemUtils _systemUtils = new();

    static readonly DatabaseUtils _databaseUtils = new(_systemUtils);

    public DatabaseBaseTests()
        : base(
                new DatabaseDeps {
                    SystemUtils = _systemUtils,
                    DatabaseUtils = _databaseUtils,
                    ConsoleUtils = new ConsoleUtils(),
                }
            ) {
    }

    protected override DatabaseTestingMetadata[] ComposeMetadata() {
        return [
                new DatabaseTestingMetadata {
                        Signature = "Proxy.PGQL",
                        Provider = DatabaseProviders.PostgresSQL,
                    },
                new DatabaseTestingMetadata {
                        Signature = "Proxy.SQLS",
                        Provider = DatabaseProviders.SQLServer,
                    }
            ];
    }
}
