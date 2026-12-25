using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using UseItemsAnywhere.Integration;

namespace UseItemsAnywhere.Patches;

// SPT can clear the whole fast panel on death, including items the PMC keeps.
// Only IDs survive the profile reload. Never keep the raid's item wrappers.
internal sealed class RaidItemBindings(string profileId, Dictionary<EBoundItem, string> bindings)
{
    private static readonly EquipmentSlot[] ExtraSlots =
        [EquipmentSlot.SecuredContainer, EquipmentSlot.Backpack, EquipmentSlot.ArmBand];

    internal static RaidItemBindings? Pending;

    internal static RaidItemBindings? Capture(LocalPlayer player)
    {
        if (CoopRuntime.IsHeadless || !CoopRuntime.FeaturesEnabled || player.Side == EPlayerSide.Savage
            || string.IsNullOrEmpty(player.ProfileId)
            || player.InventoryController?.Inventory?.FastAccess?.BoundItems is not { } bound) return null;

        var items = new Dictionary<EBoundItem, string>();
        for (var key = EBoundItem.Item4; key <= EBoundItem.Item10; key++)
        {
            if (bound.TryGetValue(key, out var item) && !string.IsNullOrEmpty(item?.Id))
                items.Add(key, item.Id);
        }
        return items.Count == 0 ? null : new RaidItemBindings(player.ProfileId, items);
    }

    internal void Restore(OfflineInventoryController? controller)
    {
        if (CoopRuntime.IsHeadless || !CoopRuntime.FeaturesEnabled || controller?.Profile?.ProfileId != profileId
            || controller.Inventory?.FastAccess is not { } panel) return;

        Item[]? equipped = null;
        foreach (var (key, id) in bindings)
        {
            if (panel.GetBoundItem(key) != null) continue;
            equipped ??= controller.Inventory.GetItemsInSlots(
                InventorySlotQueries.SelectExistingSlots(ExtraSlots, controller.Inventory.Equipment._cachedSlots)).ToArray();
            var item = equipped.FirstOrDefault(candidate => candidate?.Id == id);
            if (item == null || panel.BoundItems.ContainsValue(item)) continue;

            // Let EFT validate the current slot rules and send the normal bind event to SPT.
            var bind = BindResult.Run(controller, item, key, simulate: true);
            if (bind.Succeeded) _ = controller.TryRunNetworkTransaction(bind);
        }
    }
}

internal sealed class CaptureRaidBindingsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(LocalPlayer), nameof(LocalPlayer.OnGameSessionEnd));

    [PatchPrefix]
    internal static void Prefix(LocalPlayer __instance)
    {
        // IsLocalPlayer requires a living player, which would exclude death exits.
        if (!__instance.IsYourPlayer || __instance.IsAI || CoopRuntime.LocalGameOwner == null) return;
        RaidItemBindings.Pending = null;
        try
        {
            RaidItemBindings.Pending = RaidItemBindings.Capture(__instance);
        }
        catch (Exception error)
        {
            Plugin.LogSource?.LogWarning($"Could not read raid hotkeys: {error.Message}");
        }
    }
}

internal sealed class RestoreRaidBindingsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(MainMenuShowOperation), nameof(MainMenuShowOperation.ShowMenuScreen));

    [PatchPostfix]
    internal static void Postfix(MainMenuShowOperation __instance)
    {
        // Consume once, before any transaction can trigger another profile reload.
        var pending = RaidItemBindings.Pending;
        RaidItemBindings.Pending = null;
        if (pending == null) return;
        try
        {
            pending.Restore(__instance.InventoryController);
        }
        catch (Exception error)
        {
            Plugin.LogSource?.LogWarning($"Could not restore raid hotkeys: {error.Message}");
        }
    }
}
