using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.Integration;
using Native = Il2CppSystem.Collections.Generic;

namespace UseItemsAnywhere.Patches;

internal sealed class ContainerSlotsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.PropertyGetter(typeof(InventoryEquipment), nameof(InventoryEquipment.ContainerSlots));

    [PatchPrefix]
    internal static bool PatchPrefix(InventoryEquipment __instance, ref Native.IReadOnlyList<Slot> __result)
    {
        if (!CoopRuntime.FeaturesEnabled) return true;
        __result = InventorySlotQueries.GetSlots(__instance,
            [EquipmentSlot.Backpack, EquipmentSlot.TacticalVest, EquipmentSlot.Pockets,
                EquipmentSlot.ArmBand, EquipmentSlot.SecuredContainer]);
        return false;
    }
}
