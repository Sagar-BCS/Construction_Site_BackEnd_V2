namespace Site_Api_V2.Domain.Enums;

/// <summary>Ownership classification for construction machinery.</summary>
public enum OwnershipType
{
    Our,
    Rental
}

/// <summary>Metering unit used when logging machinery usage.</summary>
public enum UsageType
{
    HoursBased,
    DayBased
}

/// <summary>Daily activity/session status logged for a machine.</summary>
public enum MachineryLogStatus
{
    Working,
    Idle,
    NoWork,
    Transfer
}
