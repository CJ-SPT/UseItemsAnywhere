using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.Integration;
using Native = Il2CppSystem.Collections.Generic;

namespace UseItemsAnywhere.Patches;

internal sealed class GrenadeThrowingSlotsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(InventoryEquipment), nameof(InventoryEquipment.GrenadeThrowingSlots));

    [PatchPrefix]
    internal static bool PatchPrefix(InventoryEquipment __instance, ref Native.IReadOnlyList<Slot> __result)
    {
        if (!CoopRuntime.FeaturesEnabled) return true;
        __result = InventorySlotQueries.GetSlots(__instance, Configuration.ActiveRules.Slots(ItemCategory.Grenades));
        return false;
    }
}
