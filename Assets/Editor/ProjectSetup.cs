using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR.Features;

namespace HollowPlanet.EditorTools
{
    /// <summary>
    /// Prepares a freshly cloned project: creates the start scene and sets up Quest and PC builds.
    /// Runs by itself the first time, and any time from the "Hollow Planet" menu.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";

        static ProjectSetup()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) SetUp(); };
        }

        [MenuItem("Hollow Planet/Set up project")]
        public static void SetUp()
        {
            CreateScene();
            PlayerOptions();
            EnableOpenXR(BuildTargetGroup.Android, "com.unity.openxr.feature.metaquest", "com.unity.openxr.feature.input.oculustouch", "com.unity.openxr.feature.input.metaquestplus");
            EnableOpenXR(BuildTargetGroup.Standalone, "com.unity.openxr.feature.input.oculustouch", "com.unity.openxr.feature.input.metaquestplus");
            AssetDatabase.SaveAssets();
            Debug.Log("Hollow Planet: project is set up. Press Play to try it.");
        }

        [MenuItem("Hollow Planet/Switch to Meta Quest build")]
        public static void SwitchToQuest() { EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android); }

        static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                // The game builds everything in code when it starts, so the scene itself stays empty.
                Directory.CreateDirectory("Assets/Scenes");
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void PlayerOptions()
        {
            PlayerSettings.productName = "Hollow Planet Rescue";
            PlayerSettings.companyName = "Hollow Planet";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.hollowplanet.rescue");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 1;
        }

        static void EnableOpenXR(BuildTargetGroup group, params string[] features)
        {
            XRManagerSettings manager = ManagerFor(group);
            if (manager == null || !XRPackageMetadataStore.AssignLoader(manager, OpenXRLoader, group))
            {
                Debug.LogWarning("Hollow Planet: could not switch on OpenXR for " + group + ". Tick it by hand in Project Settings > XR Plug-in Management.");
                return;
            }
            if (manager.activeLoaders.Count == 0)
            {
                // Happens if Unity is still indexing its XR packages. Running the menu item again fixes it.
                Debug.LogWarning("Hollow Planet: Unity was not ready to switch on OpenXR for " + group + ". Choose Hollow Planet > Set up project again.");
            }
            FeatureHelpers.RefreshFeatures(group);
            foreach (string id in features)
            {
                OpenXRFeature f = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
                if (f == null) { Debug.LogWarning("Hollow Planet: OpenXR feature not found: " + id); continue; }
                f.enabled = true;
                EditorUtility.SetDirty(f);
            }
        }

        static XRManagerSettings ManagerFor(BuildTargetGroup group)
        {
            XRGeneralSettingsPerBuildTarget all;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out all) || all == null)
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(all, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
            }
            if (!all.HasManagerSettingsForBuildTarget(group)) all.CreateDefaultManagerSettingsForBuildTarget(group);
            return all.ManagerSettingsForBuildTarget(group);
        }
    }
}
