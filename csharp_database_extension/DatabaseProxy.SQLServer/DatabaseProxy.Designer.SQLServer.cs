using CSharp_Database_Extension.Abstractions.Bases;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

namespace DatabaseProxy.SQLServer;

public class DatabaseProxy_Designer_SQLServer
    : DatabaseDesignerBase<DatabaseProxy> {

    public DatabaseProxy_Designer_SQLServer()
        : base(
                new ConsoleUtils()
            ) {

    }

    public override DatabaseProxy CreateDatabase(string[] args) {

        ISystemUtils systemUtils = new SystemUtils();
        IDatabaseUtils dbUtils = new DatabaseUtils(systemUtils);

        DatabaseDeps dbDeps = new() {
            DatabaseUtils = dbUtils,
            SystemUtils = systemUtils,
            ConsoleUtils = _consoleUtils,
        };

        return new DatabaseProxy(
                new DatabaseOptions<DatabaseProxy> {
                    Signature = "Proxy.SQLS",
                    Provider = DatabaseProviders.SQLServer,
                    Migrations = GetType().Assembly
                },
                dbDeps
            );
    }
}
