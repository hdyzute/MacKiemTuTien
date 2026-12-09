using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VanGio.EditorTools
{
    /// <summary>Thiết lập cửa sổ PC, cảnh chính, camera và hậu kỳ cho Vạn Giờ Tu Tiên.</summary>
    public static class VanGioSetup
    {
        const string ScenePath = "Assets/Scenes/VanGio.unity";
        const string ProfilePath = "Assets/Settings/VanGioPostProcess.asset";

        [MenuItem("Vạn Giờ/Thiết lập dự án")]
        public static string Setup()
        {
            // Cửa sổ PC nhỏ, dọc, chạy cả khi không được chọn
            PlayerSettings.productName = "Vạn Giờ Tu Tiên";
            PlayerSettings.companyName = "TuTien";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = false;

            // Cảnh chính
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") != null)
                AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var cam = Camera.main;
            if (cam == null) throw new System.Exception("Không tìm thấy Main Camera trong cảnh.");
            cam.clearFlags = CameraClearFlags.SolidColor;
            ColorUtility.TryParseHtmlString("#0A0D12", out var bg);
            cam.backgroundColor = bg;
            cam.orthographic = true;
            if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
            {
                camData.renderPostProcessing = true;
                EditorUtility.SetDirty(camData);
            }

            // Hậu kỳ: bloom nhẹ cho hào quang, vignette tối viền
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.7f);
            if (!profile.TryGet<Vignette>(out var vig)) vig = profile.Add<Vignette>();
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.5f);
            EditorUtility.SetDirty(profile);

            var volume = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include).FirstOrDefault(v => v.isGlobal);
            if (volume == null) volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);

            // Đối tượng chạy app
            var app = Object.FindAnyObjectByType<TuLuyenApp>();
            if (app == null) app = new GameObject("VanGioApp").AddComponent<TuLuyenApp>();
            AssignArt(app);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            return "Đã thiết lập: toàn màn hình (cửa sổ 1280x720), cảnh " + ScenePath + ", hậu kỳ bloom + vignette.";
        }

        const string ArtFolder = "Assets/Art/Realms";

        /// <summary>Gắn ảnh Assets/Art/Realms/realm_0.png ... realm_9.png vào app.</summary>
        static int AssignArt(TuLuyenApp app)
        {
            if (app.realmArt == null || app.realmArt.Length != RealmData.Realms.Length)
                app.realmArt = new Sprite[RealmData.Realms.Length];
            int n = 0;
            for (int i = 0; i < app.realmArt.Length; i++)
            {
                string path = $"{ArtFolder}/realm_{i}.png";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) { app.realmArt[i] = null; continue; }
                bool dirty = imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled || imp.maxTextureSize != 2048
                             || imp.textureCompression != TextureImporterCompression.CompressedHQ;
                if (dirty)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.maxTextureSize = 2048;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                }
                app.realmArt[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (app.realmArt[i] != null) n++;
            }
            if (app.realmVideo == null || app.realmVideo.Length != RealmData.Realms.Length)
                app.realmVideo = new UnityEngine.Video.VideoClip[RealmData.Realms.Length];
            for (int i = 0; i < app.realmVideo.Length; i++)
                app.realmVideo[i] = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>($"{ArtFolder}/realm_{i}.mp4");
            const string matPath = "Assets/Art/CircleFeather.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var sh = Shader.Find("VanGio/UICircleFeather");
                if (sh == null) throw new System.Exception("Không tìm thấy shader VanGio/UICircleFeather.");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            app.circleMaterial = mat;
            EditorUtility.SetDirty(app);
            return n;
        }

        [MenuItem("Vạn Giờ/Gắn ảnh cảnh giới")]
        public static string AssignArtMenu()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var app = Object.FindAnyObjectByType<TuLuyenApp>();
            if (app == null) return "Chưa có VanGioApp, hãy chạy Vạn Giờ/Thiết lập dự án.";
            int n = AssignArt(app);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            int v = app.realmVideo.Count(c => c != null);
            return $"Đã gắn {n} ảnh và {v} video cảnh giới.";
        }

        [MenuItem("Vạn Giờ/Build bản Windows")]
        public static string BuildWindows() => BuildWindowsTo("Build");

        /// <summary>Build vào thư mục khác, dùng khi bản trong Build đang chạy và bị khóa.</summary>
        public static string BuildWindowsTo(string folder)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = folder + "/VanGioTuTien.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            return report.summary.result + " · " + report.summary.outputPath;
        }
    }
}
