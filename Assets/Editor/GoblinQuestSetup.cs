#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Готовит проект при первом открытии: делает модели читаемыми, создаёт сцену и базовый материал.
// Всё происходит само. Вручную ничего расставлять не нужно: просто нажми Play.
[InitializeOnLoad]
public static class GoblinQuestSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string MatPath = "Assets/Resources/GQ_BaseMaterial.mat";
    const string DonePrefix = "GoblinQuest.SetupDone.";

    static GoblinQuestSetup()
    {
        EditorApplication.delayCall += AutoSetup;
    }

    static void AutoSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string key = DonePrefix + Application.dataPath;
        if (EditorPrefs.GetBool(key, false)) return;
        EditorPrefs.SetBool(key, true);
        RunSetup(true);
    }

    [MenuItem("Гоблин/Настроить проект заново")]
    static void SetupMenu()
    {
        RunSetup(false);
    }

    [MenuItem("Гоблин/Открыть главную сцену")]
    static void OpenSceneMenu()
    {
        if (!File.Exists(ScenePath)) RunSetup(false);
        if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("Гоблин/Как играть")]
    static void HelpMenu()
    {
        EditorUtility.DisplayDialog("Гоблин и пещера монстров", HelpText, "Понятно");
    }

    [MenuItem("Гоблин/Собрать игру для Windows (exe)")]
    static void BuildWindows()
    {
        try
        {
            if (!File.Exists(ScenePath)) RunSetup(false);
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Build");
            Directory.CreateDirectory(dir);
            string exe = Path.Combine(dir, "GoblinQuest.exe");
            BuildPlayerOptions opt = new BuildPlayerOptions();
            opt.scenes = new[] { ScenePath };
            opt.locationPathName = exe;
            opt.target = BuildTarget.StandaloneWindows64;
            opt.options = BuildOptions.None;
            BuildPipeline.BuildPlayer(opt);
            EditorUtility.RevealInFinder(exe);
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("Не удалось собрать игру",
                "Проверь, что в Unity Hub установлен модуль Windows Build Support.\n\n" + e.Message, "Ок");
        }
    }

    const string HelpText =
        "Нажми Play: игра запустится сама в любой сцене.\n\n" +
        "WASD / стрелки: ходить\nShift: бежать\nE: действие\nПробел / Enter / клик: дальше в диалоге\n" +
        "← → или правая кнопка мыши: камера\nEsc: меню\nF10: пропустить допрос или танец\nF9: экономный режим (если ноутбук греется)\n\n" +
        "На допросах монстры понимают твои фразы сами (маленькая встроенная модель). Подсказки видны в панели справа.";

    static void RunSetup(bool welcome)
    {
        try
        {
            FixModels();
            CreateBaseMaterial();
            CreateScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Настройка проекта: " + e.Message + " (игра всё равно запустится по кнопке Play)");
        }

        if (welcome)
            EditorUtility.DisplayDialog("Гоблин и пещера монстров: проект готов", HelpText, "Понятно");
    }

    static void FixModels()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Models" });
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) continue;
            if (!mi.isReadable || mi.importCameras || mi.importLights)
            {
                mi.isReadable = true;
                mi.importCameras = false;
                mi.importLights = false;
                mi.SaveAndReimport();
            }
        }
    }

    static void CreateBaseMaterial()
    {
        Shader sh = null;
        RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
        if (rp != null) sh = rp.defaultShader;
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) return;

        Material old = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (old != null)
        {
            if (old.shader == sh) return;
            old.shader = sh;
            EditorUtility.SetDirty(old);
            return;
        }
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.CreateAsset(new Material(sh), MatPath);
    }

    static void CreateScene()
    {
        if (!File.Exists(ScenePath))
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Scenes");
            UnityEngine.SceneManagement.Scene sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(sc, ScenePath);
        }

        EditorBuildSettingsScene[] cur = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene s in cur)
            if (s.path == ScenePath) return;
        EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[cur.Length + 1];
        for (int i = 0; i < cur.Length; i++) next[i] = cur[i];
        next[cur.Length] = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = next;
    }
}

// Монстры из FBX должны быть читаемыми, иначе игра не определит, куда у них перёд.
public class GoblinModelPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/Models/")) return;
        ModelImporter mi = assetImporter as ModelImporter;
        if (mi == null) return;
        mi.isReadable = true;
        mi.importCameras = false;
        mi.importLights = false;
    }
}
#endif
