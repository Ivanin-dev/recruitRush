using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A soldier prefab (or the soldier inside an enemy or boss prefab): a nested character model whose size,
    /// shadows and animator are set in the prefab. A unit marked as the player's wears the shop skin shown right now
    /// (<see cref="Cosmetics.Skin"/>) and follows later switches.
    /// </summary>
    public class SoldierView : MonoBehaviour, IPrefabParts
    {
        /// <summary>Which part of a skin this unit wears. Enemies stay <see cref="Wears.Nothing"/>.</summary>
        public enum Wears
        {
            Nothing,
            Soldier,
            Commander
        }

        [SerializeField] Animator animator;

        [Header("Shop skin (player units only)")]
        [Tooltip("Nothing on enemies and bosses. Soldier and Commander only on SoldierUnit and CommanderUnit.")]
        [SerializeField] Wears wears;
        [Tooltip("Model renderers that take the skin's material.")]
        [SerializeField] Renderer[] uniform;
        [Tooltip("The model's head. A skin may replace its mesh.")]
        [SerializeField] MeshFilter head;
        [Tooltip("Empty slot next to the head, shown only when the skin has a mesh for it.")]
        [SerializeField] MeshFilter headExtra;
        [Tooltip("Empty slot on the spine, shown only when the skin has a mesh for it.")]
        [SerializeField] MeshFilter back;

        // What the prefab came with: a skin's empty field brings it back.
        Material[] ownMaterials;
        Material ownHeadExtra, ownBack;
        Mesh ownHead;

        public Wears Role => wears;

        public bool IsWired => animator && animator.runtimeAnimatorController &&
                               (wears == Wears.Nothing ||
                                (PrefabParts.All(uniform) && head && Slot(headExtra) && Slot(back)));

        static bool Slot(MeshFilter slot) => slot && slot.TryGetComponent(out MeshRenderer r) && r.sharedMaterial;

        void OnEnable()
        {
            if (wears == Wears.Nothing) return;
            Cosmetics.SkinChanged += Dress;
            Dress(); // also catches up on a switch made while this unit was hidden
        }

        void OnDisable()
        {
            if (wears != Wears.Nothing) Cosmetics.SkinChanged -= Dress;
        }

        void Dress() => Wear(Cosmetics.Skin);

        /// <summary>
        /// Puts a skin on by switching shared meshes and materials (no per-unit copies). Null or an empty field
        /// gives back what the prefab has. Does nothing on a unit that wears nothing.
        /// </summary>
        public void Wear(SkinDef skin)
        {
            if (wears == Wears.Nothing || !IsWired) return;
            if (ownMaterials == null) Remember();

            var look = !skin ? default : wears == Wears.Commander ? skin.commander : skin.soldier;
            var material = skin ? skin.material : null;
            for (int i = 0; i < uniform.Length; i++)
                uniform[i].sharedMaterial = material ? material : ownMaterials[i];
            head.sharedMesh = look.head ? look.head : ownHead;
            Fill(headExtra, look.headExtra, material ? material : ownHeadExtra);
            Fill(back, look.back, material ? material : ownBack);
        }

        void Remember()
        {
            ownMaterials = new Material[uniform.Length];
            for (int i = 0; i < uniform.Length; i++) ownMaterials[i] = uniform[i].sharedMaterial;
            ownHead = head.sharedMesh;
            ownHeadExtra = headExtra.GetComponent<MeshRenderer>().sharedMaterial;
            ownBack = back.GetComponent<MeshRenderer>().sharedMaterial;
        }

        static void Fill(MeshFilter slot, Mesh mesh, Material material)
        {
            var r = slot.GetComponent<MeshRenderer>();
            slot.sharedMesh = mesh;
            r.sharedMaterial = material;
            r.enabled = mesh;
        }

        public static Transform Spawn(SoldierView prefab, Transform parent)
        {
            var unit = Instantiate(prefab, parent);
            unit.name = "Soldier";
            unit.Desync();
            return unit.transform;
        }

        /// <summary>Random phase and speed, so the crowd doesn't march in lockstep.</summary>
        public void Desync()
        {
            if (!animator || !animator.runtimeAnimatorController) return;
            animator.Play(0, 0, Random.value);
            animator.speed = Random.Range(0.9f, 1.1f);
        }
    }
}
