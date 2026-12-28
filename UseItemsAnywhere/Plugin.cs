using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using DrakiaXYZ.VersionChecker;
using SPTushonka.Reflection.Patching;
using UseItemsAnywhere.ItemUseDelayTimer;
using UseItemsAnywhere.BackpackAccess;
using UseItemsAnywhere.Patches;
using UseItemsAnywhere.QuickUseWheel;
using UseItemsAnywhere.UI;
using UseItemsAnywhere.Integration;

namespace UseItemsAnywhere;

[BepInPlugin(PluginGuid, "Use Items Anywhere", PluginVersion)]
[BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.fika.headless", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.sptushonka.core", "~5.0.0")]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "com.cj.useFromAnywhere";
    public const string PluginVersion = "3.0.2";

    private readonly QuickUseWheelController _quickUseWheel = new();
    private readonly ItemUseDelayTimerController _itemUseDelayTimer = new();
    private RuntimeUiService? _runtimeUi;

    internal static ItemUseDelayTimerController? DelayTimer { get; private set; }
    internal static ManualLogSource? LogSource { get; private set; }

    public const int TarkovVersion = 48982;

    public override void Load()
    {
        if (!VersionChecker.CheckEftVersion(Log, Config))
        {
            throw new Exception("Invalid EFT Version");
        }

        LogSource = Log;
        var driver = AddComponent<PluginDriver>();
        driver.Owner = this;
        Configuration.Init(Config);
        CoopRuntime.Cleanup += ResetSession;
        if (!CoopRuntime.IsHeadless)
        {
            var pluginDirectory = Path.GetDirectoryName(typeof(Plugin).Assembly.Location)!;
            ClassInjector.RegisterTypeInIl2Cpp<BackpackHeldItemVisibility>();
            _runtimeUi = new RuntimeUiService(pluginDirectory, Log, driver.transform);
            _quickUseWheel.Initialize(Log, _runtimeUi);
            _itemUseDelayTimer.Initialize(_runtimeUi);
            DelayTimer = _itemUseDelayTimer;
        }

        var patchManager = new PatchManager(this, true);
        patchManager.EnablePatches();
        ModulePatch.Summarise("Use Items Anywhere");
    }

    internal void Update()
    {
        CoopRuntime.Tick();
        if (_runtimeUi == null || CoopRuntime.IsHeadless) return;
        if (Configuration.ClearItemAccessDelay.Value.IsDown())
        {
            ItemAccessDelayPatch.ClearPendingItemAccess();
        }

        _quickUseWheel.Update();
        _itemUseDelayTimer.Update();
    }

    private void ResetSession()
    {
        ItemAccessDelayPatch.ResetSession();
        if (_runtimeUi == null) return;
        _quickUseWheel.ResetSession();
        _itemUseDelayTimer.HideImmediately();
    }

    internal void OnDestroy()
    {
        CoopRuntime.EndSession();
        CoopRuntime.Cleanup -= ResetSession;
        DelayTimer = null;
        if (_runtimeUi == null) return;
        _itemUseDelayTimer.OnDestroy();
        _quickUseWheel.OnDestroy();
        _runtimeUi?.Destroy();
        _runtimeUi = null;
    }
}

public sealed class PluginDriver(IntPtr pointer) : MonoBehaviour(pointer)
{
    internal Plugin? Owner;

    private void Update() => Owner?.Update();
    private void OnDestroy() => Owner?.OnDestroy();
}
