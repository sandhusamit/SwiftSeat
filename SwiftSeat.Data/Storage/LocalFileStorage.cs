using SwiftSeat.Data.Configuration;

namespace SwiftSeat.Data.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(StorageOptions options)
    {
        _rootPath = Path.GetFullPath(options.RootPath);

        Directory.CreateDirectory(_rootPath);
    }

    private string ResolvePath(string key)
    {
        // Prevent access outside the storage directory.
        string fullPath = Path.GetFullPath(
            Path.Combine(_rootPath, key)
        );

        string relativePath = Path.GetRelativePath(
            _rootPath, fullPath
        );

        if (relativePath == "." ||
            relativePath == ".." ||
            relativePath.StartsWith(
                ".." + Path.DirectorySeparatorChar) ||
            Path.IsPathRooted(relativePath))
        {
            throw new ArgumentException("Invalid storage key.");
        }

        return fullPath;
    }

    public async Task SaveAsync(string key, Stream content)
    {
        string path = ResolvePath(key);

        Directory.CreateDirectory(
            Path.GetDirectoryName(path)!
        );

        await using var file = File.Create(path);

        await content.CopyToAsync(file);
    }

    public Task<Stream> ReadAsync(string key)
    {
        Stream file = File.OpenRead(ResolvePath(key));

        return Task.FromResult(file);
    }

    public Task DeleteAsync(string key)
    {
        File.Delete(ResolvePath(key));

        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key)
    {
        return Task.FromResult(
            File.Exists(ResolvePath(key))
        );
    }
}