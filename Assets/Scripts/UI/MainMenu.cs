using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu principal (estilo Rainbow Six): coluna de CATEGORIAS à esquerda e um
/// painel de conteúdo à direita com o briefing, as DEFINIÇÕES (gráficos, áudio,
/// controlos e jogabilidade) e os créditos. Tudo construído em UGUI por código.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public static MainMenu I;

    Font font;

    Canvas canvas;
    GameObject canvasGO;

    RectTransform catColumn;
    RectTransform contentRoot;

    Text headerTitle;
    Text headerSub;
    Text headerCrumb;

    GameObject briefingPage;
    GameObject operatorPage;
    GameObject settingsPage;
    GameObject creditsPage;

    Text briefingBody;
    Text creditsBody;
    Text mapNameText;
    Text mapDescText;
    Text[] briefValues = new Text[3];

    // categorias
    List<CatButton> cats = new List<CatButton>();
    int catIndex;

    // avatares
    List<OperatorTile> operatorTiles = new List<OperatorTile>();

    // abas de definições
    List<TabButton> tabs = new List<TabButton>();
    int tabIndex;

    // linhas de definições
    List<SettingRow> rows = new List<SettingRow>();
    bool tabsFocused = true;
    int rowIndex;

    bool inside;

    static readonly Color Accent = new Color(1f, 0.58f, 0.16f);
    static readonly Color Soft = new Color(0.9f, 0.92f, 0.94f);
    static readonly Color Muted = new Color(0.55f, 0.6f, 0.66f);
    static readonly Color Panel = new Color(0.055f, 0.062f, 0.072f, 0.99f);

    class CatButton
    {
        public GameObject root;
        public Image bg;
        public Image bar;
        public Text label;
        public Text num;
    }

    class TabButton
    {
        public GameObject root;
        public Image bg;
        public Image under;
        public Text label;
    }

    class SettingRow
    {
        public GameObject root;
        public Image highlight;
        public Text label;
        public Text value;
        public int tab;
        public System.Func<string> read;
        public System.Action<int> adjust;
    }

    class OperatorTile
    {
        public GameObject root;
        public Image bg;
        public Image bar;
        public Text name;
        public Text role;
    }

    // ---------------------------------------------------------------- ciclo de vida

    void Awake()
    {
        I = this;
        font = LoadFont();
        EnsureEventSystem();
        Build();
        RefreshAll();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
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

    // ---------------------------------------------------------------- utilidades UI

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

    static string Pct(float v)
    {
        return Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";
    }

    static string OnOff(bool v)
    {
        return v ? "ATIVADO" : "DESATIVADO";
    }

    // ---------------------------------------------------------------- construção

    void Build()
    {
        canvasGO = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var root = (RectTransform)canvasGO.transform;

        // fundo
        var bg = new GameObject("Backdrop", typeof(RectTransform)).AddComponent<Image>();
        bg.transform.SetParent(root, false);
        Stretch(bg.rectTransform);
        bg.sprite = GradientSprite(180,
            new Color(0.02f, 0.024f, 0.03f, 1f),
            new Color(0.05f, 0.058f, 0.068f, 0.9f),
            new Color(0.015f, 0.018f, 0.024f, 1f));
        bg.color = Color.white;
        bg.raycastTarget = false;

        BuildCategoryColumn(root);
        BuildContent(root);

        // rodapé global
        var foot = NewText("Footer", root, "BLACKOUT STUDIO   ·   BUILD 1.3   ·   UNITY 6", 15, TextAnchor.LowerRight, Muted);
        Place(foot.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-54f, 30f), new Vector2(700f, 22f));

        var help = NewText("Help", root,
            "<color=#ffa63d>W/S</color> navegar   <color=#ffa63d>A/D</color> alterar   <color=#ffa63d>ENTER</color> selecionar   <color=#ffa63d>ESC</color> voltar",
            16, TextAnchor.LowerLeft, Muted);
        Place(help.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(54f, 30f), new Vector2(900f, 22f));
        help.fontStyle = FontStyle.Normal;
    }

    void BuildCategoryColumn(RectTransform root)
    {
        var col = NewImage("CategoryColumn", root, Panel);
        catColumn = col.rectTransform;
        catColumn.anchorMin = new Vector2(0f, 0f);
        catColumn.anchorMax = new Vector2(0f, 1f);
        catColumn.pivot = new Vector2(0f, 0.5f);
        catColumn.offsetMin = Vector2.zero;
        catColumn.offsetMax = new Vector2(548f, 0f);

        var edge = NewImage("Edge", catColumn, new Color(0.9f, 0.34f, 0.1f, 0.85f));
        edge.rectTransform.anchorMin = new Vector2(1f, 0f);
        edge.rectTransform.anchorMax = new Vector2(1f, 1f);
        edge.rectTransform.pivot = new Vector2(1f, 0.5f);
        edge.rectTransform.anchoredPosition = Vector2.zero;
        edge.rectTransform.sizeDelta = new Vector2(2f, 0f);

        var logo = NewText("Logo", catColumn, "BLACKOUT STUDIO", 16, TextAnchor.UpperLeft, Accent);
        Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -58f), new Vector2(420f, 22f));

        var title1 = NewText("Title1", catColumn, "OPERATION", 56, TextAnchor.UpperLeft, Soft);
        Place(title1.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -92f), new Vector2(480f, 64f));

        var title2 = NewText("Title2", catColumn, "BLACKOUT", 56, TextAnchor.UpperLeft, Accent);
        Place(title2.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -152f), new Vector2(480f, 64f));

        var rule = NewImage("Rule", catColumn, new Color(0.9f, 0.34f, 0.1f, 0.75f));
        Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -230f), new Vector2(120f, 3f));

        var sub = NewText("Sub", catColumn, "OPERAÇÃO NOTURNA   ·   CASO 07", 15, TextAnchor.UpperLeft, Muted);
        Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -246f), new Vector2(460f, 22f));
        sub.fontStyle = FontStyle.Normal;

        string[] names = { "JOGAR", "OPERADOR", "DEFINIÇÕES", "CRÉDITOS", "SAIR" };
        for (int i = 0; i < names.Length; i++)
        {
            var rt = NewRT("Cat" + i, catColumn);
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -312f - i * 66f), new Vector2(470f, 58f));

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0f);
            bg.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            int index = i;
            btn.onClick.AddListener(delegate { if (!inside) { catIndex = index; RefreshAll(); } SelectCategory(); });

            var bar = NewImage("Bar", rt, Accent);
            Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 58f));

            var num = NewText("Num", rt, "0" + (i + 1), 15, TextAnchor.MiddleLeft, Muted);
            Place(num.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(50f, 22f));

            var label = NewText("Label", rt, names[i], 27, TextAnchor.MiddleLeft, Soft);
            Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(66f, 0f), new Vector2(380f, 40f));

            cats.Add(new CatButton { root = rt.gameObject, bg = bg, bar = bar, label = label, num = num });
        }

        var status = NewText("Status", catColumn,
            "<color=#ffa63d>●</color> SISTEMA PRONTO\nSERVIDOR LOCAL   ·   SEM LIGAÇÃO", 14, TextAnchor.LowerLeft, Muted);
        Place(status.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(52f, 82f), new Vector2(440f, 50f));
        status.fontStyle = FontStyle.Normal;
    }

    void BuildContent(RectTransform root)
    {
        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(root, false);
        contentRoot = (RectTransform)contentGO.transform;
        contentRoot.anchorMin = new Vector2(0f, 0f);
        contentRoot.anchorMax = new Vector2(1f, 1f);
        contentRoot.pivot = new Vector2(0.5f, 0.5f);
        contentRoot.offsetMin = new Vector2(612f, 76f);
        contentRoot.offsetMax = new Vector2(-70f, -60f);

        var topBar = NewImage("TopBar", contentRoot, new Color(1f, 1f, 1f, 0.06f));
        Place(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -6f), new Vector2(1240f, 1f));

        headerCrumb = NewText("Crumb", contentRoot, "PRINCIPAL   /   JOGAR", 14, TextAnchor.UpperLeft, Accent);
        Place(headerCrumb.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -18f), new Vector2(900f, 22f));

        headerTitle = NewText("Header", contentRoot, "BRIEFING DA OPERAÇÃO", 44, TextAnchor.UpperLeft, Soft);
        Place(headerTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -46f), new Vector2(1100f, 56f));

        headerSub = NewText("HeaderSub", contentRoot, "", 17, TextAnchor.UpperLeft, Muted);
        Place(headerSub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -102f), new Vector2(1100f, 26f));
        headerSub.fontStyle = FontStyle.Normal;

        var rule = NewImage("HeaderRule", contentRoot, new Color(0.9f, 0.34f, 0.1f, 0.8f));
        Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -136f), new Vector2(180f, 3f));

        BuildBriefingPage();
        BuildOperatorPage();
        BuildSettingsPage();
        BuildCreditsPage();
    }

    RectTransform NewPage(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(contentRoot, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(0f, 0f);
        rt.offsetMax = new Vector2(0f, -162f);
        return rt;
    }

    void BuildBriefingPage()
    {
        var page = NewPage("BriefingPage");
        briefingPage = page.gameObject;

        briefingBody = NewText("Briefing", page,
            "Zona urbana isolada. A rede de comunicações caiu e o setor está sob controlo hostil.\n" +
            "A tua equipa entra a pé, sem apoio aéreo. Sobrevive a ondas sucessivas e mantém a praça.\n\n" +
            "<color=#ffa63d>OBJETIVO</color>   Resistir a ondas infinitas de hostis.\n" +
            "<color=#ffa63d>AMEAÇA</color>      A cada 5 ondas entra um <color=#ff8a4d>SENTINELA</color> blindado.\n" +
            "<color=#ffa63d>APOIO</color>        Drops de saúde e munição entre ondas.",
            19, TextAnchor.UpperLeft, new Color(0.78f, 0.81f, 0.85f));
        briefingBody.fontStyle = FontStyle.Normal;
        briefingBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        Place(briefingBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(900f, 220f));

        // cartões de estatísticas
        string[] labels = { "ONDA MÁXIMA", "RECORDE (MAPA)", "ABATES" };
        int mi = GameSettings.MapIndex;
        string[] values =
        {
            GameManager.GetMapBestWave(mi).ToString("00"),
            GameManager.GetMapBestScore(mi).ToString(),
            GameManager.I != null ? GameManager.I.Kills.ToString() : "0"
        };

        for (int i = 0; i < labels.Length; i++)
        {
            var card = NewImage("Card" + i, page, new Color(1f, 1f, 1f, 0.045f));
            Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 264f, -250f), new Vector2(248f, 96f));

            var accent = NewImage("Accent", card.rectTransform, new Color(0.9f, 0.34f, 0.1f, 0.9f));
            Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 96f));

            var l = NewText("Label", card.rectTransform, labels[i], 14, TextAnchor.UpperLeft, Muted);
            Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(210f, 20f));

            var v = NewText("Value", card.rectTransform, values[i], 34, TextAnchor.LowerLeft, Soft);
            Place(v.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(210f, 40f));
            briefValues[i] = v;
        }

        // seletor de mapa
        var mapLabel = NewText("MapLabel", page, "MAPA DA OPERAÇÃO", 14, TextAnchor.UpperLeft, Muted);
        Place(mapLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -368f), new Vector2(400f, 22f));

        var prevRT = NewRT("MapPrev", page);
        Place(prevRT, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -394f), new Vector2(40f, 40f));
        var prevBg = prevRT.gameObject.AddComponent<Image>();
        prevBg.color = new Color(1f, 1f, 1f, 0.07f);
        prevBg.raycastTarget = true;
        var prevBtn = prevRT.gameObject.AddComponent<Button>();
        prevBtn.targetGraphic = prevBg;
        var prevCb = prevBtn.colors;
        prevCb.normalColor = Color.white;
        prevCb.highlightedColor = new Color(1.8f, 1.8f, 1.8f, 1f);
        prevCb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        prevCb.fadeDuration = 0.06f;
        prevBtn.colors = prevCb;
        prevBtn.onClick.AddListener(delegate { ChangeMap(-1); });
        var prevGlyph = NewText("L", prevRT, "<", 22, TextAnchor.MiddleCenter, Soft);
        Stretch(prevGlyph.rectTransform);

        mapNameText = NewText("MapName", page, MapCatalog.Get(GameSettings.MapIndex).name, 28, TextAnchor.MiddleLeft, Soft);
        Place(mapNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -394f), new Vector2(600f, 40f));

        var nextRT = NewRT("MapNext", page);
        Place(nextRT, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(664f, -394f), new Vector2(40f, 40f));
        var nextBg = nextRT.gameObject.AddComponent<Image>();
        nextBg.color = new Color(1f, 1f, 1f, 0.07f);
        nextBg.raycastTarget = true;
        var nextBtn = nextRT.gameObject.AddComponent<Button>();
        nextBtn.targetGraphic = nextBg;
        var nextCb = nextBtn.colors;
        nextCb.normalColor = Color.white;
        nextCb.highlightedColor = new Color(1.8f, 1.8f, 1.8f, 1f);
        nextCb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        nextCb.fadeDuration = 0.06f;
        nextBtn.colors = nextCb;
        nextBtn.onClick.AddListener(delegate { ChangeMap(1); });
        var nextGlyph = NewText("R", nextRT, ">", 22, TextAnchor.MiddleCenter, Soft);
        Stretch(nextGlyph.rectTransform);

        mapDescText = NewText("MapDesc", page, MapCatalog.Get(GameSettings.MapIndex).description, 15, TextAnchor.UpperLeft, Muted);
        mapDescText.fontStyle = FontStyle.Normal;
        mapDescText.horizontalOverflow = HorizontalWrapMode.Wrap;
        Place(mapDescText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -442f), new Vector2(900f, 60f));

        // botão iniciar
        var btnRT = NewRT("Deploy", page);
        Place(btnRT, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 8f), new Vector2(420f, 72f));

        var btnBg = btnRT.gameObject.AddComponent<Image>();
        btnBg.color = new Color(0.85f, 0.32f, 0.08f, 0.97f);
        btnBg.raycastTarget = true;

        var btn = btnRT.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnBg;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        btn.onClick.AddListener(StartGame);

        var bt = NewText("Label", btnRT, "INICIAR OPERAÇÃO", 26, TextAnchor.MiddleCenter, Color.white);
        Stretch(bt.rectTransform);

        var hint = NewText("DeployHint", page, "ENTER PARA ENTRAR EM CAMPO", 15, TextAnchor.LowerLeft, Muted);
        Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, -22f), new Vector2(600f, 22f));
    }

    void BuildSettingsPage()
    {
        var page = NewPage("SettingsPage");
        settingsPage = page.gameObject;

        string[] tabNames = { "GRÁFICOS", "ÁUDIO", "CONTROLOS", "JOGABILIDADE", "INTERFACE" };
        for (int i = 0; i < tabNames.Length; i++)
        {
            var rt = NewRT("Tab" + i, page);
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 216f, 0f), new Vector2(208f, 46f));

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.03f);
            bg.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.5f, 1.5f, 1.5f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            int index = i;
            btn.onClick.AddListener(delegate { tabIndex = index; tabsFocused = true; RefreshAll(); });

            var label = NewText("Label", rt, tabNames[i], 17, TextAnchor.MiddleCenter, Muted);
            Stretch(label.rectTransform);

            var under = NewImage("Under", rt, Accent);
            under.rectTransform.anchorMin = new Vector2(0f, 0f);
            under.rectTransform.anchorMax = new Vector2(1f, 0f);
            under.rectTransform.pivot = new Vector2(0.5f, 0f);
            under.rectTransform.anchoredPosition = Vector2.zero;
            under.rectTransform.sizeDelta = new Vector2(0f, 3f);

            tabs.Add(new TabButton { root = rt.gameObject, bg = bg, under = under, label = label });
        }

        // linhas
        AddRow(0, "CAMPO DE VISÃO", delegate { return Mathf.RoundToInt(GameSettings.Fov) + "°"; },
            delegate (int d)
            {
                GameSettings.Fov = Mathf.Clamp(Mathf.RoundToInt(GameSettings.Fov) + d, 60, 110);
            });

        AddRow(0, "QUALIDADE DE SOMBRAS", delegate
        {
            return GameSettings.Shadows == 0 ? "BAIXAS" : (GameSettings.Shadows == 1 ? "MÉDIAS" : "ALTAS");
        },
            delegate (int d) { GameSettings.Shadows = Mathf.Clamp(GameSettings.Shadows + d, 0, 2); GameSettings.ApplyShadows(); });

        AddRow(0, "SINCRONIZAÇÃO VERTICAL", delegate { return OnOff(GameSettings.VSync); },
            delegate (int d) { GameSettings.VSync = d > 0; });

        AddRow(0, "ECRÃ INTEIRO", delegate { return OnOff(GameSettings.Fullscreen); },
            delegate (int d) { GameSettings.Fullscreen = d > 0; });

        AddRow(1, "VOLUME GERAL", delegate { return Pct(GameSettings.MasterVolume); },
            delegate (int d) { GameSettings.MasterVolume = Snap(GameSettings.MasterVolume + d * 0.05f, 0f, 1f); });

        AddRow(1, "VOLUME DE EFEITOS", delegate { return Pct(GameSettings.EffectsVolume); },
            delegate (int d) { GameSettings.EffectsVolume = Snap(GameSettings.EffectsVolume + d * 0.05f, 0f, 1f); });

        AddRow(2, "SENSIBILIDADE DO RATO", delegate { return GameSettings.Sensitivity.ToString("0.00"); },
            delegate (int d) { GameSettings.Sensitivity = Mathf.Round(Snap(GameSettings.Sensitivity + d * 0.05f, 0.4f, 3f) * 100f) / 100f; });

        AddRow(2, "INVERTER EIXO VERTICAL", delegate { return OnOff(GameSettings.InvertY); },
            delegate (int d) { GameSettings.InvertY = d > 0; });

        AddRow(3, "DIFICULDADE", delegate
        {
            return GameSettings.Difficulty == 0 ? "FÁCIL" : (GameSettings.Difficulty == 1 ? "NORMAL" : "DIFÍCIL");
        },
            delegate (int d) { GameSettings.Difficulty = Mathf.Clamp(GameSettings.Difficulty + d, 0, 2); });

        AddRow(4, "ESCALA DO HUD", delegate
        {
            return Mathf.RoundToInt(GameSettings.HudScale * 100f) + "%";
        },
            delegate (int d)
            {
                GameSettings.HudScale = Mathf.Clamp(Mathf.Round((GameSettings.HudScale + d * 0.05f) * 100f) / 100f, 0.8f, 1.2f);
            });

        AddRow(4, "COR DA MIRA", delegate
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

        AddRow(4, "MOSTRAR FPS", delegate { return OnOff(GameSettings.ShowFps); },
            delegate (int d) { GameSettings.ShowFps = d > 0; });

        var note = NewText("Note", page,
            "As alterações são guardadas automaticamente. O campo de visão e a sensibilidade aplicam-se na próxima ronda.",
            15, TextAnchor.LowerLeft, Muted);
        Place(note.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1000f, 22f));
        note.fontStyle = FontStyle.Normal;
    }

    static float Snap(float v, float min, float max)
    {
        return Mathf.Clamp(Mathf.Round(v * 100f) / 100f, min, max);
    }

    void AddRow(int tab, string label, System.Func<string> read, System.Action<int> adjust)
    {
        int index = rows.Count;

        int rowInTab = 0;
        for (int r = 0; r < rows.Count; r++)
            if (rows[r].tab == tab) rowInTab++;

        var rt = NewRT("Row" + index, settingsPage.transform);
        Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -64f - rowInTab * 62f), new Vector2(1240f, 58f));

        var hi = rt.gameObject.AddComponent<Image>();
        hi.color = new Color(1f, 1f, 1f, 0f);
        hi.raycastTarget = false;

        var sep = NewImage("Sep", rt, new Color(1f, 1f, 1f, 0.055f));
        sep.rectTransform.anchorMin = new Vector2(0f, 0f);
        sep.rectTransform.anchorMax = new Vector2(1f, 0f);
        sep.rectTransform.pivot = new Vector2(0.5f, 0f);
        sep.rectTransform.anchoredPosition = Vector2.zero;
        sep.rectTransform.sizeDelta = new Vector2(0f, 1f);

        var l = NewText("Label", rt, label, 20, TextAnchor.MiddleLeft, Soft);
        Place(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(600f, 30f));
        l.fontStyle = FontStyle.Normal;

        var v = NewText("Value", rt, "", 21, TextAnchor.MiddleRight, Accent);
        Place(v.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-58f, 0f), new Vector2(260f, 30f));

        var row = new SettingRow { root = rt.gameObject, highlight = hi, label = l, value = v, tab = tab, read = read, adjust = adjust };
        rows.Add(row);

        // setas clicáveis
        MakeArrow(rt, "<", -1, index, -116f);
        MakeArrow(rt, ">", 1, index, -14f);
    }

    void MakeArrow(RectTransform parent, string glyph, int dir, int index, float x)
    {
        var rt = NewRT("Arrow" + dir, parent);
        Place(rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(x, 0f), new Vector2(40f, 40f));

        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.06f);
        bg.raycastTarget = true;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.8f, 1.8f, 1.8f, 1f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        cb.fadeDuration = 0.06f;
        btn.colors = cb;

        int row = index;
        int direction = dir;
        btn.onClick.AddListener(delegate { ApplyAdjust(row, direction); });

        var t = NewText("Glyph", rt, glyph, 22, TextAnchor.MiddleCenter, Soft);
        Stretch(t.rectTransform);
    }

    void BuildOperatorPage()
    {
        var page = NewPage("OperatorPage");
        operatorPage = page.gameObject;

        for (int i = 0; i < OperatorCatalog.Count; i++)
        {
            var op = OperatorCatalog.All[i];

            var rt = NewRT("Operator" + i, page);
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2((i % 3) * 272f, -(i / 3) * 350f), new Vector2(246f, 300f));

            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.035f);
            bg.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            int index = i;
            btn.onClick.AddListener(delegate { GameSettings.OperatorIndex = index; ApplyOperator(); });

            var swatch = NewImage("Swatch", rt, op.uniform);
            Place(swatch.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(214f, 92f));

            var head = NewImage("Head", swatch.rectTransform, op.visor);
            Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -17f), new Vector2(28f, 28f));

            var torso = NewImage("Torso", swatch.rectTransform, op.gear);
            Place(torso.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(64f, 46f));

            var name = NewText("Name", rt, op.name, 22, TextAnchor.UpperCenter, Soft);
            Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(230f, 28f));

            var role = NewText("Role", rt, op.role, 12, TextAnchor.UpperCenter, Accent);
            Place(role.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(230f, 18f));

            var note = NewText("Note", rt, op.note, 11, TextAnchor.UpperCenter, Muted);
            note.fontStyle = FontStyle.Normal;
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(224f, 74f));

            var bar = NewImage("Select", rt, op.accent);
            Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(246f, 4f));

            operatorTiles.Add(new OperatorTile { root = rt.gameObject, bg = bg, bar = bar, name = name, role = role });
        }

        var hint = NewText("Hint", page, "A/D, SETAS OU CLIQUE PARA ESCOLHER O AVATAR   ·   GUARDADO AUTOMATICAMENTE", 15, TextAnchor.LowerLeft, Muted);
        Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(900f, 22f));
        hint.fontStyle = FontStyle.Normal;
    }

    void BuildCreditsPage()
    {
        var page = NewPage("CreditsPage");
        creditsPage = page.gameObject;

        creditsBody = NewText("Credits", page,
            "<color=#ff9d31>OPERAÇÃO BLACKOUT</color>\n" +
            "FPS tático de ondas, 100% procedural.\n\n" +
            "<color=#ffa63d>PRODUÇÃO</color>      BLACKOUT STUDIO\n" +
            "<color=#ffa63d>DESIGN</color>         Sistemas de combate, ondas e progressão\n" +
            "<color=#ffa63d>CÓDIGO</color>         C#, Unity 6 · tudo gerado em runtime\n" +
            "<color=#ffa63d>ARTE</color>           Modelos, texturas de ruído e iluminação por código\n" +
            "<color=#ffa63d>ÁUDIO</color>          Sintetizado proceduralmente em runtime\n\n" +
            "Sem assets externos: cada modelo, material e som é construído\n" +
            "quando o jogo arranca. Obrigado por jogar.",
            19, TextAnchor.UpperLeft, new Color(0.78f, 0.81f, 0.85f));
        creditsBody.fontStyle = FontStyle.Normal;
        creditsBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        Place(creditsBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1000f, 400f));

        var back = NewText("Back", page, "ESC PARA VOLTAR ÀS CATEGORIAS", 15, TextAnchor.LowerLeft, Muted);
        Place(back.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(600f, 22f));
    }

    // ---------------------------------------------------------------- estado / refresh

    void SelectCategory()
    {
        if (catIndex == 0) { StartGame(); return; }
        if (catIndex == 4) { QuitGame(); return; }

        inside = true;
        tabsFocused = true;
        rowIndex = 0;
        RefreshAll();
    }

    void StartGame()
    {
        GameSettings.Save();

        // mapa diferente do construído: recarrega a cena e arranca automaticamente
        if (GameBootstrap.BuiltMapIndex != GameSettings.MapIndex)
        {
            GameBootstrap.AutoStartOnLoad = true;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
            return;
        }

        inside = false;
        if (canvas != null) canvasGO.SetActive(false);
        if (GameManager.I != null) GameManager.I.StartGame();
    }

    void ChangeMap(int dir)
    {
        GameSettings.MapIndex = MapCatalog.Next(GameSettings.MapIndex, dir);
        GameSettings.Save();
        RefreshAll();
    }

    void ChangeOperator(int dir)
    {
        GameSettings.OperatorIndex = OperatorCatalog.Next(GameSettings.OperatorIndex, dir);
        ApplyOperator();
    }

    void ApplyOperator()
    {
        GameSettings.OperatorIndex = Mathf.Clamp(GameSettings.OperatorIndex, 0, OperatorCatalog.Count - 1);
        GameSettings.Save();
        if (WeaponSystem.I != null) WeaponSystem.I.ApplyOperatorLook();
        GameBootstrap.RefreshShowcase();
        RefreshAll();
    }

    void RefreshOperator()
    {
        if (operatorTiles.Count == 0) return;
        int sel = Mathf.Clamp(GameSettings.OperatorIndex, 0, operatorTiles.Count - 1);
        for (int i = 0; i < operatorTiles.Count; i++)
        {
            var tile = operatorTiles[i];
            bool active = i == sel;
            tile.bg.color = active ? new Color(1f, 1f, 1f, 0.09f) : new Color(1f, 1f, 1f, 0.03f);
            tile.bar.enabled = active;
            tile.bar.color = OperatorCatalog.All[i].accent;
            tile.name.color = active ? Color.white : Soft;
            tile.role.color = active ? Accent : Muted;
        }
    }

    void QuitGame()
    {
        GameSettings.Save();
        if (GameManager.I != null) GameManager.I.QuitGame();
    }

    void RefreshAll()
    {
        if (cats.Count == 0) return;

        for (int i = 0; i < cats.Count; i++)
        {
            bool active = i == catIndex;
            cats[i].bg.color = active ? new Color(1f, 1f, 1f, 0.055f) : new Color(1f, 1f, 1f, 0f);
            cats[i].bar.enabled = active;
            cats[i].label.color = active ? Soft : Muted;
            cats[i].num.color = active ? Accent : new Color(0.4f, 0.44f, 0.49f);
        }

        // páginas
        bool briefing = catIndex == 0;
        bool operators = catIndex == 1;
        bool settings = catIndex == 2;
        bool credits = catIndex == 3;
        if (briefingPage != null) briefingPage.SetActive(briefing);
        if (operatorPage != null) operatorPage.SetActive(operators);
        if (settingsPage != null) settingsPage.SetActive(settings);
        if (creditsPage != null) creditsPage.SetActive(credits);

        // cabeçalho
        if (catIndex == 0) { headerTitle.text = "BRIEFING DA OPERAÇÃO"; headerSub.text = MapCatalog.Current.tagline + "   ·   Escolhe mapa e entra em campo"; }
        else if (catIndex == 1) { headerTitle.text = "OPERADOR"; headerSub.text = "Escolhe o avatar que vais ver em campo"; }
        else if (catIndex == 2) { headerTitle.text = "DEFINIÇÕES"; headerSub.text = "Gráficos, áudio, controlos, dificuldade e interface"; }
        else if (catIndex == 3) { headerTitle.text = "CRÉDITOS"; headerSub.text = "Quem construiu a Operação Blackout"; }
        else { headerTitle.text = "SAIR"; headerSub.text = ""; }

        if (catIndex == 2) headerCrumb.text = "PRINCIPAL   /   DEFINIÇÕES   /   " + TabName(tabIndex);
        else headerCrumb.text = "PRINCIPAL   /   " + CatName(catIndex);

        RefreshOperator();
        if (catIndex == 0) RefreshBriefing();

        // abas
        for (int i = 0; i < tabs.Count; i++)
        {
            bool active = i == tabIndex;
            tabs[i].bg.color = active ? new Color(1f, 1f, 1f, 0.075f) : new Color(1f, 1f, 1f, 0.03f);
            tabs[i].label.color = active ? Soft : Muted;
            tabs[i].under.enabled = active;
            tabs[i].under.color = inside && tabsFocused ? Accent : new Color(0.9f, 0.34f, 0.1f, 0.45f);
        }

        // linhas
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool visible = r.tab == tabIndex;
            if (r.root.activeSelf != visible) r.root.SetActive(visible);
            if (!visible) continue;

            r.value.text = r.read();
            bool focused = inside && !tabsFocused && i == rowIndex;
            r.highlight.color = focused ? new Color(1f, 1f, 1f, 0.06f) : new Color(1f, 1f, 1f, 0f);
            r.label.color = focused ? Color.white : Soft;
            r.value.color = focused ? new Color(1f, 0.78f, 0.45f) : Accent;
        }

        if (rowIndex >= 0) RefreshFocusContrast();
    }

    void RefreshBriefing()
    {
        var gm = GameManager.I;
        var def = MapCatalog.Get(GameSettings.MapIndex);
        var op = OperatorCatalog.Current;

        if (mapNameText != null) mapNameText.text = def.name;
        if (mapDescText != null) mapDescText.text = def.description;

        if (briefValues[0] != null) briefValues[0].text = GameManager.GetMapBestWave(GameSettings.MapIndex).ToString("00");
        if (briefValues[1] != null) briefValues[1].text = GameManager.GetMapBestScore(GameSettings.MapIndex).ToString();
        if (briefValues[2] != null) briefValues[2].text = gm != null ? gm.Kills.ToString() : "0";

        briefingBody.text =
            "<color=#ffa63d>MAPA</color>       " + def.name + "   ·   " + def.tagline + "\n" +
            "<color=#ffa63d>AVATAR</color>     " + op.name + "   ·   " + op.role + "\n\n" +
            "<color=#ffa63d>OBJETIVO</color>   Resistir a ondas infinitas de hostis.\n" +
            "<color=#ffa63d>AMEAÇA</color>      A cada 5 ondas entra um <color=#ff8a4d>SENTINELA</color> blindado.\n" +
            "<color=#ffa63d>ITENS</color>        Saúde, munição, <color=#66b8ff>escudo</color> e <color=#ff5e6a>adrenalina</color>.\n" +
            "<color=#ffa63d>RECORDE</color>   " +
            (gm != null && gm.BestScore > 0 ? gm.BestScore + " PONTOS   ·   ONDA " + gm.BestWave : "SEM REGISTO");
    }

    void RefreshFocusContrast()
    {
        if (catIndex != 2 || !inside) return;

        if (tabsFocused)
        {
            float a = 0.055f + 0.035f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
            for (int i = 0; i < tabs.Count; i++)
                if (i == tabIndex) tabs[i].bg.color = new Color(1f, 1f, 1f, a);
        }
        else
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].tab != tabIndex) continue;
                float a = i == rowIndex ? 0.045f + 0.025f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f)) : 0f;
                rows[i].highlight.color = new Color(1f, 1f, 1f, a);
            }
        }
    }

    static string CatName(int i)
    {
        switch (i)
        {
            case 0: return "JOGAR";
            case 1: return "OPERADOR";
            case 2: return "DEFINIÇÕES";
            case 3: return "CRÉDITOS";
            default: return "SAIR";
        }
    }

    static string TabName(int i)
    {
        switch (i)
        {
            case 0: return "GRÁFICOS";
            case 1: return "ÁUDIO";
            case 2: return "CONTROLOS";
            case 4: return "INTERFACE";
            default: return "JOGABILIDADE";
        }
    }

    List<SettingRow> RowsOfTab(int tab)
    {
        var list = new List<SettingRow>();
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].tab == tab) list.Add(rows[i]);
        return list;
    }

    void ApplyAdjust(int row, int dir)
    {
        if (row < 0 || row >= rows.Count) return;
        rowIndex = row;
        tabsFocused = false;
        rows[row].adjust(dir);
        GameSettings.Apply();
        GameSettings.Save();
        RefreshAll();
    }

    // ---------------------------------------------------------------- update

    void Update()
    {
        var gm = GameManager.I;
        bool show = gm == null || gm.State == GameState.Menu;

        if (canvasGO != null && canvasGO.activeSelf != show) canvasGO.SetActive(show);
        if (!show) { inside = false; return; }

        if (inside && InputReader.MenuBackPressed)
        {
            inside = false;
            tabsFocused = true;
            rowIndex = 0;
            RefreshAll();
            return;
        }

        if (!inside)
        {
            if (InputReader.MenuUpPressed) { catIndex = (catIndex + cats.Count - 1) % cats.Count; RefreshAll(); }
            if (InputReader.MenuDownPressed) { catIndex = (catIndex + 1) % cats.Count; RefreshAll(); }

            if (InputReader.MenuConfirmPressed || InputReader.ConfirmPressed) SelectCategory();

            // no briefing, A/D troca o mapa antes de entrar
            if (catIndex == 0 && InputReader.MenuLeftPressed) ChangeMap(-1);
            if (catIndex == 0 && InputReader.MenuRightPressed) ChangeMap(1);
            return;
        }

        if (catIndex == 1) UpdateOperator();
        if (catIndex == 2) UpdateSettings();
    }

    void UpdateOperator()
    {
        if (InputReader.MenuLeftPressed) ChangeOperator(-1);
        if (InputReader.MenuRightPressed) ChangeOperator(1);
    }

    void UpdateSettings()
    {
        var list = RowsOfTab(tabIndex);

        if (tabsFocused)
        {
            if (InputReader.MenuLeftPressed)
            {
                tabIndex = (tabIndex + tabs.Count - 1) % tabs.Count;
                rowIndex = 0;
                RefreshAll();
            }
            if (InputReader.MenuRightPressed)
            {
                tabIndex = (tabIndex + 1) % tabs.Count;
                rowIndex = 0;
                RefreshAll();
            }
            if (InputReader.MenuDownPressed || InputReader.MenuConfirmPressed)
            {
                tabsFocused = false;
                rowIndex = 0;
                RefreshAll();
            }
            return;
        }

        if (list.Count == 0) return;

        if (InputReader.MenuUpPressed)
        {
            if (rowIndex <= 0) { tabsFocused = true; }
            else rowIndex--;
            RefreshAll();
        }
        if (InputReader.MenuDownPressed)
        {
            if (rowIndex < list.Count - 1) rowIndex++;
            RefreshAll();
        }
        if (InputReader.MenuLeftPressed) { AdjustRow(list, -1); }
        if (InputReader.MenuRightPressed) { AdjustRow(list, 1); }
    }

    void AdjustRow(List<SettingRow> list, int dir)
    {
        if (rowIndex < 0 || rowIndex >= list.Count) return;
        list[rowIndex].adjust(dir);
        GameSettings.Apply();
        GameSettings.Save();
        RefreshAll();
    }
}
