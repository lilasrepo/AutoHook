global using AgentInclusionShop = AutoHook.TcCompat.AgentInclusionShop;
global using AddonInclusionShop = AutoHook.TcCompat.AddonInclusionShop;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace AutoHook.TcCompat;

// CS 6966 has neither struct. Layouts are upstream ClientStructs' own, cut to what OceanScripShop reads; every offset
// was matched against the shop window code of the TC client 2026.11.05. Drop this file once the reference ClientStructs has them.
[StructLayout(LayoutKind.Explicit, Size = 0x40)]
public unsafe struct AgentInclusionShop {
    [FieldOffset(0x38)] public AgentData* Data;

    public static AgentInclusionShop* Instance() => (AgentInclusionShop*)AgentModule.Instance()->GetAgentByInternalId(AgentId.InclusionShop);

    [StructLayout(LayoutKind.Explicit, Size = 0x1290)]
    public struct AgentData {
        [FieldOffset(0x188)] public uint InclusionShopId;
        [FieldOffset(0x190)] private Category firstCategory;
        [FieldOffset(0x1180)] private byte firstCategoryIndex;
        [FieldOffset(0x119F)] public byte CategoryCount;
        [FieldOffset(0x11D0)] public byte SelectedCategoryIndex;
        [FieldOffset(0x11D1)] public byte SelectedSubCategoryIndex;
        [FieldOffset(0x124B)] public byte VisibleSubCategoryCount; // includes the default "-- select a subcategory --"
        [FieldOffset(0x124C)] public byte SelectedSubCategoryTab;
        [FieldOffset(0x124D)] private byte firstSubCategoryIndex;
        [FieldOffset(0x128E)] public byte Flags;

        [UnscopedRef] public Span<Category> Categories => MemoryMarshal.CreateSpan(ref firstCategory, 30);
        [UnscopedRef] public Span<byte> CategoryIndexMap => MemoryMarshal.CreateSpan(ref firstCategoryIndex, 30);
        [UnscopedRef] public Span<byte> SubCategoryIndexMap => MemoryMarshal.CreateSpan(ref firstSubCategoryIndex, 60);
        public readonly bool NeedsAddonRefresh => (Flags & 1) != 0;
        public readonly bool IsShopReady => (Flags & 2) != 0;
    }

    [StructLayout(LayoutKind.Explicit, Size = 0x88)]
    public struct Category {
        [FieldOffset(0x08)] public ushort InclusionShopRowId;
        [FieldOffset(0x0A)] public ushort InclusionShopSeriesId;
        [FieldOffset(0x0D)] public byte SubCategoryCount;
        [FieldOffset(0x10)] public Utf8String Name;
        [FieldOffset(0x78)] public SubCategory* SubCategories;
    }

    [StructLayout(LayoutKind.Explicit, Size = 0x1E80)]
    public struct SubCategory {
        [FieldOffset(0x00)] public Utf8String Name;
        [FieldOffset(0x70)] private Item firstItem;
        [FieldOffset(0x1E78)] public byte ItemCount;

        [UnscopedRef] public Span<Item> Items => MemoryMarshal.CreateSpan(ref firstItem, 60);
    }

    [StructLayout(LayoutKind.Explicit, Size = 0x80)]
    public struct Item {
        [FieldOffset(0x0C)] private uint firstCostOwnedCount;
        [FieldOffset(0x20)] private uint firstCostAmount;
        [FieldOffset(0x2C)] private uint firstGiveItemId;

        [UnscopedRef] public Span<uint> CostOwnedCount => MemoryMarshal.CreateSpan(ref firstCostOwnedCount, 3);
        [UnscopedRef] public Span<uint> CostAmount => MemoryMarshal.CreateSpan(ref firstCostAmount, 3);
        [UnscopedRef] public Span<uint> GiveItemId => MemoryMarshal.CreateSpan(ref firstGiveItemId, 2);
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x3470)]
public unsafe struct AddonInclusionShop {
    [FieldOffset(0x00)] public AtkUnitBase AtkUnitBase;

    public readonly ushort AtkValuesCount => AtkUnitBase.AtkValuesCount;
    public readonly InclusionShopAtkValues* TypedAtkValues => (InclusionShopAtkValues*)AtkUnitBase.AtkValues;

    private const int ValueSize = 0x10;

    [StructLayout(LayoutKind.Explicit, Size = ValueSize * 2939)]
    public struct InclusionShopAtkValues {
        [FieldOffset(ValueSize * 298)] public AtkValue ItemCount;
        [FieldOffset(ValueSize * 299)] private InclusionShopItem firstItem;

        [UnscopedRef] public Span<InclusionShopItem> Items => MemoryMarshal.CreateSpan(ref firstItem, 60);
    }

    [StructLayout(LayoutKind.Explicit, Size = ValueSize * 18)]
    public struct InclusionShopItem {
        [FieldOffset(ValueSize * 1)] public AtkValue ItemId;
        [FieldOffset(ValueSize * 15)] public AtkValue MaxAmount;
    }
}
