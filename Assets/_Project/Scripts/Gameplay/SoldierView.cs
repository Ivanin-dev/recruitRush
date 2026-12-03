using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecruitRush
{
    /// <summary>
    /// A soldier prefab (or the soldier inside an enemy or boss prefab): a nested character model whose size,
    /// shadows and animator are set in the prefab. A unit marked as the player's wears the shop skin shown right now
    /// (<see cref="Cosmetics.Skin"/>) and follows later switches. A unit made by <see cref="Spawn"/> is drawn as one
    /// mesh (<see cref="SoldierMesh"/>).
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

        // Drawing the unit as one mesh: the body renderer takes the parts in; what it had before comes back on a change.
        bool merging;
        SkinnedMeshRenderer body;
        Mesh bodyMesh;
        Transform[] bodyBones;
        Bounds bodyBounds;
        readonly List<MeshRenderer> merged = new();

        // Animate(false) holds the pose; the animator is off.
        bool frozen;
        // Shadows: the renderers switched to cast none, so they can be switched back (see CastShadows).
        bool noShadows;
        readonly List<Renderer> shadowOff = new();
        static readonly List<Renderer> scratch = new();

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
            Split(); // the parts change on their own renderers

            var look = !skin ? default : wears == Wears.Commander ? skin.commander : skin.soldier;
            var material = skin ? skin.material : null;
            for (int i = 0; i < uniform.Length; i++)
                uniform[i].sharedMaterial = material ? material : ownMaterials[i];
            head.sharedMesh = look.head ? look.head : ownHead;
            Fill(headExtra, look.headExtra, material ? material : ownHeadExtra);
            Fill(back, look.back, material ? material : ownBack);
            if (merging) Merge();
        }

        /// <summary>
        /// Draws the body and every part that looks like it (same material and shadows) as one mesh. The others stay as
        /// they are: a back piece set to cast no shadow keeps its own renderer, and so does a part whose mesh the game
        /// may not read.
        /// </summary>
        void Merge()
        {
            merging = true;
            Split();
            if (!body)
            {
                var skinned = GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (skinned.Length != 1) return;
                body = skinned[0];
            }
            if (!body.sharedMesh || !body.sharedMesh.isReadable || body.sharedMesh.subMeshCount != 1 ||
                body.sharedMaterials.Length != 1) return;

            foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
                if (merged.Count < SoldierMesh.MaxParts && Fits(part)) merged.Add(part);
            if (merged.Count == 0) return;

            bodyMesh = body.sharedMesh;
            bodyBones = body.bones;
            bodyBounds = body.localBounds;

            var made = SoldierMesh.Get(body, bodyMesh, bodyBounds, merged);
            var bones = new Transform[bodyBones.Length + merged.Count];
            bodyBones.CopyTo(bones, 0);
            for (int i = 0; i < merged.Count; i++)
            {
                bones[bodyBones.Length + i] = merged[i].transform;
                merged[i].enabled = false;
            }
            body.sharedMesh = made.mesh;
            body.bones = bones;
            body.localBounds = made.bounds;
        }

        bool Fits(MeshRenderer part)
        {
            if (!part.enabled || part.sharedMaterial != body.sharedMaterial || part.sharedMaterials.Length != 1) return false;
            if (ModeOf(part) != ModeOf(body) || part.receiveShadows != body.receiveShadows) return false;
            if (!part.TryGetComponent(out MeshFilter filter) || part.TryGetComponent(out TMPro.TMP_Text _)) return false;
            var mesh = filter.sharedMesh;
            if (!mesh || !mesh.isReadable || mesh.subMeshCount != 1) return false;
            for (var t = part.transform; t && t != transform; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>What a renderer casts when this unit casts shadows (a unit set to cast none has them all off).</summary>
        ShadowCastingMode ModeOf(Renderer r) => shadowOff.Contains(r) ? ShadowCastingMode.On : r.shadowCastingMode;

        /// <summary>
        /// Holds the unit in its current pose (or lets it move again, from where it stopped). Used on the inner ranks
        /// of a big squad on a weak phone: the animators are the biggest cost on the CPU after drawing.
        /// </summary>
        public void Animate(bool on)
        {
            if (!animator || frozen == !on) return;
            frozen = !on;
            animator.keepAnimatorStateOnDisable = true;
            animator.enabled = on;
        }

        /// <summary>
        /// Turns the unit's shadows off or back on. Used on the inner ranks of a big squad, whose shadows fall on their
        /// neighbours (see <see cref="PlayerSquad"/>). Only what casts a shadow is touched, so the unit comes back as it was.
        /// </summary>
        public void CastShadows(bool on)
        {
            if (noShadows == !on) return;
            noShadows = !on;
            if (on)
            {
                foreach (var r in shadowOff)
                    if (r) r.shadowCastingMode = ShadowCastingMode.On;
                shadowOff.Clear();
                return;
            }
            GetComponentsInChildren(true, scratch);
            foreach (var r in scratch)
            {
                if (r.shadowCastingMode != ShadowCastingMode.On) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                shadowOff.Add(r);
            }
            scratch.Clear();
        }

        /// <summary>Gives the body its own mesh back and shows the parts again.</summary>
        void Split()
        {
            if (merged.Count == 0) return;
            body.sharedMesh = bodyMesh;
            body.bones = bodyBones;
            body.localBounds = bodyBounds;
            foreach (var part in merged)
                if (part) part.enabled = true;
            merged.Clear();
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
            unit.Merge();
            unit.Desync();
            return unit.transform;
        }

        /// <summary>Random phase and speed, so the crowd doesn't march in lockstep.</summary>
        public void Desync()
        {
            if (!animator || !animator.runtimeAnimatorController || frozen) return; // a held pose stays as it is
            animator.Play(0, 0, Random.value);
            animator.speed = Random.Range(0.9f, 1.1f);
        }
    }
}
