# R.A.T. UI asset-bundle source

`Assets/Editor/UseItemsAnywhereQuickUseWheelBuilder.cs` is the source for both
`quickusewheel` and `itemusedelaytimer`. It generates the prefabs and supporting
UI sprites, then builds self-contained Windows asset bundles.

The checked-in bundles were built with Unity `2022.3.43f1`. The SPT 5.0
client for EFT build 48982 runs Unity `6000.5.7f1`. For a fresh build, use
the matching editor with UGUI and TextMesh Pro and copy the builder to
the same relative path. The wheel uses a native radial `Image` with the
`CenterBorder` circle sprite. Keep the empty `SegmentTemplate` under the
center controls in draw order.

Run the builder from PowerShell.

```powershell
& 'C:\Path\To\Unity.exe' `
  -batchmode `
  -quit `
  -projectPath 'C:\Path\To\UnityProject' `
  -executeMethod UseItemsAnywhereQuickUseWheelBuilder.Build `
  -quickUseWheelOutput 'C:\Path\To\UseItemsAnywhere\UseItemsAnywhere\Resources' `
  -logFile 'C:\Path\To\UseItemsAnywhere\unity-wheel-build.log'
```

The output directory also receives Unity manifest files and a root manifest
bundle. Only the two extensionless bundles named above are distributed by the
mod.

## License

R.A.T. is licensed under the Creative Commons Attribution-NonCommercial-
NoDerivatives 4.0 International Public License. See the repository's `LICENSE`
file for the license notice and canonical legal-code link.
