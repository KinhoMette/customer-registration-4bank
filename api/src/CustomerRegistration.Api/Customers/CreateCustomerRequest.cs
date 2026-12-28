using System.Text.Json.Serialization;

namespace CustomerRegistration.Api.Customers;

// Request models match docs/api/openapi.yaml. Properties are nullable so the validator can report
// missing values as field errors. Server-owned values (id, timestamps, IP, consent version) are absent.

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HousingStatus { OWN_MORTGAGE, OWN_FREE_AND_CLEAR, RENT, LIVING_WITH_FAMILY, OTHER }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EmploymentStatus
{
    EMPLOYED_FULL_TIME, EMPLOYED_PART_TIME, SELF_EMPLOYED, RETIRED, STUDENT, MILITARY, HOMEMAKER, UNEMPLOYED
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GovernmentIdType
{
    DRIVERS_LICENSE, STATE_ID, US_PASSPORT, FOREIGN_PASSPORT, PERMANENT_RESIDENT_CARD, MILITARY_ID
}

public sealed record PersonName(string? GivenName, string? MiddleName, string? FamilyName, string? Suffix);

public sealed record AddressRequest(
    string? Street, string? Unit, string? City, string? State, string? Zip, DateOnly? LivingSince);

public sealed record HousingRequest(HousingStatus? Status, decimal? MonthlyPayment);

public sealed record EmploymentRequest(
    EmploymentStatus? Status, string? EmployerName, string? JobTitle, DateOnly? StartDate);

public sealed record GovernmentIdRequest(
    GovernmentIdType? Type, string? Number, string? IssuingAuthority, DateOnly? ExpirationDate);

public sealed record CreateCustomerRequest(
    PersonName? Name,
    DateOnly? DateOfBirth,
    string? Ssn,
    string? Email,
    string? Phone,
    AddressRequest? Address,
    HousingRequest? Housing,
    EmploymentRequest? Employment,
    decimal? GrossAnnualIncome,
    GovernmentIdRequest? GovernmentId,
    bool? CreditInquiryConsent);
