using System.Linq;
using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.Integration;

namespace UseItemsAnywhere.Patches;

internal class GetThrowablePriorityGrenadesListPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(InventoryExtension),
            nameof(InventoryExtension.GetThrowablePriorityGrenadesList)
        );
    }

    [PatchPrefix]
    public static bool PatchPrefix(
        ref List<ThrowWeap> __result,
        InventoryController inventoryController
    )
    {
        if (!CoopRuntime.FeaturesEnabled) return true;

        var containers = Configuration.ActiveRules.Slots(ItemCategory.Grenades)
            .Select(slot => InventorySlotQueries.ExistingSlot(inventoryController.Inventory.Equipment, slot)?.ContainedItem)
            .OfType<CompoundItem>()
            .Distinct()
            .ToIl2CppList();

        var grenades = containers.GetTopLevelItems()
            .OfType<ThrowWeap>()
            .Where(inventoryController.Examined)
            .ToList();

        grenades.Sort(InventoryExtension.__c.__9._GetThrowablePriorityGrenadesList_b__29_0);

        __result = grenades.ToIl2CppList();
        return false;
    }
}
