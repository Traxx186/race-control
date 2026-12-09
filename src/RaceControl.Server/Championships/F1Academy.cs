using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using AutoMapper;
using Microsoft.AspNet.SignalR.Client;
using Newtonsoft.Json.Linq;
using RaceControl.Data.Dtos;
using RaceControl.Data.Dtos.LiveTimingDtos;
using RaceControl.Data.Enums;
using RaceControl.Data.Events;
using RaceControl.Database;
using RaceControl.Database.Entities;

namespace RaceControl.Server.Championships;

public class F1Academy(
    ILogger<Formula1> logger,
    IHttpClientFactory httpClientFactory,
    RaceControlContext raceControlContext,
    CancellationTokenSource cts,
    IMapper mapper) : IChampionship
{
    private const string LiveTimingUrl = "https://f2f3-prod-livetiming.azurewebsites.net/streaming";

    /// <summary>
    /// Which SignalR feeds to subscribe to when connection to the live timing API.
    /// </summary>
    private static readonly string[] Feeds = ["status"];

    /// <inheritdoc/>
    public Session? ActiveSession { get; private set; }

    /// <summary>
    /// The connection object.
    /// </summary>
    private HubConnection? _connection;

    /// <summary>
    /// Proxy of the connected hub.
    /// </summary>
    private IHubProxy? _proxy;

    /// <inheritdoc/>
    public bool Connected => _connection!.State == ConnectionState.Connected;

    /// <summary>
    /// If the session has actually started.
    /// </summary>
    private bool _hasStarted;

    /// <inheritdoc/>
    public event EventHandler<FlagChangedEventArgs>? FlagParsed;

    /// <inheritdoc/>
    public event EventHandler? SessionFinished;

    /// <inheritdoc/>
    public async Task StartAsync(Session session)
    {
        logger.LogInformation("[F1 Academy] Starting API connection");

        ActiveSession = session;
        _connection = new HubConnection(LiveTimingUrl, useDefaultUrl: false);
        _connection.CookieContainer = new CookieContainer();
        _connection.Protocol = new Version(2, 1);
        _connection.Closed += () => logger.LogInformation("[F1 Academy] Hub connection closed");
        _connection.Reconnecting += () => logger.LogInformation("[F1 Academy] Reconnecting");
        _connection.Reconnected += () => logger.LogInformation("[F1 Academy] Reconnected");
        _connection.Error += e =>
        {
            logger.LogError("[F1 Academy] Error occured: {error}", e.Message);
            OnSessionFinished();
        };

#if DEBUG
        _connection.TraceWriter = Console.Out;
        _connection.TraceLevel = TraceLevels.All;
#endif

        _proxy = _connection.CreateHubProxy("streaming");
        _proxy.On<string, JObject>("trackfeed", async (_, data) => HandleEventMessageAsync("trackfeed", data));
        _proxy.On<string, JObject>("sessionfeed", async (_, data) => HandleEventMessageAsync("sessionfeed", data));

        await Task.WhenAny(_connection!.Start(), Task.Delay(Timeout.Infinite, cts.Token));
        await Task.WhenAny(_proxy!.Invoke("JoinFeeds", "F1 Academy", Feeds), Task.Delay(Timeout.Infinite, cts.Token));
    }

    /// <inheritdoc/>
    public void Stop()
    {
        FlagParsed = null;
        ActiveSession = null;

        if (!_hasStarted || _connection is null)
            return;

        logger.LogInformation("[F1 Academy] Closing API connection");
        _hasStarted = false;

        _connection?.Stop();
        _proxy = null;
        _connection = null;
    }

    /// <inheritdoc/>
    /// F1 Academy live timing API doesn't support Race control messages
    public Task ParseRaceControlMessageAsync(RaceControlMessageLiveTimingDto raceControlMessageLiveTiming)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public async Task ParseTrackStatusMessageAsync(TrackStatusMessageLiveTimingDto trackStatusMessageLiveTiming)
    {
        if (!short.TryParse(trackStatusMessageLiveTiming.Value, out var status))
        {
            logger.LogError("[F1 Academy] Invalid track status message received");
            return;
        }

        var raceControlMessage = ParseTrackStatusToRaceControlMessage(status);
        if (raceControlMessage is not null)
        {
            logger.LogInformation("[F1 Academy] Log track status message");
            raceControlContext.RacesControlMessages.Add(raceControlMessage);
            await raceControlContext.SaveChangesAsync(cancellationToken: cts.Token);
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
        logger.LogInformation("[F1 Academy] Log session status message");
        var message = mapper.Map<RaceControlMessage>(sessionStatusMessageLiveTiming);
        message.SessionId = ActiveSession!.Id;

        raceControlContext.RacesControlMessages.Add(message);
        await raceControlContext.SaveChangesAsync(cancellationToken: cts.Token);

        if (sessionStatusMessageLiveTiming.Value.Equals("Started", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[F1 Academy] Session started");
            OnFlagParsed(Flag.Clear);
            _hasStarted = true;

            return;
        }

        if (sessionStatusMessageLiveTiming.Value.Equals("Finished", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogInformation("[F1 Academy] Session finished");
            OnFlagParsed(Flag.Chequered);

            return;
        }

        if (sessionStatusMessageLiveTiming.Value.Equals("Finalised", StringComparison.OrdinalIgnoreCase) && _hasStarted)
        {
            logger.LogInformation("[F1 Academy] Session finalized, closing API connection");
            OnSessionFinished();

            return;
        }

        logger.LogInformation("[F1 Academy] Session feed message ignored");
    }

    /// <inheritdoc/>
    public async Task<Dictionary<EventDto, SessionDto[]>> FetchRaceCalendarAsync()
    {
        var events = new Dictionary<EventDto, SessionDto[]>();
        var httpClient = httpClientFactory.CreateClient("Formula1Api");
        httpClient.DefaultRequestHeaders.Add("apikey", Environment.GetEnvironmentVariable("APIKEY_F1AAPI"));

        logger.LogInformation("[F1 Academy] Fetch events in current season");
        var data = await httpClient.GetFromJsonAsync<JsonObject>("/v1/f2f3-fom-results/races?website=fa", cancellationToken: cts.Token);
        var listedEvents = data?["Races"]?.AsArray() ?? [];
        foreach (var @event in listedEvents)
        {
            var currentEvent = new EventDto
            {
                Name = @event!["CircuitShortName"]!.GetValue<string>(),
                MeetingKey = @event["RaceId"]!.GetValue<int>().ToString(),
                Location = @event["CircuitShortName"]!.GetValue<string>(),
                StartTime = DateTime.ParseExact( @event["RaceStartDate"]!.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture).ToUniversalTime(),
                EndTime = DateTime.ParseExact( @event["RaceEndDate"]!.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture).ToUniversalTime()
            };

            logger.LogInformation("[F1 Academy] Parsing sessions of event {event}", currentEvent.Name);
            var sessions = (@event["Sessions"]?.AsArray() ?? []).Select(session => new SessionDto
                {
                    Event = currentEvent,
                    Name = session!["SessionName"]!.GetValue<string>(),
                    Key = session["SessionId"]!.GetValue<int>(),
                    Type = string.Concat(session["SessionName"]!.GetValue<string>().Where(c => !char.IsNumber(c)))
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Last(),
                    StartTime = ParseDateTime(session["SessionStartTime"]!.GetValue<string>())
                })
                .ToArray();

            events[currentEvent] = sessions;
        }

        return events;
    }

    /// <summary>
    /// Parses the timestamp plus offset to a UTC <see cref="DateTime"/>.
    /// </summary>
    /// <param name="timestamp">Timestamp to parse.</param>
    /// <returns>The parsed <see cref="DateTime"/>.</returns>
    private static DateTime ParseDateTime(string timestamp) =>
        DateTime.ParseExact(timestamp, "yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture)
            .ToUniversalTime();

    /// <summary>
    /// Parses the received data and calls the next action based on the given topic.
    /// </summary>
    /// <param name="topic">The topic of the received data.</param>
    /// <param name="data">The received data.</param>
    private async Task HandleEventMessageAsync(string topic, JObject data)
    {
        switch (topic)
        {
            case "trackfeed":
                var trackFeedMessage = data.ToObject<TrackStatusMessageLiveTimingDto>();
                if (trackFeedMessage is null)
                    return;

                await ParseTrackStatusMessageAsync(trackFeedMessage);
                break;
            case "sessionfeed":
                var sessionFeedMessage = data.ToObject<SessionStatusMessageLiveTimingDto>();
                if (sessionFeedMessage is null)
                    return;

                await ParseSessionStatusMessageAsync(sessionFeedMessage);
                break;
            default:
                logger.LogWarning("[F1 Academy] Unknown event message received");
                break;
        }
    }

    /// <summary>
    /// Invokes the FlagPares event with the required arguments
    /// </summary>
    /// <param name="flag">The parsed flag.</param>
    private void OnFlagParsed(Flag flag)
    {
        var args = new FlagChangedEventArgs { Flag = flag };

        FlagParsed?.Invoke(this, args);
    }

    /// <summary>
    /// Invokes the SessionFinished event.
    /// </summary>
    private void OnSessionFinished()
    {
        Stop();

        SessionFinished?.Invoke(this, EventArgs.Empty);
        SessionFinished = null;
    }

    /// <summary>
    /// Parses the numeric track status to a <see cref="RaceControlMessage"/> object.
    /// </summary>
    /// <param name="status">The status to parse.</param>
    /// <returns>The parsed <see cref="RaceControlMessage"/>.</returns>
    private static RaceControlMessage? ParseTrackStatusToRaceControlMessage(int status)
    {
        return status switch
        {
            1 => new RaceControlMessage
            {
                Message = "TRACK CLEAR",
                Date = DateTime.UtcNow,
                Category = MessageCategory.Flag,
                Flag = "CLEAR",
                Scope = MessageScope.Track
            },
            2 => new RaceControlMessage
            {
                Message = "YELLOW ON TRACK",
                Date = DateTime.UtcNow,
                Category = MessageCategory.Flag,
                Flag = "YELLOW",
                Scope = MessageScope.Track
            },
            4 => new RaceControlMessage
            {
                Message = "SAFETY CAR DEPLOYED",
                Date = DateTime.UtcNow,
                Category = MessageCategory.SafetyCar
            },
            5 => new RaceControlMessage
            {
                Message = "RED FLAG",
                Date = DateTime.UtcNow,
                Category = MessageCategory.Flag,
                Flag = "RED",
                Scope = MessageScope.Track
            },
            6 => new RaceControlMessage
            {
                Message = "VSC DEPLOYED",
                Date = DateTime.UtcNow,
                Category = MessageCategory.SafetyCar
            },
            7 => new RaceControlMessage
            {
                Message = "VSC ENDING",
                Date = DateTime.UtcNow,
                Category = MessageCategory.SafetyCar
            },
            _ => null
        };
    }
}