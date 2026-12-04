using System.Text;
using SwiftSeat.Data.Configuration;
using SwiftSeat.Data.Storage;
using Xunit;

namespace SwiftSeat.Tests.Integration;

public class LocalFileStorageTests
{
    [Fact]
    public async Task FileStorage_ShouldSupportReadWriteDelete()
    {
        // Create an isolated test directory
        string rootPath = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString()
        );

        try
        {
            var storage = new LocalFileStorage(
                new StorageOptions
                {
                    Provider = "Local",
                    RootPath = rootPath
                }
            );

            string key = "test/sample.txt";
            string expected = "SwiftSeat storage test";

            // Write
            using var content = new MemoryStream(
                Encoding.UTF8.GetBytes(expected)
            );

            await storage.SaveAsync(key, content);

            // Verify existence
            Assert.True(await storage.ExistsAsync(key));

            // Read
            using (var result = await storage.ReadAsync(key))
            using (var reader = new StreamReader(result))
            {
                Assert.Equal(expected, await reader.ReadToEndAsync());
            }

            // Delete
            await storage.DeleteAsync(key);

            Assert.False(await storage.ExistsAsync(key));
        }
        finally
        {
            // Clean up test files
            if (Directory.Exists(rootPath))
                Directory.Delete(rootPath, true);
        }
    }
}