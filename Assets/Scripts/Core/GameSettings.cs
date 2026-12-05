using UnityEngine;

/// <summary>
/// Opções do jogador (menu principal estilo R6): áudio, gráficos, controlos e jogabilidade.
/// Guarda tudo em PlayerPrefs e aplica ao motor.
/// </summary>
public static class GameSettings
{
    public static float MasterVolume = 0.9f;
    public static float EffectsVolume = 0.9f;
    public static float Sensitivity = 1.35f;
    public static float Fov = 72f;
    public static int Shadows = 1;      // 0 baixas, 1 médias, 2 altas
    public static bool VSync = true;
    public static bool Fullscreen;
    public static bool InvertY;
    public static int Difficulty = 1;   // 0 fácil, 1 normal, 2 difícil

    public static int MapIndex;         // 0 praça, 1 estaleiro, 2 pátio industrial
    public static int OperatorIndex;    // avatar escolhido
    public static float HudScale = 1f;  // 0.8 .. 1.2
    public static bool ShowFps;
    public static int CrosshairColor;   // 0 branco, 1 verde, 2 âmbar, 3 azul

    static bool loaded;

    public static float HealthMultiplier
    {
        get { return Difficulty == 0 ? 0.85f : Difficulty == 2 ? 1.2f : 1f; }
    }

    public static float DamageMultiplier
    {
        get { return Difficulty == 0 ? 0.75f : Difficulty == 2 ? 1.25f : 1f; }
    }

    public static void Load()
    {
        if (loaded) return;
        loaded = true;

        MasterVolume = PlayerPrefs.GetFloat("ob_vol_master", MasterVolume);
        EffectsVolume = PlayerPrefs.GetFloat("ob_vol_effects", EffectsVolume);
        Sensitivity = PlayerPrefs.GetFloat("ob_sensitivity", Sensitivity);
        Fov = PlayerPrefs.GetFloat("ob_fov", Fov);
        Shadows = PlayerPrefs.GetInt("ob_shadows", Shadows);
        VSync = PlayerPrefs.GetInt("ob_vsync", VSync ? 1 : 0) == 1;
        Fullscreen = PlayerPrefs.GetInt("ob_fullscreen", Fullscreen ? 1 : 0) == 1;
        InvertY = PlayerPrefs.GetInt("ob_invert_y", InvertY ? 1 : 0) == 1;
        Difficulty = PlayerPrefs.GetInt("ob_difficulty", Difficulty);

        MapIndex = Mathf.Clamp(PlayerPrefs.GetInt("ob_map", MapIndex), 0, MapCatalog.Count - 1);
        OperatorIndex = Mathf.Clamp(PlayerPrefs.GetInt("ob_operator", OperatorIndex), 0, 3);
        HudScale = Mathf.Clamp(PlayerPrefs.GetFloat("ob_hud_scale", HudScale), 0.8f, 1.2f);
        ShowFps = PlayerPrefs.GetInt("ob_show_fps", ShowFps ? 1 : 0) == 1;
        CrosshairColor = Mathf.Clamp(PlayerPrefs.GetInt("ob_crosshair", CrosshairColor), 0, 3);

        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("ob_vol_master", MasterVolume);
        PlayerPrefs.SetFloat("ob_vol_effects", EffectsVolume);
        PlayerPrefs.SetFloat("ob_sensitivity", Sensitivity);
        PlayerPrefs.SetFloat("ob_fov", Fov);
        PlayerPrefs.SetInt("ob_shadows", Shadows);
        PlayerPrefs.SetInt("ob_vsync", VSync ? 1 : 0);
        PlayerPrefs.SetInt("ob_fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("ob_invert_y", InvertY ? 1 : 0);
        PlayerPrefs.SetInt("ob_difficulty", Difficulty);
        PlayerPrefs.SetInt("ob_map", MapIndex);
        PlayerPrefs.SetInt("ob_operator", OperatorIndex);
        PlayerPrefs.SetFloat("ob_hud_scale", HudScale);
        PlayerPrefs.SetInt("ob_show_fps", ShowFps ? 1 : 0);
        PlayerPrefs.SetInt("ob_crosshair", CrosshairColor);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = Mathf.Clamp01(MasterVolume);
        QualitySettings.vSyncCount = VSync ? 1 : 0;

        if (Application.isEditor)
        {
            // no editor o Game View não muda de ecrã inteiro
        }
        else
        {
            Screen.fullScreen = Fullscreen;
        }

        ApplyShadows();
    }

    public static void ApplyShadows()
    {
        var sun = RenderSettings.sun;
        if (sun != null)
            sun.shadows = Shadows == 0 ? LightShadows.None : (Shadows == 1 ? LightShadows.Hard : LightShadows.Soft);

        QualitySettings.shadowDistance = Shadows == 0 ? 40f : (Shadows == 1 ? 65f : 90f);
        QualitySettings.shadowCascades = Shadows == 2 ? 4 : 2;
    }
}
