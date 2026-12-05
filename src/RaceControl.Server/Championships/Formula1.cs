using System.Globalization;
using System.Text.Json.Nodes;
using AutoMapper;
using RaceControl.Data.Dtos;
using RaceControl.Data.Dtos.LiveTimingDtos;
using RaceControl.Data.Enums;
using RaceControl.Data.Events;
using RaceControl.Database;
using RaceControl.Database.Entities;

namespace RaceControl.Server.Championships;

public class Formula1(
    ILogger<Formula1> logger,
    IHttpClientFactory httpClientFactory,
    RaceControlContext raceControlContext,
    CancellationTokenSource cts,
    IMapper mapper) : IChampionship
{
    /// <inheritdoc/>
    public Session? ActiveSession { get; private set; }

    /// <inheritdoc/>
    public bool Connected => true;

    /// <summary>
    /// The global CancellationToken.
    /// </summary>
    private readonly CancellationToken _cancellationToken = cts.Token;

    /// <inheritdoc/>
    public event EventHandler<FlagChangedEventArgs>? FlagParsed;

    /// <inheritdoc/>
    public event EventHandler? SessionFinished;

    /// <inheritdoc/>
    /// Live timing is handled by client module.
    public Task StartAsync(Session session)
    {
        ActiveSession = session;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    /// Live timing is handled by client module.
    public void Stop()
    {
        ActiveSession = null;
    }

    /// <inheritdoc/>
    public async Task ParseRaceControlMessageAsync(RaceControlMessageLiveTimingDto raceControlMessageLiveTiming)
    {
        logger.LogInformation("[Formula 1] Log race control message");
        var message = mapper.Map<RaceControlMessage>(raceControlMessageLiveTiming);
        message.SessionId = ActiveSession!.Id;

        raceControlContext.RacesControlMessages.Add(message);
        await raceControlContext.SaveChangesAsync(cancellationToken: _cancellationToken);

        logger.LogInformation("[Formula 1] Parse race control message");

        // Checks if the slippery surface flag is shown.
        if (raceControlMessageLiveTiming.Message.Contains("slippery", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Parsed race control message to {flag}", Flag.Surface);
            OnFlagParsed(Flag.Surface);

            return;
        }

        // Checks if a standing start announcement is made.
        if (raceControlMessageLiveTiming.Category.Equals("other", StringComparison.OrdinalIgnoreCase) &&
            raceControlMessageLiveTiming.Message.Contains("standing start", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Parsed race control message to {flag}", Flag.StandingStart);
            OnFlagParsed(Flag.StandingStart);

            return;
        }

        // Checks if a rolling start announcement is made.
        if (raceControlMessageLiveTiming.Category.Equals("other", StringComparison.OrdinalIgnoreCase) &&
            raceControlMessageLiveTiming.Message.Contains("rolling start", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Parsed race control message to {flag}", Flag.RollingStart);
            OnFlagParsed(Flag.RollingStart);

            return;
        }

        // Skip the message if the message category is related to a flag.
        if (!raceControlMessageLiveTiming.Category.Equals("flag", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Race control message ignored");
            return;
        }

        // Checks if the flag message contains a valid flag and if the flag should be ignored.
        if (!TryParseFlag(raceControlMessageLiveTiming.Flag, out var flag))
        {
            logger.LogInformation("[Formula 1] Parsed race control flag message not relevant");
            return;
        }

        if (!int.TryParse(raceControlMessageLiveTiming.RacingNumber, out var driver))
            driver = 0;

        OnFlagParsed(flag, driver == 0 ? null : driver);
    }

    /// <inheritdoc/>
    public void ParseTrackStatusMessage(TrackStatusMessageLiveTimingDto trackStatusMessageLiveTiming)
    {
        logger.LogInformation("[Formula 1] Parsing track status message");
        if (!short.TryParse(trackStatusMessageLiveTiming.Status, out var status))
        {
            logger.LogError("[Formula 1] Invalid track status message received");
            return;
        }

        var flag = status switch
        {
            1 => Flag.Clear,
            2 => Flag.Yellow,
            4 => Flag.SafetyCar,
            5 => Flag.Red,
            6 => Flag.Vsc,
            _ => Flag.None
        };

        OnFlagParsed(flag);
    }

    /// <inheritdoc/>
    public async Task ParseSessionStatusMessageAsync(SessionStatusMessageLiveTimingDto sessionStatusMessageLiveTiming)
    {
        logger.LogInformation("[Formula 1] Log session status message");
        var message = mapper.Map<RaceControlMessage>(sessionStatusMessageLiveTiming);
        message.SessionId = ActiveSession!.Id;

        raceControlContext.RacesControlMessages.Add(message);
        await raceControlContext.SaveChangesAsync(cancellationToken: _cancellationToken);

        logger.LogInformation("[Formula 1] Parsing session status message");

        if (sessionStatusMessageLiveTiming.Status.Equals("started", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Session started");
            OnFlagParsed(Flag.Clear);

            return;
        }

        if (!sessionStatusMessageLiveTiming.Status.Equals("finalised", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[Formula 1] Session status message ignored");
            return;
        }

        logger.LogInformation("[Formula 1] Session finalised");
        OnSessionFinished();
    }

    /// <inheritdoc/>
    public async Task<Dictionary<EventDto, SessionDto[]>> FetchRaceCalendarAsync()
    {
        var events = new Dictionary<EventDto, SessionDto[]>();
        var httpClient = httpClientFactory.CreateClient("Formula1Api");
        httpClient.DefaultRequestHeaders.Add("apiKey", Environment.GetEnvironmentVariable("APIKEY_F1API"));

        logger.LogInformation("[Formula 1] Fetch events in current season");
        var data = await httpClient.GetFromJsonAsync<JsonObject>("/v1/editorial-eventlisting/events", cancellationToken: _cancellationToken);
        var listedEvents = data?["events"]?.AsArray() ?? [];
        foreach (var @event in listedEvents)
        {
            var currentEvent = new EventDto
            {
                Name = @event!["meetingName"]!.GetValue<string>(),
                MeetingKey = @event["meetingKey"]!.GetValue<string>(),
                Location = @event["meetingLocation"]!.GetValue<string>(),
                StartTime = ParseDateTime(@event["meetingStartDate"]!.GetValue<string>(), @event["gmtOffset"]!.GetValue<string>()),
                EndTime = ParseDateTime(@event["meetingEndDate"]!.GetValue<string>(), @event["gmtOffset"]!.GetValue<string>())
            };

            logger.LogInformation("[Formula 1] Fetch sessions of event {event}", currentEvent.Name);
            var eventData = await httpClient.GetFromJsonAsync<JsonObject>($"/v1/event-tracker/meeting/{currentEvent.MeetingKey}", cancellationToken: _cancellationToken);
            var eventSessions = eventData?["meetingContext"]?["timetables"]?.AsArray() ?? [];
            var sessions = eventSessions.Select(session => new SessionDto
            {
                Event = currentEvent,
                Name = session!["description"]!.GetValue<string>(),
                Key = session["meetingSessionKey"]!.GetValue<int>(),
                Type = session["sessionType"]!.GetValue<string>(),
                StartTime = ParseDateTime(session["startTime"]!.GetValue<string>(), session["gmtOffset"]!.GetValue<string>())
            })
            .ToArray();

            events[currentEvent] = sessions;
        }

        return events;
    }

    /// <summary>
    /// Invokes the FlagPares event with the required arguments
    /// </summary>
    /// <param name="flag">The parsed flag.</param>
    /// <param name="driverNumber">The number of the driver for whom the flag is intended.</param>
    private void OnFlagParsed(Flag flag, int? driverNumber = null)
    {
        var args = new FlagChangedEventArgs { Flag = flag, Driver = driverNumber};
        FlagParsed?.Invoke(this, args);
    }

    /// <summary>
    /// Invokes the SessionFinished event.
    /// </summary>
    private void OnSessionFinished()
    {
        SessionFinished?.Invoke(this, EventArgs.Empty);

        // clear event handlers
        SessionFinished = null;
        FlagParsed = null;
    }

    /// <summary>
    /// Converts the input string to a <see cref="Flag"/>.
    /// </summary>
    /// <param name="input">The string representing a flag.</param>
    /// <param name="flag">
    /// When this method returns <see langword="true"/>, the related <see cref="Flag"/> item.
    /// Else <code>Flag.None</code> will be returned.
    /// </param>
    /// <returns>If the flag could be parsed.</returns>
    private static bool TryParseFlag(string? input, out Flag flag)
    {
        flag = input switch
        {
            "BLACK AND WHITE" => Flag.BlackWhite,
            "BLUE" => Flag.Blue,
            "CHEQUERED" => Flag.Chequered,
            "DOUBLE YELLOW" => Flag.DoubleYellow,
            "SLIPPERY SURFACE" => Flag.Surface,
            _ => Flag.None
        };

        return flag != Flag.None;
    }

    /// <summary>
    /// Parses the timestamp plus offset to a UTC <see cref="DateTime"/>.
    /// </summary>
    /// <param name="timestamp">Timestamp to parse.</param>
    /// <param name="offset">Offset of the given timestamp.</param>
    /// <returns>The parsed <see cref="DateTime"/>.</returns>
    private static DateTime ParseDateTime(string timestamp, string offset) =>
        DateTime.ParseExact($"{timestamp}{offset}", "yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture)
            .ToUniversalTime();
}