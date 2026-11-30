using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Pooled world-space feedback text: damage numbers (summed per target so hundreds of bullets don't spam) and
    /// short callouts over the squad (+DMG!, RATE UP!, +12).
    /// Each kind is a template in Prefabs/UI/WorldText.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class WorldText : MonoBehaviour, IScreenPrefab
    {
        class Item
        {
            public TextMeshPro tm, kind;
            public Transform tr;
            public Vector3 vel;
            public float t, life;
            public Color color;
            public bool callout;
        }

        struct Acc
        {
            public float sum, timer;
            public bool crit;
        }

        [Header("Templates (they preview the texts in the editor and are hidden in the game)")]
        [SerializeField] TextMeshPro damage;
        [Tooltip("Heavy hits of the commander.")]
        [SerializeField] TextMeshPro crit;
        [Tooltip("Its colour is set by the event: green, red or gold. Some events also make it a bit bigger or smaller.")]
        [SerializeField] TextMeshPro callout;

        static WorldText instance;
        readonly List<Item> active = new();
        readonly Dictionary<TextMeshPro, Stack<Item>> pools = new();
        readonly Dictionary<Target, Acc> pending = new();
        readonly List<Target> keys = new();

        public bool IsWired => damage && crit && callout;

        public static WorldText I
        {
            get
            {
                if (!instance)
                {
                    instance = Instantiate(Art.Assets.worldText);
                    instance.name = "WorldText";
                }
                return instance;
            }
        }

        void Awake()
        {
            Themes.Apply(transform);
            damage.gameObject.SetActive(false);
            crit.gameObject.SetActive(false);
            callout.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ---------------- API ----------------

        /// <summary>Hides/shows every floating number and callout (used under modal screens).</summary>
        public static void SetVisible(bool on)
        {
            if (instance) instance.gameObject.SetActive(on);
        }

        /// <summary>Queue damage dealt to a target; it's shown as one summed number every few frames.</summary>
        public static void Damage(Target target, float amount, bool crit)
        {
            if (!target || amount <= 0f) return;
            var w = I;
            w.pending.TryGetValue(target, out var a);
            a.sum += amount;
            a.crit |= crit;
            w.pending[target] = a;
        }

        /// <summary>Short punchy text over the squad: upgrades, gate results.</summary>
        public static void Callout(Vector3 worldPos, string text, Color color, float sizeMul = 1f)
        {
            var w = I;
            var it = w.Spawn(w.callout, text, color, sizeMul, UiTheme.Current.calloutLife);
            it.tr.position = worldPos;
            it.vel = Vector3.up * 1.6f;
        }

        // ---------------- internals ----------------

        Item Spawn(TextMeshPro kind, string text, Color color, float sizeMul, float life)
        {
            if (active.Count >= UiTheme.Current.damageMaxActive + 8)
            {
                var oldest = active[0];
                active.RemoveAt(0);
                Release(oldest);
            }
            Item it;
            if (Pool(kind).Count > 0) it = Pool(kind).Pop();
            else
            {
                var tm = Instantiate(kind, transform);
                tm.name = kind.name;
                it = new Item { tm = tm, tr = tm.transform, kind = kind };
            }
            it.tm.gameObject.SetActive(true);
            it.tm.text = text;
            it.tm.fontSize = kind.fontSize * sizeMul;
            it.tm.color = color;
            it.color = color;
            it.t = 0f;
            it.life = life;
            it.callout = kind == callout;
            it.tr.localScale = kind.transform.localScale * 0.3f;
            active.Add(it);
            return it;
        }

        Stack<Item> Pool(TextMeshPro kind)
        {
            if (!pools.TryGetValue(kind, out var stack)) pools[kind] = stack = new Stack<Item>();
            return stack;
        }

        void Release(Item it)
        {
            it.tm.gameObject.SetActive(false);
            Pool(it.kind).Push(it);
        }

        void Update()
        {
            var th = UiTheme.Current;
            float dt = Time.deltaTime;

            // Flush summed damage.
            keys.Clear();
            keys.AddRange(pending.Keys);
            foreach (var target in keys)
            {
                var a = pending[target];
                a.timer -= dt;
                bool gone = !target || !target.Alive;
                if ((a.timer <= 0f || gone) && a.sum > 0f)
                {
                    if (target) Emit(target, a.sum, a.crit);
                    a.sum = 0f;
                    a.crit = false;
                    a.timer = th.damageInterval;
                }
                if (gone) pending.Remove(target);
                else pending[target] = a;
            }

            // Animate.
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var it = active[i];
                it.t += dt;
                float k = it.t / it.life;
                if (k >= 1f)
                {
                    active.RemoveAt(i);
                    Release(it);
                    continue;
                }
                it.tr.position += it.vel * dt;
                it.vel *= 1f - 3f * dt; // decelerate: quick pop up, then hang
                // Scale: snap in with overshoot, settle, shrink a touch at the end.
                float pop = it.t < 0.16f ? Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(it.t / 0.16f, it.callout ? 3f : 2f)) : 1f;
                float end = Mathf.Lerp(1f, 0.8f, Mathf.InverseLerp(0.7f, 1f, k));
                it.tr.localScale = it.kind.transform.localScale * (pop * end);
                float a = 1f - Mathf.InverseLerp(0.65f, 1f, k);
                it.tm.color = new Color(it.color.r, it.color.g, it.color.b, a);
            }
        }

        void Emit(Target target, float amount, bool heavy)
        {
            var th = UiTheme.Current;
            string text = amount < 10f ? Mathf.Max(1, Mathf.RoundToInt(amount)).ToString() : RollingCounter.Format(Mathf.RoundToInt(amount), true);
            if (heavy) text += "!";
            var kind = heavy ? crit : damage;
            var it = Spawn(kind, text, kind.color, 1f, th.damageLife);
            Vector3 p = target.transform.position;
            it.tr.position = new Vector3(p.x + Random.Range(-0.5f, 0.5f), target.hitHeight + Random.Range(1f, 1.6f), p.z - target.depth);
            it.vel = new Vector3(Random.Range(-0.6f, 0.6f), th.damageRise * 2.2f, 0f);
        }
    }
}
