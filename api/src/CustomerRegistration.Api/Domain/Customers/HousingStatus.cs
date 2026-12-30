namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>Housing status. Member names match the contract values. No JSON attributes: the API layer owns serialization.</summary>
public enum HousingStatus { OWN_MORTGAGE, OWN_FREE_AND_CLEAR, RENT, LIVING_WITH_FAMILY, OTHER }

