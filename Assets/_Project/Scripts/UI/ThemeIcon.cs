using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>An icon the theme may replace: its icon slot wins over the sprite saved in the prefab.</summary>
    [RequireComponent(typeof(Image))]
    public class ThemeIcon : MonoBehaviour, IThemed
    {
        public Icon icon;

        public void ApplyTheme(UiTheme t)
        {
            var custom = UiIcons.Override(icon);
            if (custom) GetComponent<Image>().sprite = custom;
        }
    }
}
