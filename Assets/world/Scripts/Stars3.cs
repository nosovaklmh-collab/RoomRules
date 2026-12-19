using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Stars3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ ----------
    const float CollectRadius = 0.65f;     // с какого расстояния звезда собирается
    const float StarHeight = 0.8f;         // размер звезды в игре

    static readonly float[] GroundX = { -3.5f, 11.5f, 21f, 28f, 38.5f };
    static readonly Vector2[] AirPoints = { new Vector2(55f, 0.9f), new Vector2(62f, 0.9f), new Vector2(68f, 0.9f) };

    static readonly Vector2 CTR = new Vector2(0.5f, 0.5f);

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
        if (s.name != "World") return;
        if (Object.FindFirstObjectByType<Stars3>() != null) return;
        new GameObject("Stars3").AddComponent<Stars3>();
    }

    class Star
    {
        public SpriteRenderer sr;
        public Vector3 basePos;
        public float phase;
        public bool taken;
        public float popT;
    }

    List<Star> stars = new List<Star>();
    Font font;

    // картинки
    Sprite starSp, heartSp, heartEmptySp, brokenSp, halfL, halfR;
    Sprite pillSp, panelSp, ribbonSp, rowSp, greenSp, orangeSp, raySp;
    bool artHearts = false;

    // интерфейс
    Canvas hudCanvas, fxCanvas;
    Text counterText;
    Image[] hudHearts;

    // звук
    AudioSource audioSrc;
    AudioClip chime, fanfare, crack, click;
    AudioClip[] dings = new AudioClip[3];

    // игра
    PlayerLives3 lives;
    int prevLives = 3;
    Transform player;
    Collider2D playerCol;
    Rigidbody2D playerRb;
    Vector2 lastPos;
    bool havePos = false;

    int collected = 0;
    int returns = 0;
    float elapsed = 0f;
    bool finished = false;

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        BuildSprites();

        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;
        chime = MakeChime(880f, 1318.5f);
        dings[0] = MakeChime(660f, 990f);
        dings[1] = MakeChime(784f, 1175f);
        dings[2] = MakeChime(988f, 1480f);
        fanfare = MakeFanfare();
        crack = MakeCrack();

        PlaceStars();

        fxCanvas = MakeCanvas("HeartFxCanvas3", 150);

        lives = Object.FindFirstObjectByType<PlayerLives3>();
        prevLives = lives != null ? lives.maxLives : 3;

        // старая надпись «Жизни: N» больше не нужна
        HeartsUI3 old = Object.FindFirstObjectByType<HeartsUI3>();
        if (old != null && old.label != null) old.label.gameObject.SetActive(false);

        BuildHud();

        if (lives != null) lives.OnLivesChanged += OnLives;
    }

    void OnDestroy()
    {
        if (lives != null) lives.OnLivesChanged -= OnLives;
    }

    // ======================= РИСУЕМ КАРТИНКИ КОДОМ =======================

    void BuildSprites()
    {
        // звезда
        Texture2D st = Resources.Load<Texture2D>("Art/star");
        if (st != null) starSp = Sprite.Create(st, new Rect(0, 0, st.width, st.height), CTR, st.height / StarHeight);
        else starSp = MakeDisc(StarHeight);

        // сердца: свои картинки, если есть обе, иначе рисуем сами
        Texture2D hf = Resources.Load<Texture2D>("Art/heart_full");
        Texture2D hb = Resources.Load<Texture2D>("Art/heart_broken");
        if (hf != null && hb != null)
        {
            artHearts = true;
            heartSp = Sprite.Create(hf, new Rect(0, 0, hf.width, hf.height), CTR, 100f);
            heartEmptySp = heartSp;
            brokenSp = Sprite.Create(hb, new Rect(0, 0, hb.width, hb.height), CTR, 100f);
        }
        else
        {
            int S = 256;
            bool[] mask;
            Color[] full = HeartPixels(S, new Color(1f, 0.45f, 0.5f), new Color(0.85f, 0.08f, 0.2f), true, out mask);
            bool[] mask2;
            Color[] empty = HeartPixels(S, new Color(0.38f, 0.34f, 0.46f), new Color(0.22f, 0.19f, 0.3f), false, out mask2);
            heartSp = PixelsToSprite(full, S);
            heartEmptySp = PixelsToSprite(empty, S);

            // половинки с зубчатой трещиной
            Color[] l = new Color[S * S];
            Color[] r = new Color[S * S];
            for (int j = 0; j < S; j++)
            {
                float wave = Mathf.Abs(((j / (float)S) * 6f) % 2f - 1f) - 0.5f;   // треугольная волна
                float xb = S * 0.5f + wave * 0.12f * S;
                for (int i = 0; i < S; i++)
                {
                    Color c = full[j * S + i];
                    if (i < xb) l[j * S + i] = c; else r[j * S + i] = c;
                }
            }
            halfL = PixelsToSprite(l, S);
            halfR = PixelsToSprite(r, S);
        }

        pillSp = MakeRound(256, 96, 40, new Color(0.16f, 0.08f, 0.28f, 0.88f), new Color(0.08f, 0.04f, 0.16f, 0.88f),
                           new Color(1f, 0.8f, 0.35f, 1f), 4, 0.08f);
        panelSp = MakeRound(512, 512, 80, new Color(0.36f, 0.2f, 0.58f), new Color(0.16f, 0.08f, 0.32f),
                            new Color(1f, 0.8f, 0.3f), 9, 0.10f);
        ribbonSp = MakeRound(256, 128, 50, new Color(1f, 0.68f, 0.22f), new Color(0.95f, 0.38f, 0.12f),
                             new Color(1f, 0.94f, 0.65f), 6, 0.25f);
        rowSp = MakeRound(128, 64, 28, new Color(1f, 1f, 1f, 0.17f), new Color(1f, 1f, 1f, 0.08f),
                          new Color(1f, 1f, 1f, 0f), 0, 0f);
        greenSp = MakeRound(256, 112, 44, new Color(0.6f, 0.95f, 0.35f), new Color(0.2f, 0.65f, 0.15f),
                            new Color(0.95f, 1f, 0.8f), 5, 0.30f);
        orangeSp = MakeRound(256, 112, 44, new Color(1f, 0.74f, 0.28f), new Color(0.9f, 0.4f, 0.1f),
                             new Color(1f, 0.95f, 0.75f), 5, 0.30f);
        raySp = MakeRays();
    }

    Sprite PixelsToSprite(Color[] px, int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), CTR, 100f);
    }

    Color[] HeartPixels(int S, Color top, Color bottom, bool gloss, out bool[] insideOut)
    {
        bool[] inside = new bool[S * S];
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                float x = ((i + 0.5f) / S - 0.5f) * 2.5f;
                float y = ((j + 0.5f) / S - 0.5f) * 2.5f + 0.1f;
                float a = x * x + y * y - 1f;
                inside[j * S + i] = (a * a * a - x * x * y * y * y) <= 0f;
            }

        Color[] px = new Color[S * S];
        Color outline = new Color(0.3f, 0.04f, 0.1f, 1f);
        if (!gloss) outline = new Color(0.12f, 0.1f, 0.18f, 1f);

        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                if (!inside[j * S + i]) { px[j * S + i] = new Color(0, 0, 0, 0); continue; }

                bool edge = false;
                for (int dy = -4; dy <= 4 && !edge; dy += 2)
                    for (int dx = -4; dx <= 4; dx += 2)
                    {
                        int ni = i + dx, nj = j + dy;
                        if (ni < 0 || nj < 0 || ni >= S || nj >= S || !inside[nj * S + ni]) { edge = true; break; }
                    }

                Color c = Color.Lerp(bottom, top, j / (float)S);
                if (edge) c = outline;
                else if (gloss)
                {
                    float gx = (i - 0.33f * S) / (0.13f * S);
                    float gy = (j - 0.70f * S) / (0.07f * S);
                    float d = gx * gx + gy * gy;
                    if (d < 1f) c = Color.Lerp(c, Color.white, 0.65f * (1f - d));
                }
                px[j * S + i] = c;
            }
        insideOut = inside;
        return px;
    }

    // скруглённый прямоугольник с рамкой и бликом (растягивается как 9-slice)
    Sprite MakeRound(int w, int h, int r, Color top, Color bottom, Color border, int bw, float gloss)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        float hw = w / 2f, hh = h / 2f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - hw) - (hw - r);
                float qy = Mathf.Abs(y + 0.5f - hh) - (hh - r);
                float mx = Mathf.Max(qx, 0f), my = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(mx * mx + my * my) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - d);
                if (a <= 0f) { px[y * w + x] = new Color(0, 0, 0, 0); continue; }

                float t = y / (float)(h - 1);
                Color c = Color.Lerp(bottom, top, t);
                if (gloss > 0f && t > 0.5f && d < -bw)
                    c = Color.Lerp(c, Color.white, gloss * (t - 0.5f) * 2f);
                if (bw > 0 && d > -bw)
                    c = Color.Lerp(c, border, Mathf.Clamp01(d + bw + 0.5f));
                c.a *= a;
                px[y * w + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), CTR, 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    Sprite MakeRays()
    {
        int S = 512;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        Color[] px = new Color[S * S];
        float c = S / 2f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f - c) / c, dy = (y + 0.5f - c) / c;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist > 1f) { px[y * S + x] = new Color(1, 1, 1, 0); continue; }
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * 6f)), 6f);
                float a = ray * Mathf.Pow(1f - dist, 1.2f);
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), CTR, 100f);
    }

    Sprite MakeDisc(float worldSize)
    {
        int S = 64;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                tex.SetPixel(x, y, new Color(1f, 0.85f, 0.3f, Mathf.Clamp01((1f - d) * 6f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), CTR, S / worldSize);
    }

    // ======================= РАССТАНОВКА ЗВЁЗД =======================

    void PlaceStars()
    {
        foreach (float x in GroundX)
        {
            float gy;
            if (GroundY(x, out gy)) AddStar(new Vector3(x, gy + 0.85f, 0.2f));
        }
        foreach (Vector2 p in AirPoints) AddStar(new Vector3(p.x, p.y, 0.2f));
    }

    bool GroundY(float x, out float y)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, 12f), Vector2.down, 30f);
        foreach (RaycastHit2D h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.GetComponentInParent<Enemy3>() != null) continue;
            if (h.collider.CompareTag("Physical")) continue;
            if (h.collider.name.ToLower().Contains("player")) continue;
            y = h.point.y;
            return true;
        }
        y = 0f;
        return false;
    }

    void AddStar(Vector3 pos)
    {
        GameObject g = new GameObject("Star");
        g.transform.SetParent(transform, false);
        g.transform.position = pos;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = starSp;
        sr.sortingOrder = 5;

        Star s = new Star();
        s.sr = sr;
        s.basePos = pos;
        s.phase = Random.Range(0f, 6.28f);
        stars.Add(s);
    }

    // ======================= ПОМОЩНИКИ ДЛЯ ИНТЕРФЕЙСА =======================

    Canvas MakeCanvas(string name, int order)
    {
        GameObject c = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        c.transform.SetParent(transform, false);
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = order;
        CanvasScaler cs = c.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        return cv;
    }

    Image Img(Transform parent, Sprite sp, Color col, Vector2 anchor, Vector2 pos, Vector2 size,
              bool sliced = false, bool raycast = false)
    {
        GameObject g = new GameObject("Img", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        Image im = g.GetComponent<Image>();
        im.sprite = sp;
        im.color = col;
        im.raycastTarget = raycast;
        if (sliced) im.type = Image.Type.Sliced;
        return im;
    }

    Text Txt(Transform parent, string s, int size, Color col, TextAnchor al,
             Vector2 anchor, Vector2 pos, Vector2 box, bool outline)
    {
        GameObject g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        g.transform.SetParent(parent, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = box;
        Text t = g.GetComponent<Text>();
        t.font = font;
        t.text = s;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = al;
        t.color = col;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        if (outline)
        {
            UnityEngine.UI.Outline o = g.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = new Color(0.15f, 0.04f, 0.2f, 0.9f);
            o.effectDistance = new Vector2(3f, -3f);
        }
        else g.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static float EaseOutBack(float k)
    {
        float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }

    IEnumerator Tween(float dur, System.Action<float> apply)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            apply(Mathf.Clamp01(t / dur));
            yield return null;
        }
        apply(1f);
    }

    // ======================= ПАНЕЛЬ СВЕРХУ: СЕРДЦА И ЗВЁЗДЫ =======================

       void BuildHud()
    {
        hudCanvas = MakeCanvas("StarsCanvas3", 95);

        GameObject pill = new GameObject("Pill", typeof(RectTransform), typeof(Image));
        pill.transform.SetParent(hudCanvas.transform, false);
        RectTransform pr = pill.GetComponent<RectTransform>();
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(1f, 1f);
        pr.anchoredPosition = new Vector2(-165f, -24f);   // чем больше минус по x, тем левее
        pr.sizeDelta = new Vector2(580f, 110f);
        Image pi = pill.GetComponent<Image>();
        pi.sprite = pillSp;
        pi.type = Image.Type.Sliced;
        pi.raycastTarget = false;

        Vector2 L = new Vector2(0f, 0.5f);
        int max = lives != null ? lives.maxLives : 3;
        hudHearts = new Image[max];
        for (int i = 0; i < max; i++)
            hudHearts[i] = Img(pill.transform, heartSp, Color.white, L, new Vector2(58f + i * 78f, 0f), new Vector2(66f, 66f));

        float sx = 58f + max * 78f + 24f;
        Img(pill.transform, starSp, Color.white, L, new Vector2(sx, 0f), new Vector2(70f, 70f));
        counterText = Txt(pill.transform, "0 / " + stars.Count, 56, Color.white, TextAnchor.MiddleLeft,
                          L, new Vector2(sx + 125f, 0f), new Vector2(190f, 90f), true);
    }

    void SetHeart(int i, bool full)
    {
        if (hudHearts == null || i < 0 || i >= hudHearts.Length) return;
        hudHearts[i].sprite = full ? heartSp : heartEmptySp;
        hudHearts[i].color = (artHearts && !full) ? new Color(0.25f, 0.25f, 0.32f, 0.9f) : Color.white;
    }

    void SetHearts(int count)
    {
        if (hudHearts == null) return;
        for (int i = 0; i < hudHearts.Length; i++) SetHeart(i, i < count);
    }

    void OnLives(int l)
    {
        if (hudHearts == null) { prevLives = l; return; }
        if (l < prevLives) StartCoroutine(LoseHeartFx(l));
        else SetHearts(l);
        prevLives = l;
    }

    // большое сердце раскалывается и улетает на своё место в панели
    IEnumerator LoseHeartFx(int newLives)
    {
        int idx = Mathf.Clamp(newLives, 0, hudHearts.Length - 1);

        GameObject root = new GameObject("BigHeart", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(fxCanvas.transform, false);
        RectTransform rr = root.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = CTR;
        rr.sizeDelta = new Vector2(480f, 480f);
        rr.anchoredPosition = new Vector2(0f, 40f);
        CanvasGroup cg = root.GetComponent<CanvasGroup>();

        Image full = Img(root.transform, heartSp, Color.white, CTR, Vector2.zero, new Vector2(480f, 480f));
        Image left = Img(root.transform, artHearts ? brokenSp : halfL, Color.white, CTR, Vector2.zero, new Vector2(480f, 480f));
        Image right = Img(root.transform, artHearts ? brokenSp : halfR, Color.white, CTR, Vector2.zero, new Vector2(480f, 480f));
        if (artHearts) right.gameObject.SetActive(false);
        left.gameObject.SetActive(false);
        right.gameObject.SetActive(false);

        // 1. сердце вырастает
        rr.localScale = Vector3.one * 0.2f;
        yield return Tween(0.3f, k => { rr.localScale = Vector3.one * (0.2f + 0.8f * EaseOutBack(k)); });

        // 2. раскалывается
        full.gameObject.SetActive(false);
        left.gameObject.SetActive(true);
        if (!artHearts) right.gameObject.SetActive(true);
        audioSrc.PlayOneShot(crack, 0.9f);
        Vector2 basePos = rr.anchoredPosition;
        yield return Tween(0.55f, k =>
        {
            float open = 1f - Mathf.Pow(1f - k, 2f);
            if (!artHearts)
            {
                left.rectTransform.anchoredPosition = new Vector2(-55f * open, -10f * open);
                right.rectTransform.anchoredPosition = new Vector2(55f * open, -10f * open);
                left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 9f * open);
                right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -9f * open);
            }
            float shake = (1f - k) * 14f;
            rr.anchoredPosition = basePos + new Vector2(Random.Range(-shake, shake), Random.Range(-shake, shake));
        });

        // 3. улетает в панель
        Vector3 start = rr.position;
        Vector3 end = hudHearts[idx].rectTransform.position;
        float endScale = 72f / 480f;
        yield return Tween(0.4f, k =>
        {
            float e = k * k;
            rr.position = Vector3.Lerp(start, end, e);
            rr.localScale = Vector3.one * Mathf.Lerp(1f, endScale, e);
            cg.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
        });

        SetHeart(idx, false);
        Destroy(root);

        // маленький «толчок» пустого сердца
        RectTransform hr = hudHearts[idx].rectTransform;
        yield return Tween(0.25f, k => { hr.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(k * Mathf.PI)); });
        hr.localScale = Vector3.one;
    }

    // ======================= ИГРА =======================

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null)
            {
                player = p.transform;
                playerCol = p.GetComponentInChildren<Collider2D>();
                playerRb = p.GetComponent<Rigidbody2D>();
                havePos = false;
            }
        }

        if (!finished)
        {
            if (Time.timeScale > 0f) elapsed += Time.deltaTime;

            // возврат на чекпойнт = резкий скачок позиции
            if (playerRb != null)
            {
                if (havePos && (playerRb.position - lastPos).magnitude > 3f) returns++;
                lastPos = playerRb.position;
                havePos = true;
            }

            Collect();

            // финиш: выходная дверь ставит игру на паузу
            if (Time.timeScale == 0f && elapsed > 3f) Finish();
        }

        AnimateStars();
    }

    void Collect()
    {
        if (player == null) return;
        Vector2 pp = playerCol != null ? (Vector2)playerCol.bounds.center : (Vector2)player.position + Vector2.up * 0.2f;

        foreach (Star s in stars)
        {
            if (s.taken) continue;
            if (Vector2.Distance(pp, s.sr.transform.position) < CollectRadius)
            {
                s.taken = true;
                s.popT = 0f;
                collected++;
                if (counterText != null) counterText.text = collected + " / " + stars.Count;
                audioSrc.PlayOneShot(chime, 0.7f);
            }
        }
    }

    void AnimateStars()
    {
        foreach (Star s in stars)
        {
            if (s.sr == null) continue;
            if (!s.taken)
            {
                float k = Time.time * 2f + s.phase;
                s.sr.transform.position = s.basePos + new Vector3(0f, Mathf.Sin(k) * 0.1f, 0f);
                float sc = 1f + Mathf.Sin(k * 1.3f) * 0.05f;
                s.sr.transform.localScale = new Vector3(sc, sc, 1f);
            }
            else if (s.sr.enabled)
            {
                s.popT += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(s.popT / 0.3f);
                float sc = 1f + p * 1.2f;
                s.sr.transform.localScale = new Vector3(sc, sc, 1f);
                s.sr.color = new Color(1f, 1f, 1f, 1f - p);
                if (p >= 1f) s.sr.enabled = false;
            }
        }
    }

    // ======================= ФИНАЛЬНЫЙ ЭКРАН =======================

    string Fmt(float sec)
    {
        int m = Mathf.FloorToInt(sec / 60f);
        int s = Mathf.FloorToInt(sec % 60f);
        return m.ToString("00") + ":" + s.ToString("00");
    }

    void Finish()
    {
        finished = true;

        // старую панель «Уровень пройден» прячем и отключаем «клик в любом месте»
        WorldExit3 we = Object.FindFirstObjectByType<WorldExit3>();
        if (we != null)
        {
            if (we.finishPanel != null) we.finishPanel.SetActive(false);
            we.enabled = false;
        }
        if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        StartCoroutine(ResultsRoutine());
    }

    IEnumerator ResultsRoutine()
    {
        int earned = 1;
        if (stars.Count > 0 && collected * 2 >= stars.Count) earned = 2;
        if (stars.Count > 0 && collected == stars.Count) earned = 3;

        string key = "bestTime_World";
        float best = PlayerPrefs.GetFloat(key, 0f);
        bool newRecord = best <= 0f || elapsed < best;
        if (newRecord) { PlayerPrefs.SetFloat(key, elapsed); PlayerPrefs.Save(); best = elapsed; }

        Canvas cv = MakeCanvas("ResultsCanvas3", 200);
        cv.gameObject.AddComponent<GraphicRaycaster>();
        Transform root = cv.transform;

        Color gold = new Color(1f, 0.88f, 0.45f);

        // затемнение
        Image dim = Img(root, null, new Color(0.05f, 0.02f, 0.1f, 0f), CTR, Vector2.zero, new Vector2(4000f, 3000f));

        // лучи света
        Image rays = Img(root, raySp, new Color(1f, 0.9f, 0.5f, 0f), CTR, new Vector2(0f, 180f), new Vector2(1500f, 1500f));

        // панель
        Image panel = Img(root, panelSp, Color.white, CTR, new Vector2(0f, -50f), new Vector2(1000f, 820f), true);
        panel.transform.localScale = Vector3.zero;

        // три места для звёзд
        Image[] slots = new Image[3];
        Image[] got = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            float sz = i == 1 ? 250f : 210f;
            Vector2 pos = new Vector2((i - 1) * 270f, i == 1 ? 200f : 175f);
            slots[i] = Img(panel.transform, starSp, new Color(0.2f, 0.12f, 0.3f, 0.95f), CTR, pos, new Vector2(sz, sz));
            got[i] = Img(panel.transform, starSp, Color.white, CTR, pos, new Vector2(sz, sz));
            got[i].transform.localScale = Vector3.zero;
        }

        // строки со статистикой
        string[] names = { "Время", "Звёзды", "Возвраты на чекпойнт" };
        Text[] vals = new Text[3];
        CanvasGroup[] rowCg = new CanvasGroup[3];
        for (int i = 0; i < 3; i++)
        {
            float y = -10f - i * 100f;
            Image row = Img(panel.transform, rowSp, Color.white, CTR, new Vector2(0f, y), new Vector2(720f, 84f), true);
            rowCg[i] = row.gameObject.AddComponent<CanvasGroup>();
            rowCg[i].alpha = 0f;
            Txt(row.transform, names[i], 44, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleLeft, CTR,
                new Vector2(-60f, 0f), new Vector2(560f, 80f), false);
            vals[i] = Txt(row.transform, "", 52, gold, TextAnchor.MiddleRight, CTR,
                new Vector2(0f, 0f), new Vector2(660f, 80f), false);
        }

        string rec = newRecord ? "НОВЫЙ РЕКОРД!  " + Fmt(best) : "Рекорд: " + Fmt(best);
        Text recText = Txt(panel.transform, rec, 42, newRecord ? gold : new Color(1f, 1f, 1f, 0.7f),
                           TextAnchor.MiddleCenter, CTR, new Vector2(0f, -300f), new Vector2(900f, 60f), false);
        recText.color = new Color(recText.color.r, recText.color.g, recText.color.b, 0f);

        // лента с заголовком
        Image ribbon = Img(root, ribbonSp, Color.white, CTR, new Vector2(0f, 400f), new Vector2(860f, 150f), true);
        ribbon.transform.localScale = Vector3.zero;
        Txt(ribbon.transform, "УРОВЕНЬ ПРОЙДЕН!", 66, Color.white, TextAnchor.MiddleCenter, CTR,
            Vector2.zero, new Vector2(820f, 120f), true);

        // кнопки
        Button b1 = MakeButton(root, "ЗАНОВО", greenSp, new Vector2(-230f, -440f), new Vector2(400f, 110f),
                               () => { audioSrc.PlayOneShot(MakeClickOnce(), 0.8f); SceneFader3.Load("World"); });
        Button b2 = MakeButton(root, "В МЕНЮ", orangeSp, new Vector2(230f, -440f), new Vector2(400f, 110f),
                               () => { audioSrc.PlayOneShot(MakeClickOnce(), 0.8f); SceneFader3.Load("Menu"); });
        b1.transform.localScale = Vector3.zero;
        b2.transform.localScale = Vector3.zero;

        // конфетти
        int cn = 70;
        RectTransform[] cr = new RectTransform[cn];
        float[] cvx = new float[cn], cvy = new float[cn], crot = new float[cn], cph = new float[cn];
        for (int i = 0; i < cn; i++)
        {
            Color cc = Color.HSVToRGB(Random.value, 0.7f, 1f);
            Image ci = Img(root, null, cc, CTR, new Vector2(Random.Range(-980f, 980f), Random.Range(-600f, 800f)),
                           new Vector2(Random.Range(14f, 24f), Random.Range(24f, 40f)));
            cr[i] = ci.rectTransform;
            cvy[i] = Random.Range(180f, 420f);
            crot[i] = Random.Range(-240f, 240f);
            cph[i] = Random.Range(0f, 6.28f);
            cvx[i] = Random.Range(20f, 60f);
        }

        audioSrc.PlayOneShot(fanfare, 0.8f);

        // 1. фон и панель выезжают
        yield return Tween(0.45f, k =>
        {
            dim.color = new Color(0.05f, 0.02f, 0.1f, 0.9f * k);
            rays.color = new Color(1f, 0.9f, 0.5f, 0.32f * k);
            panel.transform.localScale = Vector3.one * EaseOutBack(k);
        });

        // 2. лента падает сверху
        yield return Tween(0.35f, k =>
        {
            ribbon.transform.localScale = Vector3.one;
            ribbon.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(700f, 400f, EaseOutBack(k)));
        });

        // 3. звёзды выскакивают по очереди
        for (int i = 0; i < earned; i++)
        {
            int ii = i;
            audioSrc.PlayOneShot(dings[Mathf.Min(i, 2)], 0.9f);
            StartCoroutine(Burst(panel.transform, got[ii].rectTransform.anchoredPosition));
            yield return Tween(0.4f, k => { got[ii].transform.localScale = Vector3.one * EaseOutBack(k); });
            yield return new WaitForSecondsRealtime(0.12f);
        }

        // 4. строки появляются, числа накручиваются
        yield return Tween(1.1f, k =>
        {
            for (int i = 0; i < 3; i++) rowCg[i].alpha = Mathf.Clamp01(k * 3f - i * 0.4f);
            vals[0].text = Fmt(elapsed * k);
            vals[1].text = Mathf.RoundToInt(collected * k) + " из " + stars.Count;
            vals[2].text = Mathf.RoundToInt(returns * k).ToString();
        });
        vals[0].text = Fmt(elapsed);
        vals[1].text = collected + " из " + stars.Count;
        vals[2].text = returns.ToString();

        // 5. рекорд и кнопки
        yield return Tween(0.3f, k =>
        {
            Color c = recText.color; c.a = k; recText.color = c;
            float s = EaseOutBack(k);
            b1.transform.localScale = Vector3.one * s;
            b2.transform.localScale = Vector3.one * s;
        });

        // 6. дальше всё живёт: лучи крутятся, конфетти падает, кнопка пульсирует
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            rays.transform.Rotate(0f, 0f, -10f * dt);

            float pulse = 1f + Mathf.Sin(t * 4f) * 0.04f;
            b1.transform.localScale = Vector3.one * pulse;

            for (int i = 0; i < cn; i++)
            {
                Vector2 p = cr[i].anchoredPosition;
                p.y -= cvy[i] * dt;
                p.x += Mathf.Sin(t * 2f + cph[i]) * cvx[i] * dt;
                if (p.y < -640f) { p.y = 640f; p.x = Random.Range(-980f, 980f); }
                cr[i].anchoredPosition = p;
                cr[i].Rotate(0f, 0f, crot[i] * dt);
            }
            yield return null;
        }
    }

    Button MakeButton(Transform parent, string label, Sprite sp, Vector2 pos, Vector2 size, UnityAction onClick)
    {
        Image im = Img(parent, sp, Color.white, CTR, pos, size, true, true);
        Button b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        b.colors = cb;
        b.onClick.AddListener(onClick);
        Txt(im.transform, label, 54, Color.white, TextAnchor.MiddleCenter, CTR, Vector2.zero, size, true);
        return b;
    }

    // искры вокруг появившейся звезды
    IEnumerator Burst(Transform parent, Vector2 center)
    {
        int n = 10;
        Image[] ims = new Image[n];
        Vector2[] dirs = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = (i / (float)n) * 6.2832f + Random.Range(-0.2f, 0.2f);
            dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            ims[i] = Img(parent, starSp, new Color(1f, 0.92f, 0.55f, 1f), CTR, center, new Vector2(46f, 46f));
        }
        yield return Tween(0.7f, k =>
        {
            float e = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < n; i++)
            {
                if (ims[i] == null) continue;
                ims[i].rectTransform.anchoredPosition = center + dirs[i] * (200f * e + 20f);
                ims[i].transform.localScale = Vector3.one * (1f - 0.6f * k);
                ims[i].color = new Color(1f, 0.92f, 0.55f, 1f - k);
            }
        });
        for (int i = 0; i < n; i++) if (ims[i] != null) Destroy(ims[i].gameObject);
    }

    // ======================= ЗВУКИ =======================

    const int SR = 22050;

    AudioClip MakeChime(float f1, float f2)
    {
        int n = (int)(SR * 0.45f);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = t < 0.1f ? f1 : f2;
            float t0 = t < 0.1f ? 0f : 0.1f;
            float env = Mathf.Exp(-8f * (t - t0));
            d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.5f;
        }
        return Clip("chime", d);
    }

    AudioClip MakeFanfare()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        int n = (int)(SR * 1.2f);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float t0 = k * 0.16f;
                if (t < t0) continue;
                float env = Mathf.Exp(-4f * (t - t0));
                s += Mathf.Sin(2f * Mathf.PI * notes[k] * (t - t0)) * env * 0.3f;
            }
            d[i] = Mathf.Clamp(s, -1f, 1f);
        }
        return Clip("fanfare", d);
    }

    AudioClip MakeCrack()
    {
        int n = (int)(SR * 0.35f);
        float[] d = new float[n];
        System.Random r = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float noise = ((float)r.NextDouble() * 2f - 1f) * Mathf.Pow(1f - p, 4f) * 0.7f;
            float thud = Mathf.Sin(2f * Mathf.PI * 70f * i / SR) * Mathf.Pow(1f - p, 2f) * 0.6f;
            d[i] = Mathf.Clamp(noise + thud, -1f, 1f);
        }
        return Clip("crack", d);
    }

    AudioClip MakeClickOnce()
    {
        if (click != null) return click;
        int n = (int)(SR * 0.08f);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            d[i] = Mathf.Sin(2f * Mathf.PI * 700f * i / SR) * Mathf.Pow(1f - p, 2f) * 0.5f;
        }
        click = Clip("click", d);
        return click;
    }

    AudioClip Clip(string name, float[] data)
    {
        AudioClip c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }
}