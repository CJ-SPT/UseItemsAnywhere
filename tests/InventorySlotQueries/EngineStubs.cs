using System.Reflection;
using EFT.InventoryLogic;

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public sealed class Il2CppStructArray<T>(T[] values) : List<T>(values)
    {
        public static implicit operator Il2CppStructArray<T>(T[] values) => new(values);
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public interface IReadOnlyList<T> : System.Collections.Generic.IReadOnlyList<T> { }
    public sealed class List<T> : System.Collections.Generic.List<T>, IReadOnlyList<T> { }
}

namespace EFT.InventoryLogic
{
    public enum EquipmentSlot { Backpack = 4, SecuredContainer = 5, TacticalVest = 6, Pockets = 8, Dogtag = 13, ArmBand = 14 }
    public class Item(string id) { public string Id { get; } = id; }
    public sealed class Ammo(string id) : Item(id);
    public sealed class Magazine(string id) : Item(id);
    public sealed class ThrowWeap(string id) : Item(id);
    public sealed class Slot { public List<Item> Items { get; } = []; }
    public sealed class InventoryEquipment(int size)
    {
        public Slot[] _cachedSlots = new Slot[size];
        public Il2CppSystem.Collections.Generic.IReadOnlyList<Slot>? _paymentSlots;
        public IReadOnlyList<Slot> ContainerSlots => [];
        public IReadOnlyList<Slot> GrenadeThrowingSlots => [];
        public Slot GetSlot(EquipmentSlot slot) => _cachedSlots[(int)slot];
    }
    public sealed class Inventory(int size)
    {
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<EquipmentSlot> FastAccessSlots = Array.Empty<EquipmentSlot>();
        public InventoryEquipment Equipment { get; } = new(size);
        public FastAccess FastAccess { get; } = new();
        public IEnumerable<Item> GetItemsInSlots(Il2CppSystem.Collections.Generic.List<EquipmentSlot> slots) =>
            slots.SelectMany(slot => Equipment.GetSlot(slot).Items);
    }
    public class InventoryController(int size)
    {
        public Inventory Inventory { get; } = new(size);
        public T? TryCast<T>() where T : class => this as T;
    }
    public static class ItemManipulator { public static void PurchaseTraderService() { } }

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
    public sealed class LocalPlayer : Player
    {
        public string ProfileId = "pmc";
        public bool IsYourPlayer = true, IsAI;
        public EPlayerSide Side;
        public void OnGameSessionEnd() { }
    }
    public sealed record MainMenuShowOperation(OfflineInventoryController InventoryController)
    {
        public void ActivatePreparedProfile() { }
    }
    public class Player
    {
        public InventoryController InventoryController = null!;
        public class PlayerInventoryController : InventoryController
        {
            public Player Player { get; }
            public PlayerInventoryController(int size) : base(size) => Player = new Player { InventoryController = this };
        }
        public sealed class PlayerOwnerInventoryController(int size) : PlayerInventoryController(size);
    }
}

namespace UseItemsAnywhere
{
    internal static class Plugin
    {
        internal static Logger LogSource { get; } = new();
        internal sealed class Logger { public void LogWarning(string text) => throw new InvalidOperationException(text); }
    }
    internal static class Configuration
    {
        internal static readonly Integration.TestRules ActiveRules = new();
    }
}

namespace UseItemsAnywhere.Integration
{
    internal enum ItemCategory { Reload, Grenades }
    internal static class CoopRuntime
    {
        internal static bool FeaturesEnabled = true;
        internal static bool IsHeadless;
        internal static object? LocalGameOwner = new();
        internal static EFT.Player? LocalPlayer;
        internal static bool IsLocalPlayer(EFT.Player? player) => player != null && player == LocalPlayer;
    }
    internal sealed class TestRules
    {
        internal EquipmentSlot[] Reload = [], Grenades = [];
        internal IReadOnlyList<EquipmentSlot> Slots(ItemCategory category) => category == ItemCategory.Reload ? Reload : Grenades;
    }
}

namespace HarmonyLib
{
    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name) => type.GetMethod(name)!;
        public static MethodInfo DeclaredMethod(Type type, string name) => type.GetMethod(name)!;
        public static MethodInfo PropertyGetter(Type type, string name) => type.GetProperty(name)!.GetMethod!;
    }
}

namespace SPTushonka.Reflection.Patching
{
    public abstract class ModulePatch { protected abstract MethodBase GetTargetMethod(); }
    public class PatchPrefixAttribute : Attribute { }
    public class PatchPostfixAttribute : Attribute { }
    public class PatchFinalizerAttribute : Attribute { }
}

namespace SPTushonka.Reflection.Il2Cpp
{
    public static class ListExtensions
    {
        public static Il2CppSystem.Collections.Generic.List<T> ToIl2CppList<T>(this IEnumerable<T> items) => [..items];
    }
}
