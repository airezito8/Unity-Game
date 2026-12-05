using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Teste de fumo automático do jogo em PlayMode. Usa reflexão sobre Assembly-CSharp
/// para não criar dependência de compilação entre o assembly de testes e o jogo.
/// </summary>
public class RuntimeSmokeTests
{
    static readonly List<string> errors = new List<string>();
    static bool listening;

    // ---------------------------------------------------------------- helpers

    static Type T(string name)
    {
        return Type.GetType(name + ", Assembly-CSharp");
    }

    static object StaticField(Type t, string field)
    {
        var f = t.GetField(field, BindingFlags.Public | BindingFlags.Static);
        return f != null ? f.GetValue(null) : null;
    }

    static object Field(object target, string field)
    {
        if (target == null) return null;
        var f = target.GetType().GetField(field, BindingFlags.Public | BindingFlags.Instance);
        return f != null ? f.GetValue(target) : null;
    }

    static object Prop(object target, string prop)
    {
        if (target == null) return null;
        var p = target.GetType().GetProperty(prop, BindingFlags.Public | BindingFlags.Instance);
        return p != null ? p.GetValue(target) : null;
    }

    static object Call(object target, string method, params object[] args)
    {
        if (target == null) return null;
        var m = target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
        return m != null ? m.Invoke(target, args) : null;
    }

    static Component Find(string typeName)
    {
        var t = T(typeName);
        return t == null ? null : Object.FindAnyObjectByType(t) as Component;
    }

    static IEnumerator WaitFor(Func<bool> condition, int maxFrames, string label)
    {
        for (int i = 0; i < maxFrames; i++)
        {
            if (condition()) yield break;
            yield return null;
        }

        Assert.Fail("Timeout à espera de: " + label);
    }

    static void OnLog(string condition, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error)
            errors.Add(type + ": " + condition + "\n" + stack);
    }

    static void StartCapture()
    {
        if (listening) return;
        listening = true;
        Application.logMessageReceived += OnLog;
    }

    static bool HasFatal()
    {
        for (int i = 0; i < errors.Count; i++)
        {
            if (errors[i].StartsWith("Exception:") || errors[i].Contains("NullReferenceException") ||
                errors[i].Contains("MissingReferenceException"))
                return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- testes

    [UnityTest]
    public IEnumerator A_MainScene_Boots_Menu()
    {
        StartCapture();
        errors.Clear();

        SceneManager.LoadScene("Main");
        yield return null;

        yield return WaitFor(delegate { return Find("GameManager") != null; }, 2400, "GameManager");

        var gm = Find("GameManager");
        var hud = Find("HUD");
        var level = GameObject.Find("Level");
        var menuCanvas = GameObject.Find("MainMenuCanvas");

        Assert.NotNull(gm, "GameManager não foi criado");
        Assert.NotNull(hud, "HUD não foi criado");
        Assert.NotNull(level, "Level não foi construído");
        Assert.NotNull(menuCanvas, "Canvas do menu principal não foi criado");
        Assert.AreEqual("Menu", Prop(gm, "State").ToString(), "O jogo devia arrancar no menu");
        Assert.NotNull(GameObject.Find("MemorialPylon"), "Memorial da praça não foi construído");
        Assert.NotNull(GameObject.Find("BusShelter") ?? GameObject.Find("ShelterRoof"), "Paragem da praça não foi construída");

        var enemyType = T("EnemyAI");
        Assert.NotNull(enemyType, "Tipo EnemyAI em falta");

        var showcase = StaticField(enemyType, "Showcase") as Component;
        Assert.NotNull(showcase, "Soldado em exibição do menu não foi criado");

        var mapCatalog = T("MapCatalog");
        Assert.NotNull(mapCatalog, "MapCatalog em falta");
        var maps = StaticField(mapCatalog, "All") as Array;
        Assert.NotNull(maps, "Catálogo de mapas vazio");
        Assert.AreEqual(3, maps.Length, "Esperados 3 mapas");

        var operatorCatalog = T("OperatorCatalog");
        var operators = StaticField(operatorCatalog, "All") as Array;
        Assert.NotNull(operators, "Catálogo de operadores vazio");
        Assert.AreEqual(4, operators.Length, "Esperados 4 operadores");

        Debug.Log("[SMOKE] Boot OK: menu, showcase, level e catálogos.");
    }

    [UnityTest]
    public IEnumerator B_MapReload_Grenade_Sniper_Boss_PauseOptions()
    {
        StartCapture();
        errors.Clear();

        // ---- troca de mapa pelo mesmo caminho do menu: define índice e recarrega ----
        var settings = T("GameSettings");
        Assert.NotNull(settings, "GameSettings em falta");
        settings.GetField("MapIndex").SetValue(null, 1);

        var bootstrap = T("GameBootstrap");
        bootstrap.GetField("AutoStartOnLoad").SetValue(null, true);

        SceneManager.LoadScene("Main");
        yield return null;

        yield return WaitFor(delegate
        {
            var gm = Find("GameManager");
            return gm != null && Prop(gm, "State") != null && Prop(gm, "State").ToString() == "Playing";
        }, 3600, "partida a arrancar após reload do mapa");

        var gameManager = Find("GameManager");
        Assert.NotNull(gameManager, "GameManager ausente após reload");
        Assert.AreEqual(1, (int)StaticField(bootstrap, "BuiltMapIndex"), "Mapa construído não corresponde ao escolhido");

        var mapCatalog = T("MapCatalog");
        var current = mapCatalog.GetProperty("Current", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        StringAssert.Contains("ESTALEIRO", (string)Field(current, "name"), "Nome do mapa atual inesperado");

        // atmosfera (chuva) do estaleiro
        var rain = GameObject.Find("Rain");
        Assert.NotNull(rain, "Atmosfera de chuva não foi criada no estaleiro");
        Assert.NotNull(GameObject.Find("QuayWall"), "Cais do estaleiro não foi construído");
        Assert.NotNull(GameObject.Find("ShipHull"), "Navio do estaleiro não foi construído");
        Assert.NotNull(GameObject.Find("ShedRoof"), "Armazém do estaleiro não foi construído");

        // ---- avatar: aplica o operador como o menu faz (sem gravar preferências) ----
        var settingsType = T("GameSettings");
        var operatorIndex = settingsType.GetField("OperatorIndex", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(operatorIndex, "GameSettings.OperatorIndex em falta");
        int originalOperator = (int)operatorIndex.GetValue(null);
        operatorIndex.SetValue(null, 1);

        var weaponSystemComponent = Find("WeaponSystem");
        Assert.NotNull(weaponSystemComponent, "WeaponSystem ausente ao aplicar avatar");
        Call(weaponSystemComponent, "ApplyOperatorLook");

        var bootstrapType = T("GameBootstrap");
        var refreshShowcase = bootstrapType.GetMethod("RefreshShowcase", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(refreshShowcase, "GameBootstrap.RefreshShowcase não encontrado");
        refreshShowcase.Invoke(null, null);
        yield return null;

        var enemyTypeForShowcase = T("EnemyAI");
        Assert.NotNull(StaticField(enemyTypeForShowcase, "Showcase") as Component, "Showcase não foi recriado ao trocar de avatar");

        operatorIndex.SetValue(null, originalOperator);
        Call(weaponSystemComponent, "ApplyOperatorLook");
        refreshShowcase.Invoke(null, null);
        yield return null;

        // ---- granada: contagem inicial e explosão ----
        var weaponSystem = Find("WeaponSystem");
        Assert.NotNull(weaponSystem, "WeaponSystem ausente");
        Assert.AreEqual(2, (int)Field(weaponSystem, "Grenades"), "Granadas iniciais deviam ser 2");

        var grenadeType = T("Grenade");
        Assert.NotNull(grenadeType, "Tipo Grenade em falta");

        var cam = Camera.main;
        Assert.NotNull(cam, "Câmara do jogador ausente");

        Vector3 spawnPos = cam.transform.position + cam.transform.forward * 14f + Vector3.up * 2f;
        var spawned = grenadeType.GetMethod("Spawn", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { spawnPos, new Vector3(0f, 2f, 0f) });
        Assert.NotNull(spawned, "Granada não foi criada");

        float t = 0f;
        while (t < 5f)
        {
            t += Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue((Object)spawned == null, "Granada não foi destruída após a explosão");

        // ---- sniper: criação forçada, laser presente e desligado sem alvo ----
        var enemyType = T("EnemyAI");
        var enemyKind = T("EnemyType");
        object sniperKind = Enum.Parse(enemyKind, "Sniper");
        MethodInfo create = enemyType.GetMethod("Create", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(create, "Método Create do EnemyAI não encontrado");

        var sniper = create.Invoke(null, new object[] { new Vector3(14f, 0.4f, 14f), sniperKind, null }) as Component;
        Assert.NotNull(sniper, "Sniper não foi criado");
        Assert.AreEqual("Sniper", Field(sniper, "type").ToString(), "Tipo do inimigo não é Sniper");

        var laserTf = sniper.transform.Find("LaserSight");
        Assert.NotNull(laserTf, "Mira laser do sniper não foi criada");
        var line = laserTf.GetComponent<LineRenderer>();
        Assert.NotNull(line, "LineRenderer da mira laser ausente");
        Assert.IsFalse(line.enabled, "Laser devia estar desligado sem alvo");

        Object.Destroy(sniper.gameObject);

        // ---- chefe em fúria abaixo de 40% de vida ----
        MethodInfo spawnBoss = enemyType.GetMethod("SpawnBoss", BindingFlags.Public | BindingFlags.Static);
        var boss = spawnBoss.Invoke(null, new object[] { new Vector3(0f, 0.4f, 24f), 6 }) as Component;
        Assert.NotNull(boss, "SENTINELA não foi criado");

        float maxHp = (float)Field(boss, "maxHealth");
        MethodInfo takeDamage = enemyType.GetMethod("TakeDamage", BindingFlags.Public | BindingFlags.Instance);
        takeDamage.Invoke(boss, new object[] { maxHp * 0.7f, boss.transform.position, Vector3.forward, false });

        Assert.IsTrue((bool)Prop(boss, "IsEnraged"), "Chefe não entrou em fúria abaixo de 40%");

        Object.Destroy(boss.gameObject);
        yield return null;

        // ---- pausa + painel de opções ----
        Call(gameManager, "Pause");
        yield return null;

        var hud = Find("HUD");
        Assert.NotNull(hud, "HUD ausente na pausa");

        var toggle = hud.GetType().GetMethod("ToggleOptions", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(toggle, "Método ToggleOptions não encontrado");
        toggle.Invoke(hud, null);
        yield return null;

        Assert.IsTrue((bool)Prop(hud, "OptionsOpen"), "Painel de opções não abriu");

        Call(hud, "CloseOptions");
        yield return null;
        Assert.IsFalse((bool)Prop(hud, "OptionsOpen"), "Painel de opções não fechou");

        Call(gameManager, "Resume");
        yield return null;
        Assert.AreEqual("Playing", Prop(gameManager, "State").ToString(), "Jogo não retomou");

        // ---- erros/exceções em runtime ----
        if (errors.Count > 0)
        {
            Debug.LogWarning("[SMOKE] Logs de erro capturados (" + errors.Count + "):\n" + string.Join("\n---\n", errors));
        }

        Assert.IsFalse(HasFatal(), "Exceções em runtime:\n" + string.Join("\n---\n", errors));
        Debug.Log("[SMOKE] Granada, sniper, fúria do chefe e opções da pausa OK.");
    }

    [UnityTest]
    public IEnumerator C_IndustrialMap_Boots()
    {
        StartCapture();
        errors.Clear();

        var settings = T("GameSettings");
        var mapIndex = settings.GetField("MapIndex", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(mapIndex, "GameSettings.MapIndex em falta");
        int original = (int)mapIndex.GetValue(null);
        mapIndex.SetValue(null, 2);

        var bootstrap = T("GameBootstrap");
        bootstrap.GetField("AutoStartOnLoad").SetValue(null, true);

        SceneManager.LoadScene("Main");
        yield return null;

        yield return WaitFor(delegate
        {
            var gm = Find("GameManager");
            return gm != null && Prop(gm, "State") != null && Prop(gm, "State").ToString() == "Playing";
        }, 3600, "pátio industrial a arrancar");

        Assert.AreEqual(2, (int)StaticField(bootstrap, "BuiltMapIndex"), "Mapa construído não é o pátio industrial");
        var current = T("MapCatalog").GetProperty("Current", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        StringAssert.Contains("INDUSTRIAL", (string)Field(current, "name"), "Nome do mapa atual inesperado");

        Assert.NotNull(GameObject.Find("CatwalkDeck"), "Catwalk do pátio não foi construído");
        Assert.NotNull(GameObject.Find("Rail"), "Linha férrea do pátio não foi construída");
        Assert.NotNull(GameObject.Find("BridgePipe"), "Ponte de tubagens não foi construída");

        mapIndex.SetValue(null, original);
        Assert.IsFalse(HasFatal(), "Exceções no pátio industrial:\n" + string.Join("\n---\n", errors));
        Debug.Log("[SMOKE] Pátio industrial OK: catwalk, linha férrea e tubagens.");
    }
}
