namespace CustomerRegistration.Api.Domain;

// Domain enums. They have no JSON attributes: the Api layer owns serialization. The member names match
// the contract values and the API request enums, which are mapped to these by value.

public enum HousingStatus { OWN_MORTGAGE, OWN_FREE_AND_CLEAR, RENT, LIVING_WITH_FAMILY, OTHER }

public enum EmploymentStatus
{
    EMPLOYED_FULL_TIME, EMPLOYED_PART_TIME, SELF_EMPLOYED, RETIRED, STUDENT, MILITARY, HOMEMAKER, UNEMPLOYED
}

public enum GovernmentIdType
{
    DRIVERS_LICENSE, STATE_ID, US_PASSPORT, FOREIGN_PASSPORT, PERMANENT_RESIDENT_CARD, MILITARY_ID
}
