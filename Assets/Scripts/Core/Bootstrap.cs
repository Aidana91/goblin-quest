using UnityEngine;

// Запускается сам при нажатии Play в ЛЮБОЙ сцене. Больше ничего расставлять не нужно:
// игра строит камеру, свет, мир, интерфейс и персонажей кодом.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (Game.I != null) return;

        Settings.Load();   // ограничивает кадры и читает сохранённые настройки

        // Выключаем всё, что уже есть в открытой сцене (SampleScene и т.п.), игра делает свои камеры и свет.
        foreach (Camera c in Camera.allCameras)
            if (c != null) c.gameObject.SetActive(false);
        foreach (Light l in FindLights())
            if (l != null) l.gameObject.SetActive(false);

        GameObject go = new GameObject("GoblinQuest");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<Game>();
    }

    static Light[] FindLights()
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
        return Object.FindObjectsOfType<Light>();
#endif
    }
}
