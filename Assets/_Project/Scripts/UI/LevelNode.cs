using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>A numbered node of the lobby's level road. The lobby clones it from a template saved in its prefab.</summary>
    public class LevelNode : MonoBehaviour
    {
        public TextMeshProUGUI number;
        [Tooltip("Gift shown on the current node when that level holds a chest. Empty on the other nodes.")]
        public GameObject gift;
    }
}
