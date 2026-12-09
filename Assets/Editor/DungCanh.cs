using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MacKiem.EditorTools
{
    /// <summary>Dựng cảnh trận đấu: vật liệu nét mực, camera Cinemachine bám nhân vật, đối tượng TranDau, hậu kỳ.</summary>
    public static class DungCanh
    {
        [MenuItem("Mặc Kiếm/Dựng cảnh trận đấu")]
        public static string Run()
        {
            // Vật liệu cho nét vẽ, vệt kiếm, giọt mực: không chịu ánh sáng, nhận màu theo từng đỉnh.
            const string matPath = "Assets/Resources/VetMuc.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) return "Không tìm thấy shader Sprite-Unlit-Default";
                mat = new Material(sh) { name = "VetMuc" };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var cam = Camera.main;
            cam.orthographic = true; cam.orthographicSize = 6.5f; cam.backgroundColor = new Color(0.914f, 0.878f, 0.796f, 1);
            if (!cam.GetComponent<CinemachineBrain>()) cam.gameObject.AddComponent<CinemachineBrain>();

            var cmGo = GameObject.Find("CM TheoDoi") ?? new GameObject("CM TheoDoi");
            var cm = cmGo.GetComponent<CinemachineCamera>() ?? cmGo.AddComponent<CinemachineCamera>();
            var lens = cm.Lens; lens.OrthographicSize = 6.5f; lens.NearClipPlane = -1; lens.FarClipPlane = 1000; cm.Lens = lens;
            cmGo.transform.position = new Vector3(0, 0.9f, -10);
            var pc = cmGo.GetComponent<CinemachinePositionComposer>() ?? cmGo.AddComponent<CinemachinePositionComposer>();
            pc.Damping = new Vector3(0.35f, 0.35f, 0); pc.TargetOffset = new Vector3(0, 0.9f, 0); pc.CameraDistance = 10;
            pc.Lookahead = new LookaheadSettings { Enabled = true, Time = 0.25f, Smoothing = 6, IgnoreY = false };
            if (!cmGo.GetComponent<CinemachineImpulseListener>()) cmGo.AddComponent<CinemachineImpulseListener>();

            var gm = GameObject.Find("TranDau") ?? new GameObject("TranDau");
            if (!gm.GetComponent<TranDau>()) gm.AddComponent<TranDau>();

            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol && vol.sharedProfile)
            {
                // Giữ đúng màu tranh: không nén tông; chỉ những gì sáng hơn trắng (sét, linh khí) mới tỏa sáng.
                if (vol.sharedProfile.TryGet<Tonemapping>(out var tm)) tm.mode.Override(TonemappingMode.None);
                if (vol.sharedProfile.TryGet<Bloom>(out var bl)) { bl.threshold.Override(1f); bl.intensity.Override(0.8f); }
                EditorUtility.SetDirty(vol.sharedProfile);
            }
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "ok " + scene.path;
        }
    }
}
