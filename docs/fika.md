# Fika compatibility

Use Items Anywhere **3.0.1** targets SPT 5.0.0 and EFT 1.3.5.1 build 48982. The optional **UseItemsAnywhereFika 2.0.0** add-on targets Fika Core 3.0.0.

## Installation

- Standalone SPT: extract the core ZIP into the game directory.
- For Fika, install the core and add-on ZIPs for your SPT version from the same release on every player, host and headless client. Replace both DLLs in `BepInEx/plugins/UseItemsAnywhere/` when updating. The add-on checks the core version embedded when it was built.
- The core ZIP contains `UseItemsAnywhere.dll`, `quickusewheel`, `itemusedelaytimer`, and the license. The addon ZIP contains `UseItemsAnywhereFika.dll` and the license. Neither includes game, Unity, or Fika dependencies.
- Restart the affected clients after installation. No SPT server plugin or profile migration is required.

## Shared rules

The host captures one immutable rules snapshot when its raid network session is created. It supplies allowed item-category slots, delay enablement, each slot's delay, backpack nesting delay, and movement/damage cancellation. On a headless host, these values come from its own `BepInEx/config/com.cj.useFromAnywhere.cfg`.

Clients apply the snapshot in memory and keep their saved settings. Gameplay changes made during a raid take effect next raid. Rejoining players receive that raid's existing snapshot. An extracted host retains the snapshot while it continues hosting other players. Network teardown discards it. A new raid captures fresh rules.

Shortcuts, favorites, wheel layout, queue interaction preference, timer appearance, and backpack presentation stay personal. Shared settings displayed in the local configuration editor remain personal values for standalone play or a future hosted raid, not the effective current host rules.

Both wheels resolve Fika's local player. Only that player's item access receives a delay. Once it finishes, normal EFT/Fika controllers perform and replicate the action. The addon does not send duplicate consumption, inventory, reload, grenade, or device-control operations. Custom backpack props, hand animation, and search audio remain local.

## Missing or incompatible addon

While awaiting host rules, the mod uses native item access and disables both wheels, delays, and custom presentation. Requests retry once per second for up to 10 seconds after connection. Missing addons, incompatible core/protocol versions, invalid host rules, or lost connections disable features for that raid with a warning. Late replies cannot reactivate a failed session.

Disabled mode leaves container, trader payment, grenade and reload selection to EFT. Bot reloads still filter out missing equipment slots.

## Build and packaging

The default Debug and Release configurations build the standalone plugin. The `Release-Fika` configuration builds both ZIPs. Use the .NET 10 SDK or newer. The [SP-Tushonka feed](https://nuget.sp-tushonka.com/v3/index.json) in `nuget.config` supplies the client, Unity, BepInEx and SPT references.

```powershell
dotnet build UseItemsAnywhere.sln -c Release -p:DeployOnBuild=false
dotnet build UseItemsAnywhere.sln -c Release-Fika -p:DeployOnBuild=false
dotnet run --project tests/FikaIntegration -c Release
dotnet run --project tests/InventorySlotQueries -c Release
dotnet run --project tests/QuickUseCategorySlots -c Release
dotnet run --project tests/BackpackHeldItemVisibility -c Release
dotnet run --project tests/BackpackAccessMotion -c Release
```

The add-on needs `Fika.Core.dll`. It checks `BepInEx/plugins/Fika/` under `TarkovDir`, then `artifacts/references/` in this repository. Pass `-p:FikaAssemblyPath=...` to use another path. The reference used for validation came from [Project Fika's 5.0 development branch at 53b92bb](https://github.com/project-fika/Fika-Plugin/tree/53b92bb4c51bfb67261f9a28a39b1cc430b4d90e).

Find both ZIPs in `UseItemsAnywhere/release/` after a `Release-Fika` build. A regular `Release` build only refreshes the core ZIP. Each project also writes a copy beside its DLL in `bin/Release/net10.0/` and in `artifacts/packages/Release/`. Set `PackageUseItemsAnywhere=false` to skip packaging.

Builds deploy only to existing BepInEx installations. The normal installation defaults to two directories above this repository. Set `TarkovDir` to override it. Headless deployment requires an explicit `TarkovHeadlessDir`. The add-on only deploys where Fika is installed. Set `DeployOnBuild=false` to skip installation.

## Acceptance

Offline tests exercise the production rules, session logic and delayed-use coroutines. With a Fika reference they also exercise Fika's LiteNetLib packet reader and writer and check the co-op player and network manager types. Without that reference the transport checks report a skip.

Manually verify standalone, ordinary host/joiner, and headless raids:

- Different personal settings converge to host slot/delay rules; shortcuts and layout remain personal. Change host settings mid-raid and verify they apply only next raid.
- Use backpack meds/food through hotkeys and the wheel; confirm one consumption and normal remote hands animation. Try queue, replacement, manual cancellation, movement, and damage.
- Test extended-slot magazines, loose ammunition, grenades, lights/lasers, and fire-mode selection. Observe another player using items without applying a second delay.
- Die, extract, disconnect, and start another raid with the wheel open or an access request queued. Verify normal input and held-item visibility return.
- Reconnect during a raid and verify the original host rules. Test host extraction while another player remains.
- Remove the addon from a test host or client, or use incompatible versions: expect one warning, native access, and disabled mod features for that raid.

Application restarts and these live raid checks are user-controlled.
