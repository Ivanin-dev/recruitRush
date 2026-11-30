namespace RecruitRush
{
    /// <summary>
    /// A component whose look lives in a prefab. ProjectSetup refuses to build when a prefab referenced by
    /// <see cref="GameAssets"/> is missing or has lost one of the parts the script needs.
    /// </summary>
    public interface IPrefabParts
    {
        bool IsWired { get; }
    }

    /// <summary>A piece of the interface (a screen or world-space UI): its prefab lives in Prefabs/UI.</summary>
    public interface IScreenPrefab : IPrefabParts
    {
    }

    public static class PrefabParts
    {
        /// <summary>A non-empty list with no lost reference in it.</summary>
        public static bool All(UnityEngine.Object[] parts) => parts is { Length: > 0 } && System.Array.TrueForAll(parts, p => p);
    }
}
