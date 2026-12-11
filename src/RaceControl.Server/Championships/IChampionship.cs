using RaceControl.Data.Dtos;
using RaceControl.Data.Dtos.LiveTimingDtos;
using RaceControl.Data.Events;
using RaceControl.Database.Entities;

namespace RaceControl.Server.Championships;

public interface IChampionship
{
    /// <summary>
    /// Returns the currently active session, if there is any.
    /// </summary>
    Session? ActiveSession { get; }

    /// <summary>
    /// If the live timing API is active.
    /// </summary>
    bool Connected { get; }

    /// <summary>
    /// Event that gets invoked when the active flag of the category has changed.
    /// </summary>
    event EventHandler<FlagChangedEventArgs> FlagParsed;

    /// <summary>
    /// Event that gets invoked when a session of the category has finished.
    /// </summary>
    event EventHandler SessionFinished;

    /// <summary>
    /// Sets up and starts the live timing service related to the category.
    /// </summary>
    Task StartAsync(Session session);

    /// <summary>
    /// Closes the connection to the live timing service related to the category.
    /// </summary>
    void Stop();

    /// <summary>
    /// Parses the received race control message to relevant flag.
    /// </summary>
    Task ParseRaceControlMessageAsync(RaceControlMessageLiveTimingDto raceControlMessageLiveTiming);

    /// <summary>
    /// Parses the received track status message to relevant flag.
    /// </summary>
    Task ParseTrackStatusMessageAsync(TrackStatusMessageLiveTimingDto trackStatusMessageLiveTiming);

    /// <summary>
    /// Parses the session status message to relevant action.
    /// </summary>
    Task ParseSessionStatusMessageAsync(SessionStatusMessageLiveTimingDto sessionStatusMessageLiveTiming);

    /// <summary>
    /// Fetches the events & sessions of the championship.
    /// </summary>
    /// <returns>Dictionary containing events and the session related to the event.</returns>
    Task<Dictionary<EventDto, SessionDto[]>> FetchRaceCalendarAsync();
}