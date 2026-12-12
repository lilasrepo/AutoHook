namespace AutoHook.Enums;

// porting-note(api13): types upstream takes from FFXIVClientStructs that do not exist in the
// version this generation ships (CS 6966). Verified absent by reading the metadata of
// TC_ok/_dalamud_api13/FFXIVClientStructs.dll rather than assumed.

/// <summary>
/// Upstream reads this from CS as <c>(FishingHookStrength)actionTimelineId</c>. CS 6966 has no
/// such enum, but the ids are the same ones this tree's own <see cref="BiteType"/> already
/// documents (Weak/Strong/Legendary = 36/37/38), which is where these values come from — they are
/// not invented. Kept as a separate type so the vendored WorldState code compiles unchanged.
/// </summary>
public enum FishingHookStrength : ushort
{
    None = 0,
    Weak = 36,
    Strong = 37,
    Legendary = 38,
}

/// <summary>
/// Upstream reads this off <c>FishingEventHandler.CurrentCastBaitFlags</c>, a field CS 6966's
/// FishingEventHandler does not have. On this generation the value is synthesised from the pin's
/// own detection (<c>BaitManager.IsMooching()</c> / <c>PlayerRes.IsMoochAvailable()</c>) instead
/// of being read from game memory, so these bits are internal to this build only — do NOT treat
/// them as the game's own flag values.
/// </summary>
[Flags]
public enum FishingBaitFlags : byte
{
    None = 0,
    Mooch = 1 << 0,
    Swimbait = 1 << 1,
}

/// <summary>
/// Upstream uses <c>WksMissionRank</c>; CS 6966's WKSMissionModule has no such
/// nested type. Cosmic Exploration mission rank is only consumed by CosmicMissionScoreCD, which no
/// community preset in the measured corpus uses, so this stays at <see cref="None"/> on this
/// generation (B1) rather than being read from a guessed offset.
/// </summary>
public enum WksMissionRank : byte
{
    None = 0,
}

/// <summary>
/// Constants for FishingState members CS 6966 leaves unnamed.
/// </summary>
public static class Api13FishingState
{
    /// <summary>
    /// Upstream's <c>FishingState.ModestLure</c>. CS 6966 declares no name for value 10 — it is a
    /// gap in an otherwise contiguous run — while the newer FFXIVClientStructs assembly names it
    /// ModestLure, and every other member of the enum carries an identical value in both builds.
    /// The state itself does exist on this client: the Modest Lure action (37595) is populated on
    /// the TC v7.20 Action sheet, checked against HoshinoLYK/ffxiv-datamining-tc @ 8076e39. So the
    /// only thing missing is the NAME in the CS build we compile against, which is why this is a
    /// measured constant rather than a guess — and why dropping the branch instead would silently
    /// stop AutoLures from firing during modest-lure fishing.
    /// </summary>
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState ModestLure =
        (FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState)10;

    /// <summary>
    /// The newer FFXIVClientStructs renamed several members without changing their values
    /// (verified 2026-09-02 against JP/Dalamud/lib/FFXIVClientStructs: None=0 was NotFishing,
    /// Quitting=3 was Quit, AmbitiousLure=9 was NormalFishing, LineInWater=12 was LureFishing).
    /// Upstream code written against the new names is kept verbatim and pointed here; the
    /// refresh rule is FishingState.&lt;newName&gt; -> Api13FishingState.&lt;newName&gt;.
    /// </summary>
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState None = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.NotFishing;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState Quitting = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.Quit;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState AmbitiousLure = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.NormalFishing;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState LineInWater = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.LureFishing;

    // 2026-12-12: the remaining new names upstream now uses, value-for-value against the international
    // FFXIVClientStructs (Cecil dump of the XIVLauncher dev FFXIVClientStructs.dll: None=0 CastingOut=1
    // PullingPoleIn=2 Quitting=3 PoleReady=4 Bite=5 Hooking=6 ReleasingCatch=7 ConfirmingCollectable=8
    // AmbitiousLure=9 ModestLure=10 Unk11=11 LineInWater=12) vs CS 6966 (NotFishing=0 PoleOut=1
    // PullPoleIn=2 Quit=3 PoleReady=4 Bite=5 Reeling=6 Waiting=8 NormalFishing=9 LureFishing=12).
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState CastingOut = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.PoleOut;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState PullingPoleIn = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.PullPoleIn;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState PoleReady = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.PoleReady;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState Bite = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.Bite;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState Hooking = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.Reeling;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState ReleasingCatch = (FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState)7;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState ConfirmingCollectable = FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState.Waiting;
    public const FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState Unk11 = (FFXIVClientStructs.FFXIV.Client.Game.Event.FishingState)11;
}
