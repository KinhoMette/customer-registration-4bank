namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>Employment status. Member names match the contract values. No JSON attributes: the API layer owns serialization.</summary>
public enum EmploymentStatus
{
    EMPLOYED_FULL_TIME, EMPLOYED_PART_TIME, SELF_EMPLOYED, RETIRED, STUDENT, MILITARY, HOMEMAKER, UNEMPLOYED
}
