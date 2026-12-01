using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RecruitRush.EditorTools
{
    /// <summary>Shop card picture of a map: its two large buildings on a patch of its ground.</summary>
    public static partial class MapSetup
    {
        const int IconSize = 256;

        /// <summary>The base map has nothing else to build: only its card picture, from the camp's own buildings.</summary>
        [MenuItem("Recruit Rush/Shop/Maps/Build Camp Icon")]
        public static void BuildCampIcon()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorSceneManager.GetActiveScene().path != GameScene)
            {
                Debug.LogWarning($"[SHOP] Open {GameScene} outside Play Mode to draw the camp card picture.");
                return;
            }
            var def = AssetDatabase.LoadAssetAtPath<MapDef>(Root + "/Data/Shop/Map_Camp.asset");
            var barracks = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Decor/DecorCampBarracks.prefab");
            var tower = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Decor/DecorCampTower.prefab");
            var ground = AssetDatabase.LoadAssetAtPath<Material>(CampGround);
            if (!def || !barracks || !tower || !ground)
                throw new System.Exception("Map_Camp, a camp building prefab or the camp ground material is missing");
            EnsureFolder(Root + "/Textures/Maps");
            var icon = SaveIcon(Diorama(barracks, tower, ground), Root + "/Textures/Maps/Icon_map_camp.png");
            if (def.icon) return;
            def.icon = icon;
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
        }

        /// <summary>A PNG with a transparent background, rendered at twice the size and scaled down.</summary>
        public static byte[] Diorama(GameObject barracks, GameObject tower, Material ground)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture big = null, small = null;
            Texture2D image = null;
            Material patch = null;
            var before = RenderTexture.active;
            try
            {
                GameObject Put(GameObject prefab, Vector3 at, float yaw)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                    return go;
                }

                // The tower stands behind the building, so the picture is compact and both read large on a card.
                Put(barracks, new Vector3(0.7f, 0f, -0.4f), -8f);
                Put(tower, new Vector3(-2.4f, 0f, 3.4f), 0f);
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                EditorSceneManager.MoveGameObjectToScene(disc, scene);
                disc.transform.position = new Vector3(-0.5f, -0.22f, 0.4f);
                disc.transform.localScale = new Vector3(10f, 0.2f, 11f);
                patch = new Material(ground);
                patch.SetTextureScale("_BaseMap", Vector2.one);
                disc.GetComponent<Renderer>().sharedMaterial = patch;

                Light(scene, new Vector3(42f, -22f, 0f), new Color(1f, 0.96f, 0.9f), 1.35f);
                Light(scene, new Vector3(20f, 60f, 0f), new Color(0.8f, 0.86f, 1f), 0.55f);
                Light(scene, new Vector3(35f, 170f, 0f), Color.white, 0.8f);

                var camera = new GameObject("IconCamera").AddComponent<Camera>();
                EditorSceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 80f;
                var look = Quaternion.Euler(27f, 28f, 0f);
                // Frames tightly what is seen from this side: every vertex, projected on the picture plane.
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = -min;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var part in root.GetComponentsInChildren<MeshFilter>())
                        foreach (var vertex in part.sharedMesh ? part.sharedMesh.vertices : new Vector3[0])
                        {
                            Vector2 seen = Quaternion.Inverse(look) * part.transform.TransformPoint(vertex);
                            min = Vector2.Min(min, seen);
                            max = Vector2.Max(max, seen);
                        }
                var middle = (min + max) * 0.5f;
                camera.orthographicSize = Mathf.Max(max.x - min.x, max.y - min.y) * 0.51f;
                camera.transform.SetPositionAndRotation(look * new Vector3(middle.x, middle.y, -30f), look);

                big = new RenderTexture(IconSize * 2, IconSize * 2, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = big };
                // The first frame of a new preview scene can come out empty.
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderPipeline.SubmitRenderRequest(camera, request);
                small = new RenderTexture(IconSize, IconSize, 0, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB);
                Graphics.Blit(big, small);
                RenderTexture.active = small;
                image = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
                image.Apply();
                return image.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = before;
                if (big) Object.DestroyImmediate(big);
                if (small) Object.DestroyImmediate(small);
                if (image) Object.DestroyImmediate(image);
                if (patch) Object.DestroyImmediate(patch);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static void Light(UnityEngine.SceneManagement.Scene scene, Vector3 angles, Color colour, float intensity)
        {
            var light = new GameObject("IconLight").AddComponent<Light>();
            EditorSceneManager.MoveGameObjectToScene(light.gameObject, scene);
            light.type = LightType.Directional;
            light.color = colour;
            light.intensity = intensity;
            light.transform.rotation = Quaternion.Euler(angles);
        }

        static Sprite SaveIcon(byte[] png, string path)
        {
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = IconSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
