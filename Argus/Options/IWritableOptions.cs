using System;

namespace Argus.Options;

public interface IWritableOptions : IOptions
{
    void Save(Action<ApplicationOptions> changeOptions);
    void Reset();
}
