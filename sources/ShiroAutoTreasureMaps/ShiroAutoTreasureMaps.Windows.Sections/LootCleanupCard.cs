using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class LootCleanupCard
{
	private const float PadX = 12f;

	private const float PadY = 6f;

	private const float RowGap = 1f;

	private const float RowPad = 4f;

	private const float ButtonGap = 4f;

	private const float IconInset = 1f;

	private const float IconRounding = 3f;

	private const float TitleGap = 16f;

	private const float ColumnGap = 14f;

	private const float WideColumn = 180f;

	private static readonly List<(uint ItemId, bool HighQuality, uint IconId, string Label)> rows = new List<(uint, bool, uint, string)>();

	private static readonly Dictionary<uint, int> quantities = new Dictionary<uint, int>();

	private static int builtRevision = -1;

	private static LanguageInfo? builtLanguage;

	private static string kindsCaption = string.Empty;

	public static void Draw(TreasureController controller)
	{
		if (Plugin.Instance.Configuration.AutoDiscard && LootCleanup.HasShown)
		{
			if (LootCleanup.Revision != builtRevision || builtLanguage != Loc.Current)
			{
				Build();
			}
			Styling.VSpace(16f);
			DrawTitle(controller);
			DrawCard();
		}
	}

	private static void DrawTitle(TreasureController controller)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		string label = Loc.T(L.Cleanup.PendingTitle);
		Vector2 vector = TextDraw.SectionTitleSize(label);
		TextDraw.SectionTitle(label, cursorScreenPos, Styling.TextStrong);
		bool running = LootCleanup.Running;
		string label2 = Loc.T(running ? L.Cleanup.Discarding : L.Cleanup.DiscardNow);
		float num = PillButton.Width(label2, FontAwesomeIcon.TrashAlt);
		float num2 = 22f;
		float y = cursorScreenPos.Y + (vector.Y - num2 * globalScale) * 0.5f;
		using (Fonts.PushCaption())
		{
			float rightX = cursorScreenPos.X + x - num - 10f * globalScale;
			TextDraw.Right(kindsCaption, rightX, cursorScreenPos.Y + vector.Y - TextDraw.Measure(kindsCaption).Y, Styling.TextMuted);
		}
		bool enabled = !running && LootCleanup.HasPending && (!controller.Running || controller.Paused);
		ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + x - num, y));
		if (PillButton.Draw("##atm_cleanup_now", label2, Styling.AccentRose, PillButton.Emphasis.Tinted, FontAwesomeIcon.TrashAlt, enabled, num2))
		{
			LootCleanup.Start();
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, MathF.Max(vector.Y, num2 * globalScale) + 6f * globalScale));
	}

	private static void DrawCard()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = ImGui.GetTextLineHeight() + 4f * globalScale;
		float num2 = 1f * globalScale;
		int num3 = (((ImGui.GetContentRegionAvail().X - 24f * globalScale - 28f * globalScale) / 3f >= 180f * globalScale) ? 3 : 2);
		int num4 = (rows.Count + num3 - 1) / num3;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 12f * globalScale + (float)num4 * num + (float)(num4 - 1) * num2);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Card(windowDrawList, cursorScreenPos, max, 10f * globalScale, Styling.AccentRose, 0.03f);
		float num5 = cursorScreenPos.X + 12f * globalScale;
		float num6 = max.X - 12f * globalScale;
		float num7 = 14f * globalScale;
		float num8 = (num6 - num5 - num7 * (float)(num3 - 1)) / (float)num3;
		float num9 = (num - ImGui.GetTextLineHeight()) * 0.5f;
		string tooltip = Loc.T(L.Cleanup.Keep);
		uint num10 = 0u;
		for (int i = 0; i < rows.Count; i++)
		{
			float num11 = num5 + (float)(i % num3) * (num8 + num7);
			float num12 = cursorScreenPos.Y + 6f * globalScale + (float)(i / num3) * (num + num2);
			float num13 = 1f * globalScale;
			ItemIcon.Draw(windowDrawList, rows[i].IconId, new Vector2(num11 + num13, num12 + num13), new Vector2(num11 + num - num13, num12 + num - num13), 3f * globalScale, rows[i].HighQuality);
			float num14 = num11 + num8 - num;
			ImGui.SetCursorScreenPos(new Vector2(num14, num12));
			ImGui.PushID(i);
			if (IconButton.Draw(FontAwesomeIcon.ShieldAlt, "##atm_cleanup_keep", num, Styling.AccentMint, tooltip))
			{
				num10 = rows[i].ItemId;
			}
			ImGui.PopID();
			float num15 = num11 + num + 4f * globalScale;
			TextDraw.At(TextDraw.Truncate(rows[i].Label, num14 - 4f * globalScale - num15), new Vector2(num15, num12 + num9), Styling.TextSecondary);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(vector);
		if (num10 != 0)
		{
			LootCleanup.AddToWhitelist(num10);
		}
	}

	private static void Build()
	{
		builtRevision = LootCleanup.Revision;
		builtLanguage = Loc.Current;
		rows.Clear();
		quantities.Clear();
		Merge(LootCleanup.Pending);
		Merge(LootCleanup.Preview);
		foreach (var (key, arg) in quantities)
		{
			uint num3 = BagSnapshot.ItemIdOf(key);
			bool flag = BagSnapshot.IsHighQualityKey(key);
			string arg2 = (flag ? Loc.T(L.Cleanup.HighQualityName, NotableLoot.Name(num3)) : NotableLoot.Name(num3));
			rows.Add((num3, flag, ItemIcon.IdOf(num3), Loc.T(L.Cleanup.ItemLine, arg2, arg)));
		}
		kindsCaption = Loc.Plural(L.Cleanup.PendingKinds, rows.Count);
	}

	private static void Merge(IReadOnlyList<PendingLoot> items)
	{
		for (int i = 0; i < items.Count; i++)
		{
			PendingLoot pendingLoot = items[i];
			uint key = BagSnapshot.Key(pendingLoot.ItemId, pendingLoot.HighQuality);
			quantities[key] = quantities.GetValueOrDefault(key) + pendingLoot.Quantity;
		}
	}
}
