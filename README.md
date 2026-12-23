# Use Items Anywhere

Version 3.0.0 targets SPT 5.0.0 and EFT 1.3.5.1 build 48982. Extract the core ZIP in the game directory. For co-op, install the [Fika add-on](docs/fika.md) on every client and host.

Hold **H** for the item wheel and **Left Alt + H** for weapon devices. Configure allowed slots, access delays and [category positions](docs/category-slots.md) in the BepInEx settings.

## Building

Use the .NET 10 SDK or newer. From the repository root, build the standalone ZIP without deploying it.

```powershell
dotnet build UseItemsAnywhere.sln -c Release -p:DeployOnBuild=false
```

The ZIP appears in `artifacts/packages/Release/`. The build restores `EscapeFromTushonka.GameLibs`, `BepInEx.Unity.IL2CPP` and `SPTushonka.Modules` from NuGet. The game supplies the runtime assemblies. See [build and test commands](docs/fika.md#build-and-packaging) for the optional add-on and local deployment settings.

## Inventory patches

IL2CPP shares native code between different item types. Patching a closed generic inventory collector can route searches for medicine or food through the magazine collector. This version patches the concrete reload, chamber, grenade, ammo selection and bot actions instead.

Each action temporarily selects a filtered slot array for its synchronous call. The finalizer restores the previous array even if the action fails. The original array contents stay unchanged. Nested bot reloads use the original slots filtered against the bot's equipment. The inventory tests inspect the compiled patch targets against GameLibs and reject generic or inlined targets.

The trader payment getter is inlined in build 48982. The purchase patch supplies a temporary payment slot list for that transaction and restores the previous cache afterward.
