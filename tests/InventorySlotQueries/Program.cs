using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using Mono.Cecil;
using UseItemsAnywhere;
using UseItemsAnywhere.Integration;
using UseItemsAnywhere.Patches;
using Native = Il2CppSystem.Collections.Generic;
using SlotArray = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<EFT.InventoryLogic.EquipmentSlot>;

var checks = 0;
void Check(bool passed, string description)
{
    checks++;
    if (!passed) throw new InvalidOperationException(description);
}

var player = new Player.PlayerOwnerInventoryController(15);
var bot = new Player.PlayerInventoryController(14);
CoopRuntime.LocalPlayer = player.Player;
var rules = Configuration.ActiveRules;
rules.Reload = [EquipmentSlot.Backpack, EquipmentSlot.SecuredContainer, EquipmentSlot.ArmBand,
    EquipmentSlot.Pockets, EquipmentSlot.TacticalVest];
rules.Grenades = [EquipmentSlot.ArmBand, EquipmentSlot.Backpack];
foreach (var owner in new Player.PlayerInventoryController[] { player, bot })
foreach (var slot in rules.Reload)
{
    var equipment = owner.Inventory.Equipment;
    if ((int)slot >= equipment._cachedSlots.Length) continue;
    var container = equipment._cachedSlots[(int)slot] = new Slot();
    container.Items.AddRange([new Magazine(slot.ToString()), new Ammo(slot.ToString()), new ThrowWeap(slot.ToString())]);
}

EquipmentSlot[] original = [EquipmentSlot.Pockets, EquipmentSlot.TacticalVest, EquipmentSlot.ArmBand, (EquipmentSlot)99];
var shared = Inventory.FastAccessSlots = original;
SlotArray Query<T>(Player.PlayerInventoryController controller, Native.List<T> results, Predicate<T>? predicate = null,
    ItemCategory category = ItemCategory.Reload)
{
    var state = controller == bot
        ? InventorySlotScope.Enter(controller.Player, null)
        : InventorySlotScope.Enter(controller.Player, category);
    try
    {
        var slots = Inventory.FastAccessSlots;
        foreach (var slot in slots)
        foreach (var item in controller.Inventory.Equipment.GetSlot(slot).Items.OfType<T>())
            if (predicate?.Invoke(item) != false) results.Add(item);
        return slots;
    }
    finally
    {
        state?.Restore();
    }
}

var mags = new Native.List<Magazine>();
Query(player, mags);
Check(mags.Select(m => m.Id).SequenceEqual(rules.Reload.Select(s => s.ToString())), "All player slots in configured order");
Check(Inventory.FastAccessSlots == shared, "Original native array restored");
var ui = InventorySlotScope.Enter(player);
Check(Inventory.FastAccessSlots.SequenceEqual(rules.Reload), "UI controller resolves the local player");
Check(InventorySlotScope.Enter(player.Player) == null, "Identical nested reload needs no replacement");
ui?.Restore();
var ammo = new Native.List<Ammo>();
Query(player, ammo, a => a.Id == "ArmBand");
Check(ammo.Single().Id == "ArmBand", "Loose ammo keeps predicate");
var grenades = new Native.List<ThrowWeap>();
Query(player, grenades, g => g.Id != "Backpack", ItemCategory.Grenades);
Check(grenades.Single().Id == "ArmBand", "Grenades keep separate slots and predicate");

var nested = 0;
Query(player, mags, _ =>
{
    var botMags = new Native.List<Magazine> { new("sentinel") };
    Query(bot, botMags);
    Check(botMags.Select(m => m.Id).SequenceEqual(["sentinel", "Pockets", "TacticalVest"]),
        "Nested bot search appends only native slots present on the bot");
    Check(Inventory.FastAccessSlots.SequenceEqual(rules.Reload), "Nested lookup restores the outer reload slots");
    nested++;
    return true;
});
Check(nested == 5, "Nested bot lookups exercised");
var threw = false;
try { Query(player, mags, _ => throw new InvalidOperationException("predicate")); }
catch (InvalidOperationException error) when (error.Message == "predicate") { threw = true; }
Check(threw && shared == Inventory.FastAccessSlots && shared.SequenceEqual(original), "No shared mutation on exception");
rules.Reload = [];
Check(Query(player, mags).Count == 0, "Empty configuration stays empty");
EquipmentSlot[] weird = [(EquipmentSlot)(-1), EquipmentSlot.Pockets, EquipmentSlot.Dogtag, EquipmentSlot.Pockets,
    EquipmentSlot.ArmBand, (EquipmentSlot)99, EquipmentSlot.TacticalVest];
var gear = bot.Inventory.Equipment;
Check(InventorySlotQueries.SelectExistingSlots(weird, gear._cachedSlots)
    .SequenceEqual([EquipmentSlot.Pockets, EquipmentSlot.TacticalVest]), "Invalid, missing and duplicate slots filtered in order");
Check(InventorySlotQueries.SelectExistingSlots(weird, null).Length == 0, "Uninitialized cache is safe");

Native.IReadOnlyList<Slot> result = new Native.List<Slot>();
Check(!ContainerSlotsPatch.PatchPrefix(gear, ref result) && result.Count == 4, "Bot container getter skips missing slots");
Check(!GrenadeThrowingSlotsPatch.PatchPrefix(gear, ref result) && result.Count == 1, "Bot grenade getter skips missing slots");
PaymentSlotsPatch.Prefix(bot, out var outer);
var payment = gear._paymentSlots;
Check(payment?.Count == 4, "Payment cache skips missing slots");
PaymentSlotsPatch.Prefix(bot, out var inner);
PaymentSlotsPatch.Restore(inner);
Check(gear._paymentSlots == payment, "Nested purchase restores outer cache");
PaymentSlotsPatch.Restore(outer);
Check(gear._paymentSlots == null, "Purchase restores uninitialized cache");
CoopRuntime.FeaturesEnabled = false;
var previous = result;
PaymentSlotsPatch.Prefix(bot, out var disabled);
Check(disabled == null && gear._paymentSlots == null && ContainerSlotsPatch.PatchPrefix(gear, ref result)
    && GrenadeThrowingSlotsPatch.PatchPrefix(gear, ref result) && result == previous, "Disabled patches leave native caches alone");
Check(Query(player, mags).SequenceEqual(original[..3]), "Disabled query filters invalid slots without applying personal rules");

RaidBindingTests.Run(Check);

// Inspect actual GameLibs metadata without loading Unity or running any game code.
var paths = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
    .ToDictionary(a => a.Key, a => a.Value!);
using var game = ModuleDefinition.ReadModule(paths["GameLibsPath"]);
using var plugin = ModuleDefinition.ReadModule(paths["PluginPath"]);
Check(!plugin.AssemblyReferences.Any(a => a.Name.StartsWith("Fika")), "Core has no Fika dependency");
Check(!plugin.GetTypeReferences().Any(t => t.FullName == "UnityEngine.UI.VertexHelper")
    && !plugin.GetTypes().SelectMany(t => t.Methods).Any(m => m.Name == "OnPopulateMesh"),
    "Wheel must never call VertexHelper from a managed mesh callback on IL2CPP");
Check(plugin.GetMemberReferences().Any(m => m.DeclaringType.FullName == "UnityEngine.UI.Image" && m.Name == "set_fillAmount"),
    "Native wheel fill is present");
var actions = new HashSet<string>();
foreach (var patch in plugin.GetTypes().Where(t => t.BaseType?.Name == "ModulePatch"))
{
    var target = patch.Methods.Single(m => m.Name == "GetTargetMethod").Body.Instructions;
    var owner = target.Select(i => i.Operand).OfType<TypeReference>().First();
    var name = target.Select(i => i.Operand).OfType<string>().Single();
    var method = game.GetType(owner.FullName).Methods.Single(m => m.Name == name || m.Name == "get_" + name);
    // A closed Magazine hook also captures Meds/FoodDrink on IL2CPP. Checking
    // the prefix's list type cannot repair the original method's type context.
    Check(!method.HasGenericParameters && !method.DeclaringType.HasGenericParameters,
        $"No shared generic target for {patch.Name}");
    Check(!method.CustomAttributes.Any(a => a.AttributeType.Name == "InlinedIntoAttribute"),
        $"No inlined target for {patch.Name}");
    if (patch.Methods.Any(m => m.Parameters.Any(p => p.ParameterType.GetElementType().Name == "InventorySlotScope")))
    {
        Check(patch.Methods.Any(m => m.CustomAttributes.Any(a => a.AttributeType.Name == "PatchFinalizerAttribute")),
            $"Restore slot selection in {patch.Name}");
        actions.Add(method.Name);
    }
}
foreach (var name in new[] { "Reload", "QuickReload", "ReloadWithAmmo", "ReloadBarrels", "ReloadRevolverDrum",
    "ReloadExternalMagazine", "LoadAmmoToChamber", "FindAmmoForWeapon", "FindSuitableMagazine",
    "SetRandomGrenadeInHands", "GetMagazineForReload", "AddAmmoToMagazines", "CanReload" })
    Check(actions.Contains(name), $"Covered inventory action {name}");
var purchase = game.GetType("EFT.InventoryLogic.ItemManipulator").Methods.Single(m => m.Name == "PurchaseTraderService");
Check(purchase.Parameters.Any(p => p.Name == "inventoryController" && p.ParameterType.Name == "InventoryController"),
    "Trader service exposes the correct inventory");
Console.WriteLine($"PASS: {checks} inventory query, isolation, cache, raid binding and GameLibs contract checks.");
