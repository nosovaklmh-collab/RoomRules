using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class LookFX3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ (меняй числа, если слишком ярко или тускло) ----------
    const bool  UseBloom      = true;    // свечение (на слабых телефонах можно выключить)
    const float BloomIntensity = 0.7f;   // сила свечения
    const float BloomThreshold = 0.9f;   // чем меньше, тем больше предметов светится
    const float VignetteAmount = 0.28f;  // затемнение по краям
    const float Saturation     = 12f;    // насыщенность цветов
    const float Contrast       = 8f;     // контраст
    const int   SparkCount     = 40;     // сколько искорок в воздухе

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
        if (s.name != "Level1" && s.name != "Level2" && s.name != "World") return;
        if (Object.FindFirstObjectByType<LookFX3>() != null) return;
        new GameObject("LookFX3").AddComponent<LookFX3>();
    }

    // ---------- внутренности ----------
    class Halo
    {
        public SpriteRenderer sr;
        public Color color;
        public float phase;
        public float baseScale;
    }

    Camera cam;
    Sprite starSprite;
    Sprite glowSprite;
    SpriteRenderer[] spark;
    Vector2[] pos;
    float[] speed;
    float[] phase;
    float[] size;
    Color[] tint;
    System.Collections.Generic.List<Halo> halos = new System.Collections.Generic.List<Halo>();
    bool placed = false;

    void Start()
    {
        starSprite = MakeStar();
        glowSprite = MakeGlow();
        cam = Camera.main;
        SetupPostProcessing();
        BuildHalos();
        BuildSparks();
    }

    void SetupPostProcessing()
    {
        if (cam != null)
        {
            UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true;
        }

        GameObject go = new GameObject("LookFX3_Volume");
        go.transform.SetParent(transform, false);
        Volume vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;

        VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();

        if (UseBloom)
        {
            Bloom bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(BloomThreshold);
            bloom.intensity.Override(BloomIntensity);
            bloom.scatter.Override(0.6f);
        }

        Vignette vig = p.Add<Vignette>(true);
        vig.intensity.Override(VignetteAmount);
        vig.smoothness.Override(0.5f);

        ColorAdjustments ca = p.Add<ColorAdjustments>(true);
        ca.saturation.Override(Saturation);
        ca.contrast.Override(Contrast);

        vol.sharedProfile = p;
    }

    // мягкое пульсирующее свечение за дверью и рычагом
    void BuildHalos()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            string n = t.name.ToLower();
            if (n.Contains("platform")) continue;

            Color c;
            if (n.Contains("door")) c = new Color(0.45f, 0.9f, 1f, 1f);
            else if (n.Contains("lever")) c = new Color(1f, 0.85f, 0.4f, 1f);
            else continue;

            Renderer r = t.GetComponentInChildren<Renderer>();
            if (r == null) continue;

            Bounds b = r.bounds;
            GameObject g = new GameObject("Halo_" + t.name);
            g.transform.SetParent(transform, false);
            g.transform.position = new Vector3(b.center.x, b.center.y, 0f);

            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite;
            sr.color = new Color(c.r, c.g, c.b, 0.35f);
            sr.sortingOrder = r is SpriteRenderer ? ((SpriteRenderer)r).sortingOrder - 1 : 0;

            float world = Mathf.Max(b.size.x, b.size.y) * 2.4f;
            float baseScale = world / 1.28f;      // спрайт свечения 128px = 1.28 ед.
            g.transform.localScale = new Vector3(baseScale, baseScale, 1f);

            Halo h = new Halo();
            h.sr = sr; h.color = c; h.phase = Random.Range(0f, 6.28f); h.baseScale = baseScale;
            halos.Add(h);
        }
    }

    void BuildSparks()
    {
        spark = new SpriteRenderer[SparkCount];
        pos = new Vector2[SparkCount];
        speed = new float[SparkCount];
        phase = new float[SparkCount];
        size = new float[SparkCount];
        tint = new Color[SparkCount];

        for (int i = 0; i < SparkCount; i++)
        {
            GameObject g = new GameObject("Spark");
            g.transform.SetParent(transform, false);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = starSprite;
            sr.sortingOrder = 20;
            spark[i] = sr;

            float r = Random.value;
            tint[i] = r < 0.55f ? new Color(1f, 0.9f, 0.5f) : (r < 0.8f ? Color.white : new Color(0.6f, 0.9f, 1f));
            speed[i] = Random.Range(0.1f, 0.35f);
            phase[i] = Random.Range(0f, 6.28f);
            size[i] = Random.Range(0.12f, 0.32f);
            g.transform.localScale = Vector3.one * (size[i] / 0.64f);
        }
    }

    void LateUpdate()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }

        float halfH = cam.orthographic ? cam.orthographicSize : 5f;
        float halfW = halfH * cam.aspect;
        float m = 1f;
        Vector3 cp = cam.transform.position;
        float t = Time.time;

        // первое размещение: раскидать искорки по экрану
        if (!placed)
        {
            for (int i = 0; i < SparkCount; i++)
                pos[i] = new Vector2(cp.x + Random.Range(-halfW, halfW), cp.y + Random.Range(-halfH, halfH));
            placed = true;
        }

        for (int i = 0; i < SparkCount; i++)
        {
            pos[i].y += speed[i] * Time.deltaTime;

            // дошли до края — переносим на другую сторону экрана
            float w = (halfW + m) * 2f;
            float h = (halfH + m) * 2f;
            while (pos[i].x < cp.x - halfW - m) pos[i].x += w;
            while (pos[i].x > cp.x + halfW + m) pos[i].x -= w;
            while (pos[i].y < cp.y - halfH - m) pos[i].y += h;
            while (pos[i].y > cp.y + halfH + m) pos[i].y -= h;

            float sway = Mathf.Sin(t * 0.8f + phase[i]) * 0.25f;
            spark[i].transform.position = new Vector3(pos[i].x + sway, pos[i].y, 0f);

            float tw = Mathf.Abs(Mathf.Sin(t * (1f + speed[i] * 3f) + phase[i]));
            Color c = tint[i];
            c.a = 0.15f + tw * 0.6f;
            spark[i].color = c;
        }

        // свечение у двери и рычага дышит
        foreach (Halo h in halos)
        {
            if (h.sr == null) continue;
            float k = Mathf.Sin(t * 2f + h.phase) * 0.5f + 0.5f;
            Color c = h.color;
            c.a = 0.18f + k * 0.30f;
            h.sr.color = c;
            float s = h.baseScale * (1f + k * 0.08f);
            h.sr.transform.localScale = new Vector3(s, s, 1f);
        }
    }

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