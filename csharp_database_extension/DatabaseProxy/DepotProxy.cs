using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Database_Extension.Depots.Abstractions.Bases;

using CSharp_Extension.Common.Abstractions.Interfaces;

using DatabaseProxy.Entities;

namespace DatabaseProxy;

public class DepotProxy
    : DepotBase<DatabaseProxy, EntityProxy> {

    public DepotProxy(
            DatabaseProxy Database,
            IEntityUtils entityUtils,
            IDisposer<IEntity>? Disposer
        ) : base(Database, entityUtils, Disposer) {
    }
}
