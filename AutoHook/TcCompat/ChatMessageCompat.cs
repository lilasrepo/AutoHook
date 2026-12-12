using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Lumina.Excel.Sheets;

namespace AutoHook.TcCompat;

// porting-note(api13): upstream's chat handlers take Dalamud API15's IChatGui.LogMessage (ILogMessage,
// which hands over the LogMessage row id and its integer parameters directly) and the
// IHandleableChatMessage overload of ChatMessage. api13 only has the classic ChatMessage delegate
// (XivChatType, int, ref SeString, ref SeString, ref bool). This TC-only shim gives upstream's
// handler bodies (Modules/Rod/LureChatComponent.cs) the shape they expect, so refreshes stay
// merge-clean; only RodFishingModule's subscribe/unsubscribe lines differ from upstream.
//
// The log id is recovered the way the pre-2026-12 TC build did it (runtime-verified, session 15):
// match the message text back to its LogMessage row. That only works for messages without
// parameters, so only the parameterless ids AutoHook reacts to are resolved. CastLine (place-name
// parameter) is approximated from the fishing spots of the current territory whose place name
// appears in the text; SurfaceSlap (item parameter) is not resolved -- TODO(api13): see below.
public interface IHandleableChatMessage {
    XivChatType LogKind { get; }
    SeString Message { get; }
}

public interface ILogMessage {
    uint LogMessageId { get; }
    bool TryGetIntParameter(int index, out int value);
}

internal sealed record TcChatMessage(XivChatType LogKind, SeString Message) : IHandleableChatMessage;

internal sealed class TcLogMessage(uint id, int[] parameters) : ILogMessage {
    public uint LogMessageId { get; } = id;
    public bool TryGetIntParameter(int index, out int value) {
        value = index < parameters.Length ? parameters[index] : 0;
        return index < parameters.Length;
    }
}

public static class ChatMessageCompat {
    private static readonly uint[] TextMatchedIds = [LogMessageIds.CantFish, LogMessageIds.NoFishSensed, LogMessageIds.AmbLureSuccess, LogMessageIds.ModLureSuccess];
    private static Dictionary<string, uint>? _textToId;
    private static readonly List<(Action<ILogMessage>? Log, Action<IHandleableChatMessage>? Chat, IChatGui.OnMessageDelegate Adapter)> Subscriptions = [];

    private static Dictionary<string, uint> TextToId {
        get {
            if (_textToId != null)
                return _textToId;
            var map = new Dictionary<string, uint>();
            var sheet = IDataManager.Get().GetExcelSheet<LogMessage>();
            foreach (var id in TextMatchedIds) {
                if (sheet.TryGetRow(id, out var row) && row.Text.ToString() is { Length: > 0 } text)
                    map.TryAdd(text, id);
            }
            return _textToId = map;
        }
    }

    public static void Subscribe(Action<ILogMessage> handler) => Add(handler, null);
    public static void Subscribe(Action<IHandleableChatMessage> handler) => Add(null, handler);
    public static void Unsubscribe(Action<ILogMessage> handler) => Remove(x => x.Log == handler);
    public static void Unsubscribe(Action<IHandleableChatMessage> handler) => Remove(x => x.Chat == handler);

    private static void Add(Action<ILogMessage>? log, Action<IHandleableChatMessage>? chat) {
        IChatGui.OnMessageDelegate adapter = (XivChatType type, int _, ref SeString _, ref SeString message, ref bool _) => {
            try {
                // api15's LogKind is the bare chat kind; api13 hands over the kind with its source bits.
                var kind = (XivChatType)((int)type & 0x7F);
                if (chat != null)
                    chat(new TcChatMessage(kind, message));
                else if (log != null && Resolve(message) is { } resolved)
                    log(resolved);
            }
            catch (Exception e) {
                IPluginLog.Get().Error(e, "[ChatMessageCompat] handler failed");
            }
        };
        Subscriptions.Add((log, chat, adapter));
        IChatGui.Get().ChatMessage += adapter;
    }

    private static void Remove(Predicate<(Action<ILogMessage>? Log, Action<IHandleableChatMessage>? Chat, IChatGui.OnMessageDelegate Adapter)> match) {
        var i = Subscriptions.FindIndex(match);
        if (i < 0) return;
        IChatGui.Get().ChatMessage -= Subscriptions[i].Adapter;
        Subscriptions.RemoveAt(i);
    }

    private static ILogMessage? Resolve(SeString message) {
        var text = message.TextValue;
        if (TextToId.TryGetValue(text, out var id))
            return new TcLogMessage(id, []);

        // CastLine: "<cast your line> <place name>" -- pick the single fishing spot of this territory
        // whose place name appears in the text. Only feeds the fish-at-spot list in SubTabFish.
        var territory = IClientState.Get().TerritoryType;
        if (territory != 0) {
            var spots = IDataManager.Get().GetExcelSheet<FishingSpot>()
                .Where(s => s.TerritoryType.RowId == territory && s.PlaceName.RowId != 0
                            && s.PlaceName.ValueNullable?.Name.ToString() is { Length: > 0 } name && text.Contains(name))
                .Select(s => s.PlaceName.RowId).Distinct().Take(2).ToList();
            if (spots.Count == 1)
                return new TcLogMessage(LogMessageIds.CastLine, [(int)spots[0]]);
        }

        // TODO(api13): SurfaceSlap's item parameter cannot be recovered from rendered text, so the
        // slapped-fish id (RodState.OpSetSlappedFish) is not fed on TC.
        return null;
    }
}
