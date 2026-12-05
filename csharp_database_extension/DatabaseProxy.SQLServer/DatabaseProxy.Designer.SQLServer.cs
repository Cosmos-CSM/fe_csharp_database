using CSharp_Database_Extension.Abstractions.Bases;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;

namespace DatabaseProxy.SQLServer;

public class DatabaseProxy_Designer_SQLServer
    : DatabaseDesignerBase<DatabaseProxy> {

    public DatabaseProxy_Designer_SQLServer() {

    }

    public override DatabaseProxy CreateDatabase(string[] args) {


        return new DatabaseProxy(
                new DatabaseOptions<DatabaseProxy> {
                    Signature = "Proxy.SQLS",
                    Provider = DatabaseProviders.SQLServer,
                    Migrations = GetType().Assembly
                },
    new DatabaseUtils()
            );
    }
}
