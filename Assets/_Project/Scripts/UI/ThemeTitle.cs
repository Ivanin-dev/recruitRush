using UnityEngine;

namespace RecruitRush
{
    /// <summary>Gives a two-layer title the theme's font, outline materials and gradient.</summary>
    public class ThemeTitle : MonoBehaviour, IThemed
    {
        public TitleText title;
        [Tooltip("Gold gradient instead of silver.")]
        public bool gold;

        public void ApplyTheme(UiTheme t)
        {
            if (!title.face || !title.back)
            {
                Debug.LogError("[UI] ThemeTitle needs both text layers assigned.", this);
                return;
            }
            UiKit.StyleTitle(title);
            if (gold) title.SetGradient(t.titleGoldTop, t.titleGoldBottom);
            else title.SetGradient(t.titleSilverTop, t.titleSilverBottom);
        }
    }
}
