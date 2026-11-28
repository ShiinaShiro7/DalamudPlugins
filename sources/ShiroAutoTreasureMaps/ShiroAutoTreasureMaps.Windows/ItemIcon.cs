using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Windows;

internal static class ItemIcon
{
	public static uint IdOf(uint itemId)
	{
		return Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId)?.Icon ?? 0;
	}

	public static void Draw(ImDrawListPtr drawList, uint iconId, Vector2 min, Vector2 max, float rounding, bool highQuality = false, float alpha = 1f)
	{
		if (iconId != 0)
		{
			IDalamudTextureWrap wrapOrEmpty = Svc.Texture.GetFromGameIcon(new GameIconLookup(iconId, highQuality)).GetWrapOrEmpty();
			drawList.AddImageRounded(wrapOrEmpty.Handle, min, max, Vector2.Zero, Vector2.One, Paint.Col(new Vector4(1f, 1f, 1f, alpha)), rounding, ImDrawFlags.RoundCornersAll);
		}
	}
}
