using Microsoft.AspNetCore.SignalR;
using RaceControl.Data.Dtos.LiveTimingDtos;
using RaceControl.Data.Dtos.Signalr;
using RaceControl.Database;
using RaceControl.Database.Entities;
using RaceControl.Server.Services;

namespace RaceControl.Server.Hubs;

public class RaceControlHub(
    ILogger<RaceControlHub> logger,
    ITrackStatusService trackStatusService,
    IChampionshipService championshipService) : Hub<IRaceControlHubClient>
{
    public override async Task OnConnectedAsync()
    {
        logger.LogInformation("[RaceControlHub] New client connected, send flag data & current category if present");
        var championship = championshipService.ActiveChampionship?.ActiveSession?.Event.Championship;
        var flagDataDto = new FlagDataSignalrDto { Flag = trackStatusService.ActiveFlag };

        if (championship != null)
        {
            var championShip = new ChampionshipSignalrDto { Id = championship.Id, Name = championship.Name };
            await Clients.Caller.ChampionshipChange(championShip);
            await Task.Delay(championship.Latency);
        }

        await Clients.Caller.FlagChange(flagDataDto);
    }

    public async Task SendSessionStatus(SessionStatusMessageLiveTimingDto sessionStatusMessageLiveTiming)
    {
        logger.LogInformation("[RaceControlHub] Received session status message from client");
        await championshipService.ActiveChampionship?.ParseSessionStatusMessageAsync(sessionStatusMessageLiveTiming);
    }

    public async Task SendRaceControlMessage(RaceControlMessageLiveTimingDto raceControlMessageLiveTiming)
    {
        logger.LogInformation("[RaceControlHub] Received race control message from client");
        await championshipService.ActiveChampionship?.ParseRaceControlMessageAsync(raceControlMessageLiveTiming);
    }

    public async Task SendTrackStatusMessage(TrackStatusMessageLiveTimingDto trackStatusMessageLiveTiming)
    {
        logger.LogInformation("[RaceControlHub] Received track status message from client");
        await championshipService.ActiveChampionship?.ParseTrackStatusMessageAsync(trackStatusMessageLiveTiming);
    }
}