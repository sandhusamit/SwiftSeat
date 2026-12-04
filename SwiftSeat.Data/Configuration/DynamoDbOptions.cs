namespace SwiftSeat.Data.Configuration;

public class DynamoDbOptions
{
    public string Provider { get; set; } = "Local";

    public string ServiceUrl { get; set; } =
        "http://localhost:8000";

    public string Region { get; set; } = "us-east-1";
}