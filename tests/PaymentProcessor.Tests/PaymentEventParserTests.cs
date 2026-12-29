using PaymentProcessor;

namespace PaymentProcessor.Tests;

public class PaymentEventParserTests
{
    [Fact]
    public void TryParse_ValidJson_ReturnsEvent()
    {
        var json = """
            {"paymentId":"3f2c1b7e-5d0a-4c1e-9b7a-1f2e3d4c5b6a","sender":"Alice","receiver":"Bob","amount":250,"currency":"SEK","createdAt":"2026-12-27T10:00:00Z"}
            """;

        Assert.True(PaymentEventParser.TryParse(json, out var created));
        Assert.Equal("Alice", created!.Sender);
        Assert.Equal(250m, created.Amount);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]                    // parses, but has no payment id
    public void TryParse_InvalidInput_ReturnsFalse_AndDoesNotThrow(string json)
    {
        Assert.False(PaymentEventParser.TryParse(json, out var created));
        Assert.Null(created);
    }
}