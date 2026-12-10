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

    public DatabaseProxy_Designer_SQLServer() {

    }

    public override DatabaseProxy CreateDatabase(string[] args) {

        ISystemUtils systemUtils = new SystemUtils();
        IDatabaseUtils dbUtils = new DatabaseUtils(systemUtils);

        return new DatabaseProxy(
                new DatabaseOptions<DatabaseProxy> {
                    Signature = "Proxy.SQLS",
                    Provider = DatabaseProviders.SQLServer,
                    Migrations = GetType().Assembly
                },
                dbUtils,
                systemUtils
            );
    }
}
