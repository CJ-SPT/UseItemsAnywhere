using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.Integration;
using Native = Il2CppSystem.Collections.Generic;

namespace UseItemsAnywhere.Patches;

// Build 48982 inlines PaymentSlots at its only call site. Keep the temporary
// payment cache local to this purchase, including nested calls and failures.
internal sealed class PaymentSlotsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemManipulator), nameof(ItemManipulator.PurchaseTraderService));

    internal sealed record PaymentState(InventoryEquipment Equipment, Native.IReadOnlyList<Slot>? Previous);

    [PatchPrefix]
    internal static void Prefix(InventoryController inventoryController, out PaymentState? __state)
    {
        __state = null;
        if (!CoopRuntime.FeaturesEnabled || inventoryController?.Inventory?.Equipment is not { } equipment) return;

        __state = new PaymentState(equipment, equipment._paymentSlots);
        equipment._paymentSlots = InventorySlotQueries.GetSlots(equipment,
            [EquipmentSlot.Backpack, EquipmentSlot.TacticalVest, EquipmentSlot.Pockets,
                EquipmentSlot.SecuredContainer, EquipmentSlot.ArmBand]);
    }

    [PatchFinalizer]
    internal static void Restore(PaymentState? __state)
    {
        if (__state != null) __state.Equipment._paymentSlots = __state.Previous;
    }
}
