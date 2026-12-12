using FFXIVClientStructs.FFXIV.Client.Game.WKS;

namespace AutoHook.World.UpdateModules;

public sealed class WksUpdateModule : IWorldUpdateModule {
    public void Update(WorldState ws) {
        var next = CollectWKSInfo();
        var w = ws.WKS;
        if (w.DevGrade == next.DevGrade && w.CurrentFateControlRowId == next.CurrentFateControlRowId &&
            w.CurrentFateId == next.CurrentFateId && w.CurrentMissionUnitRowId == next.CurrentMissionUnitRowId &&
            w.CurrentScore == next.CurrentScore && w.CurrentRank == next.CurrentRank &&
            w.CollectedTotal == next.CollectedTotal && w.CollectedIndividual == next.CollectedIndividual)
            return;
        ws.Execute(next);
    }

    private static unsafe WksState.OpState CollectWKSInfo() {
        ushort devGrade = 0;
        ushort currentFateControlRowId = 0;
        ushort currentFateId = 0;
        ushort currentMissionUnitRowId = 0;
        uint currentScore = 0;
        var currentRank = WksMissionRank.None;
        ushort collectedTotal = 0;
        byte collectedIndividual = 0;

        try {
            if (Player.Territory is { Value.TerritoryIntendedUse.RowId: 60 } && WKSManager.Instance() is not null and var wks) {
                // porting-note(api13): CS 6966's WKSManager has no State sub-struct and no CurrentMission
                // block - the four ids below sit directly on the manager, so those are exact. The
                // per-mission score/rank/collected counters have no representation in this build (B1):
                // they feed only the cosmic-mission conditions and stay at their defaults rather than
                // being fabricated. Carried over from the pre-2026-12 TC WorldStateUpdater.
                devGrade = wks->DevGrade;
                currentFateControlRowId = wks->CurrentFateControlRowId;
                currentFateId = wks->CurrentFateId;
                currentMissionUnitRowId = wks->CurrentMissionUnitRowId;
            }
        }
        catch { }

        return new WksState.OpState(devGrade, currentFateControlRowId, currentFateId, currentMissionUnitRowId, currentScore, currentRank, collectedTotal, collectedIndividual);
    }
}
