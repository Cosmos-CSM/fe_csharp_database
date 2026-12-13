using CSharp_Database_Extension.Common.Utils.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

namespace CSharp_Database_Extension.Common.Models;

/// <summary>
///     Stores needed dependencies for <see cref="DatabaseBase{TDatabase}"/> internal operations.
/// </summary>
public struct DatabaseDeps {

    /// <summary>
    ///     System utilities.
    /// </summary>
    public ISystemUtils SystemUtils { get; set; }

    /// <summary>
    ///     Database utilities.
    /// </summary>
    public IDatabaseUtils DatabaseUtils { get; set; }

    /// <summary>
    ///     Console utilities.
    /// </summary>
    public IConsoleUtils ConsoleUtils { get; set; }
}
