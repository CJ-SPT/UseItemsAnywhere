using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using SPTushonka.Reflection.Il2Cpp;
using UseItemsAnywhere.Patches;

namespace UseItemsAnywhere.Extensions;

public static class InventoryExtensions
{
    internal static IEnumerable<Item> GetItemsInSlots(this Inventory inventory, IEnumerable<EquipmentSlot> slots)
    {
        var available = InventorySlotQueries.SelectExistingSlots(slots, inventory.Equipment._cachedSlots);
        return inventory.GetItemsInSlots(available.ToIl2CppList());
    }

    public static bool SlotsContainItem(this Inventory inventory, IEnumerable<EquipmentSlot> slots, Item item)
    {
        return inventory.GetItemsInSlots(slots).Contains(item);
    }
}