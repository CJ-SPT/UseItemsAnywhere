using EFT;
using EFT.InventoryLogic;
using UseItemsAnywhere.Integration;
using UseItemsAnywhere.Patches;
using static EFT.InventoryLogic.EBoundItem;
using static EFT.InventoryLogic.EquipmentSlot;

internal static class RaidBindingTests
{
    internal static void Run(Action<bool, string> check)
    {
        CoopRuntime.FeaturesEnabled = true;
        var player = new LocalPlayer { InventoryController = new InventoryController(15) };
        var raid = player.InventoryController.Inventory.FastAccess.BoundItems;
        raid[Item4] = new Item("afak-1");

        static OfflineInventoryController Menu(string profile = "pmc") => new(profile);
        static Item Equip(OfflineInventoryController controller, EquipmentSlot slot, string id)
        {
            var item = new Item(id);
            var container = controller.Inventory.Equipment._cachedSlots[(int)slot] ??= new Slot();
            container.Items.Add(item);
            return item;
        }
        static void Activate(OfflineInventoryController controller) =>
            RestoreRaidBindingsPatch.Postfix(new MainMenuShowOperation(controller));
        void Capture() => CaptureRaidBindingsPatch.Prefix(player);

        Capture();
        var menu = Menu();
        var afak = Equip(menu, SecuredContainer, "afak-1");
        var bindings = menu.Inventory.FastAccess.BoundItems;
        Activate(menu);
        check(bindings.GetValueOrDefault(Item4) == afak && menu.Transactions == 1,
            "An empty post-death panel binds 4 to the retained AFAK in the new inventory");
        bindings.Clear();
        Activate(menu);
        check(bindings.Count == 0 && menu.Transactions == 1, "A later profile reload respects a manual unbind");

        Capture();
        bindings[Item4] = afak;
        Activate(menu);
        check(menu.Transactions == 1, "Extraction with an intact binding does not submit it again");
        Capture();
        bindings[Item4] = new Item("other");
        Activate(menu);
        check(bindings[Item4].Id == "other" && menu.Transactions == 1, "An occupied key is never overwritten");
        Capture();
        bindings.Clear();
        bindings[Item5] = afak;
        Activate(menu);
        check(bindings.Count == 1 && bindings[Item5] == afak, "The same item rebound to another key wins");

        Capture();
        var replacement = Menu();
        Equip(replacement, SecuredContainer, "afak-2");
        Activate(replacement);
        check(replacement.Transactions == 0, "A consumed or lost AFAK is never replaced with a different AFAK");
        Capture();
        var other = Menu("other-pmc");
        Equip(other, SecuredContainer, "afak-1");
        Activate(other);
        bindings.Clear();
        Activate(menu);
        check(other.Transactions == 0 && menu.Transactions == 1, "Switching profiles discards the pending bindings");

        raid[Item3] = new Item("reserved");
        raid[Item5] = new Item("pocket");
        raid[Item6] = new Item("backpack");
        raid[Item10] = new Item("armband");
        Equip(menu, SecuredContainer, "reserved");
        Equip(menu, Pockets, "pocket");
        Equip(menu, Backpack, "backpack");
        Equip(menu, ArmBand, "armband");
        menu.CanBind = item => item != afak;
        Capture();
        Activate(menu);
        check(bindings.Count == 2 && bindings[Item6].Id == "backpack" && bindings[Item10].Id == "armband",
            "Honor rejected binds, vanilla slots and reserved keys while restoring allowed items through key 0");

        raid.Clear();
        Capture();
        check(RaidItemBindings.Pending == null, "No stale replay after unbinding during a raid");
        raid[Item4] = afak;
        player.Side = EPlayerSide.Savage;
        Capture();
        check(RaidItemBindings.Pending == null, "No Scav bindings carried to the PMC");
        player.Side = EPlayerSide.Usec;
        CoopRuntime.IsHeadless = true;
        Capture();
        check(RaidItemBindings.Pending == null, "Headless clients never capture bindings");
        CoopRuntime.IsHeadless = false;
        CoopRuntime.FeaturesEnabled = false;
        Capture();
        check(RaidItemBindings.Pending == null, "A disabled session cannot create pending bindings");
        CoopRuntime.FeaturesEnabled = true;
        Capture();
        var pending = RaidItemBindings.Pending;
        player.IsYourPlayer = false;
        Capture();
        player.IsYourPlayer = true;
        player.IsAI = true;
        Capture();
        check(pending != null && ReferenceEquals(pending, RaidItemBindings.Pending),
            "Remote and AI callbacks cannot replace the local snapshot");
        CoopRuntime.FeaturesEnabled = false;
        Activate(Menu());
        check(RaidItemBindings.Pending == null, "Discard pending bindings if features become disabled");
    }
}
