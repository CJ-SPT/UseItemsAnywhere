using System;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;

namespace UseItemsAnywhere.Integration;

// This assembly deliberately has no Fika reference. Only the addon owns networking.
public static class CoopRuntime
{
    public static RuleSession Session { get; } = new();
    public static bool AddonPresent { get; set; }
    public static bool AddonHeadless { get; set; }
    public static bool IsHeadless => AddonHeadless || IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.headless");
    internal static BaseLocalGame<EftGamePlayerOwner>? LocalGameOwner =>
        Singleton<AbstractGame>.Instance?.TryCast<BaseLocalGame<EftGamePlayerOwner>>();
    private static bool IsCoopGame => LocalGameOwner is { } game && game.TryCast<LocalGame>() == null;
    private static bool _warned;
    private static bool _missingAddonRaid;
    private static Player? _lastPlayer;
    public static event Action? Cleanup;

    public static bool FeaturesEnabled => Session.Status == RuleSessionStatus.Active
        || Session.Status == RuleSessionStatus.Standalone && !IsCoopGame;

    public static GameplayRules CaptureLocalRules() => Configuration.CaptureGameplayRules();

    public static void ClearLocalWork() => Cleanup?.Invoke();

    public static bool IsLocalPlayer(Player? player) => !IsHeadless && player != null && player
        && !player.IsAI && player.IsYourPlayer
        && LocalGameOwner is { } game
        && game.PlayerOwner && game.PlayerOwner.Player == player
        && player.HealthController?.IsAlive == true;

    public static void BeginSession()
    {
        Cleanup?.Invoke();
        Session.Begin();
        _warned = false;
    }

    public static void Disable(string reason)
    {
        Session.Disable(reason);
        Cleanup?.Invoke();
    }

    public static void EndSession()
    {
        Cleanup?.Invoke();
        Session.Reset();
        _warned = false;
        _lastPlayer = null;
    }

    internal static void Tick()
    {
        if (!AddonPresent && IsCoopGame && !_missingAddonRaid)
        {
            _missingAddonRaid = true;
            BeginSession();
            Disable("The Use Items Anywhere Fika addon is missing. Mod features are disabled for this raid.");
        }
        else if (_missingAddonRaid && !IsCoopGame)
        {
            _missingAddonRaid = false;
            EndSession();
        }

        var player = LocalGameOwner?.PlayerOwner?.Player;
        if (!IsLocalPlayer(player)) player = null;
        if (!Equals(player, _lastPlayer))
        {
            Cleanup?.Invoke();
            _lastPlayer = player;
        }
        if (Session.Status == RuleSessionStatus.Disabled && !_warned)
        {
            Plugin.LogSource?.LogWarning(Session.Failure);
            if (!IsHeadless) EFT.Communications.NotificationManager.DisplayWarningNotification("Use Items Anywhere: " + Session.Failure);
            _warned = true;
        }
    }
}
