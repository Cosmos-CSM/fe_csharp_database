using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Utils;

using CSharp_Database_Extension_Testing.Abstractions.Bases;
using CSharp_Database_Extension_Testing.Models;

namespace Integration_Tests.Tests;

public class DatabaseBaseTests
    : DatabaseIntegrationTestsBase<DatabaseProxy.DatabaseProxy> {

    public DatabaseBaseTests()
        : base(new DatabaseUtils()) {
    }

    protected override DatabaseTestingMetadata[] ComposeMetadata() {
        return [
                new DatabaseTestingMetadata {
                        Siganture = "Proxy.PGQL",
                        Provider = DatabaseProviders.PostgresSQL,
                    },
                new DatabaseTestingMetadata {
                        Siganture = "Proxy.SQLS",
                        Provider = DatabaseProviders.SQLServer,
                    }
            ];
    }
}
