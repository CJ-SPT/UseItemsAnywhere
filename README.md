# Use Items Anywhere

[Version 3.0.1](docs/release-notes/3.0.1.md) supports SPT 4.1.x and 5.0.x in separate ZIPs. This branch targets SPT 5.0.x and EFT 1.3.5.1 build 48982. Download the [release](https://github.com/CJ-SPT/UseItemsAnywhere/releases/latest) for your SPT version and extract only that core ZIP into the game directory. For co-op, install the [Fika add-on](docs/fika.md) on every client and host.

Hold **H** for the item wheel and **Left Alt + H** for weapon devices. Configure allowed slots, access delays and [category positions](docs/category-slots.md) in the BepInEx settings.

For example, to bind an AFAK in your secure container to **4**, enable **Secured Container** under **Meds Slots**. When you return to the menu after a PMC raid, the mod restores missing hotkeys **4–0** for items still in your secure container, backpack or armband. The same item must still be eligible and the key must be free. A replacement AFAK needs its own binding.

## Publishing a release

Every release includes **four ZIPs**. Build a fresh core and Fika add-on for each SPT version, even when the add-on's own version stays the same. Both ZIP filenames use the core version because the add-on embeds it when compiling the co-op version check.

1. Set `UseItemsCoreVersion` in `Directory.Build.props` and `PluginVersion` in `UseItemsAnywhere/Plugin.cs` to the same release number on both branches. Update the tests and release notes with that number.
2. Check out `4.1.x-dev` and `5.0.x-dev` in separate Git worktrees. Each build uses its matching `Fika.Core.dll` from the game or `artifacts/references/`. The 4.1.x checkout uses the game assemblies two directories above it.
3. Run `pwsh -File ./Build-Release.ps1` from either worktree. For separate clones, pass `-Spt41Root` and `-Spt50Root` with their repository paths. The script rebuilds and verifies both pairs without installing them.
4. Attach all four ZIPs from `artifacts/releases/<version>/` to the same GitHub release. Link each pair in the release notes and verify all four public downloads against the printed checksums.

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
