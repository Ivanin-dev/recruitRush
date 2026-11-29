using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A soldier prefab (or the soldier inside an enemy or boss prefab): a nested character model whose size,
    /// shadows and animator are set in the prefab.
    /// </summary>
    public class SoldierView : MonoBehaviour, IPrefabParts
    {
        [SerializeField] Animator animator;

        public bool IsWired => animator && animator.runtimeAnimatorController;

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
