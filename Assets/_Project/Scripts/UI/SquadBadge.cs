using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Floating squad counter: a small world-space pill [soldier icon | 30] with a pointer tail. Grows a little with
    /// the squad size, pops + flashes green on gains, shakes + flashes red on losses, and rolls its number.
    /// Look lives in Prefabs/UI/SquadBadge.prefab (referenced by GameAssets); colours come from UiTheme.
    /// </summary>
    public class SquadBadge : MonoBehaviour, IScreenPrefab
    {
        [Tooltip("Shakes when soldiers are lost.")]
        [SerializeField] RectTransform visual;
        [Tooltip("Pops on every change. The script sets its width from the length of the number; the height is yours " +
                 "(the corner multipliers on the block's images are made for 116).")]
        [SerializeField] RectTransform pill;
        [Tooltip("Flashes green on gains and red on losses.")]
        [SerializeField] Image face;
        [SerializeField] RollingCounter counter;

        [Header("Size (canvas units)")]
        [SerializeField] float baseWidth = 150f;
        [SerializeField] float digitWidth = 56f;
        [Tooltip("Extra size for a big army: 0.45 = up to 45% bigger.")]
        [SerializeField] float armyGrowth = 0.45f;

        [Header("Place over the squad (meters)")]
        [SerializeField] float height = 1.6f;
        [Tooltip("Extra height per meter of squad radius.")]
        [SerializeField] float heightPerRadius = 0.15f;

        [Header("Reaction")]
        [SerializeField] float lossShake = 10f;
        [SerializeField] float flashSeconds = 0.4f;

        PlayerSquad squad;
        Color faceColor;
        Vector3 restScale;
        int last;
        float scale = 1f, grown = 1f; // size for the current army, and the size on screen

        public bool IsWired => visual && pill && face && counter && counter.text;

        public static SquadBadge Attach(PlayerSquad squad)
        {
            var b = Instantiate(Art.Assets.squadBadge, squad.transform);
            b.name = "SquadBadge";
            b.Bind(squad);
            return b;
        }

        void Bind(PlayerSquad target)
        {
            Themes.Apply(transform);
            faceColor = face.color;
            restScale = transform.localScale; // the prefab's scale: 0.01 = 100 canvas units per meter
            squad = target;
            squad.CountChanged += OnCount;
            last = squad.Count;
            counter.Set(squad.Count, true);
            Resize(squad.Count);
        }

        void OnDestroy()
        {
            if (squad) squad.CountChanged -= OnCount;
        }

        void OnCount(int n)
        {
            var th = UiTheme.Current;
            if (n == last) return;
            bool gain = n > last;
            last = n;
            counter.Set(n, false, false);
            Resize(n);
            Pop.Play(pill, gain ? th.squadPunchGain : th.squadPunchLoss);
            if (!gain) Shake.Play(visual, lossShake);
            var flash = GraphicFlash.On(face);
            flash.baseColor = faceColor;
            flash.Flash(UiKit.BevelTint(gain ? th.green : th.red), flashSeconds);
        }

        void Resize(int n)
        {
            // Width follows the digit count; overall scale grows gently with the squad (bigger army, bigger badge).
            int length = (counter.prefix + RollingCounter.Format(n, counter.compact) + counter.suffix).Length;
            pill.sizeDelta = new Vector2(baseWidth + length * digitWidth, pill.sizeDelta.y);
            scale = 1f + Mathf.Clamp01(Mathf.Log10(Mathf.Max(1, n)) / 2.5f) * armyGrowth;
        }

        void LateUpdate()
        {
            if (!squad) return;
            transform.localPosition = new Vector3(0f, height + squad.Radius * heightPerRadius + squad.JumpHeight, 0f); // rides the jump
            grown = Mathf.Lerp(grown, scale, 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.localScale = restScale * grown;
        }
    }
}
