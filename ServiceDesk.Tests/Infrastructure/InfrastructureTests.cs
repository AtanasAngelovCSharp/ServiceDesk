using ServiceDesk.Data.Models.Enums;
using ServiceDesk.Infrastructure.Extensions;
using ServiceDesk.Infrastructure.Identity;
using Xunit;

namespace ServiceDesk.Tests.Infrastructure;

public class InfrastructureTests
{
    [Theory]
    [InlineData(RequestStatus.New, "Нова")]
    [InlineData(RequestStatus.WaitingForParts, "Чака части")]
    [InlineData(DeviceType.Laptop, "Лаптоп")]
    public void GetDisplayName_ReturnsTheBulgarianName(Enum value, string expected)
    {
        Assert.Equal(expected, value.GetDisplayName());
    }

    [Fact]
    public void BulgarianIdentityErrorDescriber_ReturnsBulgarianMessages()
    {
        var describer = new BulgarianIdentityErrorDescriber();

        Assert.Equal("Паролата трябва да е поне 6 символа.", describer.PasswordTooShort(6).Description);
        Assert.Equal("Вече има профил с имейл „maria@test.bg“.", describer.DuplicateEmail("maria@test.bg").Description);
        Assert.Equal(nameof(describer.PasswordRequiresDigit), describer.PasswordRequiresDigit().Code);

        var errors = new[]
        {
            describer.DefaultError(), describer.ConcurrencyFailure(), describer.PasswordMismatch(),
            describer.InvalidToken(), describer.InvalidUserName("x"), describer.InvalidEmail("x"),
            describer.DuplicateUserName("x"), describer.InvalidRoleName("x"), describer.DuplicateRoleName("x"),
            describer.UserAlreadyInRole("x"), describer.UserNotInRole("x"), describer.PasswordRequiresLower(),
            describer.PasswordRequiresUpper(), describer.PasswordRequiresNonAlphanumeric(),
            describer.PasswordRequiresUniqueChars(2)
        };
        Assert.All(errors, e => Assert.False(string.IsNullOrEmpty(e.Description)));
    }
}
