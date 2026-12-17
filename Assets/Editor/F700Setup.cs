// Configura el proyecto la primera vez que se abre en Unity:
// crea la escena de simulación, la abre y la añade a Build Settings.
// Menú "F700" con accesos directos para abrir la escena y generar el ejecutable.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace F700.EditorTools
{
    [InitializeOnLoad]
    public static class F700Setup
    {
        public const string ScenePath = "Assets/Scenes/F700_Simulacion.unity";
        const string PrefKey = "F700_SetupDone_v1";

        static F700Setup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool exists = File.Exists(ScenePath);
            if (!exists) CreateScene();
            EnsureBuildSettings();
            if (!EditorPrefs.GetBool(PrefKey + Application.dataPath, false))
            {
                EditorPrefs.SetBool(PrefKey + Application.dataPath, true);
                PlayerSettings.companyName = "Simulacion";
                PlayerSettings.productName = "Simulador F700";
                if (SceneManager.GetActiveScene().path != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Debug.Log("[F700] Proyecto listo. Pulse Play para iniciar la simulación.");
            }
        }

        [MenuItem("F700/Abrir escena de simulación", false, 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("F700/Abrir escena y jugar", false, 2)]
        public static void OpenAndPlay()
        {
            OpenScene();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("F700/Generar ejecutable para Windows", false, 20)]
        public static void BuildWindows() { BuildFor(BuildTarget.StandaloneWindows64, "Builds/Windows/SimuladorF700.exe"); }

        [MenuItem("F700/Generar ejecutable para macOS", false, 21)]
        public static void BuildMac() { BuildFor(BuildTarget.StandaloneOSX, "Builds/macOS/SimuladorF700.app"); }

        [MenuItem("F700/Generar versión web (WebGL)", false, 22)]
        public static void BuildWebGLMenu() { BuildWeb("Build/WebGL", false); }

        // Usado por GitHub Actions (GameCI) para publicar el juego en GitHub Pages.
        public static void BuildWebGLCI() { BuildWeb("build/WebGL", true); }

        static void BuildWeb(string output, bool ci)
        {
            if (!File.Exists(ScenePath)) CreateScene();
            EnsureBuildSettings();
            IncludeStandardShader();
            PlayerSettings.companyName = "Simulacion";
            PlayerSettings.productName = "Cambio de Formato Fase 2 TPM";
            // GitHub Pages no envía cabeceras de compresión: se publica sin comprimir.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            bool ok = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            if (!ok) throw new System.Exception("[F700] La compilación WebGL falló: " + report.summary.result);
            Debug.Log("[F700] Versión web generada en: " + Path.GetFullPath(output));
            if (!ci) EditorUtility.RevealInFinder(output);
        }

        // El material se crea en tiempo de ejecución con Shader.Find("Standard"): hay que incluir el shader en la build.
        static void IncludeStandardShader()
        {
            var shader = Shader.Find("Standard");
            if (shader == null) return;
            var so = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings());
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        static void BuildFor(BuildTarget target, string output)
        {
            if (!File.Exists(ScenePath)) CreateScene();
            EnsureBuildSettings();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[F700] Ejecutable generado en: " + Path.GetFullPath(output));
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError("[F700] La compilación falló: " + report.summary.result +
                               ". Compruebe que el módulo de compilación para esa plataforma está instalado en Unity Hub.");
            }
        }

        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Simulacion_F700");
            go.AddComponent<Machine>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[F700] Escena creada: " + ScenePath);
        }

        static void EnsureBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            foreach (var s in scenes) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
