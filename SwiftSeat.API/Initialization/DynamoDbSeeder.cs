using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.EntityFrameworkCore;
using SwiftSeat.Data.Persistence;

namespace SwiftSeat.API.Initialization;

public static class DynamoDbSeeder
{
    private static AttributeValue N(long value) =>
        new() { N = value.ToString(
            System.Globalization.CultureInfo.InvariantCulture) };

    private static AttributeValue S(string value) =>
        new() { S = value };

    private static async Task EnsureTableAsync(
        IAmazonDynamoDB db,
        string table,
        string partitionKey,
        string sortKey,
        ScalarAttributeType sortType)
    {
        try
        {
            await db.DescribeTableAsync(table);
        }
        catch (ResourceNotFoundException)
        {
            await db.CreateTableAsync(new CreateTableRequest
            {
                TableName = table,
                BillingMode = BillingMode.PAY_PER_REQUEST,
                AttributeDefinitions = new()
                {
                    new AttributeDefinition(
                        partitionKey, ScalarAttributeType.N),
                    new AttributeDefinition(sortKey, sortType)
                },
                KeySchema = new()
                {
                    new KeySchemaElement(partitionKey, KeyType.HASH),
                    new KeySchemaElement(sortKey, KeyType.RANGE)
                }
            });
        }

        for (int attempt = 0; attempt < 60; attempt++)
        {
            var result = await db.DescribeTableAsync(table);

            if (result.Table.TableStatus == TableStatus.ACTIVE)
                return;

            await Task.Delay(1000);
        }

        throw new TimeoutException($"Table {table} is not ready.");
    }

    private static async Task PutIfMissingAsync(
        IAmazonDynamoDB db,
        string table,
        string partitionKey,
        Dictionary<string, AttributeValue> item)
    {
        try
        {
            await db.PutItemAsync(new PutItemRequest
            {
                TableName = table,
                Item = item,
                ConditionExpression = "attribute_not_exists(#pk)",
                ExpressionAttributeNames = new()
                {
                    ["#pk"] = partitionKey
                }
            });
        }
        catch (ConditionalCheckFailedException)
        {
            // Existing records are preserved.
        }
    }

    public static async Task SeedAsync(
        IAmazonDynamoDB dynamo,
        SwiftSeatDbContext db, bool manageTables = true)
    {
        // AWS tables and TTL are provisioned and verified by the deployment operator.
        if (manageTables)
        {
            await EnsureTableAsync(dynamo, "SeatInventory",
                "EventId", "EventSeatId", ScalarAttributeType.N);

            await EnsureTableAsync(dynamo, "SeatHolds",
                "EventId", "EventSeatId", ScalarAttributeType.N);

            await EnsureTableAsync(dynamo, "ActivityLogs",
                "UserId", "ActivityKey", ScalarAttributeType.S);

            var ttl = await dynamo.DescribeTimeToLiveAsync(
                new DescribeTimeToLiveRequest
                {
                    TableName = "SeatHolds"
                });

            if (ttl.TimeToLiveDescription.TimeToLiveStatus ==
                TimeToLiveStatus.DISABLED)
            {
                await dynamo.UpdateTimeToLiveAsync(
                    new UpdateTimeToLiveRequest
                    {
                        TableName = "SeatHolds",
                        TimeToLiveSpecification =
                            new TimeToLiveSpecification
                            {
                                AttributeName = "ExpiresAt",
                                Enabled = true
                            }
                    });
            }

        }

        var customer = await db.Users.SingleAsync(
            x => x.Email == "demo04@swiftseat.example");

        var seats = await db.EventSeats
            .Where(x => x.Event.Title.StartsWith("[Demo "))
            .OrderBy(x => x.EventId)
            .ThenBy(x => x.EventSeatId)
            .ToListAsync();

        var expiresAt = DateTimeOffset.UtcNow
            .AddHours(24).ToUnixTimeSeconds();

        foreach (var seat in seats)
        {
            var ticket = await db.Tickets.FirstOrDefaultAsync(
                x => x.EventSeatId == seat.EventSeatId &&
                     x.Status == "Active");

            var inventory = new Dictionary<string, AttributeValue>
            {
                ["EventId"] = N(seat.EventId),
                ["EventSeatId"] = N(seat.EventSeatId),
                ["Status"] = S(ticket == null ? "Available" : "Booked"),
                ["UpdatedAtUtc"] = S(DateTime.UtcNow.ToString("O"))
            };

            if (ticket != null)
                inventory["BookingId"] = N(ticket.BookingId);

            await PutIfMissingAsync(
                dynamo, "SeatInventory", "EventId", inventory);

            if (ticket == null && seat.SeatLabel == "A2")
            {
                await PutIfMissingAsync(
                    dynamo, "SeatHolds", "EventId", new()
                    {
                        ["EventId"] = N(seat.EventId),
                        ["EventSeatId"] = N(seat.EventSeatId),
                        ["HoldId"] = S($"demo-hold-{seat.EventSeatId}"),
                        ["HeldByUserId"] = N(customer.UserId),
                        ["ExpiresAt"] = N(expiresAt)
                    });
            }
        }

        var bookings = await db.Bookings
            .Where(x => x.Event.Title.StartsWith("[Demo "))
            .OrderBy(x => x.BookingId)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            await PutIfMissingAsync(
                dynamo, "ActivityLogs", "UserId", new()
                {
                    ["UserId"] = N(booking.UserId),
                    ["ActivityKey"] = S(
                        $"{booking.CreatedAtUtc:O}#DEMO#{booking.BookingId}"),
                    ["Action"] = S("BookingConfirmed"),
                    ["EntityId"] = S(booking.BookingId.ToString()),
                    ["CreatedAtUtc"] = S(
                        booking.CreatedAtUtc.ToString("O")),
                    ["Details"] = S("Development seed booking")
                });
        }

        foreach (var table in new[]
            { "SeatInventory", "SeatHolds", "ActivityLogs" })
        {
            var result = await dynamo.ScanAsync(new ScanRequest
            {
                TableName = table,
                Select = Select.COUNT,
                ConsistentRead = true
            });

            Console.WriteLine($"{table}: {result.Count} items");
        }

        Console.WriteLine("DynamoDB initialization complete.");
    }
}
