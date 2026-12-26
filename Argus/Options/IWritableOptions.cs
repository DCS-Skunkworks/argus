using System;
using System.Threading.Tasks;

namespace Argus.Options;

public interface IWritableOptions : IOptions
{
    Task Save(Action<ApplicationOptions> changeOptions);
    Task<bool> Reset();
}
