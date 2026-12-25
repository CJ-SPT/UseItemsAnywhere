using EFT.InventoryLogic;

namespace EFT.InventoryLogic
{
    // Values match the installed 40743 enum, including ArmBand at index 14.
    public enum EquipmentSlot { Backpack = 4, SecuredContainer = 5, TacticalVest = 6, Pockets = 8, Dogtag = 13, ArmBand = 14 }
    public class Item(string id) { public string Id { get; } = id; }
    public sealed class Ammo(string id) : Item(id);
    public sealed class Magazine(string id) : Item(id);
    public sealed class ThrowWeap(string id) : Item(id);
    public sealed class Slot { public List<Item> Items { get; } = []; }
    public sealed class ContainerCollection;
    public sealed class InventoryEquipment(int size)
    {
        public Slot[] _cachedSlots = new Slot[size];
        public IReadOnlyList<Slot> ContainerSlots => [];
        public IReadOnlyList<Slot> PaymentSlots => [];
        public IReadOnlyList<Slot> GrenadeThrowingSlots => [];
        public Slot GetSlot(EquipmentSlot slot) => _cachedSlots[(int)slot];
    }
    public sealed class Inventory(int size)
    {
        public static EquipmentSlot[] FastAccessSlots = [EquipmentSlot.Pockets, EquipmentSlot.TacticalVest];
        public InventoryEquipment Equipment { get; } = new(size);
        public FastAccess FastAccess { get; } = new();
        public IEnumerable<Item> GetItemsInSlots(IEnumerable<EquipmentSlot> slots) =>
            slots.SelectMany(slot => Equipment.GetSlot(slot).Items);
    }
    public class InventoryController(int size)
    {
        public Inventory Inventory { get; } = new(size);
        public void GetAcceptableItemsNonAlloc<TItem>(EquipmentSlot[] slots, IList<TItem> items,
            Predicate<TItem>? predicate, Predicate<ContainerCollection>? goDeeperPredicate) where TItem : Item
        {
            foreach (var slot in slots)
            foreach (var item in Inventory.Equipment.GetSlot(slot).Items.OfType<TItem>())
            {
                if (predicate?.Invoke(item) != false) items.Add(item);
            }
        }
        public IEnumerable<TItem> GetReachableItemsOfType<TItem>(Predicate<TItem>? predicate) where TItem : Item
        {
            var items = new List<TItem>();
            GetReachableItemsOfTypeNonAlloc(items, predicate);
            return items;
        }
        public void GetReachableItemsOfTypeNonAlloc<TItem>(IList<TItem> items, Predicate<TItem>? predicate) where TItem : Item =>
            GetAcceptableItemsNonAlloc(Inventory.FastAccessSlots, items, predicate, null);
    }

    public enum EBoundItem { ItemG, ItemV, Item1, Item2, Item3, Item4, Item5, Item6, Item7, Item8, Item9, Item10 }
    public sealed class FastAccess
    {
        public Dictionary<EBoundItem, Item> BoundItems { get; } = [];
        public Item? GetBoundItem(EBoundItem key) => BoundItems.GetValueOrDefault(key);
    }
    public sealed record BindResult(Item Item, EBoundItem Key, bool Succeeded)
    {
        public static BindResult Run(OfflineInventoryController controller, Item item, EBoundItem key, bool simulate) =>
            new(item, key, simulate && controller.CanBind(item));
    }
    public sealed class OfflineInventoryController(string profileId) : InventoryController(15)
    {
        public Profile Profile { get; } = new(profileId);
        public Func<Item, bool> CanBind = _ => true;
        public int Transactions;
        public bool TryRunNetworkTransaction(BindResult bind)
        {
            if (!bind.Succeeded) throw new InvalidOperationException("Rejected bind submitted");
            Transactions++;
            Inventory.FastAccess.BoundItems.Add(bind.Key, bind.Item);
            return true;
        }
    }
}

namespace EFT
{
    public enum EPlayerSide { Usec, Bear, Savage }
    public sealed record Profile(string ProfileId);
    public sealed class LocalPlayer
    {
        public InventoryController InventoryController = null!;
        public string ProfileId = "pmc";
        public bool IsYourPlayer = true, IsAI;
        public EPlayerSide Side;
        public void OnGameSessionEnd() { }
    }
    public sealed record MainMenuShowOperation(OfflineInventoryController InventoryController)
    {
        public void ShowMenuScreen() { }
    }
}

namespace UseItemsAnywhere
{
    internal static class Plugin
    {
        internal static Logger LogSource { get; } = new();
        internal sealed class Logger { public void LogWarning(string text) => throw new InvalidOperationException(text); }
    }
    internal sealed class Setting<T>(T value) { internal T Value = value; }
    internal static class Configuration
    {
        internal static readonly Integration.TestRules ActiveRules = new();
        internal static Setting<List<EFT.InventoryLogic.EquipmentSlot>> ReloadSlots = new([]), GrenadeThrowSlots = new([]);
    }
}

// Only identities for the production transpiler's routing. Actual call sites and
// signatures are inspected separately in the installed assembly with Cecil.
namespace EFT
{
    public class FirearmHandsInputTranslator
    {
        public void Reload() { }
        public void ReloadBarrels() { }
        public void ReloadRevolverDrum() { }
        public void ReloadWithAmmo() { }
        public void ReloadExternalMagazine() { }
        public class CG_LoadAmmoToChamber { public void method_0() { } }
    }
    public class PlayerInputTranslator { public void vmethod_1() { } }
}
namespace EFT.UI
{
    public class ItemUiContext { public void FindSuitableMagazine() { } }
    public class AmmoSelector
    {
        public class CG_FindAmmoForWeapon
        {
            public void method_0() { }
            public void method_6() { }
        }
    }
}
public class BotReload { public void GetMagazineForReload() { } public void AddAmmoToMagazines() { } }
public class BotReloadOnlyBarrel { public void CanReload() { } }
public class BotReloadRevolver { public void CanReload() { } }

namespace UseItemsAnywhere.Integration
{
    internal enum ItemCategory { Reload, Grenades }
    internal static class CoopRuntime
    {
        internal static bool FeaturesEnabled = true;
        internal static bool IsHeadless;
        internal static object? LocalGameOwner = new();
    }
    internal sealed class TestRules
    {
        internal IReadOnlyList<EFT.InventoryLogic.EquipmentSlot> Slots(ItemCategory category) => category == ItemCategory.Reload ? Configuration.ReloadSlots.Value : Configuration.GrenadeThrowSlots.Value;
    }
}

namespace SPT.Reflection.Patching
{
    public abstract class ModulePatch { protected abstract System.Reflection.MethodBase GetTargetMethod(); }
    public class PatchPrefixAttribute : Attribute { }
    public class PatchPostfixAttribute : Attribute { }
}
