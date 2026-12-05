using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using SwiftSeat.API.Mapping;
using SwiftSeat.Contracts.Users;
using SwiftSeat.Data.Entities;
using Xunit;

namespace SwiftSeat.Tests.Unit;

public class MappingTests
{
    private static MapperConfiguration CreateConfiguration()
    {
        return new MapperConfiguration(
            cfg => cfg.AddProfile<DomainMappingProfile>(),
            NullLoggerFactory.Instance);
    }

    [Fact]
    public void MappingConfiguration_IsValid()
    {
        CreateConfiguration().AssertConfigurationIsValid();
    }

    [Fact]
    public void UserMapping_ProducesSafeResponse()
    {
        var mapper = CreateConfiguration().CreateMapper();

        var user = new User
        {
            UserId = 1,
            FullName = "Test User",
            Email = "test@example.com",
            PasswordHash = "TEST_HASH",
            Role = "Customer"
        };

        var result = mapper.Map<UserDto>(user);

        Assert.Equal(user.UserId, result.UserId);
        Assert.Equal(user.FullName, result.FullName);
        Assert.Equal(user.Email, result.Email);
        Assert.Null(typeof(UserDto).GetProperty("PasswordHash"));
    }
}
