using System;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class PartyInviteSettings
{
	private const int DelaySecondsMax = 30;

	private const int MessageMaxLength = 480;

	private static readonly LocString[] ChannelNames = new LocString[3]
	{
		L.Safety.ChannelTellName,
		L.Safety.ChannelSayName,
		L.Safety.ChannelYellName
	};

	private static readonly LocString[] ChannelDetails = new LocString[3]
	{
		L.Safety.ChannelTellDetail,
		L.Safety.ChannelSayDetail,
		L.Safety.ChannelYellDetail
	};

	private static readonly string[] channelLabels = new string[ChannelNames.Length];

	private static SliderFormat delayFormat;

	public static void Draw(Configuration configuration)
	{
		DrawDeclineGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_invites_reply", configuration.DeclinePartyInvites);
		if (styleDisposable != null)
		{
			DrawReplyGroup(configuration);
		}
	}

	private static void DrawDeclineGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.InvitesDecline)))
		{
			bool value = configuration.DeclinePartyInvites;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.AutoDecline), Loc.T(L.Safety.AutoDeclineHelp), "##atm_invites_on", ref value))
			{
				configuration.DeclinePartyInvites = value;
				configuration.SaveDebounced();
			}
			using (Motion.PushSwitch("##atm_invites_body", configuration.DeclinePartyInvites))
			{
				DrawDeclineBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawDeclineBody(Configuration configuration)
	{
		if (!configuration.DeclinePartyInvites)
		{
			SettingsControls.Note(Loc.T(L.Safety.AutoDeclineOff));
			return;
		}
		int shortest = configuration.DeclineInviteDelayMinSeconds;
		int longest = configuration.DeclineInviteDelayMaxSeconds;
		if (SettingsControls.RangeRow(Loc.T(L.Safety.DeclineDelay), Loc.T(L.Safety.DeclineDelayHelp), "##atm_invites_delay", ref shortest, ref longest, 0, 30, delayFormat.For(Loc.T(L.Safety.SecondsFormat))))
		{
			configuration.DeclineInviteDelayMinSeconds = shortest;
			configuration.DeclineInviteDelayMaxSeconds = longest;
			configuration.SaveDebounced();
		}
	}

	private static void DrawReplyGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.InvitesReply)))
		{
			bool value = configuration.DeclineInviteReply;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.SendReply), Loc.T(L.Safety.SendReplyHelp), "##atm_invites_reply_on", ref value))
			{
				configuration.DeclineInviteReply = value;
				configuration.SaveDebounced();
			}
			using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_invites_channel_section", configuration.DeclineInviteReply);
			if (styleDisposable != null)
			{
				DrawChannelRow(configuration);
				DrawMessageRow(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawChannelRow(Configuration configuration)
	{
		SettingsControls.Translate(ChannelNames, channelLabels);
		int selected = Math.Clamp((int)configuration.DeclineInviteReplyChannel, 0, ChannelNames.Length - 1);
		if (SettingsControls.ComboRow(Loc.T(L.Safety.ReplyChannel), Loc.T(ChannelDetails[selected]), Loc.T(L.Safety.ReplyChannelHelp), "##atm_invites_channel", ref selected, channelLabels))
		{
			configuration.DeclineInviteReplyChannel = (PartyInviteReplyChannel)selected;
			configuration.SaveDebounced();
		}
	}

	private static void DrawMessageRow(Configuration configuration)
	{
		string text = configuration.DeclineInviteReplyMessage;
		Gw.BeginRow(Loc.T(L.Safety.ReplyMessage), default, "##atm_invites_message_row");
		ImGui.SetNextItemWidth(360f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_invites_message");
		bool flag = Gw.TextField(ref text, Loc.T(L.Safety.ReplyMessageHint), default, 480);
		ImGui.PopID();
		Gw.TooltipFor(ImGui.IsItemHovered() && !ImGui.IsItemActive(), Loc.T(L.Safety.ReplyMessageHelp));
		Gw.EndRow();
		if (flag)
		{
			configuration.DeclineInviteReplyMessage = text;
			configuration.SaveDebounced();
		}
	}
}
