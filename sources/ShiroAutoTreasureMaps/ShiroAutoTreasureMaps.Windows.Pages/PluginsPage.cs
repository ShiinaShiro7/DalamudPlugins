using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class PluginsPage
{
	private const float PadX = 16f;

	private const float DiscRadius = 17f;

	private const float InstallButtonHeight = 30f;

	public void Draw()
	{
		IReadOnlyList<ExternalPlugin> all = ExternalPlugins.All;
		int num = 0;
		for (int i = 0; i < all.Count; i++)
		{
			if (ExternalPlugins.Catalog[all[i]].Required && !ExternalPlugins.IsInstalled(all[i]))
			{
				num++;
			}
		}
		string subtitle = ((num == 0) ? Loc.T(L.Plugins.AllInstalled) : Loc.Plural(L.Plugins.Missing, num));
		PageHeader.Draw(Loc.T(L.Plugins.Title), subtitle, (num == 0) ? Styling.AccentMint : Styling.AccentRose);
		for (int j = 0; j < all.Count; j++)
		{
			DrawCard(all[j]);
			Styling.VSpace(4f);
		}
		Styling.VSpace(6f);
		using (Fonts.PushCaption())
		{
			Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
			float x = ImGui.GetContentRegionAvail().X;
			string text = Loc.T(L.Plugins.Footer);
			TextDraw.Wrapped(text, cursorScreenPos, x, Styling.TextMuted);
			ImGui.Dummy(new Vector2(x, TextDraw.MeasureWrapped(text, x).Y));
		}
	}

	private static string Purpose(ExternalPlugin plugin)
	{
		return plugin switch
		{
			ExternalPlugin.Vnavmesh => Loc.T(L.Plugins.PurposeVnavmesh), 
			ExternalPlugin.BossMod => Loc.T(L.Plugins.PurposeBossMod), 
			ExternalPlugin.RotationSolver => Loc.T(L.Plugins.PurposeRotationSolver), 
			ExternalPlugin.Lifestream => Loc.T(L.Plugins.PurposeLifestream), 
			_ => ExternalPlugins.Catalog[plugin].Purpose, 
		};
	}

	private static void DrawCard(ExternalPlugin plugin)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ExternalPluginInfo externalPluginInfo = ExternalPlugins.Catalog[plugin];
		bool flag = ExternalPlugins.IsInstalled(plugin);
		bool installing = PluginInstaller.IsInstalling(plugin);
		bool required = externalPluginInfo.Required;
		(FontAwesomeIcon, Vector4) tuple;
		if (flag)
		{
			tuple = (FontAwesomeIcon.CheckCircle, Styling.AccentMint);
		}
		else
		{
			tuple = ((!required) ? (FontAwesomeIcon.Circle, Styling.TextDim) : (FontAwesomeIcon.TimesCircle, Styling.AccentRose));
		}
		(FontAwesomeIcon, Vector4) tuple2 = tuple;
		FontAwesomeIcon item = tuple2.Item1;
		Vector4 item2 = tuple2.Item2;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 76f * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector2 = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Tile(windowDrawList, cursorScreenPos, vector2, 10f * globalScale, item2, 0.06f);
		float num = 16f * globalScale;
		float num2 = cursorScreenPos.Y + vector.Y * 0.5f;
		float num3 = 17f * globalScale;
		Vector2 center = new Vector2(cursorScreenPos.X + num + num3, num2);
		ProgressRing.Disc(center, num3, Styling.Tint(Styling.Surface1, item2, 0.3f));
		ProgressRing.Track(center, num3, 1.2f * globalScale, Styling.WithAlpha(item2, 0.7f));
		ProgressRing.CenterIcon(center, item, item2, num3 * 0.95f);
		float num4 = DrawAction(plugin, flag, installing, vector2, num2);
		string text = Purpose(plugin);
		float num5 = center.X + num3 + 16f * globalScale;
		float maxWidth = vector2.X - num - num4 - num5;
		float y;
		using (Fonts.PushHeadline())
		{
			y = TextDraw.Measure(externalPluginInfo.DisplayName).Y;
		}
		float y2;
		using (Fonts.PushCaption())
		{
			y2 = TextDraw.Measure(text).Y;
		}
		float num6 = num2 - (y + 3f * globalScale + y2) * 0.5f;
		Vector2 vector3;
		using (Fonts.PushHeadline())
		{
			vector3 = TextDraw.Measure(externalPluginInfo.DisplayName);
			TextDraw.At(externalPluginInfo.DisplayName, new Vector2(num5, num6), Styling.TextStrong);
		}
		DrawRequirementTag(windowDrawList, externalPluginInfo.Required, num5 + vector3.X + 10f * globalScale, num6 + y * 0.5f);
		using (Fonts.PushCaption())
		{
			TextDraw.At(TextDraw.Truncate(text, maxWidth), new Vector2(num5, num6 + y + 3f * globalScale), Styling.TextDim);
		}
		Vector2 vector4 = new Vector2(num5, num6);
		if (Hit.HoveringRect(vector4, vector4 + vector3))
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			Tooltip.Show(Loc.T(L.Plugins.RepoHint, externalPluginInfo.RepoUrl));
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				UrlActions.OpenInBrowser(externalPluginInfo.RepoUrl);
			}
			else if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
			{
				ImGui.SetClipboardText(externalPluginInfo.RepoUrl);
			}
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(vector);
	}

	private static void DrawRequirementTag(ImDrawListPtr drawList, bool required, float x, float midY)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string text = Loc.Upper(required ? Loc.T(L.Plugins.Required) : Loc.T(L.Plugins.Optional));
		using (Fonts.PushCaption())
		{
			Vector2 vector = TextDraw.Measure(text);
			Vector2 vector2 = new Vector2(x, midY - vector.Y * 0.5f - 3f * globalScale);
			Vector2 max = vector2 + vector + new Vector2(14f * globalScale, 6f * globalScale);
			Vector4 c = (required ? Styling.AccentGlow : Styling.TextDim);
			Paint.Pill(drawList, vector2, max, Styling.WithAlpha(c, 0.18f), Styling.WithAlpha(c, 0.45f));
			TextDraw.Middle(text, vector2, max, required ? Styling.AccentGlowSoft : Styling.TextSecondary);
		}
	}

	private static float DrawAction(ExternalPlugin plugin, bool installed, bool installing, Vector2 end, float midY)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 16f * globalScale;
		if (installed)
		{
			string text = Loc.T(L.Plugins.Installed);
			Vector2 vector = TextDraw.Measure(text);
			Vector2 vector2 = TextDraw.IconSize(FontAwesomeIcon.Check);
			float num2 = end.X - num - vector.X;
			TextDraw.At(text, new Vector2(num2, midY - vector.Y * 0.5f), Styling.AccentMint);
			float num3 = num2 - 6f * globalScale - vector2.X;
			TextDraw.Icon(FontAwesomeIcon.Check, new Vector2(num3, midY - vector2.Y * 0.5f), Styling.AccentMint);
			return end.X - num - num3 + 12f * globalScale;
		}
		string label = (installing ? Loc.T(L.Plugins.Installing) : Loc.T(L.Plugins.Install));
		float num4 = PillButton.Width(label, FontAwesomeIcon.Download);
		ImGui.SetCursorScreenPos(new Vector2(end.X - num - num4, midY - 30f * globalScale * 0.5f));
		ImGui.PushID((nint)(plugin + 1));
		if (PillButton.Draw("##install", label, Styling.AccentGlow, PillButton.Emphasis.Filled, FontAwesomeIcon.Download, !installing, 30f))
		{
			PluginInstaller.Install(plugin);
		}
		ImGui.PopID();
		return num4 + 12f * globalScale;
	}
}
