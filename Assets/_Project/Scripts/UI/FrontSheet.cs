using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// The endless campaign road: it winds as a sine wave, the current level always at the same height, with the front
    /// just under it. Everything follows from the level number, so the map itself has nothing to save.
    /// Lives in Front.prefab.
    /// </summary>
    public class FrontSheet : MonoBehaviour
    {
        // Enough nodes to run past both edges of the tallest screen, or the dotted road shows holes where levels belong.
        // Behind counts one extra level: the advance starts from the view of the level just beaten.
        const int EliteEvery = 5, Behind = 6, Ahead = 10, DotsPerLevel = 8;
        const float FrontBelow = 90f;

        [SerializeField] FrontLineGraphic front;
        [Tooltip("Paper grain and grid; moves with the road.")]
        [SerializeField] RectTransform grain;

        [Header("Templates (hidden)")]
        [SerializeField] LevelNode done;
        [SerializeField] LevelNode current, next, elite;
        [SerializeField] RectTransform chest, newTag, skull, dot, fortress, flag;
        [Tooltip("Coin and multiplier beside a fortress: an elite level pays more.")]
        [SerializeField] RectTransform reward;
        [Tooltip("Terrain; which one stands beside a level is picked by its number.")]
        [SerializeField] RectTransform[] scenery;

        [Header("Road (map units, from the bottom centre)")]
        [SerializeField] float home = 350f;
        [SerializeField] float step = 180f, amplitude = 230f, turn = 1.25f;

        [Header("Look")]
        [SerializeField] Color routeAhead = new(0.45f, 0.34f, 0.2f);
        [SerializeField] Color routeTaken = new(0.12f, 0.3f, 0.75f);
        [SerializeField] float nodeSize = 132f, currentSize = 188f;

        readonly List<GameObject> spawned = new();
        readonly List<(Image image, float at)> dots = new();
        RectTransform content, ownFlag, takenFlag, currentNode, doneNode;
        /// <summary>The level the road is laid out around.</summary>
        int level;

        public bool Advancing { get; private set; }

        public bool IsWired => front && grain && done && current && next && elite && chest && newTag && skull && dot &&
                               fortress && flag && reward && scenery != null && scenery.Length > 0;

        /// <summary>Where a point of the road is; whole numbers are levels.</summary>
        Vector2 Road(float n) => new(amplitude * Mathf.Sin(n * turn), home + (n - level) * step);

        public void Show(int shownLevel)
        {
            Stop();
            level = shownLevel;
            Build(level - 1, level, level);
            Scroll(0f);
            front.Set(home - FrontBelow, level);
        }

        /// <summary>The win being told: the beaten level is stamped, the front pushes on, the map follows.</summary>
        public void Advance(int shownLevel)
        {
            Stop();
            level = shownLevel;
            StartCoroutine(Run());
        }

        void Stop()
        {
            StopAllCoroutines();
            Advancing = false;
        }

        IEnumerator Run()
        {
            Advancing = true;
            int beaten = level - 1;
            float from = home - FrontBelow;
            Build(beaten - 1, beaten, beaten);
            Scroll(step);
            front.Set(from, beaten);
            yield return Over(0.4f, null);

            // The stamp.
            Build(beaten, 0, beaten);
            if (doneNode) Pop.Play(doneNode, 1.5f);
            Sfx.Stamp();
            if (beaten % EliteEvery == 0)
            {
                if (takenFlag) Pop.Play(takenFlag, 2.2f);
                Sfx.Boom(1.2f);
                Haptics.Heavy();
            }
            else Haptics.Medium();
            yield return Over(0.2f, null);

            // The front pushes over the stretch just won.
            int ticks = 0;
            yield return Over(0.5f, k =>
            {
                float eased = Mathf.SmoothStep(0f, 1f, k);
                front.Set(from + step * eased, beaten + eased);
                Paint(beaten + eased);
                if (k * 3f >= ticks + 1)
                {
                    ticks++;
                    Sfx.Pickup();
                }
            });
            Haptics.Light();

            // The map catches up, the front staying where it is on the paper.
            yield return Over(0.55f, k =>
            {
                float offset = step * (1f - Mathf.SmoothStep(0f, 1f, k));
                Scroll(offset);
                front.Set(from + offset, level);
            });

            Vector2 start = FlagSpot(beaten, out _), end = FlagSpot(level, out float side);
            ownFlag.localScale = new Vector3(side, 1f, 1f);
            yield return Over(0.3f, k =>
                ownFlag.anchoredPosition = Vector2.Lerp(start, end, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 120f));

            Build(beaten, level, level);
            if (currentNode) Pop.Play(currentNode, 0.5f);
            Sfx.Upgrade();
            Haptics.Medium();
            Advancing = false;
        }

        // Real time with a capped step: the first frames after a scene load are long and would eat the animation.
        static IEnumerator Over(float seconds, System.Action<float> apply)
        {
            for (float t = 0f; t < seconds;)
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                apply?.Invoke(Mathf.Clamp01(t / seconds));
            }
        }

        void Scroll(float offset)
        {
            content.anchoredPosition = new Vector2(0f, offset);
            grain.anchoredPosition = new Vector2(0f, offset);
        }

        void Paint(float taken)
        {
            foreach (var (image, at) in dots) image.color = at <= taken ? routeTaken : routeAhead;
        }

        /// <param name="beaten">Levels up to this one are done.</param>
        /// <param name="highlighted">The level drawn as current; 0 for none.</param>
        /// <param name="flagAt">The level the own flag stands beside.</param>
        void Build(int beaten, int highlighted, int flagAt)
        {
            if (!content)
            {
                content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
                content.SetParent(transform, false);
                content.anchorMin = Vector2.zero;
                content.anchorMax = Vector2.one;
                content.sizeDelta = Vector2.zero;
            }
            foreach (var old in spawned)
            {
                old.SetActive(false);
                Destroy(old);
            }
            spawned.Clear();
            dots.Clear();
            currentNode = doneNode = takenFlag = null;

            int first = Mathf.Max(1, level - Behind), last = level + Ahead;
            // Draw order: scenery, route, strongholds, nodes with their badges, own flag.
            for (int n = Mathf.Max(1, first - 1); n <= last + 1; n++) Scenery(n);
            for (int i = (first - 1) * DotsPerLevel; i <= last * DotsPerLevel; i++) Dot(i / (float)DotsPerLevel);
            Paint(highlighted > 0 ? highlighted : beaten);
            for (int n = first; n <= last; n++)
                if (n % EliteEvery == 0) Stronghold(n, beaten);
            for (int n = first; n <= last; n++) Node(n, beaten, highlighted);

            var spot = FlagSpot(flagAt, out float side);
            ownFlag = Put(flag, spot);
            ownFlag.localScale = new Vector3(side, 1f, 1f);
        }

        // Beside the node, on the side the road does not leave to.
        Vector2 FlagSpot(int n, out float side)
        {
            side = Road(n + 1).x > Road(n).x ? -1f : 1f;
            float reach = n % EliteEvery == 0 ? 135f : currentSize * 0.55f;
            return Road(n) + new Vector2(side * reach, -30f);
        }

        // Opposite the road's swing, so it never sits under a node.
        void Scenery(int n)
        {
            var road = Road(n);
            int pick = (int)((uint)(n * 2654435761u) >> 8) % scenery.Length;
            float side = road.x > 0f ? -1f : 1f, shift = (n % 3 - 1) * 30f;
            Put(scenery[pick], new Vector2(side * (330f + shift), road.y));
        }

        void Dot(float n)
        {
            // none right under a node
            if (Mathf.Abs(n - Mathf.Round(n)) < 0.2f) return;
            dots.Add((Put(dot, Road(n)).GetComponent<Image>(), n));
        }

        void Stronghold(int n, int beaten)
        {
            var at = Road(n) + new Vector2(0f, 80f);
            Put(fortress, at);
            if (n > beaten) return;
            var taken = Put(flag, at + new Vector2(10f, fortress.sizeDelta.y * 0.45f));
            taken.localScale = Vector3.one * 0.7f;
            if (n == beaten) takenFlag = taken;
        }

        void Node(int n, int beaten, int highlighted)
        {
            var at = Road(n);
            bool isCurrent = n == highlighted, isDone = n <= beaten, stronghold = n % EliteEvery == 0;
            bool hasChest = MetaProgress.ChestAt(n) && !isDone;
            float size = isCurrent ? currentSize : nodeSize;

            if (hasChest && !isCurrent && !stronghold) Sized(chest, at, size);
            else
            {
                var template = isCurrent ? current : isDone ? done : stronghold ? elite : next;
                var node = Sized(template.transform, at, size).GetComponent<LevelNode>();
                node.number.text = n.ToString();
                if (node.gift) node.gift.SetActive(hasChest);
                if (isCurrent) currentNode = (RectTransform)node.transform;
                if (n == beaten) doneNode = (RectTransform)node.transform;
            }
            if (isDone) return;

            float top = stronghold ? 80f + fortress.sizeDelta.y * 0.5f : size * 0.5f;
            if (stronghold)
            {
                Badge(skull, at + new Vector2(0f, top + 36f));
                var tag = Put(reward, at + new Vector2(-100f, top + 36f));
                tag.localScale = Vector3.one * 2f;
                tag.GetComponent<TextMeshProUGUI>().text =
                    "x" + LevelConfig.EliteReward.ToString("0.#", CultureInfo.InvariantCulture);
            }
            if (stronghold && hasChest && !isCurrent) // the current node carries its own gift
            {
                FlagSpot(n, out float flagSide);
                Badge(chest, at + new Vector2(-130f * flagSide, 0f)); // across from where the flag will stand
            }
            // Beside the skull, not over it: the top of the map is under the title plate.
            if (Unlocks.NewAt(n) != null)
                Badge(newTag, at + (stronghold ? new Vector2(105f, top + 36f) : new Vector2(0f, top + 26f)));
        }

        RectTransform Put(Transform template, Vector2 at)
        {
            var copy = (RectTransform)Instantiate(template, content);
            copy.anchorMin = copy.anchorMax = new Vector2(0.5f, 0f);
            copy.anchoredPosition = at;
            copy.gameObject.SetActive(true);
            spawned.Add(copy.gameObject);
            return copy;
        }

        RectTransform Sized(Transform template, Vector2 at, float size)
        {
            var copy = Put(template, at);
            copy.localScale = Vector3.one * (size / Mathf.Max(1f, copy.rect.width));
            return copy;
        }

        void Badge(RectTransform template, Vector2 at) => Put(template, at).localScale = Vector3.one * 2f;
    }
}
