// porting-note(api13): CS 6966's WKSMissionModule has no nested MissionRank enum (its whole
// surface is StructSize/WKSModuleBase/VirtualTable plus a handful of methods). Api13Compat
// declares the placeholder this build uses; the value is never populated - see the B1 note
// in WorldStateUpdater's WKS collector.
using FFXIVClientStructs.FFXIV.Client.Game.WKS;

namespace AutoHook.World.State;

public sealed class WksState {
    public ushort DevGrade;
    public ushort CurrentFateControlRowId;
    public ushort CurrentFateId;
    public ushort CurrentMissionUnitRowId;
    public uint CurrentScore;
    public WksMissionRank CurrentRank;
    public ushort CollectedTotal;
    public byte CollectedIndividual;

    public IEnumerable<WorldState.Operation> CompareToInitial() {
        if (DevGrade != 0 || CurrentFateControlRowId != 0 || CurrentFateId != 0 ||
            CurrentMissionUnitRowId != 0 || CurrentScore != 0 || CurrentRank != WksMissionRank.None ||
            CollectedTotal != 0 || CollectedIndividual != 0) {
            yield return new OpState(DevGrade, CurrentFateControlRowId, CurrentFateId, CurrentMissionUnitRowId, CurrentScore, CurrentRank, CollectedTotal, CollectedIndividual);
        }
    }

    public sealed record OpState(ushort DevGrade, ushort CurrentFateControlRowId, ushort CurrentFateId, ushort CurrentMissionUnitRowId, uint CurrentScore, WksMissionRank CurrentRank, ushort CollectedTotal, byte CollectedIndividual) : WorldState.Operation {
        protected override void Exec(WorldState ws) {
            ws.WKS.DevGrade = DevGrade;
            ws.WKS.CurrentFateControlRowId = CurrentFateControlRowId;
            ws.WKS.CurrentFateId = CurrentFateId;
            ws.WKS.CurrentMissionUnitRowId = CurrentMissionUnitRowId;
            ws.WKS.CurrentScore = CurrentScore;
            ws.WKS.CurrentRank = CurrentRank;
            ws.WKS.CollectedTotal = CollectedTotal;
            ws.WKS.CollectedIndividual = CollectedIndividual;
        }

        public override void Write(Replay.ReplayOutput output)
            => output.EmitFourCC("WKST")
                .Emit(DevGrade).Emit(CurrentFateControlRowId).Emit(CurrentFateId)
                .Emit(CurrentMissionUnitRowId).Emit(CurrentScore).Emit((byte)CurrentRank)
                .Emit(CollectedTotal).Emit(CollectedIndividual);
    }
}
