using System.Globalization;
using PaymentProcessor;

namespace PaymentProcessor.Tests;

public class PaymentRulesTests
{
    [Theory]
    [InlineData("100", "Completed")]
    [InlineData("50000", "Completed")]     // the limit itself is allowed
    [InlineData("50000.01", "Failed")]
    [InlineData("1000000", "Failed")]
    public void Decide_AppliesAmountLimit(string amount, string expected)
    {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        Assert.Equal(expected, PaymentRules.Decide(value));
    }
}