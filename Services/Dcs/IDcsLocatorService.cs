using System.Collections.Generic;

namespace Services.Dcs;

/// <summary>
/// Service for locating existing DCS installations.
/// </summary>
public interface IDcsLocatorService
{
    /// <summary>
    /// Returns the user's DCS user folders, ordered by which one is most likely to be their primary install.
    /// </summary>
    /// <returns></returns>
    public List<string> FindDcsUserFolders();
}
