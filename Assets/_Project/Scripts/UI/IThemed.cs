using UnityEngine;

namespace RecruitRush
{
    /// <summary>A piece of a UI prefab that takes its colours from <see cref="UiTheme"/>.</summary>
    public interface IThemed
    {
        void ApplyTheme(UiTheme theme);
    }

    /// <summary>A colour of the theme palette.</summary>
    public enum ThemeColor
    {
        SlateFace, SlateLip, SlateTrack, TextMain, TextMuted, Blue, BlueDark, Green, GreenDark, Red, RedDark,
        Gold, GoldDark, GoldText, Edge, Dim
    }

    public static class Themes
    {
        public static Color Get(this UiTheme t, ThemeColor role) => role switch
        {
            ThemeColor.SlateFace => t.slateFace,
            ThemeColor.SlateLip => t.slateLip,
            ThemeColor.SlateTrack => t.slateTrack,
            ThemeColor.TextMain => t.textMain,
            ThemeColor.TextMuted => t.textMuted,
            ThemeColor.Blue => t.blue,
            ThemeColor.BlueDark => t.blueDark,
            ThemeColor.Green => t.green,
            ThemeColor.GreenDark => t.greenDark,
            ThemeColor.Red => t.red,
            ThemeColor.RedDark => t.redDark,
            ThemeColor.Gold => t.gold,
            ThemeColor.GoldDark => t.goldDark,
            ThemeColor.GoldText => t.goldText,
            ThemeColor.Dim => t.dim,
            _ => t.edge
        };

        /// <summary>Colours every themed piece under <paramref name="root"/>, hidden ones included.</summary>
        public static void Apply(Transform root)
        {
            var theme = UiTheme.Current;
            foreach (var piece in root.GetComponentsInChildren<IThemed>(true)) piece.ApplyTheme(theme);
        }
    }
}
