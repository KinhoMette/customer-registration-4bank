using CustomerRegistration.Api.Customers;
using Xunit;

namespace CustomerRegistration.Api.Tests.Unit.Customers;

public class CustomerRequestNormalizerTests
{
    private static CreateCustomerRequest Empty() =>
        new(null, null, null, null, null, null, null, null, null, null, null);

    private static CreateCustomerRequest WithPhone(string? phone) => Empty() with { Phone = phone };

    [Fact]
    public void Trims_strings_in_all_sections()
    {
        var result = CustomerRequestNormalizer.Normalize(Empty() with
        {
            Ssn = " 000-00-0000 ",
            Name = new PersonName("  Michael ", " Robert", "Davis  ", " Jr "),
            Address = new AddressRequest(" 412 W 4th St ", " Apt 12 ", " Austin ", " TX ", " 78701 ", null),
            Employment = new EmploymentRequest(null, " Example Corp ", " Analyst ", null),
            GovernmentId = new GovernmentIdRequest(null, " 00000000 ", " TX ", null),
        });

        Assert.Equal("000-00-0000", result.Ssn);
        Assert.Equal(new PersonName("Michael", "Robert", "Davis", "Jr"), result.Name);
        Assert.Equal(new AddressRequest("412 W 4th St", "Apt 12", "Austin", "TX", "78701", null), result.Address);
        Assert.Equal("Example Corp", result.Employment!.EmployerName);
        Assert.Equal("Analyst", result.Employment.JobTitle);
        Assert.Equal("TX", result.GovernmentId!.IssuingAuthority);
    }

    [Fact]
    public void Lowercases_and_trims_email()
    {
        var result = CustomerRequestNormalizer.Normalize(Empty() with { Email = "  Michael.Davis@Example.COM " });
        Assert.Equal("michael.davis@example.com", result.Email);
    }

    [Theory]
    [InlineData("(512) 555-0198", "+15125550198")]
    [InlineData("512.555.0198", "+15125550198")]
    [InlineData("+1 (512) 555-0198", "+15125550198")]
    [InlineData("1-512-555-0198", "+15125550198")]
    [InlineData("512-555-0198", "+15125550198")]
    [InlineData("+1 512 555 0198", "+15125550198")]
    [InlineData("15125550198", "+15125550198")]
    public void Converts_valid_phone_to_e164(string input, string expected)
    {
        Assert.Equal(expected, CustomerRequestNormalizer.Normalize(WithPhone(input)).Phone);
    }

    [Theory]
    [InlineData("+1 (512 555-0198")]
    [InlineData("512-555-0198abc")]
    [InlineData("abc5125550198")]
    [InlineData("512) 555-0198(")]
    [InlineData("512+555-0198")]
    public void Keeps_garbage_phone_trimmed_even_with_ten_digits(string input)
    {
        Assert.Equal(input, CustomerRequestNormalizer.Normalize(WithPhone(" " + input + " ")).Phone);
    }

    [Theory]
    [InlineData(" 555-0198 ", "555-0198")]
    [InlineData("2 512 555 0198", "2 512 555 0198")]
    [InlineData("+44 20 7946 0958", "+44 20 7946 0958")]
    public void Keeps_phone_trimmed_when_it_cannot_be_converted(string input, string expected)
    {
        Assert.Equal(expected, CustomerRequestNormalizer.Normalize(WithPhone(input)).Phone);
    }

    [Fact]
    public void Uppercases_id_number_and_removes_whitespace()
    {
        var result = CustomerRequestNormalizer.Normalize(Empty() with
        {
            GovernmentId = new GovernmentIdRequest(null, " ab 12\t34 cd ", null, null),
        });
        Assert.Equal("AB1234CD", result.GovernmentId!.Number);
    }

    [Fact]
    public void Replaces_typographic_apostrophe_in_names()
    {
        var result = CustomerRequestNormalizer.Normalize(Empty() with
        {
            Name = new PersonName("D\u2019Angelo", null, "O\u2019Brien", null),
        });
        Assert.Equal("D'Angelo", result.Name!.GivenName);
        Assert.Equal("O'Brien", result.Name.FamilyName);
    }

    [Fact]
    public void Normalizes_names_to_nfc()
    {
        var decomposed = "Jose\u0301"; // e + combining acute
        var result = CustomerRequestNormalizer.Normalize(Empty() with
        {
            Name = new PersonName(decomposed, null, "Davis", null),
        });
        Assert.Equal("Jos\u00E9", result.Name!.GivenName);
    }

    [Fact]
    public void Keeps_null_values_and_sections_null()
    {
        var result = CustomerRequestNormalizer.Normalize(Empty());
        Assert.Equal(Empty(), result);
    }

    [Fact]
    public void Leaves_non_string_fields_unchanged()
    {
        var input = Empty() with
        {
            DateOfBirth = new DateOnly(1988, 5, 22),
            GrossAnnualIncome = 115000m,
            CreditInquiryConsent = true,
            Housing = new HousingRequest(HousingStatus.RENT, 1850m),
        };
        var result = CustomerRequestNormalizer.Normalize(input);
        Assert.Equal(input, result);
    }
}
