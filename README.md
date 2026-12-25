# Use Items Anywhere

[Version 3.0.1](docs/release-notes/3.0.1.md) supports SPT 4.1.x and 5.0.x in separate ZIPs. This branch targets SPT 4.1.x and EFT build 40743. Download the [release](https://github.com/CJ-SPT/UseItemsAnywhere/releases/latest) for your SPT version and extract only that core ZIP into the game directory. For co-op, install the [Fika add-on](docs/fika.md) on every client and host.

Hold **H** for the item wheel and **Left Alt + H** for weapon devices. Configure allowed slots, access delays and [category positions](docs/category-slots.md) in the BepInEx settings.

For example, to bind an AFAK in your secure container to **4**, enable **Secured Container** under **Meds Slots**. When you return to the menu after a PMC raid, the mod restores missing hotkeys **4–0** for items still in your secure container, backpack or armband. The same item must still be eligible and the key must be free. A replacement AFAK needs its own binding.

## Building

Run `dotnet build UseItemsAnywhere/UseItemsAnywhere.csproj -c Release -p:DeployOnBuild=false` from the repository root to build the core ZIP in `artifacts/packages/Release/`. See the [build instructions](docs/fika.md#build-and-packaging) for the optional Fika add-on.
