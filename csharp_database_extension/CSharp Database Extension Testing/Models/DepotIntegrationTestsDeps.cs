using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Database_Extension_Testing.Abstractions.Bases;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

namespace CSharp_Database_Extension_Testing.Models;

/// <summary>
///     Represents the dependencies needed for <see cref="DepotIntegrationTestsBase{TEntity, TDepot, TDatabase}"/> internal operations.
/// </summary>
public struct DepotIntegrationTestsDeps {

    /// <summary>
    ///     Entity utilities.
    /// </summary>
    public IEntityUtils EntityUtils { get; set; }

    /// <summary>
    ///     Randomization utilities.
    /// </summary>
    public IRandomUtils RandomUtils { get; set; }

    /// <summary>
    ///     Database dependencies.
    /// </summary>
    public DatabaseDeps DatabaseDeps { get; set; }
}
