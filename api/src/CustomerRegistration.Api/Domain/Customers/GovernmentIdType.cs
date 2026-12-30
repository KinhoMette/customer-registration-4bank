namespace CustomerRegistration.Api.Domain.Customers;

/// <summary>Government ID type. Member names match the contract values. No JSON attributes: the API layer owns serialization.</summary>
public enum GovernmentIdType
{
    DRIVERS_LICENSE, STATE_ID, US_PASSPORT, FOREIGN_PASSPORT, PERMANENT_RESIDENT_CARD, MILITARY_ID
}
