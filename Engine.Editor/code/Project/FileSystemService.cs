using System.IO;

namespace Engine.Editor;

public class FileSystemService
{
    public string RootPath { get; }
    public string CurrentPath { get; set; }

    public FileSystemService(string rootPath)
    {
        RootPath = Path.GetFullPath(rootPath);
        CurrentPath = RootPath;
    }

    public string[] GetDirectories(string path) =>
        Directory.GetDirectories(path).Where(d => !Path.GetFileName(d).StartsWith(".") && Path.GetFileName(d) != "bin" && Path.GetFileName(d) != "obj").OrderBy(d => d).ToArray();

    public string[] GetFiles(string path) => Directory.GetFiles(path).OrderBy(f => f).ToArray();

    public string[] SearchFiles(string query) =>
        Directory.GetFiles(RootPath, "*.*", SearchOption.AllDirectories).Where(f => Path.GetFileName(f).Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();

    public void Rename(string oldPath, string newName)
    {
        string parent = Path.GetDirectoryName(oldPath)!;
        string newPath = Path.Combine(parent, newName);
        if (Directory.Exists(oldPath)) Directory.Move(oldPath, newPath);
        else File.Move(oldPath, newPath);
    }

    public void Delete(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, true);
        else File.Delete(path);
    }
}
