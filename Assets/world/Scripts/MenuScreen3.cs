using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MenuScreen3 : MonoBehaviour
{
    // ---- зоны нажатия на картинке: числа от 0 до 1 (x слева направо, y снизу вверх) ----
    // порядок: xMin, xMax, yMin, yMax
    static readonly float[] ZonePlay   = { 0.341f, 0.661f, 0.273f, 0.435f };
    static readonly float[] ZoneLevel1 = { 0.144f, 0.354f, 0.118f, 0.229f };
    static readonly float[] ZoneLevel2 = { 0.394f, 0.606f, 0.118f, 0.229f };
    static readonly float[] ZoneFinal  = { 0.644f, 0.856f, 0.118f, 0.229f };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Install(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m) { Install(s); }

    static void Install(Scene s)
    {
        if (s.name != "Menu") return;
        if (Object.FindFirstObjectByType<MenuScreen3>() != null) return;
        new GameObject("MenuScreen3").AddComponent<MenuScreen3>();
    }

    private static readonly Color[] themes =
    {
        new Color(0.06f, 0.16f, 0.30f),
        new Color(0.30f, 0.14f, 0.06f),
        new Color(0.26f, 0.07f, 0.28f)
    };

    private Camera cam;
    private Font font;
    private Sprite circle;
    private Sprite star;
    private Sprite glow;

    // режим «своя картинка»
    private RectTransform bgRt;
    private Image playGlow;
    private const int Sparks = 45;
    private RectTransform[] spark = new RectTransform[Sparks];
    private Image[] sparkImg = new Image[Sparks];
    private float[] sx = new float[Sparks];
    private float[] sy = new float[Sparks];
    private float[] sv = new float[Sparks];
    private float[] sp = new float[Sparks];

    // режим «рисуем сами» (запасной)
    private RectTransform titleRt;
    private const int Count = 18;
    private RectTransform[] bub = new RectTransform[Count];
    private float[] speed = new float[Count];
    private float[] phase = new float[Count];
    private float[] baseX = new float[Count];
    private bool imageMode = false;

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        circle = MakeCircle();
        star = MakeStar();
        glow = MakeGlow();

        cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cg.tag = "MainCamera";
            cam = cg.GetComponent<Camera>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = themes[0];

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        GameObject c = new GameObject("MenuCanvas3", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = c.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        Sprite bg = LoadBackground();
        if (bg != null)
        {
            imageMode = true;
            BuildImageMenu(c.transform, bg);
        }
        else
        {
            BuildProceduralMenu(c.transform);
        }
    }
    Sprite LoadBackground()
    {
        Debug.Log("MenuScreen3 v2: ищу картинку MenuBackground в Resources...");
        Sprite s = Resources.Load<Sprite>("MenuBackground");
        if (s != null) { Debug.Log("MenuScreen3: картинка найдена как Sprite"); return s; }
        Texture2D t = Resources.Load<Texture2D>("MenuBackground");
        if (t != null)
        {
            Debug.Log("MenuScreen3: картинка найдена как Texture2D");
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        }
        Debug.LogWarning("MenuScreen3: картинка НЕ найдена. Нужен файл Assets/Resources/MenuBackground.png");
        return null;
    }

    // ================= режим со своей картинкой =================

    void BuildImageMenu(Transform canvas, Sprite bg)
    {
        GameObject root = new GameObject("MenuImageRoot", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        RectTransform rr = root.GetComponent<RectTransform>();
        rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one;
        rr.offsetMin = Vector2.zero; rr.offsetMax = Vector2.zero;

        GameObject b = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        b.transform.SetParent(root.transform, false);
        bgRt = b.GetComponent<RectTransform>();
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
        bgRt.pivot = new Vector2(0.5f, 0.5f);
        Image bi = b.GetComponent<Image>();
        bi.sprite = bg;
        bi.raycastTarget = false;
        AspectRatioFitter fit = b.GetComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // заполняет экран, лишнее обрезается
        fit.aspectRatio = bg.rect.width / bg.rect.height;

        // свечение под кнопкой «ИГРАТЬ»
        GameObject g = new GameObject("PlayGlow", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(bgRt, false);
        RectTransform gr = g.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(ZonePlay[0] - 0.05f, ZonePlay[2] - 0.07f);
        gr.anchorMax = new Vector2(ZonePlay[1] + 0.05f, ZonePlay[3] + 0.07f);
        gr.offsetMin = Vector2.zero; gr.offsetMax = Vector2.zero;
        playGlow = g.GetComponent<Image>();
        playGlow.sprite = glow;
        playGlow.color = new Color(1f, 0.85f, 0.4f, 0f);
        playGlow.raycastTarget = false;

        // искорки
        for (int i = 0; i < Sparks; i++)
        {
            GameObject s = new GameObject("Spark", typeof(RectTransform), typeof(Image));
            s.transform.SetParent(bgRt, false);
            RectTransform r = s.GetComponent<RectTransform>();
            float size = Random.Range(14f, 42f);
            r.sizeDelta = new Vector2(size, size);
            Image im = s.GetComponent<Image>();
            im.sprite = star;
            im.color = Random.value < 0.6f ? new Color(1f, 0.9f, 0.5f, 0f) : new Color(1f, 1f, 1f, 0f);
            im.raycastTarget = false;
            spark[i] = r;
            sparkImg[i] = im;
            sx[i] = Random.Range(0.02f, 0.98f);
            sy[i] = Random.Range(0f, 1f);
            sv[i] = Random.Range(0.015f, 0.05f);
            sp[i] = Random.Range(0f, 6.28f);
        }

        // невидимые зоны нажатия поверх кнопок картинки
        MakeZone(bgRt, "Zone_Play", ZonePlay, () => SceneFader3.Load("Level1"));
        MakeZone(bgRt, "Zone_Level1", ZoneLevel1, () => SceneFader3.Load("Level1"));
        MakeZone(bgRt, "Zone_Level2", ZoneLevel2, () => SceneFader3.Load("Level2"));
        MakeZone(bgRt, "Zone_Final", ZoneFinal, () => SceneFader3.Load("World"));
    }

    void MakeZone(Transform parent, string name, float[] z, UnityAction onClick)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(MenuZone3));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(z[0], z[2]);
        r.anchorMax = new Vector2(z[1], z[3]);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        Image im = g.GetComponent<Image>();
        im.sprite = circle;
        im.type = Image.Type.Sliced;
        im.color = new Color(1f, 1f, 1f, 0f);
        MenuZone3 mz = g.GetComponent<MenuZone3>();
        mz.img = im;
        mz.onClick = onClick;
    }

    // ================= запасной режим: меню без картинки =================

    void BuildProceduralMenu(Transform c)
    {
        for (int i = 0; i < Count; i++)
        {
            GameObject b = new GameObject("Bubble", typeof(RectTransform), typeof(Image));
            b.transform.SetParent(c, false);
            RectTransform r = b.GetComponent<RectTransform>();
            float size = Random.Range(60f, 260f);
            r.sizeDelta = new Vector2(size, size);
            baseX[i] = Random.Range(-1000f, 1000f);
            r.anchoredPosition = new Vector2(baseX[i], Random.Range(-600f, 600f));
            Image im = b.GetComponent<Image>();
            im.sprite = circle;
            im.color = new Color(1f, 1f, 1f, Random.Range(0.04f, 0.12f));
            im.raycastTarget = false;
            bub[i] = r;
            speed[i] = Random.Range(25f, 80f);
            phase[i] = Random.Range(0f, 6.28f);
        }

        titleRt = MakeText(c, "КОМНАТА\nМЕНЯЕТ ПРАВИЛА", 130, FontStyle.Bold,
                           new Vector2(0.5f, 0.70f), new Vector2(1700f, 380f), Color.white).rectTransform;
        MakeText(c, "головоломка-платформер", 48, FontStyle.Italic,
                 new Vector2(0.5f, 0.50f), new Vector2(1200f, 80f), new Color(1f, 1f, 1f, 0.7f));

        MakeButton(c, "ИГРАТЬ", new Vector2(0.5f, 0.36f), new Vector2(620f, 170f), 80,
                   new Color(1f, 1f, 1f, 0.92f), new Color(0.1f, 0.1f, 0.25f), () => SceneFader3.Load("Level1"));
        Color soft = new Color(1f, 1f, 1f, 0.22f);
        MakeButton(c, "Уровень 1", new Vector2(0.5f, 0.18f), new Vector2(400f, 110f), 44,
                   soft, Color.white, () => SceneFader3.Load("Level1"), -480f);
        MakeButton(c, "Уровень 2", new Vector2(0.5f, 0.18f), new Vector2(400f, 110f), 44,
                   soft, Color.white, () => SceneFader3.Load("Level2"), 0f);
        MakeButton(c, "Финал", new Vector2(0.5f, 0.18f), new Vector2(400f, 110f), 44,
                   soft, Color.white, () => SceneFader3.Load("World"), 480f);
        MakeText(c, "Касайся рычагов: комната меняет правила", 36, FontStyle.Normal,
                 new Vector2(0.5f, 0.06f), new Vector2(1400f, 60f), new Color(1f, 1f, 1f, 0.6f));
    }

    // ================= анимация =================

    void Update()
    {
        if (imageMode) AnimateImage();
        else AnimateProcedural();
    }

    void AnimateImage()
    {
        float t = Time.time;

        // картинка медленно «дышит» и чуть покачивается
        if (bgRt != null)
        {
            float k = 1f + 0.015f + Mathf.Sin(t * 0.5f) * 0.015f;
            bgRt.localScale = new Vector3(k, k, 1f);
            bgRt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.3f) * 8f, Mathf.Cos(t * 0.25f) * 5f);
        }

        // свечение «ИГРАТЬ» пульсирует
        if (playGlow != null)
        {
            float a = 0.05f + (Mathf.Sin(t * 2.2f) * 0.5f + 0.5f) * 0.30f;
            playGlow.color = new Color(1f, 0.85f, 0.4f, a);
        }

        // искорки плывут вверх и мерцают
        for (int i = 0; i < Sparks; i++)
        {
            sy[i] += sv[i] * Time.deltaTime;
            if (sy[i] > 1.05f)
            {
                sy[i] = -0.05f;
                sx[i] = Random.Range(0.02f, 0.98f);
            }
            float x = sx[i] + Mathf.Sin(t * 0.7f + sp[i]) * 0.008f;
            spark[i].anchorMin = spark[i].anchorMax = new Vector2(x, sy[i]);
            spark[i].anchoredPosition = Vector2.zero;

            float tw = Mathf.Abs(Mathf.Sin(t * (1.2f + sv[i] * 20f) + sp[i]));
            Color col = sparkImg[i].color;
            col.a = 0.15f + tw * 0.75f;
            sparkImg[i].color = col;
        }
    }

    void AnimateProcedural()
    {
        float s = Time.time / 4f;
        int a = Mathf.FloorToInt(s) % themes.Length;
        int b = (a + 1) % themes.Length;
        if (cam != null) cam.backgroundColor = Color.Lerp(themes[a], themes[b], Mathf.SmoothStep(0f, 1f, s - Mathf.Floor(s)));

        if (titleRt != null)
        {
            float k = 1f + Mathf.Sin(Time.time * 1.6f) * 0.03f;
            titleRt.localScale = new Vector3(k, k, 1f);
        }

        for (int i = 0; i < Count; i++)
        {
            Vector2 p = bub[i].anchoredPosition;
            p.y += speed[i] * Time.deltaTime;
            p.x = baseX[i] + Mathf.Sin(Time.time * 0.5f + phase[i]) * 60f;
            if (p.y > 700f)
            {
                p.y = -700f;
                baseX[i] = Random.Range(-1000f, 1000f);
            }
            bub[i].anchoredPosition = p;
        }
    }

    // ================= помощники =================

    Text MakeText(Transform parent, string text, int size, FontStyle style, Vector2 anchor, Vector2 box, Color color)
    {
        GameObject g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = box;
        Text t = g.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    void MakeButton(Transform parent, string label, Vector2 anchor, Vector2 size, int fontSize,
                    Color bg, Color fg, UnityAction onClick, float xOffset = 0f)
    {
        GameObject g = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = size;
        r.anchoredPosition = new Vector2(xOffset, 0f);
        Image im = g.GetComponent<Image>();
        im.sprite = circle;
        im.type = Image.Type.Sliced;
        im.color = bg;
        g.GetComponent<Button>().onClick.AddListener(onClick);

        Text t = MakeText(g.transform, label, fontSize, FontStyle.Bold, new Vector2(0.5f, 0.5f), size, fg);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = Vector2.zero;
        t.rectTransform.offsetMax = Vector2.zero;
    }

    Sprite MakeCircle()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float rad = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rad, rad));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((rad - d) / 1.5f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // четырёхлучевая звёздочка
    Sprite MakeStar()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs(x + 0.5f - c) / c;
                float v = Mathf.Abs(y + 0.5f - c) / c;
                float a = Mathf.Clamp01((1f - (Mathf.Pow(u, 0.6667f) + Mathf.Pow(v, 0.6667f))) * 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // мягкое круглое свечение
    Sprite MakeGlow()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

// невидимая зона нажатия над кнопкой на картинке
public class MenuZone3 : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
                                        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public Image img;
    public UnityAction onClick;
    private bool hover = false;
    private bool down = false;

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }
    public void OnPointerClick(PointerEventData e) { if (onClick != null) onClick(); }

    void Update()
    {
        if (img == null) return;
        float target = down ? 0.22f : (hover ? 0.10f : 0f);
        Color c = img.color;
        c.a = Mathf.Lerp(c.a, target, 12f * Time.unscaledDeltaTime);
        img.color = c;
    }
}