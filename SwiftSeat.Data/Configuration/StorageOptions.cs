namespace SwiftSeat.Data.Configuration;

public class StorageOptions
{
    public string Provider { get; set; } = "Local";

    public string RootPath { get; set; } = ".local-data";
}