using CSharp_Database_Extension.Abstractions.Bases;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;

namespace DatabaseProxy.PostgresSQL;

public class DatabaseProxy_Designer_PostgresSQL
    : DatabaseDesignerBase<DatabaseProxy> {

    public override DatabaseProxy CreateDatabase(string[] args) {
        return new DatabaseProxy(
                new DatabaseOptions<DatabaseProxy> {
                    Signature = "Proxy.PGQL",
                    Provider = DatabaseProviders.PostgresSQL,
                    Migrations = GetType().Assembly
                },
                new DatabaseUtils()
            );
    }
}
