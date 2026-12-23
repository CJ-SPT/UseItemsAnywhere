using System.Linq;
using EFT;
using EFT.InventoryLogic;
using UseItemsAnywhere.Integration;
using SlotArray = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<EFT.InventoryLogic.EquipmentSlot>;

namespace UseItemsAnywhere.Patches;

// The native actions read a static slot array. Swap in a fresh array only for
// the synchronous action and restore the exact previous reference in its
// finalizer. Never edit another mod's array or pad a short array with Dogtag.
internal sealed class InventorySlotScope
{
    private static InventorySlotScope? _active;
    private readonly InventorySlotScope? _parent = _active;
    private readonly SlotArray _previous = Inventory.FastAccessSlots;
    private readonly SlotArray _native;

    private InventorySlotScope(EquipmentSlot[] slots)
    {
        _native = _parent?._native ?? _previous;
        Inventory.FastAccessSlots = slots;
        _active = this;
    }

    internal static InventorySlotScope? Enter(InventoryController? controller) =>
        Enter(controller?.TryCast<Player.PlayerInventoryController>()?.Player);

    internal static InventorySlotScope? Enter(Player? player, ItemCategory? category = ItemCategory.Reload)
    {
        if (player?.InventoryController?.Inventory?.Equipment is not { } equipment
            || Inventory.FastAccessSlots is not { } current) return null;

        // A nested bot query must use the original selection, never the
        // temporarily expanded player slots. Filter it against the bot's cache.
        var requested = category.HasValue && CoopRuntime.FeaturesEnabled && CoopRuntime.IsLocalPlayer(player)
            ? Configuration.ActiveRules.Slots(category.Value)
            : _active?._native ?? current;
        var slots = InventorySlotQueries.SelectExistingSlots(requested, equipment._cachedSlots);
        return current.SequenceEqual(slots) ? null : new InventorySlotScope(slots);
    }

    internal void Restore()
    {
        Inventory.FastAccessSlots = _previous;
        _active = _parent;
    }
}
