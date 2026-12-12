using System.Collections.Generic;
using System.Threading.Tasks;

namespace Argus.Options.File;

public interface IFileSystem
{
    Task<string> ReadFileAsync(string path);
    Task WriteFileAsync(string path, string contents);
    IAsyncEnumerable<string> ReadLinesAsync(string path);
    Task<string[]> ReadAllLinesAsync(string path);
    Task WriteAllLinesAsync(string path, IEnumerable<string> contents);
    void CreateDirectory(string path);
    bool Exists(string path);
}
