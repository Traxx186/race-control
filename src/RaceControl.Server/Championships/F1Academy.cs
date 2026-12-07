using System.Globalization;
using System.Text.Json.Nodes;
using AutoMapper;
using RaceControl.Data.Dtos;
using RaceControl.Data.Dtos.LiveTimingDtos;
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
    private const string LiveTimingUrl = "https://f2f3-prod-livetiming.azurewebsites.net/";

    /// <inheritdoc/>
    public Session? ActiveSession { get; }

    /// <inheritdoc/>
    public bool Connected { get; }

    /// <inheritdoc/>
    public event EventHandler<FlagChangedEventArgs>? FlagParsed;

    /// <inheritdoc/>
    public event EventHandler? SessionFinished;

    /// <inheritdoc/>
    public Task StartAsync(Session session)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public void Stop()
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    /// F1 Academy live timing API doesn't support Race control messages
    public Task ParseRaceControlMessageAsync(RaceControlMessageLiveTimingDto raceControlMessageLiveTiming)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public void ParseTrackStatusMessage(TrackStatusMessageLiveTimingDto trackStatusMessageLiveTiming)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public Task ParseSessionStatusMessageAsync(SessionStatusMessageLiveTimingDto sessionStatusMessageLiveTiming)
    {
        throw new NotImplementedException();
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
}