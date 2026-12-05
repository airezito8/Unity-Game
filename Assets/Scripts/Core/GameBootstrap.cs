using UnityEngine;

/// <summary>
/// Ponto de entrada do jogo: monta cenário, jogador, HUD, áudio e gerenciador.
/// Também cria tudo automaticamente ao dar Play em qualquer cena vazia.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    static GameBootstrap instance;

    /// <summary>Mapa com que o nível atual foi construído (o menu pode pedir outro).</summary>
    public static int BuiltMapIndex;

    /// <summary>Quando verdadeiro, o próximo carregamento da cena arranca a partida automaticamente.</summary>
    public static bool AutoStartOnLoad;

    public static readonly Vector3 ShowcasePosition = new Vector3(1.4f, 1.25f, 3.2f);

    /// <summary>Recria o soldado em exibição com o avatar atualmente escolhido.</summary>
    public static void RefreshShowcase()
    {
        if (EnemyAI.Showcase != null) Destroy(EnemyAI.Showcase.gameObject);
        EnemyAI.Showcase = null;
        EnemyAI.SpawnShowcase(ShowcasePosition, 180f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (FindAnyObjectByType<GameBootstrap>() != null) return;

        var existing = FindAnyObjectByType<Camera>();
        if (existing != null && existing.gameObject.name == "PlayerCamera") return;

        var go = new GameObject("FPS Game");
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        Application.targetFrameRate = 144;
        GameSettings.Load();
        Time.timeScale = 1f;
        EnemyAI.All.Clear();
        EnemyAI.Boss = null;
        EnemyAI.Showcase = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        BuiltMapIndex = GameSettings.MapIndex;
        var level = LevelBuilder.Build(BuiltMapIndex);

        var audioGO = new GameObject("Audio");
        audioGO.transform.SetParent(transform, false);
        audioGO.AddComponent<AudioDirector>();

        var fxGO = new GameObject("Effects");
        fxGO.transform.SetParent(transform, false);
        fxGO.AddComponent<Effects>();

        BuildPlayer(level);

        // soldado em exibição sobre a plataforma central, de frente para a câmara do menu
        EnemyAI.SpawnShowcase(ShowcasePosition, 180f);

        BuildMenuCamera();

        var hudGO = new GameObject("HUD");
        hudGO.transform.SetParent(transform, false);
        hudGO.AddComponent<HUD>();

        var gmGO = new GameObject("GameManager");
        gmGO.transform.SetParent(transform, false);
        var gm = gmGO.AddComponent<GameManager>();
        gm.Init(level);

        var menuGO = new GameObject("MainMenu");
        menuGO.transform.SetParent(transform, false);
        menuGO.AddComponent<MainMenu>();

        if (AutoStartOnLoad)
        {
            AutoStartOnLoad = false;
            gm.StartGame();
        }

        Debug.Log("[FPS] Operation Blackout pronto. Mapa: " + MapCatalog.Current.name + ". Menu principal carregado.");
    }

    void BuildPlayer(LevelInfo level)
    {
        var go = new GameObject("Player");
        go.tag = "Player";
        go.transform.position = level.playerSpawn;

        Vector3 look = -level.playerSpawn;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
            go.transform.rotation = Quaternion.LookRotation(look.normalized);

        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.34f;
        cc.center = new Vector3(0f, 0.925f, 0f);
        cc.slopeLimit = 52f;
        cc.stepOffset = 0.45f;
        cc.skinWidth = 0.03f;

        // desativa câmeras que já existam na cena (ex.: Main Camera padrão)
        var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
        foreach (var c in cameras)
        {
            if (c != null) c.enabled = false;
        }

        var camGO = new GameObject("PlayerCamera");
        camGO.tag = "MainCamera";
        camGO.transform.SetParent(go.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 1.66f, 0f);

        var cam = camGO.AddComponent<Camera>();
        cam.nearClipPlane = 0.02f;
        cam.farClipPlane = 400f;
        cam.fieldOfView = 72f;
        cam.depth = 10f;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        if (FindAnyObjectByType<AudioListener>() == null)
            camGO.AddComponent<AudioListener>();

        var fps = go.AddComponent<FPSController>();
        fps.cam = cam;

        go.AddComponent<PlayerHealth>();

        var weapons = go.AddComponent<WeaponSystem>();
        weapons.cam = cam;
    }

    void BuildMenuCamera()
    {
        var menuGO = new GameObject("MenuCamera");
        menuGO.transform.SetParent(transform, false);

        var menuCam = menuGO.AddComponent<Camera>();
        menuCam.clearFlags = CameraClearFlags.Skybox;
        menuCam.depth = 20f;
        menuCam.fieldOfView = 46f;
        menuCam.nearClipPlane = 0.2f;
        menuCam.farClipPlane = 600f;
        menuCam.allowHDR = true;

        menuGO.AddComponent<MenuCamera>();
    }
}
