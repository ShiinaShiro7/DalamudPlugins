using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Sections.Config;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class SettingsPage
{
	private enum Tab
	{
		General,
		Maps,
		Dungeons,
		Repair,
		Consumables,
		Cleanup,
		Humanizer,
		PartyInvites,
		GmAlert
	}

	private readonly record struct Entry(Tab Tab, LocString Label, FontAwesomeIcon Icon);

	private const float NavGap = 18f;

	private static readonly Entry[] entries = new Entry[9]
	{
		new Entry(Tab.General, L.Settings.CatGeneral, FontAwesomeIcon.Cog),
		new Entry(Tab.Maps, L.Maps.Cat, FontAwesomeIcon.Map),
		new Entry(Tab.Dungeons, L.Dungeon.Cat, FontAwesomeIcon.Dungeon),
		new Entry(Tab.Repair, L.Safety.CatRepair, FontAwesomeIcon.Wrench),
		new Entry(Tab.Consumables, L.Safety.CatConsumables, FontAwesomeIcon.Utensils),
		new Entry(Tab.Cleanup, L.Cleanup.Cat, FontAwesomeIcon.TrashAlt),
		new Entry(Tab.Humanizer, L.Safety.CatHumanizer, FontAwesomeIcon.Walking),
		new Entry(Tab.PartyInvites, L.Safety.CatPartyInvites, FontAwesomeIcon.UserSlash),
		new Entry(Tab.GmAlert, L.Safety.CatGmAlert, FontAwesomeIcon.UserSecret)
	};

	private Tab activeTab;

	private bool resetScroll;

	public void Draw(Plugin plugin)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float x = 196f * globalScale;
		using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero))
		{
			using (ImRaii.ChildDisposable childDisposable = ImRaii.Child("##atm_settings_nav", new Vector2(x, -1f), border: false, ImGuiWindowFlags.NoScrollbar))
			{
				if ((bool)childDisposable)
				{
					DrawNav();
				}
			}
			ImGui.SameLine(0f, 18f * globalScale);
			using ImRaii.ChildDisposable childDisposable2 = ImRaii.Child("##atm_settings_content", new Vector2(-1f, -1f), border: false, ImGuiWindowFlags.None);
			if ((bool)childDisposable2)
			{
				DrawContent(plugin);
			}
		}
	}

	private void DrawNav()
	{
		float width = 196f;
		for (int i = 0; i < entries.Length; i++)
		{
			Entry entry = entries[i];
			ButtonStyle style = ((activeTab == entry.Tab) ? ButtonStyle.Tinted : ButtonStyle.Plain);
			ImGui.PushID(i);
			bool flag = Gw.Button(Loc.T(entry.Label), style, ButtonSize.Regular, IconGlyphs.Of(entry.Icon), width);
			ImGui.PopID();
			if (flag)
			{
				Select(entry.Tab);
			}
		}
	}

	private void Select(Tab tab)
	{
		if (activeTab != tab)
		{
			activeTab = tab;
			resetScroll = true;
		}
	}

	private void DrawContent(Plugin plugin)
	{
		Configuration configuration = plugin.Configuration;
		if (resetScroll)
		{
			ImGui.SetScrollY(0f);
			resetScroll = false;
		}
		using (Motion.PushSwitch("##atm_settings_tab", (int)activeTab))
		{
			switch (activeTab)
			{
			case Tab.General:
				GeneralSettings.Draw(configuration);
				break;
			case Tab.Maps:
				MapSettings.Draw(configuration, plugin.Catalog);
				break;
			case Tab.Dungeons:
				DungeonSettings.Draw(configuration);
				break;
			case Tab.Repair:
				RepairSettings.Draw(configuration);
				break;
			case Tab.Consumables:
				ConsumableSettings.Draw(configuration);
				break;
			case Tab.Cleanup:
				CleanupSettings.Draw(configuration);
				break;
			case Tab.Humanizer:
				HumanizerSettings.Draw(configuration);
				break;
			case Tab.PartyInvites:
				PartyInviteSettings.Draw(configuration);
				break;
			case Tab.GmAlert:
				GmAlertSettings.Draw(configuration);
				break;
			}
		}
	}
}
