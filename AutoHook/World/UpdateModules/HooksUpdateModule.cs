using clib.Enums;
using Dalamud.Game;
using Dalamud.Hooking;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.Network;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using System.Numerics;
using System.Runtime.InteropServices;
using AchievementStruct = FFXIVClientStructs.FFXIV.Client.Game.UI.Achievement;

namespace AutoHook.World.UpdateModules;

public sealed class HooksUpdateModule : IAsyncDisposable {
    private const uint SetBaseStat = 13; // a1 = stat, a2 = new amount

    private unsafe delegate void EffectResultDetourDelegate(uint targetId, byte* packet, byte replaying);

    // porting-note(api13): upstream drives the catch and bite feeds from two hooks CS 6966 cannot
    // express - AgentCatch.UpdateCatch (the type is absent) and FishingEventHandler's PlayAnimation
    // vtable slot (the slot is absent). The replacements are this tree's own runtime-verified
    // mechanisms, carried over from the pre-2026-12 WorldStateUpdater:
    //   catch -> the UpdateCatch SIGNATURE hook (SignaturePatterns.UpdateCatch, transplanted from
    //            GatherBuddyReborn's 7.3 rescan). Its parameter list is identical to upstream's
    //            AgentCatch one, param for param.
    //   bite  -> SeTugType, a static-address read, sampled by SampleTug() on the transition into
    //            FishingState.Bite (called from WorldStateUpdater.Update).
    // Upstream's third hook, PacketDispatcher.HandleActorControlPacket, is also absent from CS 6966;
    // it only marks the inventory dirty on two Cosmic Exploration categories (Dalamud's
    // InventoryChanged still covers that, less promptly) and clears pending GP when a WKS mission
    // ends, so it is dropped rather than approximated.
    private unsafe delegate void UpdateCatchDelegate(IntPtr module, uint fishId, bool large, ushort size,
        byte amount, byte level, byte stars, byte oceanStars, bool isMoochable, bool isFirstTimeCatch,
        byte a11, byte a12);
    private readonly global::AutoHook.SeFunctions.SeTugType? _tugType;
    private FishingState _lastSampledState;

    private readonly Action _markInventoryDirty;
    private readonly Hook<ActionManager.Delegates.UseAction>? _useActionHook;
    private readonly Hook<GameMain.Delegates.ExecuteCommand>? _executeCommandHook;
    private readonly Hook<UpdateCatchDelegate>? _updateCatchHook;
    private readonly Hook<AchievementStruct.Delegates.ReceiveAchievementProgress>? _receiveAchievementProgressHook;
    private readonly Hook<ActionEffectHandler.Delegates.Receive>? _receiveActionEffectHook;
    private readonly Hook<EffectResultDetourDelegate>? _effectResultHook;
    private readonly EventSubscription _gpChanged;
    private bool _wksMissionEnding;

    private static Dictionary<(uint Seq, byte TargetIndex), int> PendingGp => WorldState.Get().Player.PendingGp;

    public unsafe HooksUpdateModule(Action markInventoryDirty) {
        _markInventoryDirty = markInventoryDirty;
        _gpChanged = WorldState.Get().Player.GpChanged.Subscribe(OnGpChanged);
        try {
            _updateCatchHook = IGameInteropProvider.Get().HookFromSignature<UpdateCatchDelegate>(SignaturePatterns.UpdateCatch, UpdateCatchDetour);
            _tugType = new global::AutoHook.SeFunctions.SeTugType(ISigScanner.Get());
        }
        catch (Exception e) {
            // A signature that no longer resolves must degrade, not kill the plugin.
            IPluginLog.Get().Error(e, "[WorldStateUpdater] catch/tug feed unavailable - fish counting and tug type will not update.");
        }
        _useActionHook = IGameInteropProvider.Get().HookFromAddress<ActionManager.Delegates.UseAction>((nint)ActionManager.MemberFunctionPointers.UseAction, UseActionDetour);
        _receiveAchievementProgressHook = IGameInteropProvider.Get().HookFromAddress<AchievementStruct.Delegates.ReceiveAchievementProgress>((nint)AchievementStruct.MemberFunctionPointers.ReceiveAchievementProgress, ReceiveAchievementProgressDetour);
        _receiveActionEffectHook = IGameInteropProvider.Get().HookFromAddress<ActionEffectHandler.Delegates.Receive>((nint)ActionEffectHandler.MemberFunctionPointers.Receive, ActionEffectDetour);
        // porting-note(api13): upstream's hard-coded 7.5 pattern with no TC source (CLAUDE.md §4 step 7
        // C) - guarded so a miss only loses the spearfishing effect-result feed.
        try {
            _effectResultHook = IGameInteropProvider.Get().HookFromSignature<EffectResultDetourDelegate>("48 8B C4 44 88 40 18 89 48 08", EffectResultDetour);
        }
        catch (Exception e) {
            IPluginLog.Get().Error(e, "[WorldStateUpdater] effect-result feed unavailable (upstream 7.5 sig, no TC source).");
        }
        _executeCommandHook = IGameInteropProvider.Get().HookFromAddress<GameMain.Delegates.ExecuteCommand>((nint)GameMain.MemberFunctionPointers.ExecuteCommand, ExecuteCommandDetour);
        _updateCatchHook?.Enable();
        _useActionHook?.Enable();
        _receiveAchievementProgressHook?.Enable();
        _receiveActionEffectHook?.Enable();
        _effectResultHook?.Enable();
        _executeCommandHook?.Enable();
    }

    public async ValueTask DisposeAsync() {
        _gpChanged.Dispose();
        await _useActionHook.DisposeAsync();
        _updateCatchHook?.Dispose();
        await _receiveAchievementProgressHook.DisposeAsync();
        await _receiveActionEffectHook.DisposeAsync();
        _effectResultHook?.Dispose();
        await _executeCommandHook.DisposeAsync();
    }

    private bool ExecuteCommandDetour(int command, int param1, int param2, int param3, int param4) {
        if (command == CommandFlag.FinishWKSMission.Value)
            _wksMissionEnding = true;
        return _executeCommandHook!.Original(command, param1, param2, param3, param4);
    }

    private unsafe bool UseActionDetour(ActionManager* thisPtr, ActionType actionType, uint actionId, ulong targetId, uint extraParam, ActionManager.UseActionMode mode, uint comboRouteId, bool* outOptAreaTargeted) {
        try {
            // make sure preset's bait is selected
            if (actionType == ActionType.Action && actionId == IDs.Actions.Cast && mode != ActionManager.UseActionMode.Queue && !ActionExecutor.IssuingAction && Configuration.C.PluginEnabled)
                FishingSessionManager.Get().Rod.PrepareManualCast();
        }
        catch (Exception e) {
            IPluginLog.Get().Warning(e, "[WorldStateUpdater] PrepareManualCast");
        }
        try {
            if (actionType == ActionType.Action && Configuration.C.PluginEnabled && WorldState.Get().ActionAvailable(actionId, actionType))
                WorldState.Get().Execute(new RodState.OpPlayerUsedAction(new UsedAction(actionId, actionType)));
        }
        catch (Exception e) {
            IPluginLog.Get().Warning(e, "[WorldStateUpdater] UseAction");
        }
        return _useActionHook!.Original(thisPtr, actionType, actionId, targetId, extraParam, mode, comboRouteId, outOptAreaTargeted);
    }

    private unsafe void UpdateCatchDetour(IntPtr thisPtr, uint itemId, bool isLarge, ushort size, byte amount, byte level, byte stars, byte oceanStars, bool isMoochable, bool isFirstTimeCatch, byte a11, byte a12) {
        _updateCatchHook!.Original(thisPtr, itemId, isLarge, size, amount, level, stars, oceanStars, isMoochable, isFirstTimeCatch, a11, a12);
        if (ItemUtil.GetBaseId(itemId) is { ItemId: > 0 and var id }) {
            WorldState.Get().Execute(new RodState.OpSetLastCatch(new CatchInfo(id, amount, isLarge, size, level, stars, oceanStars, isMoochable, isFirstTimeCatch)));
        }
        // keep a stop/quit requested while reeling in, or the catch would wipe it and auto cast would carry on
        var pendingStop = WorldState.Get().Fishing.FishingStep & (FishingSteps.StopCasting | FishingSteps.QuitRequested);
        WorldState.Get().Execute(new RodState.OpSetFishingStep(FishingSteps.FishCaught | pendingStop));
    }

    private unsafe void ReceiveAchievementProgressDetour(AchievementStruct* thisPtr, uint id, uint current, uint max) {
        _receiveAchievementProgressHook!.Original(thisPtr, id, current, max);
        WorldState.Get().Execute(new WorldState.OpAchievementProgress(id, current, max));
    }

    /// <summary>
    /// Stands in for upstream's PlayAnimation hook: called every frame from WorldStateUpdater.Update
    /// after the fishing module ran, it reads the tug from the static address on the transition into
    /// FishingState.Bite - exactly when upstream's hook would have fired.
    /// </summary>
    public void SampleTug(WorldState ws) {
        var state = ws.Fishing.FishingState;
        if (_lastSampledState != FishingState.Bite && state == FishingState.Bite) {
            var tugType = (FishingHookStrength)(_tugType?.Bite ?? BiteType.Unknown);
            if (tugType is FishingHookStrength.Weak or FishingHookStrength.Strong or FishingHookStrength.Legendary)
                ws.Execute(new RodState.OpTugType(tugType));
            else
                ws.Execute(new RodState.OpTugType(0));
        }
        _lastSampledState = state;
    }

    private unsafe void ActionEffectDetour(uint casterEntityId, Character* casterPtr, Vector3* targetPos, ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* effects, GameObjectId* targetEntityIds) {
        var me = UIState.Instance()->PlayerState.EntityId;
        for (var i = 0; i < header->NumTargets; i++) {
            var targetId = targetEntityIds[i].ObjectId;
            var te = effects[i];
            for (var j = 0; j < 8; j++) {
                var e = te.Effects[j];
                if (e.Type != SetBaseStat)
                    continue;
                var atSource = (e.Param4 & 0x80) != 0;
                var affectsSelf = atSource ? casterEntityId == me : targetId == me;
                if (!affectsSelf || IObjectTable.Get().LocalPlayer is { CurrentGp: var cur, MaxGp: var max } && cur >= max) // don't add a pending gp at max
                    continue;
                PendingGp[(header->GlobalSequence, (byte)i)] = e.Value;
                WorldState.Get().Decide(DecisionContext.AutoCast, false, "GP pending", $"+{e.Value}");
            }
        }
        _receiveActionEffectHook!.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);
    }

    private void OnGpChanged(uint previous, uint current) {
        var delta = (int)current - (int)previous;
        if (delta <= 0)
            return;

        var pendingGp = PendingGp;
        var hadPending = pendingGp.Count > 0;
        if (!hadPending && previous == 0)
            return;

        (uint Seq, byte TargetIndex)? exact = null;
        if (hadPending) {
            foreach (var (key, amount) in pendingGp) {
                if (amount != delta)
                    continue;
                exact = key;
                break;
            }
        }

        if (exact is { } exactKey)
            pendingGp.Remove(exactKey);

        string detail;
        if (exact != null)
            detail = PendingGp.Count == 0 ? $"+{delta} ({previous} -> {current}), cleared pending" : $"+{delta} ({previous} -> {current}), cleared pending, still pending {PendingGp.JoinValues()}";
        else if (hadPending)
            detail = $"+{delta} ({previous} -> {current}), no exact match (pending {PendingGp.JoinValues()})";
        else
            detail = $"+{delta} ({previous} -> {current})";

        WorldState.Get().Decide(DecisionContext.AutoCast, exact != null, "GP gain", detail);
    }

    private unsafe void EffectResultDetour(uint targetId, byte* packet, byte replaying) {
        _effectResultHook!.Original(targetId, packet, replaying);
        if (targetId == UIState.Instance()->PlayerState.EntityId) {
            var count = packet[0];
            var p = (EffectResultEntry*)(packet + 4);
            for (var i = 0; i < count; i++, p++)
                PendingGp.Remove((p->RelatedActionSequence, p->RelatedTargetIndex));
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct EffectResultEntry {
        public uint RelatedActionSequence;
        public uint ActorID;
        public uint CurHP;
        public uint MaxHP;
        public ushort CurMP;
        public byte RelatedTargetIndex;
        public byte ClassID;
        public byte ShieldValue;
        public byte EffectCount;
        public ushort Pad;
    }
}
