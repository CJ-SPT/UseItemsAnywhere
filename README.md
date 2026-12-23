# Use Items Anywhere

Version 3.0.0 targets SPT 5.0.0 and EFT 1.3.5.1 build 48982. Extract the core ZIP in the game directory. For co-op, install the [Fika add-on](docs/fika.md) on every client and host.

Hold **H** for the item wheel and **Left Alt + H** for weapon devices. Configure allowed slots, access delays and [category positions](docs/category-slots.md) in the BepInEx settings.

## Building

Find the release ZIPs in **`UseItemsAnywhere/release/`** under the repository root. Select `Release` to build the core ZIP or `Release-Fika` to build both ZIPs. The [Fika add-on](docs/fika.md#build-and-packaging) requires a `Fika.Core.dll` reference.

With the .NET 10 SDK or newer, run either command from the repository root to package without installing.

```powershell
# Core only
dotnet build UseItemsAnywhere.sln -c Release -p:DeployOnBuild=false

# Core and Fika add-on
dotnet build UseItemsAnywhere.sln -c Release-Fika -p:DeployOnBuild=false
```

Each project also writes its ZIP beside its DLL in `bin/<configuration>/net10.0/` and in `artifacts/packages/<configuration>/`. Debug builds use these two locations only. Look for `Mod ZIP ->` in the build log for full paths.

The build restores `EscapeFromTushonka.GameLibs`, `BepInEx.Unity.IL2CPP` and `SPTushonka.Modules` from NuGet. The game supplies the runtime assemblies.

## Inventory patches

IL2CPP shares native code between different item types. Patching a closed generic inventory collector can route searches for medicine or food through the magazine collector. This version patches the concrete reload, chamber, grenade, ammo selection and bot actions instead.

Each action temporarily selects a filtered slot array for its synchronous call. The finalizer restores the previous array even if the action fails. The original array contents stay unchanged. Nested bot reloads use the original slots filtered against the bot's equipment. The inventory tests inspect the compiled patch targets against GameLibs and reject generic or inlined targets.

The trader payment getter is inlined in build 48982. The purchase patch supplies a temporary payment slot list for that transaction and restores the previous cache afterward.
