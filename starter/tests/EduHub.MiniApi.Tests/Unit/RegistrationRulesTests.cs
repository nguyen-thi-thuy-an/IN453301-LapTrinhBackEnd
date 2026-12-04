
using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>3.1: unit tests for pure business rules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    [Fact]
    public void HasSeat_KhoaDaDay_TraFalse()
    {
        // Arrange
        const int capacity = 2;
        const int active = 2;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(30, 0, true)]
    [InlineData(30, 29, true)]
    [InlineData(30, 30, false)]
    [InlineData(2, 3, false)]
    public void HasSeat_TraDungKetQua(int capacity, int active, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.HasSeat(capacity, active));
    }

    [Theory]
    [InlineData("pending", "confirmed", true)]
    [InlineData("pending", "cancelled", true)]
    [InlineData("confirmed", "cancelled", true)]
    [InlineData("confirmed", "pending", false)]
    [InlineData("cancelled", "confirmed", false)]
    [InlineData("cancelled", "pending", false)]
    [InlineData("pending", "pending", false)]
    [InlineData("confirmed", "confirmed", false)]
    public void CanChangeStatus_TraDungKetQua(
        string from, string to, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.CanChangeStatus(from, to));
    }

    [Theory]
    [InlineData("confirmed", true)]
    [InlineData("cancelled", true)]
    [InlineData("pending", false)]
    [InlineData("CONFIRMED", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTargetStatus_TraDungKetQua(
        string? status, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.IsValidTargetStatus(status));
    }
}
