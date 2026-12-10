using System.Text.RegularExpressions;

namespace RaceControl.Database.Entities;

public partial class Session
{
    /// <summary>
    /// Unique identifier of the session.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name of the Session.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The Session key.
    /// </summary>
    public int Key { get; set; }

    /// <summary>
    /// The Session Type.
    /// </summary>
    public SessionType Type { get; set; }

    /// <summary>
    /// Start time of the Session in UTC.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// If the Session is canceled, is set manually.
    /// </summary>
    public bool Cancelled { get; set; }

    /// <summary>
    /// The identifier of the parent event of the Session.
    /// </summary>
    public int EventId { get; set; }

    /// <summary>
    /// The parent <see cref="Event"/>.
    /// </summary>
    public Event Event { get; set; }

    /// <summary>
    /// The related <see cref="RaceControlMessage"/> of the Event.
    /// </summary>
    public ICollection<RaceControlMessage> RaceControlMessages { get; set; } = new List<RaceControlMessage>();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>
    /// Parses the given type to a <see cref="SessionType"/>.
    /// </summary>
    /// <param name="type">Type to parse.</param>
    /// <returns>The parsed <see cref="SessionType"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">If the given type is not valid.</exception>
    public static SessionType ParseSessionType(string type)
    {
        type = WhitespaceRegex().Replace(type.ToLowerInvariant(), string.Empty);
        return type switch
        {
            "practice" => SessionType.Practice,
            "qualifying" => SessionType.Qualifying,
            "race" => SessionType.Race,
            "sprintqualifying" => SessionType.SprintQualifying,
            "sprintshootout" => SessionType.SprintShootout,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };
    }
}

public enum SessionType
{
    Practice,
    Qualifying,
    Race,
    SprintQualifying,
    SprintShootout
}