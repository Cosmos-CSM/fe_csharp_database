using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

namespace CSharp_Database_Extension.Common.Models.Abstractions.Interfaces;

/// <summary>
///     Represents database main dependencies for structural operations.
/// </summary>
public interface IDatabaseBaseDependencies {

    /// <summary>
    ///     Database utilities.
    /// </summary>
    IDatabaseUtils DatabaseUtils { get; set; }

    /// <summary>
    ///     System utilities.
    /// </summary>
    ISystemUtils SystemUtils { get; set; }
}
