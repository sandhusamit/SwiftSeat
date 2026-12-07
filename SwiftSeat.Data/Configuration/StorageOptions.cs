namespace SwiftSeat.Data.Configuration;

public class StorageOptions
{
    public string Provider { get; set; } = "Local";

    public string BucketName { get; set; } = string.Empty;
    public string Region { get; set; } = "us-east-1";

    public string RootPath { get; set; } = ".local-data";
}
