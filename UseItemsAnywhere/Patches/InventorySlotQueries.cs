using System.Collections.Generic;
using EFT.InventoryLogic;
using Native = Il2CppSystem.Collections.Generic;

namespace UseItemsAnywhere.Patches;

internal static class InventorySlotQueries
{
    internal static Slot? ExistingSlot(InventoryEquipment equipment, EquipmentSlot slot)
    {
        var cache = equipment._cachedSlots;
        var index = (int)slot;
        return cache != null && index >= 0 && index < cache.Length ? cache[index] : null;
    }

    // Bots and modded equipment can have shorter caches or unpopulated slots.
    internal static EquipmentSlot[] SelectExistingSlots(IEnumerable<EquipmentSlot> requestedSlots,
        IReadOnlyList<Slot>? cachedSlots)
    {
        if (cachedSlots == null) return [];
        var result = new List<EquipmentSlot>();
        foreach (var slot in requestedSlots)
        {
            var index = (int)slot;
            if (index >= 0 && index < cachedSlots.Count && cachedSlots[index] != null && !result.Contains(slot))
                result.Add(slot);
        }
        return result.ToArray();
    }

    internal static Native.List<Slot> GetSlots(InventoryEquipment equipment, IEnumerable<EquipmentSlot> slots)
    {
        var result = new Native.List<Slot>();
        foreach (var slot in slots)
        {
            var existing = ExistingSlot(equipment, slot);
            if (existing != null && !result.Contains(existing)) result.Add(existing);
        }
        return result;
    }
}
