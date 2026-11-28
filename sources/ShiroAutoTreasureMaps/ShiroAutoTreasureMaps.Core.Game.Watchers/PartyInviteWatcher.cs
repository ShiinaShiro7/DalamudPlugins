using System;
using System.Text;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.Automation;
using ECommons.DalamudServices;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;

namespace ShiroAutoTreasureMaps.Core.Game.Watchers;

internal sealed class PartyInviteWatcher : IDisposable
{
	private enum Stage : byte
	{
		Idle,
		DeclinePending,
		ConfirmPending
	}

	private readonly struct PromptTemplate
	{
		public static readonly PromptTemplate Invalid = new PromptTemplate("", "");

		private readonly string prefix;

		private readonly string suffix;

		public bool IsValid => prefix.Length + suffix.Length > 0;

		private PromptTemplate(string prefix, string suffix)
		{
			this.prefix = prefix;
			this.suffix = suffix;
		}

		public bool Matches(string prompt)
		{
			if (IsValid && prompt.Length > prefix.Length + suffix.Length && prompt.StartsWith(prefix, StringComparison.Ordinal))
			{
				return prompt.EndsWith(suffix, StringComparison.Ordinal);
			}
			return false;
		}

		public override string ToString()
		{
			return prefix + "<name>" + suffix;
		}

		public static PromptTemplate FromAddonRow(uint rowId)
		{
			Addon? rowOrDefault = Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(rowId);
			if (!rowOrDefault.HasValue)
			{
				return Invalid;
			}
			StringBuilder stringBuilder = new StringBuilder();
			StringBuilder stringBuilder2 = new StringBuilder();
			bool flag = false;
			foreach (ReadOnlySePayload item in rowOrDefault.Value.Text)
			{
				ReadOnlySePayload payload = item;
				if (payload.Type == ReadOnlySePayloadType.Text)
				{
					(flag ? stringBuilder2 : stringBuilder).Append(Encoding.UTF8.GetString(payload.Body.Span));
				}
				else if (!IsLayoutMacro(in payload))
				{
					flag = true;
					stringBuilder2.Clear();
				}
			}
			if (!flag)
			{
				return Invalid;
			}
			return new PromptTemplate(Normalize(stringBuilder.ToString()), Normalize(stringBuilder2.ToString()));
		}

		public static string Normalize(string text)
		{
			StringBuilder stringBuilder = new StringBuilder(text.Length);
			foreach (char c in text)
			{
				bool flag;
				switch (c)
				{
				case '\n':
				case '\r':
				case '\u00a0':
				case '\u00ad':
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (!flag)
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}

		private static bool IsLayoutMacro(in ReadOnlySePayload payload)
		{
			bool flag = payload.Type == ReadOnlySePayloadType.Macro;
			if (flag)
			{
				MacroCode macroCode = payload.MacroCode;
				bool flag2 = ((macroCode == MacroCode.NewLine || macroCode == MacroCode.SoftHyphen || macroCode == MacroCode.NonBreakingSpace) ? true : false);
				flag = flag2;
			}
			return flag;
		}
	}

	private const string SelectYesnoAddonName = "SelectYesno";

	private const uint JoinPartyPromptRow = 120u;

	private const uint DeclineInvitePromptRow = 121u;

	private const int ConfirmDelayMinMs = 400;

	private const int ConfirmDelayMaxMs = 900;

	private const int ConfirmWaitMs = 4000;

	private const int NotReadyAbandonMs = 15000;

	private PromptTemplate joinPrompt = PromptTemplate.Invalid;

	private PromptTemplate declinePrompt = PromptTemplate.Invalid;

	private bool templatesLoaded;

	private Stage stage;

	private long actAtTick;

	private long confirmDeadlineTick;

	private ushort inviteAddonId;

	private ushort confirmAddonId;

	private string inviterName = "";

	private string inviterWorld = "";

	public PartyInviteWatcher()
	{
		Svc.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, "SelectYesno", OnSelectYesnoSetup);
		Svc.Framework.Update += OnUpdate;
	}

	public void Dispose()
	{
		Svc.Framework.Update -= OnUpdate;
		Svc.AddonLifecycle.UnregisterListener(AddonEvent.PostSetup, "SelectYesno", OnSelectYesnoSetup);
	}

	private static bool DeclineArmed()
	{
		Plugin instance = Plugin.Instance;
		if (instance.Configuration.DeclinePartyInvites && instance.Controller.Running)
		{
			return !instance.Controller.Paused;
		}
		return false;
	}

	private unsafe void OnSelectYesnoSetup(AddonEvent type, AddonArgs args)
	{
		AtkUnitBase* address = (AtkUnitBase*)args.Addon.Address;
		if (address != null && stage != Stage.DeclinePending && (stage != Stage.Idle || DeclineArmed()))
		{
			EnsureTemplates();
			string text = ReadPrompt(address);
			if (joinPrompt.Matches(text))
			{
				ArmDecline(address);
			}
			else if (declinePrompt.Matches(text))
			{
				ArmConfirm(address);
			}
			else if (stage == Stage.ConfirmPending || MentionsPendingInviter(text))
			{
				RunLog.Warning($"Party invite: SelectYesno {address->Id} looks invite-related but matched neither prompt template: \"{text}\" (join '{joinPrompt}', decline '{declinePrompt}').", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			}
			else
			{
				RunLog.Debug($"SelectYesno {address->Id} is not a party invite: \"{text}\"", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			}
		}
	}

	private unsafe void ArmDecline(AtkUnitBase* addon)
	{
		CaptureInviter();
		Configuration configuration = Plugin.Instance.Configuration;
		int num = Math.Max(0, configuration.DeclineInviteDelayMinSeconds);
		int num2 = Math.Max(num, configuration.DeclineInviteDelayMaxSeconds);
		int num3 = Random.Shared.Next(num, num2 + 1) * 1000;
		stage = Stage.DeclinePending;
		inviteAddonId = addon->Id;
		confirmAddonId = 0;
		actAtTick = Environment.TickCount64 + num3;
		RunLog.Info($"Party invite from {DisplayName()} detected; declining in ~{num3 / 1000}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
	}

	private unsafe void ArmConfirm(AtkUnitBase* addon)
	{
		if (stage == Stage.Idle)
		{
			CaptureInviter();
		}
		stage = Stage.ConfirmPending;
		confirmAddonId = addon->Id;
		actAtTick = Environment.TickCount64 + Random.Shared.Next(400, 901);
		RunLog.Debug($"Party invite: decline confirmation {addon->Id} opened for {DisplayName()}; confirming shortly.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
	}

	private void OnUpdate(IFramework _)
	{
		switch (stage)
		{
		case Stage.DeclinePending:
			UpdateDecline();
			break;
		case Stage.ConfirmPending:
			UpdateConfirm();
			break;
		}
	}

	private unsafe void UpdateDecline()
	{
		AtkUnitBase* ptr = FindSelectYesno(inviteAddonId);
		if (ptr == null)
		{
			RunLog.Debug("Party invite: the prompt closed before the decline; standing down.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			stage = Stage.Idle;
			return;
		}
		long tickCount = Environment.TickCount64;
		if (tickCount >= actAtTick && WaitUntilReady(ptr, tickCount, "invite prompt"))
		{
			stage = Stage.ConfirmPending;
			confirmAddonId = 0;
			confirmDeadlineTick = tickCount + 4000;
			if (!Click(ptr, yes: false, "decline click"))
			{
				stage = Stage.Idle;
			}
		}
	}

	private unsafe void UpdateConfirm()
	{
		long tickCount = Environment.TickCount64;
		if (confirmAddonId == 0)
		{
			if (tickCount >= confirmDeadlineTick)
			{
				RunLog.Info("Declined the party invite from " + DisplayName() + " (no confirmation prompt appeared).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
				FinishDecline();
			}
			return;
		}
		AtkUnitBase* ptr = FindSelectYesno(confirmAddonId);
		if (ptr == null)
		{
			RunLog.Debug("Party invite: the confirmation prompt closed before the click; standing down.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			stage = Stage.Idle;
		}
		else if (tickCount >= actAtTick && WaitUntilReady(ptr, tickCount, "decline confirmation"))
		{
			if (!Click(ptr, yes: true, "confirm click"))
			{
				stage = Stage.Idle;
				return;
			}
			RunLog.Info("Declined the party invite from " + DisplayName() + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			FinishDecline();
		}
	}

	private unsafe bool WaitUntilReady(AtkUnitBase* addon, long now, string what)
	{
		if (GenericHelpers.IsAddonReady(addon))
		{
			return true;
		}
		if (now < actAtTick + 15000)
		{
			return false;
		}
		RunLog.Warning($"Party invite: {what} {addon->Id} never became ready; standing down.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
		stage = Stage.Idle;
		return false;
	}

	private void FinishDecline()
	{
		stage = Stage.Idle;
		if (Plugin.Instance.Configuration.DeclineInviteReply)
		{
			SendReply();
		}
	}

	private unsafe static AtkUnitBase* FindSelectYesno(ushort addonId)
	{
		if (addonId == 0)
		{
			return null;
		}
		AtkUnitBase* addonById = RaptureAtkUnitManager.Instance()->GetAddonById(addonId);
		if (addonById == null)
		{
			return null;
		}
		if (!(addonById->NameString == "SelectYesno"))
		{
			return null;
		}
		return addonById;
	}

	private unsafe static bool Click(AtkUnitBase* addon, bool yes, string what)
	{
		try
		{
			AddonMaster.SelectYesno selectYesno = new AddonMaster.SelectYesno((nint)addon);
			if (yes)
			{
				selectYesno.Yes();
			}
			else
			{
				selectYesno.No();
			}
			return true;
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "Party invite: " + what + " threw.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			return false;
		}
	}

	private unsafe static string ReadPrompt(AtkUnitBase* addon)
	{
		try
		{
			AddonMaster.SelectYesno selectYesno = new AddonMaster.SelectYesno((nint)addon);
			return PromptTemplate.Normalize((selectYesno.Addon->PromptText != null) ? selectYesno.Text : selectYesno.TextLegacy).Trim();
		}
		catch (Exception ex)
		{
			RunLog.Debug("Party invite: failed to read the SelectYesno prompt: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			return "";
		}
	}

	private void EnsureTemplates()
	{
		if (!templatesLoaded)
		{
			templatesLoaded = true;
			try
			{
				joinPrompt = PromptTemplate.FromAddonRow(120u);
				declinePrompt = PromptTemplate.FromAddonRow(121u);
			}
			catch (Exception exception)
			{
				RunLog.Warning(exception, "Party invite: failed to read the Addon sheet prompt templates.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
			}
			if (!joinPrompt.IsValid || !declinePrompt.IsValid)
			{
				RunLog.Warning("Party invite: prompt templates unavailable; auto-decline cannot identify invites.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
				return;
			}
			RunLog.Debug($"Party invite templates: join '{joinPrompt}', decline '{declinePrompt}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
		}
	}

	private unsafe static bool MentionsPendingInviter(string prompt)
	{
		try
		{
			InfoProxyPartyInvite* ptr = InfoProxyPartyInvite.Instance();
			if (ptr == null)
			{
				return false;
			}
			string text = ptr->InviterName.ToString();
			return text.Length > 0 && prompt.Contains(text, StringComparison.Ordinal);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void SendReply()
	{
		string text = (Plugin.Instance.Configuration.DeclineInviteReplyMessage ?? "").Trim();
		if (text.Length == 0)
		{
			return;
		}
		text = text.Replace("{name}", inviterName).Replace("{world}", inviterWorld);
		string text2 = ((!text.StartsWith('/')) ? (Plugin.Instance.Configuration.DeclineInviteReplyChannel switch
		{
			PartyInviteReplyChannel.Tell => BuildTell(text), 
			PartyInviteReplyChannel.Yell => "/yell " + text, 
			_ => "/say " + text, 
		}) : text);
		string text3 = text2;
		try
		{
			Chat.SendMessage(text3);
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "Party invite: sending the reply threw for '" + text3 + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
		}
	}

	private string BuildTell(string body)
	{
		if (string.IsNullOrEmpty(inviterName))
		{
			return "/say " + body;
		}
		string text = (string.IsNullOrEmpty(inviterWorld) ? inviterName : (inviterName + "@" + inviterWorld));
		return "/tell " + text + " " + body;
	}

	private unsafe void CaptureInviter()
	{
		inviterName = "";
		inviterWorld = "";
		try
		{
			InfoProxyPartyInvite* ptr = InfoProxyPartyInvite.Instance();
			if (ptr != null)
			{
				inviterName = ptr->InviterName.ToString();
				inviterWorld = Svc.Data.GetExcelSheet<World>().GetRowOrDefault(ptr->InviterWorldId)?.Name.ExtractText() ?? "";
			}
		}
		catch (Exception ex)
		{
			RunLog.Debug("Party invite: failed to read the inviter: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\PartyInviteWatcher.cs");
		}
	}

	private string DisplayName()
	{
		if (!string.IsNullOrEmpty(inviterName))
		{
			if (!string.IsNullOrEmpty(inviterWorld))
			{
				return inviterName + "@" + inviterWorld;
			}
			return inviterName;
		}
		return "a player";
	}
}
