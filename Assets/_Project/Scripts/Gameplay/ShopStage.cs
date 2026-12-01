using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The shop showcase: its own commander and soldiers (copies of the battle prefabs) standing at ease where the
    /// squad was, which is hidden meanwhile. Turned by the finger; a new skin runs through them as a wave from the
    /// commander. It also frames the camera: the formation, the same squad as seen in battle, or the roadside for
    /// maps. Slots, shots and timings live in Prefabs/ShopStage.prefab.
    /// </summary>
    public class ShopStage : MonoBehaviour, IPrefabParts
    {
        /// <summary>Where the camera stands and what it looks at, in metres from the squad.</summary>
        [Serializable]
        public struct Shot
        {
            public Vector3 camera;
            public Vector3 lookAt;
        }

        const float FacingPlayer = 180f, FacingBattle = 0f;

        [Tooltip("Turns with the finger. Slots are its children; +Z is where a soldier faces.")]
        [SerializeField] Transform formation;
        [SerializeField] Transform commanderSlot;
        [SerializeField] Transform[] soldierSlots;
        [Tooltip("Standing at ease.")]
        [SerializeField] RuntimeAnimatorController idle;
        [Tooltip("Flashes over a unit as it changes.")]
        [SerializeField] Material flash;

        [Header("Camera")]
        [SerializeField] Shot parade;
        [Tooltip("The battle camera's angle and distance, with the squad kept in the open part of the screen.")]
        [SerializeField] Shot battle;
        [Tooltip("Looks across the road; slides along it between 0 and Road Length.")]
        [SerializeField] Shot roadside;
        [SerializeField] float cameraSeconds = 0.55f;
        [SerializeField] float roadLength = 22f;
        [Tooltip("Metres per second of the idle slide along the road.")]
        [SerializeField] float roadSpeed = 1.6f;

        [Header("Finger")]
        [Tooltip("Degrees per canvas unit of drag.")]
        [SerializeField] float turnPerUnit = 0.35f;
        [Tooltip("Metres of road per canvas unit of drag.")]
        [SerializeField] float slidePerUnit = 0.025f;

        [Header("Reactions")]
        [Tooltip("Delay from one soldier to the next in a change of skin.")]
        [SerializeField] float waveStep = 0.04f;
        [SerializeField] float flashSeconds = 0.07f;
        [SerializeField] float hopHeight = 0.45f;
        [SerializeField] float hopSeconds = 0.36f;
        [SerializeField] Color muzzleColor = new(1f, 0.82f, 0.35f);
        [Tooltip("Where the commander's salute flashes, from the commander.")]
        [SerializeField] Vector3 muzzle = new(0.15f, 1.15f, 0.7f);

        class Unit
        {
            public SoldierView view;
            public Animator animator;
            public SkinDef worn;
            public float changeAt = -1f, flashEnd = -1f;
            public Renderer[] flashed;
            public Material[][] materials;
        }

        /// <summary>Commander first, then by distance from them: the order of the wave.</summary>
        readonly List<Unit> units = new();
        PlayerSquad squad;
        CameraFollow cam;
        SkinDef target;
        bool shown, onRoad, battleView, held;
        float yaw, spin, slide, slideDirection = 1f, slideRest, celebration = -1f;
        /// <summary>Angle the formation is turning to on its own (into and out of the battle view).</summary>
        float? turnTo;
        float paradeYaw;
        int shots;

        public bool IsWired => formation && commanderSlot && soldierSlots is { Length: 8 } &&
                               PrefabParts.All(soldierSlots) && idle && flash;

        public bool Shown => shown;
        public bool BattleView => battleView;
        /// <summary>How many soldiers the showcase has (the commander included).</summary>
        public int UnitCount => units.Count;

        /// <summary>Builds the showcase, hidden. Null (the shop then works without it) when the prefab is incomplete.</summary>
        public static ShopStage Create()
        {
            var prefab = Art.Assets ? Art.Assets.shopStage : null;
            if (!prefab || !prefab.IsWired)
            {
                Debug.LogError("[SHOP] The showcase prefab (GameAssets.shopStage) is missing or incomplete.");
                return null;
            }
            var stage = Instantiate(prefab);
            stage.name = "ShopStage";
            stage.Populate();
            stage.gameObject.SetActive(false);
            return stage;
        }

        void Populate()
        {
            Add(Art.Assets.commanderUnit, commanderSlot);
            var order = new List<Transform>(soldierSlots);
            order.Sort((a, b) => (a.position - commanderSlot.position).sqrMagnitude
                .CompareTo((b.position - commanderSlot.position).sqrMagnitude));
            foreach (var slot in order) Add(Art.Assets.soldierUnit, slot);
        }

        void Add(SoldierView prefab, Transform slot)
        {
            var root = SoldierView.Spawn(prefab, slot);
            var unit = new Unit { view = root.GetComponent<SoldierView>(), animator = root.GetComponentInChildren<Animator>() };
            unit.animator.runtimeAnimatorController = idle;
            units.Add(unit);
        }

        void OnDestroy() => Cosmetics.SkinChanged -= OnSkinChanged;

        // ---------------- Show / hide ----------------

        public void Show(PlayerSquad playerSquad, CameraFollow follow)
        {
            squad = playerSquad;
            cam = follow;
            shown = true;
            onRoad = battleView = held = false;
            yaw = FacingPlayer;
            spin = slide = slideRest = 0f;
            celebration = -1f;
            turnTo = null;
            var at = squad.transform.position;
            transform.position = new Vector3(at.x, 0f, at.z);
            formation.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (squad.UnitsRoot) squad.UnitsRoot.gameObject.SetActive(false);
            gameObject.SetActive(true);

            target = Cosmetics.Skin;
            foreach (var unit in units)
            {
                unit.changeAt = unit.flashEnd = -1f;
                unit.worn = target;
                unit.view.Wear(target);
                unit.view.transform.localPosition = Vector3.zero;
                unit.view.Desync(); // a re-enabled animator restarts: without this they would breathe in step
            }
            // Subscribed after the units themselves, so this runs after they changed and can hold them back.
            Cosmetics.SkinChanged -= OnSkinChanged;
            Cosmetics.SkinChanged += OnSkinChanged;
            Frame(cameraSeconds);
        }

        /// <summary>Gives the camera and the battle squad back.</summary>
        public void Hide(float seconds)
        {
            if (!shown) return;
            shown = false;
            Cosmetics.SkinChanged -= OnSkinChanged;
            foreach (var unit in units) Unflash(unit);
            if (cam) cam.Unstage(seconds);
            gameObject.SetActive(false);
            if (!squad || !squad.UnitsRoot) return;
            squad.UnitsRoot.gameObject.SetActive(true);
            foreach (var view in squad.UnitsRoot.GetComponentsInChildren<SoldierView>()) view.Desync();
        }

        // ---------------- Camera and finger ----------------

        public void ShowRoadside(bool on)
        {
            if (!shown || on == onRoad) return;
            if (battleView) ShowBattleView(false);
            onRoad = on;
            spin = 0f;
            slideRest = 0f;
            Frame(cameraSeconds);
        }

        public void ShowBattleView(bool on)
        {
            if (!shown || onRoad || on == battleView) return;
            battleView = on;
            spin = 0f;
            if (on) paradeYaw = turnTo ?? yaw;
            turnTo = on ? FacingBattle : paradeYaw;
            Frame(cameraSeconds);
        }

        Shot Current => onRoad ? roadside : battleView ? battle : parade;

        void Frame(float seconds)
        {
            if (cam) cam.Stage(Place(Current.camera), Place(Current.lookAt), seconds);
        }

        Vector3 Place(Vector3 offset) => transform.position + offset + (onRoad ? Vector3.forward * slide : Vector3.zero);

        /// <summary>A finger came down on the showcase: nothing moves on its own under it.</summary>
        public void Press()
        {
            held = true;
            spin = 0f;
        }

        /// <summary>A finger moving over the showcase, in canvas units.</summary>
        public void Drag(float dx)
        {
            if (!shown) return;
            if (onRoad)
            {
                slide = Mathf.Clamp(slide - dx * slidePerUnit, 0f, roadLength);
                slideRest = 2f;
            }
            else if (!battleView)
            {
                spin = 0f;
                turnTo = null;
                yaw -= dx * turnPerUnit;
            }
        }

        /// <param name="speed">Finger speed at release, canvas units per second.</param>
        public void Release(float speed)
        {
            held = false;
            if (shown && !onRoad && !battleView) spin = Mathf.Clamp(-speed * turnPerUnit, -540f, 540f);
        }

        // ---------------- Reactions ----------------

        /// <summary>A purchase: the commander fires a salute and the squad hops.</summary>
        public void Celebrate()
        {
            if (!shown) return;
            celebration = Time.unscaledTime;
            shots = 0;
        }

        void OnSkinChanged()
        {
            target = Cosmetics.Skin;
            float now = Time.unscaledTime;
            bool any = false;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                Unflash(unit);
                // The unit has already switched by itself: put the old look back until the wave reaches it.
                unit.view.Wear(unit.worn);
                unit.changeAt = unit.worn == target ? -1f : now + i * waveStep;
                any |= unit.changeAt >= 0f;
            }
            if (!any) return;
            Sfx.Dress();
            Haptics.Light();
        }

        void Flash(Unit unit)
        {
            Unflash(unit);
            unit.flashed = unit.view.GetComponentsInChildren<Renderer>();
            unit.materials = new Material[unit.flashed.Length][];
            for (int i = 0; i < unit.flashed.Length; i++)
            {
                var r = unit.flashed[i];
                unit.materials[i] = r.sharedMaterials;
                var white = new Material[unit.materials[i].Length];
                for (int m = 0; m < white.Length; m++) white[m] = flash;
                r.sharedMaterials = white;
            }
            unit.flashEnd = Time.unscaledTime + flashSeconds;
        }

        static void Unflash(Unit unit)
        {
            unit.flashEnd = -1f;
            if (unit.flashed == null) return;
            for (int i = 0; i < unit.flashed.Length; i++)
                if (unit.flashed[i]) unit.flashed[i].sharedMaterials = unit.materials[i];
            unit.flashed = null;
        }

        // ---------------- Frame ----------------

        void Update()
        {
            if (!shown) return;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;

            foreach (var unit in units)
            {
                if (unit.flashEnd >= 0f && now >= unit.flashEnd) Unflash(unit);
                if (unit.changeAt < 0f || now < unit.changeAt) continue;
                unit.changeAt = -1f;
                unit.worn = target;
                unit.view.Wear(target);
                Flash(unit);
                Pop.Play(unit.view.transform, 1.12f);
            }

            if (onRoad)
            {
                if (!held && slideRest > 0f) slideRest -= dt;
                else if (!held)
                {
                    slide += slideDirection * roadSpeed * dt;
                    if (slide >= roadLength) slideDirection = -1f;
                    else if (slide <= 0f) slideDirection = 1f;
                    slide = Mathf.Clamp(slide, 0f, roadLength);
                }
                if (cam) cam.MoveStage(Place(roadside.camera), Place(roadside.lookAt));
            }
            if (turnTo is { } goal)
            {
                yaw = Mathf.LerpAngle(yaw, goal, 1f - Mathf.Exp(-9f * dt));
                if (!battleView && Mathf.Abs(Mathf.DeltaAngle(yaw, goal)) < 0.5f)
                {
                    yaw = goal;
                    turnTo = null;
                }
            }
            else
            {
                yaw += spin * dt;
                spin *= Mathf.Exp(-4f * dt);
            }
            formation.localRotation = Quaternion.Euler(0f, yaw, 0f);

            if (celebration >= 0f) Salute(now - celebration);
        }

        void Salute(float t)
        {
            if (shots < 3 && t >= shots * 0.13f)
            {
                shots++;
                var commander = units[0].view.transform;
                Fx.Muzzle(commander.TransformPoint(muzzle), muzzleColor);
                Sfx.Shot(2);
                Haptics.Light();
            }
            bool busy = shots < 3;
            for (int i = 0; i < units.Count; i++)
            {
                float k = Mathf.Clamp01((t - i * waveStep) / hopSeconds);
                if (k < 1f) busy = true;
                units[i].view.transform.localPosition = Vector3.up * (Mathf.Sin(k * Mathf.PI) * hopHeight);
            }
            if (!busy) celebration = -1f;
        }
    }
}
