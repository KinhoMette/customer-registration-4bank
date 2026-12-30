using CustomerRegistration.Api.Errors;
using CustomerErrorCodes = CustomerRegistration.Api.Domain.Customers.CustomerErrorCodes;
using DomainError = CustomerRegistration.Api.Domain.Common.DomainError;

namespace CustomerRegistration.Api.Tests.Unit;

public class ErrorCodesTests
{
    [Fact]
    public void Every_message_is_non_empty_and_has_no_placeholder()
    {
        Assert.NotEmpty(ErrorMessages.Messages);
        foreach (var (code, message) in ErrorMessages.Messages)
        {
            Assert.False(string.IsNullOrWhiteSpace(message), code);
            Assert.DoesNotContain("{", message);
            Assert.DoesNotContain("}", message);
        }
    }

    [Fact]
    public void MessageFor_unknown_code_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ErrorMessages.MessageFor("nope"));
    }
}
