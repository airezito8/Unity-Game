using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Menu,
    Playing,
    Paused,
    GameOver
}

/// <summary>Fluxo da partida: menu, ondas infinitas, pausa, morte e reinício.</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public GameState State { get; private set; }
    public int Score { get; private set; }
    public int Kills { get; private set; }
    public int Wave { get; private set; }
    public int EnemiesLeftInWave { get; private set; }
    public int AliveEnemies { get { return EnemyAI.All.Count; } }
    public int BestScore { get; private set; }
    public int BestWave { get; private set; }

    public int MapBestScore { get; private set; }
    public int MapBestWave { get; private set; }
    public int ActiveMap { get; private set; }

    /// <summary>Anomalia da onda atual (variante que altera os inimigos).</summary>
    public string ModifierName { get; private set; } = "";
    public string ModifierDesc { get; private set; } = "";
    public bool ModifierActive { get { return !string.IsNullOrEmpty(ModifierName); } }

    float modSpeed = 1f;
    float modHealth = 1f;
    float modAccuracy;
    float modFire = 1f;

    const string BestScoreKey = "ob_best_score";
    const string BestWaveKey = "ob_best_wave";

    static string MapScoreKey(int map) { return "ob_best_score_m" + map; }
    static string MapWaveKey(int map) { return "ob_best_wave_m" + map; }

    /// <summary>Recorde guardado de um mapa (usado pelo menu antes de arrancar).</summary>
    public static int GetMapBestScore(int map) { return PlayerPrefs.GetInt(MapScoreKey(map), 0); }
    public static int GetMapBestWave(int map) { return PlayerPrefs.GetInt(MapWaveKey(map), 0); }

    LevelInfo level;
    Coroutine waveRoutine;

    void Awake()
    {
        I = this;
        State = GameState.Menu;
    }

    public void Init(LevelInfo info)
    {
        level = info;
        ActiveMap = Mathf.Clamp(GameSettings.MapIndex, 0, MapCatalog.Count - 1);
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        BestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
        MapBestScore = PlayerPrefs.GetInt(MapScoreKey(ActiveMap), BestScore);
        MapBestWave = PlayerPrefs.GetInt(MapWaveKey(ActiveMap), BestWave);
        ClearModifier();
        State = GameState.Menu;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (HUD.I != null) HUD.I.RefreshState();
    }

    void Update()
    {
        switch (State)
        {
            case GameState.Menu:
                // input do menu principal é tratado por MainMenu
                break;

            case GameState.Playing:
                if (InputReader.PausePressed) Pause();
                break;

            case GameState.Paused:
                bool optionsOpen = HUD.I != null && HUD.I.OptionsOpen;
                if (InputReader.PausePressed)
                {
                    if (optionsOpen) HUD.I.CloseOptions();
                    else Resume();
                }
                else if (optionsOpen)
                {
                    // o painel de opções está aberto: só o rato/ESC atuam
                    break;
                }
                else if (InputReader.ConfirmPressed) Resume();
                else if (InputReader.ReloadPressed) Restart();
                else if (InputReader.QuitPressed) QuitGame();
                break;

            case GameState.GameOver:
                if (InputReader.ConfirmPressed || InputReader.ReloadPressed) Restart();
                else if (InputReader.QuitPressed) QuitGame();
                break;
        }
    }

    public void StartGame()
    {
        if (State == GameState.Playing) return;
        State = GameState.Playing;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (waveRoutine == null) waveRoutine = StartCoroutine(WaveLoop());
    }

    public void Pause()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        EnemyAI.All.Clear();
        EnemyAI.Boss = null;

        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else SceneManager.LoadScene(scene.name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void GameOver()
    {
        if (State == GameState.GameOver) return;

        if (Score > BestScore)
        {
            BestScore = Score;
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
        }
        if (Wave > BestWave)
        {
            BestWave = Wave;
            PlayerPrefs.SetInt(BestWaveKey, BestWave);
        }

        // recordes por mapa
        if (Score > MapBestScore)
        {
            MapBestScore = Score;
            PlayerPrefs.SetInt(MapScoreKey(ActiveMap), MapBestScore);
        }
        if (Wave > MapBestWave)
        {
            MapBestWave = Wave;
            PlayerPrefs.SetInt(MapWaveKey(ActiveMap), MapBestWave);
        }

        PlayerPrefs.Save();

        State = GameState.GameOver;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (waveRoutine != null)
        {
            StopCoroutine(waveRoutine);
            waveRoutine = null;
        }

        Debug.Log("[FPS] Fim de jogo. Pontos: " + Score + " | Abates: " + Kills + " | Onda: " + Wave);
    }

    public void OnEnemyKilled(bool headshot, bool boss = false)
    {
        Kills++;
        Score += boss ? 500 : (headshot ? 25 : 10);

        if (HUD.I == null) return;
        if (boss) HUD.I.ShowBanner("SENTINELA ABATIDA   +500", 3f);
        else HUD.I.ShowKill(headshot);
    }

    IEnumerator WaveLoop()
    {
        yield return new WaitForSeconds(1.4f);

        while (true)
        {
            Wave++;
            bool bossWave = Wave % 5 == 0;
            int total = bossWave
                ? 6 + Mathf.FloorToInt(Wave * 0.6f)
                : 4 + Mathf.FloorToInt(Wave * 1.7f);
            int maxAlive = bossWave ? Mathf.Min(5 + Wave / 2, 10) : Mathf.Min(4 + Wave, 12);
            EnemiesLeftInWave = total + (bossWave ? 1 : 0);
            RollModifier(Wave);

            string suffix = ModifierActive ? "  ·  " + ModifierName : "";

            if (bossWave)
            {
                if (HUD.I != null) HUD.I.ShowBanner("ONDA " + Wave + "  ·  SENTINELA" + suffix, 3f);
                if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.bossSpawn, 0.6f);
                SpawnBoss(Wave);
            }
            else
            {
                if (HUD.I != null) HUD.I.ShowBanner("ONDA " + Wave + (ModifierActive ? "  ·  ANOMALIA: " + ModifierName : ""), 2.4f);
                if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.waveStart, 0.55f);
            }

            Debug.Log("[FPS] Onda " + Wave + " iniciada - " + total + " inimigos (max simultaneo " + maxAlive + ")" +
                      (bossWave ? " + SENTINELA" : ""));

            int spawned = 0;
            while (spawned < total)
            {
                if (State != GameState.Playing) yield break;

                if (EnemyAI.All.Count < maxAlive)
                {
                    SpawnEnemy(Wave);
                    spawned++;
                    yield return new WaitForSeconds(0.65f);
                }
                else
                {
                    yield return new WaitForSeconds(0.4f);
                }
            }

            while (EnemyAI.All.Count > 0)
            {
                if (State != GameState.Playing) yield break;
                yield return new WaitForSeconds(0.35f);
            }

            int bonus = Mathf.RoundToInt(120 * Wave * (ModifierActive ? 1.2f : 1f));
            Score += bonus;
            Debug.Log("[FPS] Onda " + Wave + " limpa. Pontos: " + Score + " Abates: " + Kills);
            if (HUD.I != null) HUD.I.ShowBanner("ONDA LIMPA  +" + bonus, 2.6f);
            if (AudioDirector.I != null) AudioDirector.I.Play(AudioDirector.I.waveClear, 0.5f);
            if (WeaponSystem.I != null) WeaponSystem.I.RefillAll();
            if (PlayerHealth.I != null) PlayerHealth.I.HealFull();

            yield return new WaitForSeconds(3.2f);
        }
    }

    Vector3 PickSpawnPoint(float minDistance)
    {
        if (level == null || level.spawnPoints.Count == 0) return Vector3.zero;

        Vector3 playerPos = FPSController.I != null ? FPSController.I.transform.position : Vector3.zero;
        Vector3 best = level.spawnPoints[Random.Range(0, level.spawnPoints.Count)];
        float bestDist = -1f;

        for (int i = 0; i < 10; i++)
        {
            Vector3 candidate = level.spawnPoints[Random.Range(0, level.spawnPoints.Count)];
            float d = Vector3.Distance(candidate, playerPos);
            if (d > minDistance) return candidate;
            if (d > bestDist)
            {
                bestDist = d;
                best = candidate;
            }
        }

        return best;
    }

    void SpawnEnemy(int wave)
    {
        if (level == null) return;
        var enemy = EnemyAI.Spawn(PickSpawnPoint(18f) + Random.insideUnitSphere * 1.5f, wave);
        ApplyModifier(enemy);
    }

    void SpawnBoss(int wave)
    {
        if (level == null) return;
        var boss = EnemyAI.SpawnBoss(PickSpawnPoint(24f) + Random.insideUnitSphere * 1.0f, wave);
        ApplyModifier(boss);
        var escort = EnemyAI.Spawn(PickSpawnPoint(20f), wave); // escolta do chefe
        ApplyModifier(escort);
        Debug.Log("[FPS] SENTINELA da onda " + wave + " entrou em campo.");
    }

    void ClearModifier()
    {
        ModifierName = "";
        ModifierDesc = "";
        modSpeed = 1f;
        modHealth = 1f;
        modAccuracy = 0f;
        modFire = 1f;
    }

    /// <summary>Escolhe (ou não) uma anomalia para a onda: variantes que mudam os inimigos.</summary>
    void RollModifier(int wave)
    {
        ClearModifier();
        if (wave < 2 || Random.value > 0.45f) return;

        switch (Random.Range(0, 4))
        {
            case 0:
                ModifierName = "CAÇADA";
                ModifierDesc = "Hostis 20% mais rápidos";
                modSpeed = 1.2f;
                break;

            case 1:
                ModifierName = "PRECISÃO";
                ModifierDesc = "Ponta de mira mais precisa";
                modAccuracy = 0.13f;
                break;

            case 2:
                ModifierName = "BLINDAGEM";
                ModifierDesc = "Hostis com 35% mais vida";
                modHealth = 1.35f;
                break;

            default:
                ModifierName = "FRENESI";
                ModifierDesc = "Disparam 25% mais depressa";
                modFire = 0.75f;
                break;
        }
    }

    void ApplyModifier(EnemyAI enemy)
    {
        if (enemy == null || !ModifierActive) return;

        enemy.speed *= modSpeed;
        enemy.maxHealth *= modHealth;
        enemy.health = enemy.maxHealth;
        enemy.accuracy = Mathf.Clamp01(enemy.accuracy + modAccuracy);
        enemy.fireInterval *= modFire;
    }
}
