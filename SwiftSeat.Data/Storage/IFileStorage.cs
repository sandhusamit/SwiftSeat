namespace SwiftSeat.Data.Storage;

public interface IFileStorage
{
    Task SaveAsync(string key, Stream content);

    Task<Stream> ReadAsync(string key);

    Task DeleteAsync(string key);

    Task<bool> ExistsAsync(string key);
}