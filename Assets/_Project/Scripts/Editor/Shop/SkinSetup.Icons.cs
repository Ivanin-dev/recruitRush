using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RecruitRush.EditorTools
{
    /// <summary>Shop card pictures: a head-and-shoulders portrait of a soldier in each built skin.</summary>
    public static partial class SkinSetup
    {
        const string IdleClip = "Assets/ToonyTinyPeople/TT_ww1_demo/animation/m_weapon_idle_A.FBX";
        const int IconSize = 256;

        [MenuItem("Recruit Rush/Shop/Skins/Build Skin Icons")]
        public static void BuildIcons()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SHOP] Stop Play Mode before building skin icons.");
                return;
            }
            Parts(); // without the pack this says so, instead of failing halfway
            PrepareFolders();
            foreach (var name in new[] { "Recruit", "Guardsman", "Hussar", "Winged" })
            {
                var def = AssetDatabase.LoadAssetAtPath<SkinDef>($"{Root}/Data/Shop/Skin_{name}.asset");
                bool basic = name == "Recruit";
                if (!def || (!basic && !def.HasContent)) continue;
                // The base look gets its picture too; nothing else of its def is touched.
                def.icon = SaveIcon(Portrait(def), $"{Textures}/Icon_{def.id}.png");
                EditorUtility.SetDirty(def);
                AssetDatabase.SaveAssetIfDirty(def);
            }
            Debug.Log("[SHOP] Skin icons built.");
        }

        /// <summary>A PNG with a transparent background, rendered at twice the size and scaled down.</summary>
        static byte[] Portrait(SkinDef def)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture big = null, small = null;
            Texture2D image = null;
            var before = RenderTexture.active;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Units/SoldierUnit.prefab");
                var unit = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                unit.transform.rotation = Quaternion.Euler(0f, 158f, 0f); // three quarters to the viewer
                var animator = unit.GetComponentInChildren<Animator>();
                var view = unit.GetComponent<SoldierView>();
                AnimationClip idle = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(IdleClip))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__"))
                        idle = clip;
                // Failing here keeps a good picture from being overwritten by a wrong one.
                if (!idle || !view || !view.IsWired)
                    throw new System.Exception("Skin icons need the pack's idle clip and a wired SoldierUnit.");
                idle.SampleAnimation(animator.gameObject, 0.2f);
                view.Wear(def);

                MeshRenderer head = null;
                foreach (var r in unit.GetComponentsInChildren<MeshRenderer>())
                {
                    if (r.name.StartsWith("w_")) r.enabled = false; // the rifle would cover the chest
                    else if (r.name.StartsWith("Head_")) head = r;
                }
                // Frames the headgear and the shoulders, whatever the height of the cap.
                var bounds = head.bounds;
                float top = bounds.max.y, bottom = bounds.min.y - 0.20f;
                // What rises above the head from the back (wings) has to fit whole, in height and in width.
                float halfWidth = 0f;
                foreach (var r in unit.GetComponentsInChildren<MeshRenderer>())
                    if (r.name == "BackSlot" && r.enabled && r.bounds.max.y > top)
                    {
                        top = r.bounds.max.y;
                        halfWidth = r.bounds.extents.x + Mathf.Abs(r.bounds.center.x - bounds.center.x);
                    }
                var centre = new Vector3(bounds.center.x, (top + bottom) * 0.5f, bounds.center.z);

                Light(scene, new Vector3(38f, -32f, 0f), new Color(1f, 0.96f, 0.9f), 1.35f);
                Light(scene, new Vector3(12f, 55f, 0f), new Color(0.8f, 0.86f, 1f), 0.6f);
                Light(scene, new Vector3(35f, 165f, 0f), Color.white, 0.9f);

                var camera = new GameObject("IconCamera").AddComponent<Camera>();
                EditorSceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max((top - bottom) * 0.54f, halfWidth * 1.03f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                var look = Quaternion.Euler(10f, 0f, 0f);
                camera.transform.SetPositionAndRotation(centre - look * Vector3.forward * 5f, look);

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
