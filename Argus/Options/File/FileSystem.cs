using System.Collections.Generic;
using System.Threading.Tasks;

namespace Argus.Options.File;

public class FileSystem : IFileSystem
{
    public async Task<string> ReadFileAsync(string path)
    {
        return await System.IO.File.ReadAllTextAsync(path);
    }

    public async Task WriteFileAsync(string path, string contents)
    {
        await System.IO.File.WriteAllTextAsync(path, contents);
    }

    public IAsyncEnumerable<string> ReadLinesAsync(string path)
    {
        return System.IO.File.ReadLinesAsync(path);
    }

    public async Task<string[]> ReadAllLinesAsync(string path)
    {
        return await System.IO.File.ReadAllLinesAsync(path);
    }

    public async Task WriteAllLinesAsync(string path, IEnumerable<string> contents)
    {
        await System.IO.File.WriteAllLinesAsync(path, contents);
    }

    public void CreateDirectory(string path)
    {
        System.IO.Directory.CreateDirectory(path);
    }

    public bool Exists(string path)
    {
        return System.IO.File.Exists(path);
    }
}
