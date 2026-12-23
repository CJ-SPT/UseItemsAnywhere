using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
#if FIKA
using Fika.Core.Networking.LiteNetLib.Utils;
using Mono.Cecil;
#endif
using UseItemsAnywhere;
using UseItemsAnywhere.BackpackAccess;
using UseItemsAnywhere.Integration;
using UseItemsAnywhere.Patches;
using UseItemsAnywhereFika;

var checks = 0;
void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
void Reject(Action action, string message)
{
    try { action(); } catch (ArgumentException) { checks++; return; }
    catch (System.Text.Json.JsonException) { checks++; return; }
    throw new Exception(message);
}
GameplayRulesData Data(float delay = 1) => new()
{
    Slots = Enum.GetValues<ItemCategory>().ToDictionary(category => category, _ => new[] { EquipmentSlot.Backpack }),
    Delays = new[] { EquipmentSlot.Pockets, EquipmentSlot.TacticalVest, EquipmentSlot.ArmBand,
        EquipmentSlot.Backpack, EquipmentSlot.SecuredContainer }.ToDictionary(slot => slot, _ => delay),
    EnableDelays = true, NestingDelay = 0.5f, CancelOnMovement = true, CancelOnDamage = true,
};
var data = Data();
var rules = new GameplayRules(data);
data.Slots[ItemCategory.Meds][0] = EquipmentSlot.Pockets;
data.Delays[EquipmentSlot.Backpack] = 5;
var exported = rules.ToData();
exported.Slots[ItemCategory.Meds][0] = EquipmentSlot.Pockets;
Check(rules.Slots(ItemCategory.Meds)[0] == EquipmentSlot.Backpack && rules.Delays[EquipmentSlot.Backpack] == 1,
    "Snapshot owns both incoming and outgoing collections");
var json = RulesCodec.Serialize(rules);
Check(RulesCodec.Serialize(RulesCodec.Deserialize(json)) == json, "Rules JSON round trip");
foreach (var invalid in new[] { -1f, 5.1f, float.NaN, float.PositiveInfinity })
{
    var bad = Data(); bad.Delays[EquipmentSlot.Backpack] = invalid;
    Reject(() => new GameplayRules(bad), "Reject invalid delays");
}
var missing = Data(); missing.Slots.Remove(ItemCategory.Reload);
Reject(() => new GameplayRules(missing), "Reject missing category");
var invalidSlot = Data(); invalidSlot.Slots[ItemCategory.Other] = [(EquipmentSlot)99];
Reject(() => new GameplayRules(invalidSlot), "Reject undefined slots");
Reject(() => RulesCodec.Deserialize(new string('x', RulesCodec.MaximumJsonLength + 1)), "Reject oversized rules");
Reject(() => RulesCodec.Deserialize("{\"unexpected\":1}"), "Reject unknown schema");

var requestId = Guid.NewGuid().ToString("N");
var reply = new RulesReplyPacket { Protocol = RulesCodec.ProtocolVersion, CoreVersion = Plugin.PluginVersion,
    RequestId = requestId, RulesJson = json, Error = "" };
#if FIKA
var request = new RulesRequestPacket { Protocol = RulesCodec.ProtocolVersion, CoreVersion = Plugin.PluginVersion, RequestId = requestId };
var writer = new NetDataWriter();
request.Serialize(writer);
var requestCopy = new RulesRequestPacket();
requestCopy.Deserialize(new NetDataReader(writer.CopyData()));
Check(requestCopy.RequestId == request.RequestId && requestCopy.CoreVersion == request.CoreVersion && requestCopy.Protocol == 1,
    "Request packet round trip");
writer.Reset(); reply.Serialize(writer);
var replyCopy = new RulesReplyPacket(); replyCopy.Deserialize(new NetDataReader(writer.CopyData()));
Check(replyCopy.RequestId == request.RequestId && replyCopy.RulesJson == json && replyCopy.Error == "", "Reply packet round trip");
#else
Console.WriteLine("SKIP: Fika.Core reference unavailable. LiteNetLib packet tests require FikaAssemblyPath.");
var replyCopy = reply;
#endif
Check(RulesCodec.Serialize(RulesCodec.DecodeReply(replyCopy)) == json, "Matching reply accepted");
replyCopy.Protocol++;
Reject(() => RulesCodec.DecodeReply(replyCopy), "Protocol mismatch rejected");
replyCopy = reply; replyCopy.CoreVersion = "old";
Reject(() => RulesCodec.DecodeReply(replyCopy), "Core version mismatch rejected");
replyCopy = reply; replyCopy.Error = "Host unavailable";
Reject(() => RulesCodec.DecodeReply(replyCopy), "Host failure rejected");
Reject(() => RulesCodec.Deserialize(json.Replace("\"EnableDelays\":true,", "")), "Incomplete payload rejected");

var session = new RuleSession();
session.Begin(); session.Tick(1000);
Check(session.Status == RuleSessionStatus.Waiting, "Loading before connection does not consume timeout");
session.Connected(1000); session.Connected(1005); session.Tick(1009.99);
Check(session.Status == RuleSessionStatus.Waiting, "Retry does not restart deadline");
var oldRequest = session.RequestId;
session.Tick(1010);
Check(session.Status == RuleSessionStatus.Disabled && !session.Apply(oldRequest, rules), "Timeout is permanent for this raid");
session.Begin();
Check(!session.Apply(oldRequest, rules), "Prior raid reply rejected");
Check(session.Apply(session.RequestId, rules) && !session.Apply(session.RequestId, new GameplayRules(Data(5))), "First valid snapshot is frozen");
session.Reset();
Check(session.Rules == null && session.Status == RuleSessionStatus.Standalone, "Reset drops shared rules");

Configuration.LocalRules = rules;
var localPlayer = new Player();
Singleton<AbstractGame>.Instance = new LocalGame { PlayerOwner = new() { Player = localPlayer } };
Check(CoopRuntime.FeaturesEnabled && CoopRuntime.IsLocalPlayer(localPlayer), "Standalone local player enabled");
Check(!CoopRuntime.IsLocalPlayer(new Player()) && !CoopRuntime.IsLocalPlayer(new Player { IsAI = true }), "Remote players and bots excluded");
IL2CPPChainloader.Instance.Plugins.Add("com.fika.headless", new());
Check(!CoopRuntime.IsLocalPlayer(localPlayer), "Headless never owns presentation");
IL2CPPChainloader.Instance.Plugins.Clear();
CoopRuntime.AddonHeadless = true;
Check(!CoopRuntime.IsLocalPlayer(localPlayer), "Fika backend headless status suppresses input without plugin detection");
CoopRuntime.AddonHeadless = false;
Singleton<AbstractGame>.Instance = new BaseLocalGame<EftGamePlayerOwner> { PlayerOwner = new() { Player = localPlayer } };
Check(!CoopRuntime.FeaturesEnabled && CoopRuntime.IsLocalPlayer(localPlayer), "Co-op owner resolves while rules are inactive");
CoopRuntime.Tick(); CoopRuntime.Tick();
Check(CoopRuntime.Session.Status == RuleSessionStatus.Disabled && EFT.Communications.NotificationManager.Warnings == 1,
    "Missing addon disables features and warns once");
Singleton<AbstractGame>.Instance = new LocalGame { PlayerOwner = new() { Player = localPlayer } };
CoopRuntime.Tick();
Check(CoopRuntime.FeaturesEnabled, "Leaving missing-addon raid restores standalone");
CoopRuntime.BeginSession(); CoopRuntime.Session.Apply(CoopRuntime.Session.RequestId, new GameplayRules(Data(2)));
Check(Configuration.ActiveRules.Delays[EquipmentSlot.Backpack] == 2 && Configuration.LocalRules.Delays[EquipmentSlot.Backpack] == 1,
    "Host rules override without changing personal settings");
CoopRuntime.EndSession();
Check(ReferenceEquals(Configuration.ActiveRules, rules), "Personal rules restored after raid");

CoopRuntime.Cleanup += ItemAccessDelayPatch.ResetSession;
void Fresh()
{
    CoopRuntime.EndSession();
    UnityEngine.Time.time = 0;
    localPlayer = new Player();
    Singleton<AbstractGame>.Instance = new LocalGame { PlayerOwner = new() { Player = localPlayer } };
    CoopRuntime.Tick();
}
void Use(Player player) => player.TryProceed(new Meds(), new Callback<IHandsController>(_ => { }), false);
Fresh(); Use(localPlayer);
Check(localPlayer.NativeUses == 0 && BackpackAccessAnimation.Active == 1, "Delay precedes native use");
localPlayer.Step(2); localPlayer.Step(3);
Check(localPlayer.NativeUses == 1 && BackpackAccessAnimation.Active == 0 && localPlayer.HealthController.Subscribers == 0,
    "Completion enters native use exactly once and releases presentation/events");
Fresh(); Use(localPlayer); ItemAccessDelayPatch.ClearPendingItemAccess(); localPlayer.Step(2);
Check(localPlayer.NativeUses == 0, "Manual cancellation never uses item");
Fresh(); Use(localPlayer); localPlayer.HealthController.Damage(); localPlayer.Step(2);
Check(localPlayer.NativeUses == 0, "Damage cancellation never uses item");
Fresh(); Use(localPlayer); localPlayer.MovementContext.MovementDirection.sqrMagnitude = 1; localPlayer.Step(0.5f);
Check(localPlayer.NativeUses == 0 && localPlayer.Routines.Count == 0, "Movement cancellation releases coroutine");
Fresh(); Use(localPlayer); Use(localPlayer); localPlayer.HealthController.IsAlive = false; CoopRuntime.Tick(); localPlayer.Step(2);
Check(localPlayer.NativeUses == 0 && localPlayer.Routines.Count == 0 && localPlayer.HealthController.Subscribers == 0,
    "Death clears current and queued use immediately");
Fresh(); Use(localPlayer); Use(localPlayer); CoopRuntime.Disable("test disconnect"); localPlayer.Step(2);
Check(localPlayer.NativeUses == 0 && BackpackAccessAnimation.Active == 0, "Disconnect cleans presentation without executing queue");
Fresh(); Use(localPlayer); Use(localPlayer); localPlayer.Step(2); localPlayer.Controller.Finish(); localPlayer.Step(4);
Check(localPlayer.NativeUses == 2, "Queued item waits until first native item finishes");
Fresh(); localPlayer.DelayCallback = true;
var callbacks = 0;
localPlayer.TryProceed(new Meds(), new Callback<IHandsController>(_ => callbacks++), false); localPlayer.Step(2);
var callback = localPlayer.PendingCallback!;
CoopRuntime.EndSession(); callback.Invoke(new(localPlayer.Controller));
Check(callbacks == 0, "Late native callback cannot revive ended session");
Fresh(); localPlayer.DelayCallback = true;
localPlayer.TryProceed(new Meds(), new Callback<IHandsController>(_ => callbacks++), false); localPlayer.Step(2);
localPlayer.PendingCallback!.Invoke(new(localPlayer.Controller)); localPlayer.PendingCallback!.Invoke(new(localPlayer.Controller));
Check(callbacks == 1 && localPlayer.NativeUses == 1, "Repeated native callback completes once");
Fresh(); var remote = new Player { IsYourPlayer = false }; Use(remote);
Check(remote.NativeUses == 1 && remote.Routines.Count == 0, "Observed use bypasses delay");
CoopRuntime.BeginSession(); Use(localPlayer);
Check(localPlayer.NativeUses == 1 && localPlayer.Routines.Count == 0, "Waiting for rules uses native behavior");
CoopRuntime.EndSession();

#if FIKA
using var fika = ModuleDefinition.ReadModule(typeof(NetDataReader).Assembly.Location);
var coopGame = fika.GetType("Fika.Core.Main.GameMode.CoopGame");
Check(coopGame.BaseType.FullName == "EFT.BaseLocalGame`1<EFT.EftGamePlayerOwner>", "Co-op uses the EFT local-game player owner");
Check(!fika.GetType("Fika.Core.Main.Players.FikaPlayer").Methods.Any(m => m.Name == "TryProceed"),
    "Fika player inherits the patched TryProceed");
Check(fika.GetType("Fika.Core.Main.Utils.FikaGlobals").Properties.Any(p => p.Name == "NetworkManager"),
    "Fika publishes a network manager");
Console.WriteLine("PASS: Fika Core packet round trips and game integration contracts.");
#endif
Console.WriteLine($"PASS: {checks} rules, ownership, cancellation, callback, and session checks.");
