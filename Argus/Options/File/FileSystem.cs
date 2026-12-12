namespace Argus.Options.File;

public class FileSystem : IFileSystem
{
    public string ReadFile(string path)
    {
        return System.IO.File.ReadAllText(path);
    }

    public void WriteFile(string path, string contents)
    {
        System.IO.File.WriteAllText(path, contents);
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
