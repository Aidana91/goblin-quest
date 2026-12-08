using UnityEngine;

// Настройки игрока (запоминаются между запусками). Экономный режим включается клавишей F9.
public static class Settings
{
    public static bool Eco;              // true: 30 кадров в секунду и меньше света

    static bool loaded;

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        Eco = PlayerPrefs.GetInt("GQ_Eco", 0) == 1;
        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetInt("GQ_Eco", Eco ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void ToggleEco()
    {
        Eco = !Eco;
        Save();
        Apply();
    }

    // Частота кадров (без ограничения редактор крутит игру на максимуме и греет ноутбук)
    public static void Apply()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Eco ? 30 : 60;
    }
}
