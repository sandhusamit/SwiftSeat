using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using Xunit;

namespace SwiftSeat.Tests.Integration;

public class DynamoDbLocalTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task DynamoDb_ShouldSupportReadWrite()
    {
        using var client = new AmazonDynamoDBClient(
            new BasicAWSCredentials("local", "local"),
            new AmazonDynamoDBConfig
            {
                ServiceURL = "http://127.0.0.1:8000",
                AuthenticationRegion = "us-east-1"
            }
        );

        string tableName = $"SwiftSeatTest-{Guid.NewGuid():N}";

        // Create a temporary test table
        await client.CreateTableAsync(new CreateTableRequest
        {
            TableName = tableName,

            AttributeDefinitions = new()
            {
                new AttributeDefinition("Id", ScalarAttributeType.S)
            },

            KeySchema = new()
            {
                new KeySchemaElement("Id", KeyType.HASH)
            },

            BillingMode = BillingMode.PAY_PER_REQUEST
        });

        try
        {
            // Write a test item
            await client.PutItemAsync(new PutItemRequest
            {
                TableName = tableName,

                Item = new()
                {
                    ["Id"] = new AttributeValue { S = "1" },
                    ["Name"] = new AttributeValue
                    {
                        S = "SwiftSeat Test"
                    }
                }
            });

            // Retrieve the item
            var result = await client.GetItemAsync(
                new GetItemRequest
                {
                    TableName = tableName,
                    ConsistentRead = true,

                    Key = new()
                    {
                        ["Id"] = new AttributeValue { S = "1" }
                    }
                }
            );

            // Verify the retrieved data
            Assert.Equal(
                "SwiftSeat Test",
                result.Item["Name"].S
            );
        }
        finally
        {
            // Remove the temporary table
            await client.DeleteTableAsync(tableName);
        }
    }
}