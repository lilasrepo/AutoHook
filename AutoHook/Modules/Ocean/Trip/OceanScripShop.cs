using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using System.Runtime.CompilerServices;

namespace AutoHook.Modules.Ocean;

public static class OceanScripShop {
    public const uint VendorId = 1005423;
    public const uint ShopId = 3801095;
    public const int MenuIndex = 0;
    private const string AddonName = "InclusionShop";
    private const string ConfirmAddonName = "ShopExchangeItemDialog";

    public sealed record ScripItem(uint ItemId, string Name, uint Icon, uint CategoryRow, string Category, string SubCategory, uint Cost, uint CurrencySpecialId, uint ReceiveCount, uint Quest);

    public static IReadOnlyList<ScripItem> Items => field ??= BuildCatalog();
    public static ScripItem? Find(uint itemId) => Items.FirstOrDefault(i => i.ItemId == itemId);

    // Inscrutable Tastes
    public static uint UnlockQuest => InclusionShop.TryGetRow(ShopId, out var shop) ? shop.Unknown1 /* porting-note(api13): UnlockQuest is Unknown1 in api13 Lumina (same column position) */ : 0;
    public static bool IsUnlocked => QuestDone(UnlockQuest);
    public static bool IsItemUnlocked(ScripItem item) => IsUnlocked && QuestDone(item.Quest);
    public static bool IsItemUnlocked(uint itemId) => Find(itemId) is { } item && IsItemUnlocked(item);
    public static string QuestName(uint quest) => Quest.TryGetRow(quest, out var row) ? row.Name.ToString() : $"#{quest}";

    private static bool QuestDone(uint quest) => quest == 0 || QuestManager.IsQuestComplete(quest);

    public static IReadOnlyList<ScripItem> OceanBaits {
        get {
            if (field == null && FishBaitCatalog.Get().IsReady)
                field = [.. Items.Where(i => FishBaitCatalog.Get().Fishes.Any(f => f.IsOceanFish && f.InitialBait == i.ItemId))];
            return field ?? [];
        }
    }

    public static List<uint> BaitsFor(uint routeId) {
        var sold = Items.Select(i => i.ItemId).ToHashSet();
        return [.. OceanRouteFishCatalog.GetFish(routeId)
            .Where(f => !OceanGoalCatalog.IsLegendaryCaught(f.FishParameterId))
            .Select(f => FishBaitCatalog.Get()[f.ItemId]?.InitialBait ?? 0)
            .Where(b => b > 0 && sold.Contains((uint)b))
            .Select(b => (uint)b)
            .Distinct()];
    }

    private static List<ScripItem> BuildCatalog() {
        var result = new List<ScripItem>();
        if (!InclusionShop.TryGetRow(ShopId, out var shop))
            return result;
        var seriesSheet = IDataManager.Get().GetSubrowExcelSheet<InclusionShopSeries>();
        foreach (var categoryRef in shop.Category) {
            if (categoryRef.RowId == 0 || !categoryRef.IsValid)
                continue;
            var category = categoryRef.Value;
            if (!seriesSheet.TryGetRow(category.InclusionShopSeries.RowId, out var subrows))
                continue;
            foreach (var series in subrows) {
                if (!series.SpecialShop.IsValid)
                    continue;
                var special = series.SpecialShop.Value;
                foreach (var entry in special.Item) {
                    var give = entry.ReceiveItems[0];
                    var cost = entry.ItemCosts[0];
                    if (give.Item.RowId == 0 || !give.Item.IsValid)
                        continue;
                    result.Add(new ScripItem(give.Item.RowId, give.Item.Value.Name.ToString(), give.Item.Value.Icon,
                        categoryRef.RowId, category.Name.ToString(), special.Name.ToString(),
                        cost.CurrencyCost, cost.HqCost == 3 /* porting-note(api13): api13 Lumina names this column HqCost (upstream CostType, same position) */ ? cost.ItemCost.RowId : 0, Math.Max(give.ReceiveCount, 1),
                        entry.Quest.RowId != 0 ? entry.Quest.RowId : special.Quest.RowId));
                }
            }
        }
        return result;
    }

    public static unsafe uint CurrencyItemId(uint specialId) {
        var currency = CurrencyManager.Instance();
        return currency == null || specialId == 0 ? 0 : currency->GetItemIdBySpecialId((byte)specialId);
    }

    #region Shop window

    // TODO(api13): the scrip-exchange window is driven through FFXIVClientStructs' AgentInclusionShop
    // (+ AddonInclusionShop.TypedAtkValues), neither of which CS 6966 has. Every window accessor reports
    // "not open / nothing found", and OceanTripTask skips its scrip steps on TC before opening the
    // window (TcScripShopUnavailable). The Lumina catalog above (unlock state, prices) still works.
    public const bool TcScripShopUnavailable = true;
    public static bool IsOpen => false;
    public static bool IsReady => false;
    public static void Close() { }
    public static List<byte> CategoryOrder(uint itemId) => [];
    public static byte SelectedCategory => byte.MaxValue;
    public static void SelectCategory(byte index) { }
    public static byte SelectedTab => byte.MaxValue;
    public static int FindTab(uint itemId) => -1;
    public static void SelectTab(int tab) { }
    public static int Affordable(uint itemId, int reserve = 0) => 0;
    public static int ListIndex(uint itemId, out int maxAmount) { maxAmount = 0; return -1; }
    public static void Buy(int listIndex, int amount) { }
    public static bool ConfirmOpen => false;
    public static void Confirm() { }

    #endregion
}
