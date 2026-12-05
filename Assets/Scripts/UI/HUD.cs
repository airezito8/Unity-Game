using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>HUD e telas de menu/pausa/fim construídas em UGUI por código.</summary>
public class HUD : MonoBehaviour
{
    public static HUD I;

    Font font;

    GameObject hudRoot;
    GameObject overlayRoot;
    Text overlayTitle;
    Text overlayGlow;
    Text overlaySub;
    Text overlayHint;
    Text overlayTag;
    Text overlayVersion;
    Text controlsText;
    Image rule;

    MenuButton primaryBtn;
    MenuButton secondaryBtn;
    MenuButton tertiaryBtn;
    MenuButton quaternaryBtn;

    GameObject optionsPanel;
    List<OptionRow> optionRows = new List<OptionRow>();

    Text scoreText;
    Text waveText;
    Text modText;
    Text ammoText;
    Text weaponText;
    Text grenadeText;
    Text healthText;
    Text bannerText;
    Text feedText;

    Image healthFill;
    Image armorFill;
    Image vignette;
    CanvasScaler scaler;
    Text fpsText;
    float appliedScale = -1f;
    float fpsAccum;
    int fpsFrames;
    GameObject bossRoot;
    Image bossFill;
    RectTransform crosshairRoot;
    Image[] crossLines = new Image[4];
    Image dot;
    Image[] hitMarks = new Image[4];

    RectTransform hitRoot;
    float hitTimer;
    bool hitHead;
    float bannerTimer;
    float damageTimer;
    float damageAmount;
    float feedTimer;
    GameState lastState = (GameState)(-1);

    static readonly Color Accent = new Color(1f, 0.64f, 0.18f);
    static readonly Color Danger = new Color(0.95f, 0.2f, 0.15f);
    static readonly Color Soft = new Color(0.88f, 0.9f, 0.92f);
    static readonly Color Muted = new Color(0.62f, 0.66f, 0.71f);

    class MenuButton
    {
        public GameObject root;
        public Image bg;
        public Text label;
    }

    class OptionRow
    {
        public Text value;
        public System.Func<string> read;
    }

    void Awake()
    {
        I = this;
        font = LoadFont();
        EnsureEventSystem();
        BuildUI();
    }

    static Font LoadFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Segoe UI", 24);
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 24);
        return f;
    }

    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.transform.SetParent(transform, false);
    }

    RectTransform NewRT(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return (RectTransform)go.transform;
    }

    Text NewText(string name, Transform parent, string content, int size, TextAnchor anchor, Color color)
    {
        var rt = NewRT(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.text = content;
        t.alignment = anchor;
        t.color = color;
        t.fontStyle = FontStyle.Bold;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        return t;
    }

    Image NewImage(string name, Transform parent, Color color)
    {
        var rt = NewRT(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Sprite GradientSprite(int h, Color bottom, Color mid, Color top)
    {
        var tex = new Texture2D(4, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++)
        {
            float t = h <= 1 ? 0f : y / (float)(h - 1);
            Color c = t < 0.5f ? Color.Lerp(bottom, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 4f, h), new Vector2(0.5f, 0.5f));
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var root = (RectTransform)canvasGO.transform;

        // ---------------- HUD de jogo ----------------
        hudRoot = new GameObject("HUD", typeof(RectTransform));
        hudRoot.transform.SetParent(root, false);
        Stretch((RectTransform)hudRoot.transform);
        var hud = hudRoot.transform;

        // mira
        var crossGO = new GameObject("Crosshair", typeof(RectTransform));
        crossGO.transform.SetParent(hud, false);
        crosshairRoot = (RectTransform)crossGO.transform;
        Place(crosshairRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));

        for (int i = 0; i < 4; i++)
        {
            var line = NewImage("Line" + i, crosshairRoot, new Color(1f, 1f, 1f, 0.85f));
            bool horizontal = (i == 2 || i == 3);
            Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                horizontal ? new Vector2(12f, 2f) : new Vector2(2f, 12f));
            crossLines[i] = line;
        }

        dot = NewImage("Dot", crosshairRoot, new Color(1f, 0.85f, 0.35f, 0.95f));
        Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 3f));

        // hitmarker
        var hitGO = new GameObject("Hitmarker", typeof(RectTransform));
        hitGO.transform.SetParent(hud, false);
        hitRoot = (RectTransform)hitGO.transform;
        Place(hitRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));

        for (int i = 0; i < 4; i++)
        {
            var mark = NewImage("Hit" + i, hitRoot, new Color(1f, 1f, 1f, 0f));
            mark.rectTransform.sizeDelta = new Vector2(14f, 2.5f);
            float sx = (i == 0 || i == 3) ? 1f : -1f;
            float sy = (i < 2) ? 1f : -1f;
            mark.rectTransform.anchoredPosition = new Vector2(sx * 13f, sy * 13f);
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sy * sx > 0f ? 45f : -45f);
            hitMarks[i] = mark;
        }

        // vinheta de dano
        vignette = NewImage("Vignette", hud, new Color(0.65f, 0.02f, 0.02f, 0f));
        Stretch(vignette.rectTransform);

        // vida
        var hpBack = NewImage("HealthBack", hud, new Color(0f, 0f, 0f, 0.55f));
        Place(hpBack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 62f), new Vector2(320f, 20f));

        healthFill = NewImage("HealthFill", hpBack.rectTransform, new Color(0.3f, 0.85f, 0.4f, 1f));
        healthFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        healthFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        healthFill.rectTransform.anchoredPosition = Vector2.zero;
        healthFill.rectTransform.sizeDelta = new Vector2(320f, 0f);

        // placa de escudo (itens ESCUDO)
        var armorBack = NewImage("ArmorBack", hud, new Color(0f, 0f, 0f, 0.5f));
        Place(armorBack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 86f), new Vector2(320f, 10f));

        armorFill = NewImage("ArmorFill", armorBack.rectTransform, new Color(0.35f, 0.72f, 1f, 1f));
        armorFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        armorFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        armorFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        armorFill.rectTransform.anchoredPosition = Vector2.zero;
        armorFill.rectTransform.sizeDelta = new Vector2(0f, 0f);

        healthText = NewText("HealthText", hud, "SAÚDE 100", 22, TextAnchor.LowerLeft, Soft);
        Place(healthText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 106f), new Vector2(520f, 28f));

        // munição
        ammoText = NewText("Ammo", hud, "30 <color=#8b9096>/ 240</color>", 52, TextAnchor.LowerRight, Soft);
        Place(ammoText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 58f), new Vector2(420f, 64f));

        weaponText = NewText("Weapon", hud, "M4 CARBINE", 24, TextAnchor.LowerRight, Accent);
        Place(weaponText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 30f), new Vector2(420f, 28f));

        grenadeText = NewText("Grenades", hud, "GRANADAS  2 / 2", 17, TextAnchor.LowerRight, new Color(0.72f, 0.78f, 0.84f));
        grenadeText.fontStyle = FontStyle.Normal;
        Place(grenadeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 6f), new Vector2(420f, 22f));

        // pontuação
        scoreText = NewText("Score", hud, "PONTOS 0", 30, TextAnchor.UpperLeft, Soft);
        Place(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -46f), new Vector2(420f, 36f));

        waveText = NewText("Wave", hud, "ONDA 1   ·   0 INIMIGOS", 18, TextAnchor.UpperLeft, new Color(0.72f, 0.75f, 0.8f));
        Place(waveText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -82f), new Vector2(900f, 26f));

        modText = NewText("Modifier", hud, "", 18, TextAnchor.UpperLeft, new Color(1f, 0.62f, 0.28f));
        Place(modText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -108f), new Vector2(900f, 26f));
        modText.gameObject.SetActive(false);

        feedText = NewText("Feed", hud, "", 22, TextAnchor.UpperRight, Accent);
        Place(feedText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -46f), new Vector2(520f, 28f));
        feedText.color = new Color(1f, 0.64f, 0.18f, 0f);

        // banner central
        fpsText = NewText("Fps", hud, "", 16, TextAnchor.UpperRight, Muted);
        Place(fpsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -84f), new Vector2(160f, 22f));
        fpsText.gameObject.SetActive(false);

        bannerText = NewText("Banner", hud, "", 60, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.85f, 0f));
        Place(bannerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(1200f, 90f));

        // barra de vida do chefe
        bossRoot = new GameObject("BossBar", typeof(RectTransform));
        bossRoot.transform.SetParent(hud, false);
        var bossRT = (RectTransform)bossRoot.transform;
        Place(bossRT, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(560f, 46f));

        var bossName = NewText("BossName", bossRT, "SENTINELA", 18, TextAnchor.UpperCenter, new Color(1f, 0.45f, 0.2f));
        Place(bossName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(560f, 22f));

        var bossBack = NewImage("BossBack", bossRT, new Color(0f, 0f, 0f, 0.62f));
        Place(bossBack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(560f, 14f));

        bossFill = NewImage("BossFill", bossBack.rectTransform, new Color(0.92f, 0.32f, 0.12f, 1f));
        bossFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        bossFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        bossFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        bossFill.rectTransform.anchoredPosition = Vector2.zero;
        bossFill.rectTransform.sizeDelta = new Vector2(560f, 0f);
        bossRoot.SetActive(false);

        // ---------------- overlay (menu / pausa / fim) ----------------
        overlayRoot = new GameObject("Overlay", typeof(RectTransform));
        overlayRoot.transform.SetParent(root, false);
        Stretch((RectTransform)overlayRoot.transform);
        var ov = overlayRoot.transform;

        var bg = new GameObject("OverlayBg", typeof(RectTransform)).AddComponent<Image>();
        bg.transform.SetParent(ov, false);
        Stretch(bg.rectTransform);
        bg.sprite = GradientSprite(160,
            new Color(0.015f, 0.02f, 0.03f, 0.96f),
            new Color(0.03f, 0.04f, 0.06f, 0.62f),
            new Color(0.01f, 0.015f, 0.02f, 0.94f));
        bg.color = Color.white;
        bg.raycastTarget = false;

        // etiquetas de canto
        overlayTag = NewText("Tag", ov, "BLACKOUT STUDIO   ·   SETOR 7   ·   ZONA ISOLADA", 18, TextAnchor.UpperLeft, Accent);
        Place(overlayTag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -60f), new Vector2(900f, 26f));

        overlayVersion = NewText("Version", ov, "BUILD 1.2   ·   UNITY 6", 16, TextAnchor.UpperRight, Muted);
        Place(overlayVersion.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -60f), new Vector2(700f, 24f));

        // título com brilho
        overlayGlow = NewText("TitleGlow", ov, "OPERATION BLACKOUT", 96, TextAnchor.MiddleCenter, new Color(1f, 0.45f, 0.1f, 0.22f));
        Place(overlayGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 286f), new Vector2(1700f, 130f));

        overlayTitle = NewText("Title", ov, "OPERATION BLACKOUT", 92, TextAnchor.MiddleCenter, new Color(0.97f, 0.96f, 0.94f));
        Place(overlayTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(1700f, 130f));

        rule = NewImage("Rule", ov, new Color(0.9f, 0.35f, 0.1f, 0.9f));
        Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 232f), new Vector2(560f, 3f));

        overlaySub = NewText("Sub", ov, "", 25, TextAnchor.UpperCenter, new Color(0.76f, 0.79f, 0.84f));
        Place(overlaySub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 176f), new Vector2(1500f, 100f));
        overlaySub.fontStyle = FontStyle.Normal;

        // botões
        primaryBtn = NewButton("JOGAR", ov, new Vector2(0f, 16f), new Vector2(420f, 64f), true, OnPrimary);
        secondaryBtn = NewButton("SAIR", ov, new Vector2(0f, -62f), new Vector2(420f, 56f), false, OnSecondary);
        tertiaryBtn = NewButton("OPÇÕES", ov, new Vector2(0f, -130f), new Vector2(420f, 52f), false, ToggleOptions);
        quaternaryBtn = NewButton("SAIR", ov, new Vector2(0f, -192f), new Vector2(420f, 52f), false, OnTertiary);

        // cartão de controles
        controlsText = NewText("Controls", ov,
            "<color=#ffa63d>WASD</color> mover    <color=#ffa63d>SHIFT</color> correr    <color=#ffa63d>CTRL</color> agachar    <color=#ffa63d>ESPAÇO</color> saltar\n" +
            "<color=#ffa63d>MOUSE</color> olhar    <color=#ffa63d>ESQ</color> atirar    <color=#ffa63d>DIR</color> mirar    <color=#ffa63d>R</color> recarregar    <color=#ffa63d>1 2 3 4</color> armas    <color=#ffa63d>G</color> granada    <color=#ffa63d>ESC</color> pausar",
            17, TextAnchor.LowerRight, new Color(0.72f, 0.75f, 0.8f));
        Place(controlsText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 78f), new Vector2(1100f, 60f));
        controlsText.fontStyle = FontStyle.Normal;
        controlsText.horizontalOverflow = HorizontalWrapMode.Wrap;

        overlayHint = NewText("Hint", ov, "", 20, TextAnchor.MiddleCenter, Accent);
        Place(overlayHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1500f, 30f));

        BuildOptionsPanel(ov);

        overlayRoot.SetActive(false);
        hudRoot.SetActive(false);
    }

    MenuButton NewButton(string label, Transform parent, Vector2 pos, Vector2 size, bool primary, System.Action onClick)
    {
        var rt = NewRT(label + "Button", parent);
        Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = primary ? new Color(0.86f, 0.33f, 0.08f, 0.97f) : new Color(0.13f, 0.145f, 0.16f, 0.92f);
        bg.raycastTarget = true;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = primary ? new Color(1.18f, 1.18f, 1.18f, 1f) : new Color(1.9f, 1.9f, 1.9f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.selectedColor = primary ? new Color(1.1f, 1.1f, 1.1f, 1f) : new Color(1.6f, 1.6f, 1.6f, 1f);
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        var bar = NewImage("Accent", rt, primary ? new Color(1f, 0.86f, 0.6f, 0.95f) : new Color(0.88f, 0.35f, 0.1f, 0.95f));
        Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, size.y));

        var text = NewText("Label", rt, label, primary ? 27 : 23, TextAnchor.MiddleCenter, Color.white);
        Stretch(text.rectTransform);

        var mb = new MenuButton { root = rt.gameObject, bg = bg, label = text };

        if (onClick != null) btn.onClick.AddListener(delegate { onClick(); });

        return mb;
    }

    // ---------------------------------------------------------------- opções em pausa

    public bool OptionsOpen { get { return optionsPanel != null && optionsPanel.activeSelf; } }

    public void CloseOptions()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    void ToggleOptions()
    {
        if (optionsPanel == null) return;
        bool open = !optionsPanel.activeSelf;
        optionsPanel.SetActive(open);
        if (open) RefreshOptions();
    }

    void RefreshOptions()
    {
        for (int i = 0; i < optionRows.Count; i++)
            if (optionRows[i].value != null) optionRows[i].value.text = optionRows[i].read();
    }

    void BuildOptionsPanel(Transform parent)
    {
        optionsPanel = new GameObject("OptionsPanel", typeof(RectTransform));
        optionsPanel.transform.SetParent(parent, false);
        Stretch((RectTransform)optionsPanel.transform);

        var dim = new GameObject("Dim", typeof(RectTransform)).AddComponent<Image>();
        dim.transform.SetParent(optionsPanel.transform, false);
        Stretch(dim.rectTransform);
        dim.color = new Color(0.01f, 0.012f, 0.016f, 0.9f);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform)).AddComponent<Image>();
        card.transform.SetParent(optionsPanel.transform, false);
        Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f));
        card.color = new Color(0.07f, 0.075f, 0.085f, 0.99f);
        card.raycastTarget = true;

        var oTitle = NewText("Title", card.rectTransform, "OPÇÕES", 40, TextAnchor.UpperLeft, Soft);
        Place(oTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(500f, 46f));

        var oSub = NewText("Sub", card.rectTransform, "Alterações aplicadas e guardadas de imediato", 16, TextAnchor.UpperLeft, Muted);
        Place(oSub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -76f), new Vector2(560f, 22f));
        oSub.fontStyle = FontStyle.Normal;

        var oRule = NewImage("Rule", card.rectTransform, new Color(0.9f, 0.34f, 0.1f, 0.8f));
        Place(oRule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -104f), new Vector2(120f, 3f));

        AddOptionRow(card.rectTransform, "CAMPO DE VISÃO", 0,
            delegate { return Mathf.RoundToInt(GameSettings.Fov) + "°"; },
            delegate (int d) { GameSettings.Fov = Mathf.Clamp(Mathf.RoundToInt(GameSettings.Fov) + d, 60, 110); });

        AddOptionRow(card.rectTransform, "SENSIBILIDADE", 1,
            delegate { return GameSettings.Sensitivity.ToString("0.00"); },
            delegate (int d)
            {
                GameSettings.Sensitivity = Mathf.Clamp(Mathf.Round((GameSettings.Sensitivity + d * 0.05f) * 100f) / 100f, 0.4f, 3f);
            });

        AddOptionRow(card.rectTransform, "VOLUME GERAL", 2,
            delegate { return Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%"; },
            delegate (int d)
            {
                GameSettings.MasterVolume = Mathf.Clamp(Mathf.Round((GameSettings.MasterVolume + d * 0.05f) * 100f) / 100f, 0f, 1f);
            });

        AddOptionRow(card.rectTransform, "ESCALA DO HUD", 3,
            delegate { return Mathf.RoundToInt(GameSettings.HudScale * 100f) + "%"; },
            delegate (int d)
            {
                GameSettings.HudScale = Mathf.Clamp(Mathf.Round((GameSettings.HudScale + d * 0.05f) * 100f) / 100f, 0.8f, 1.2f);
            });

        AddOptionRow(card.rectTransform, "COR DA MIRA", 4,
            delegate
            {
                switch (GameSettings.CrosshairColor)
                {
                    case 1: return "VERDE";
                    case 2: return "ÂMBAR";
                    case 3: return "AZUL";
                    default: return "BRANCO";
                }
            },
            delegate (int d) { GameSettings.CrosshairColor = ((GameSettings.CrosshairColor + d) % 4 + 4) % 4; });

        var closeRT = NewRT("Close", card.rectTransform);
        Place(closeRT, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(300f, 52f));
        var closeBg = closeRT.gameObject.AddComponent<Image>();
        closeBg.color = new Color(0.86f, 0.33f, 0.08f, 0.97f);
        closeBg.raycastTarget = true;
        var closeBtn = closeRT.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = closeBg;
        var closeCb = closeBtn.colors;
        closeCb.normalColor = Color.white;
        closeCb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        closeCb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        closeCb.fadeDuration = 0.06f;
        closeBtn.colors = closeCb;
        closeBtn.onClick.AddListener(CloseOptions);

        var closeLabel = NewText("Label", closeRT, "VOLTAR", 22, TextAnchor.MiddleCenter, Color.white);
        Stretch(closeLabel.rectTransform);

        optionsPanel.SetActive(false);
    }

    void AddOptionRow(Transform parent, string label, int index, System.Func<string> read, System.Action<int> adjust)
    {
        float y = -132f - index * 58f;

        var l = NewText(label + "Label", parent, label, 19, TextAnchor.MiddleLeft, Soft);
        Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(380f, 30f));
        l.fontStyle = FontStyle.Normal;

        var v = NewText(label + "Value", parent, read(), 20, TextAnchor.MiddleCenter, Accent);
        Place(v.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(430f, y - 15f), new Vector2(160f, 30f));
        optionRows.Add(new OptionRow { value = v, read = read });

        var minus = NewOptionButton(parent, "-", new Vector2(608f, y - 15f));
        minus.onClick.AddListener(delegate
        {
            adjust(-1);
            GameSettings.Apply();
            GameSettings.Save();
            RefreshOptions();
        });

        var plus = NewOptionButton(parent, "+", new Vector2(660f, y - 15f));
        plus.onClick.AddListener(delegate
        {
            adjust(1);
            GameSettings.Apply();
            GameSettings.Save();
            RefreshOptions();
        });
    }

    Button NewOptionButton(Transform parent, string glyph, Vector2 topLeftPos)
    {
        var rt = NewRT("Opt" + glyph, parent);
        Place(rt, new Vector2(0f, 1f), new Vector2(0f, 0.5f), topLeftPos, new Vector2(40f, 40f));

        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.08f);
        bg.raycastTarget = true;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.7f, 1.7f, 1.7f, 1f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        cb.fadeDuration = 0.06f;
        btn.colors = cb;

        var t = NewText("Glyph", rt, glyph, 22, TextAnchor.MiddleCenter, Soft);
        Stretch(t.rectTransform);
        return btn;
    }

    // ações dos botões (contextuais ao estado)
    void OnPrimary()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        if (gm.State == GameState.Menu) gm.StartGame();
        else if (gm.State == GameState.Paused) gm.Resume();
        else if (gm.State == GameState.GameOver) gm.Restart();
    }

    void OnSecondary()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        if (gm.State == GameState.Paused) gm.Restart();
        else gm.QuitGame();
    }

    void OnTertiary()
    {
        if (GameManager.I != null) GameManager.I.QuitGame();
    }

    static void SetButton(MenuButton b, string label, bool visible)
    {
        if (b == null) return;
        b.root.SetActive(visible);
        if (visible && b.label != null) b.label.text = label;
    }

    void ApplyState(GameState state)
    {
        lastState = state;

        CloseOptions();

        // O menu principal é tratado pela classe MainMenu; o overlay só cobre pausa/fim.
        if (state == GameState.Menu) return;
        if (controlsText != null) controlsText.gameObject.SetActive(false);
        if (rule != null) rule.gameObject.SetActive(true);

        switch (state)
        {
            case GameState.Paused:
                overlayTitle.text = "PAUSADO";
                overlayGlow.text = "PAUSADO";
                overlaySub.text = "<color=#ff9d31>PONTOS " + GameManager.I.Score + "</color>   ·   ONDA " + GameManager.I.Wave +
                                   "   ·   " + GameManager.I.Kills + " ABATES";
                overlayHint.text = "ENTER CONTINUAR   ·   R REINICIAR   ·   Q SAIR";
                SetButton(primaryBtn, "CONTINUAR", true);
                SetButton(secondaryBtn, "REINICIAR", true);
                SetButton(tertiaryBtn, "OPÇÕES", true);
                SetButton(quaternaryBtn, "SAIR", true);
                break;

            case GameState.GameOver:
                bool newRecord = GameManager.I.Score > 0 && GameManager.I.Score >= GameManager.I.BestScore;
                overlayTitle.text = "VOCÊ <color=#e8452c>CAIU</color>";
                overlayGlow.text = "VOCÊ <color=#e8452c>CAIU</color>";
                overlaySub.text = "<color=#ff9d31>PONTOS " + GameManager.I.Score + "</color>   ·   ONDAS SOBREVIVIDAS " +
                                   Mathf.Max(0, GameManager.I.Wave - 1) + "   ·   ABATES " + GameManager.I.Kills +
                                   "\n<color=#8b9096>" + MapCatalog.Get(GameManager.I.ActiveMap).name +
                                   "   ·   RECORDE DO MAPA " + GameManager.I.MapBestScore + " PONTOS</color>" +
                                   "\n" + (newRecord
                                       ? "<color=#ffd07a>NOVO RECORDE PESSOAL</color>"
                                       : "<color=#8b9096>RECORDE " + GameManager.I.BestScore + " PONTOS   ·   ONDA " + GameManager.I.BestWave + "</color>");
                overlayHint.text = "R OU ENTER PARA TENTAR DE NOVO   ·   Q SAIR";
                SetButton(primaryBtn, "TENTAR DE NOVO", true);
                SetButton(secondaryBtn, "SAIR", true);
                SetButton(tertiaryBtn, "", false);
                SetButton(quaternaryBtn, "", false);
                break;
        }
    }

    /// <summary>Reaplica os textos do overlay (ex.: depois que o GameManager carrega o recorde).</summary>
    public void RefreshState()
    {
        var gm = GameManager.I;
        if (gm != null && gm.State != GameState.Menu) ApplyState(gm.State);
    }

    public void ShowBanner(string text, float duration)
    {
        bannerText.text = text;
        bannerTimer = duration;
    }

    public void ShowKill(bool headshot)
    {
        feedText.text = headshot ? "TIRO NA CABEÇA  +25" : "ABATE  +10";
        feedTimer = 2.2f;
    }

    public void ShowPickup(string message)
    {
        feedText.text = message;
        feedTimer = 1.8f;
    }

    string RecordLine()
    {
        var gm = GameManager.I;
        if (gm == null || gm.BestScore <= 0) return "";
        return "\n<color=#8b9096>RECORDE " + gm.BestScore + " PONTOS   ·   ONDA " + gm.BestWave + "</color>";
    }

    public void Hitmarker(bool headshot)
    {
        hitTimer = 0.26f;
        hitHead = headshot;
    }

    public void FlashDamage(float alpha, float strength)
    {
        damageTimer = 0.45f;
        damageAmount = Mathf.Clamp(alpha + strength * 0.2f, 0f, 0.85f);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;

        bool playing = gm.State == GameState.Playing;
        bool menu = gm.State == GameState.Menu;
        if (gm.State != GameState.Paused) CloseOptions();
        if (hudRoot != null) hudRoot.SetActive(playing);
        if (overlayRoot != null) overlayRoot.SetActive(!playing && !menu);

        if (!playing && !menu && gm.State != lastState) ApplyState(gm.State);

        UpdateCommon(gm, playing);

        if (playing) UpdatePlaying(gm);
        else if (!menu) UpdateOverlay(gm);
    }

    static readonly Color[] CrossTints =
    {
        new Color(1f, 1f, 1f),
        new Color(0.4f, 1f, 0.55f),
        new Color(1f, 0.78f, 0.28f),
        new Color(0.45f, 0.85f, 1f)
    };

    public static Color CrosshairTint
    {
        get { return CrossTints[Mathf.Clamp(GameSettings.CrosshairColor, 0, CrossTints.Length - 1)]; }
    }

    void ApplyVisualSettings()
    {
        if (scaler != null && !Mathf.Approximately(appliedScale, GameSettings.HudScale))
        {
            appliedScale = Mathf.Clamp(GameSettings.HudScale, 0.8f, 1.2f);
            scaler.referenceResolution = new Vector2(1920f / appliedScale, 1080f / appliedScale);
        }

        if (fpsText != null && fpsText.gameObject.activeSelf != GameSettings.ShowFps)
            fpsText.gameObject.SetActive(GameSettings.ShowFps);

        if (fpsText != null && GameSettings.ShowFps)
        {
            fpsAccum += Time.unscaledDeltaTime;
            fpsFrames++;
            if (fpsAccum >= 0.25f)
            {
                fpsText.text = Mathf.RoundToInt(fpsFrames / fpsAccum) + " FPS";
                fpsAccum = 0f;
                fpsFrames = 0;
            }
        }
    }

    void UpdateCommon(GameManager gm, bool playing)
    {
        ApplyVisualSettings();

        if (hitTimer > 0f)
        {
            hitTimer -= Time.deltaTime;
            float a = Mathf.Clamp01(hitTimer / 0.26f);
            var c = hitHead ? new Color(1f, 0.45f, 0.2f, a) : new Color(1f, 1f, 1f, a);
            for (int i = 0; i < hitMarks.Length; i++)
                if (hitMarks[i] != null) hitMarks[i].color = c;
        }
        else
        {
            for (int i = 0; i < hitMarks.Length; i++)
                if (hitMarks[i] != null) hitMarks[i].color = new Color(1f, 1f, 1f, 0f);
        }

        if (damageTimer > 0f)
        {
            damageTimer -= Time.deltaTime;
            float k = Mathf.Clamp01(damageTimer / 0.45f);
            vignette.color = new Color(0.7f, 0.02f, 0.02f, damageAmount * k);
        }
        else
        {
            // vida baixa: vinheta vermelha pulsante mesmo sem levar dano
            float lowHp = 0f;
            if (playing && PlayerHealth.I != null)
            {
                float f = PlayerHealth.I.health / Mathf.Max(1f, PlayerHealth.I.maxHealth);
                if (f < 0.35f) lowHp = (1f - f / 0.35f) * (0.1f + 0.07f * Mathf.Sin(Time.time * 3.4f));
            }
            vignette.color = new Color(0.7f, 0.02f, 0.02f, lowHp);
        }

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            float a = Mathf.Clamp01(bannerTimer / 0.8f);
            bannerText.color = new Color(1f, 0.92f, 0.85f, a);
        }
        else
        {
            bannerText.color = new Color(1f, 0.92f, 0.85f, 0f);
        }

        if (feedTimer > 0f)
        {
            feedTimer -= Time.deltaTime;
            float a = Mathf.Clamp01(feedTimer / 0.9f);
            feedText.color = new Color(1f, 0.64f, 0.18f, a);
        }
        else
        {
            feedText.color = new Color(1f, 0.64f, 0.18f, 0f);
        }
    }

    void UpdatePlaying(GameManager gm)
    {
        float maxHp = PlayerHealth.I != null ? PlayerHealth.I.maxHealth : 100f;
        float hp = PlayerHealth.I != null ? PlayerHealth.I.health : maxHp;
        float frac = Mathf.Clamp01(hp / Mathf.Max(1f, maxHp));

        healthFill.rectTransform.sizeDelta = new Vector2(320f * frac, 0f);
        healthFill.color = Color.Lerp(Danger, new Color(0.3f, 0.85f, 0.4f, 1f), Mathf.Clamp01((frac - 0.25f) / 0.5f));

        float armor = PlayerHealth.I != null ? PlayerHealth.I.armor : 0f;
        float maxArmor = PlayerHealth.I != null ? PlayerHealth.I.maxArmor : 100f;
        float armorFrac = Mathf.Clamp01(armor / Mathf.Max(1f, maxArmor));
        if (armorFill != null)
        {
            armorFill.rectTransform.sizeDelta = new Vector2(320f * armorFrac, 0f);
            armorFill.color = new Color(0.35f, 0.72f, 1f, armor > 0.5f ? 1f : 0.25f);
        }

        string status = "SAÚDE " + Mathf.CeilToInt(hp);
        if (armor > 0.5f) status += "   ·   ESCUDO " + Mathf.CeilToInt(armor);
        if (PlayerHealth.I != null && PlayerHealth.I.Boosted)
            status += "   ·   <color=#ff6a4d>ADRENALINA " + Mathf.CeilToInt(PlayerHealth.I.BoostSecondsLeft) + "s</color>";
        healthText.text = status;

        var ws = WeaponSystem.I;
        if (ws != null && ws.CurrentDef != null)
        {
            ammoText.text = ws.MagAmmo + " <color=#8b9096>/ " + ws.ReserveAmmo + "</color>";
            ammoText.color = ws.MagAmmo <= Mathf.CeilToInt(ws.CurrentDef.magSize * 0.25f) ? Danger : Soft;
            weaponText.text = ws.CurrentDef.name + (ws.Reloading ? "   ·   RECARREGANDO" : "");

            if (grenadeText != null)
            {
                grenadeText.text = "GRANADAS  " + ws.GrenadeCount + " / " + ws.MaxGrenades +
                                   (ws.GrenadeCount <= 0 ? "   ·   G PARA ARREMESSAR" : "   ·   G");
                grenadeText.color = ws.GrenadeCount > 0
                    ? new Color(0.72f, 0.78f, 0.84f)
                    : new Color(0.55f, 0.42f, 0.38f, 0.85f);
            }

            float spread = ws.CurrentSpread;
            float gap = 8f + spread * 8f;
            crossLines[0].rectTransform.anchoredPosition = new Vector2(0f, gap);
            crossLines[1].rectTransform.anchoredPosition = new Vector2(0f, -gap);
            crossLines[2].rectTransform.anchoredPosition = new Vector2(-gap, 0f);
            crossLines[3].rectTransform.anchoredPosition = new Vector2(gap, 0f);

            float alpha = Mathf.Lerp(1f, 0.25f, ws.AdsT);
            Color tint = CrosshairTint;
            for (int i = 0; i < crossLines.Length; i++)
                crossLines[i].color = new Color(tint.r, tint.g, tint.b, alpha * 0.85f);
            dot.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(0.95f, 0.15f, ws.AdsT));
        }

        if (modText != null)
        {
            bool showMod = gm.ModifierActive;
            if (modText.gameObject.activeSelf != showMod) modText.gameObject.SetActive(showMod);
            if (showMod) modText.text = "ANOMALIA · " + gm.ModifierName + "   —   " + gm.ModifierDesc;
        }

        scoreText.text = "PONTOS " + gm.Score;
        waveText.text = "ONDA " + gm.Wave + "   ·   " + gm.AliveEnemies + " INIMIGOS   ·   " + gm.Kills + " ABATES   ·   " +
                        MapCatalog.Get(GameBootstrap.BuiltMapIndex).name;

        var boss = EnemyAI.Boss;
        bool showBoss = boss != null && !boss.IsDead;
        if (bossRoot != null && bossRoot.activeSelf != showBoss) bossRoot.SetActive(showBoss);
        if (showBoss && bossFill != null)
        {
            bossFill.rectTransform.sizeDelta = new Vector2(560f * boss.HealthFraction, 0f);
            bossFill.color = boss.IsEnraged ? new Color(1f, 0.1f, 0.05f) : new Color(0.92f, 0.32f, 0.12f);
        }
    }

    void UpdateOverlay(GameManager gm)
    {
        float blink = 0.55f + Mathf.PingPong(Time.unscaledTime * 0.7f, 0.45f);
        overlayHint.color = new Color(Accent.r, Accent.g, Accent.b, blink);

        if (overlayGlow != null)
        {
            float pulse = 0.16f + Mathf.PingPong(Time.unscaledTime * 0.35f, 0.12f);
            overlayGlow.color = new Color(1f, 0.45f, 0.1f, pulse);
        }

        if (primaryBtn != null && primaryBtn.bg != null)
        {
            float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.6f);
            primaryBtn.bg.color = Color.Lerp(new Color(0.8f, 0.3f, 0.07f, 0.97f), new Color(0.95f, 0.42f, 0.12f, 0.97f), t);
        }
    }
}
