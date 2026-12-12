namespace Argus.Options.File;

public interface IFileSystem
{
    string ReadFile(string path);
    void WriteFile(string path, string contents);
    void CreateDirectory(string path);
    bool Exists(string path);
}
