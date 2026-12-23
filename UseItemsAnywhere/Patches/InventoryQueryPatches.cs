using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.Integration;

namespace UseItemsAnywhere.Patches;

// Hook only concrete actions. A patch on GetAcceptableItemsNonAlloc<Magazine>
// makes IL2CPP use the magazine method context for unrelated lists (including
// meds and food), even when the prefix lets the original method run.
// The selection callbacks can run after the input method has returned.
internal sealed class ReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.Reload));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ReloadBarrelsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.ReloadBarrels));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ReloadRevolverDrumPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.ReloadRevolverDrum));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ReloadWithAmmoPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.ReloadWithAmmo));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ReloadExternalMagazinePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.ReloadExternalMagazine));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class QuickReloadPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.QuickReload));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class LoadAmmoToChamberPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.LoadAmmoToChamber));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ChamberAmmoPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator.__c__DisplayClass26_0), nameof(FirearmHandsInputTranslator.__c__DisplayClass26_0.Method_Internal_Boolean_Weapon_0));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator.__c__DisplayClass26_0 __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance.__4__this._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class ChamberSelectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator.__c__DisplayClass26_0), nameof(FirearmHandsInputTranslator.__c__DisplayClass26_0.Method_Internal_Void_List_1_Ammo_Weapon_0));

    [PatchPrefix]
    private static void Prefix(FirearmHandsInputTranslator.__c__DisplayClass26_0 __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance.__4__this._player);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class GrenadeInputPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(PlayerInputTranslator), nameof(PlayerInputTranslator.SetRandomGrenadeInHands));

    [PatchPrefix]
    private static void Prefix(PlayerInputTranslator __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player, ItemCategory.Grenades);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class FindSuitableMagazinePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(ItemUiContext), nameof(ItemUiContext.FindSuitableMagazine));

    [PatchPrefix]
    private static void Prefix(ItemUiContext __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._inventoryController);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class FindAmmoForWeaponPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(AmmoSelector), nameof(AmmoSelector.FindAmmoForWeapon));

    [PatchPrefix]
    private static void Prefix(InventoryController controller, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(controller);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class MagazineSelectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(AmmoSelector.__c__DisplayClass19_0), nameof(AmmoSelector.__c__DisplayClass19_0.Method_Internal_IEnumerable_1_Item_PDM_0));

    [PatchPrefix]
    private static void Prefix(AmmoSelector.__c__DisplayClass19_0 __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance.controller);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class AlternateMagazineSelectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(AmmoSelector.__c__DisplayClass19_0), nameof(AmmoSelector.__c__DisplayClass19_0.Method_Internal_IEnumerable_1_Item_PDM_1));

    [PatchPrefix]
    private static void Prefix(AmmoSelector.__c__DisplayClass19_0 __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance.controller);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class AmmoSelectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(AmmoSelector.__c__DisplayClass19_0), nameof(AmmoSelector.__c__DisplayClass19_0.Method_Internal_IEnumerable_1_Ammo_0));

    [PatchPrefix]
    private static void Prefix(AmmoSelector.__c__DisplayClass19_0 __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance.controller);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class BotMagazinePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(BotReload), nameof(BotReload.GetMagazineForReload));

    [PatchPrefix]
    private static void Prefix(BotReload __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player, null);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class BotAmmoPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(BotReload), nameof(BotReload.AddAmmoToMagazines));

    [PatchPrefix]
    private static void Prefix(BotReload __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player, null);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class BotBarrelPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(BotReloadOnlyBarrel), nameof(BotReloadOnlyBarrel.CanReload));

    [PatchPrefix]
    private static void Prefix(BotReloadOnlyBarrel __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player, null);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}

internal sealed class BotRevolverPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(BotReloadRevolver), nameof(BotReloadRevolver.CanReload));

    [PatchPrefix]
    private static void Prefix(BotReloadRevolver __instance, out InventorySlotScope? __state) =>
        __state = InventorySlotScope.Enter(__instance._player, null);

    [PatchFinalizer]
    private static void Restore(InventorySlotScope? __state) => __state?.Restore();
}
