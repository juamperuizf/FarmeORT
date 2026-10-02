namespace Domain.Enums;

public enum BattleStatus
{
    /// <summary>
    /// The battle is open for skill launches.
    /// </summary>
    Pending,

    /// <summary>
    /// The battle is awaiting the organizer's decision.
    /// </summary>
    Arbitration,

    /// <summary>
    /// The battle has been resolved.
    /// </summary>
    Finished,

    /// <summary>
    /// The battle has been cancelled.
    /// </summary>
    Cancelled
}
