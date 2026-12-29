using ErrorCodes = CustomerRegistration.Api.Domain.ErrorCodes;
using FieldError = CustomerRegistration.Api.Domain.FieldError;

namespace CustomerRegistration.Api.Tests.Unit;

public class ErrorCodesTests
{
    [Fact]
    public void Every_message_is_non_empty_and_has_no_placeholder()
    {
        Assert.NotEmpty(ErrorCodes.Messages);
        foreach (var (code, message) in ErrorCodes.Messages)
        {
            Assert.False(string.IsNullOrWhiteSpace(message), code);
            Assert.DoesNotContain("{", message);
            Assert.DoesNotContain("}", message);
        }
    }

    [Fact]
    public void MessageFor_unknown_code_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ErrorCodes.MessageFor("nope"));
    }
}
