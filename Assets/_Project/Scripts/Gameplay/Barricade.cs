using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Barricade closing a side corridor. While it stands, that corridor's conveyor is frozen.
    /// The look (planks, posts, HP plate and text) lives in Prefabs/Lane/Barricade.prefab, referenced by GameAssets.
    /// </summary>
    public class Barricade : Target, IPrefabParts
    {
        [Header("Prefab parts")]
        [Tooltip("Punches when hit.")]
        [SerializeField] Transform body;
        [SerializeField] TMPro.TextMeshPro hpText;
        [Tooltip("Colour of hit sparks and explosion debris.")]
        [SerializeField] Color debrisColor = Color.red;

        float hp;
        float punch;
        Vector3 bodyScale;

        /// <summary>The prefab parts the script needs are assigned.</summary>
        public bool IsWired => body && hpText;

        void Awake()
        {
            if (body) bodyScale = body.localScale; // the hit punch scales relative to the prefab's own value
        }

        /// <summary>
        /// The hit box (the Target fields shown in the Inspector) is set here by gameplay, not by the prefab.
        /// </summary>
        /// <param name="width">Hit width; the prefab's planks are modelled to the same corridor width.</param>
        public static Barricade Spawn(Transform parent, Vector3 pos, float hp, float width)
        {
            var b = Instantiate(Art.Assets.barricade, parent);
            b.name = "Barricade";
            b.transform.position = pos;
            b.hp = hp;
            b.halfWidth = width * 0.5f;
            b.depth = 0.35f;
            b.hitHeight = 0.8f;
            b.airHeight = 0f;
            b.hpText.text = Mathf.CeilToInt(hp).ToString();
            return b;
        }

        void Update()
        {
            if (punch <= 0f) return;
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 6f);
            body.localScale = bodyScale * (1f + punch * 0.06f);
        }

        public override void TakeHit(float damage)
        {
            if (!Alive) return;
            hp -= damage;
            punch = 1f;
            hpText.text = Mathf.Max(0, Mathf.CeilToInt(hp)).ToString();
            Sfx.CrateHit();
            if (Random.value < 0.3f)
                Fx.Sparks(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(0.3f, 1.4f), -depth), debrisColor, 2);
            if (hp > 0f) return;

            Alive = false;
            ExplosionFX.Spawn(transform.position + Vector3.up * 0.8f, 2f, debrisColor);
            Sfx.Boom(1f);
            Haptics.Medium();
            var gm = GameManager.I;
            if (gm && gm.Cam) gm.Cam.Shake(0.15f);
            Destroy(gameObject);
        }
    }
}
