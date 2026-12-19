using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(1000)]
public class ParallaxBG3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ ----------
    const bool HideOldBackground = true;   // выключать старый фон сцены

    // follow: 1 = слой стоит на месте относительно экрана, 0 = стоит на месте в мире
    // heightScale: размер слоя относительно высоты экрана
    // alpha: прозрачность, dark: затемнение (1 = без затемнения)
    // order: порядок отрисовки (меньше = дальше)
    const float FarFollow = 0.92f, FarHeight = 1.10f, FarAlpha = 1.00f, FarDark = 0.85f;
    const float MidFollow = 0.70f, MidHeight = 1.25f, MidAlpha = 0f, MidDark = 0.75f;
    const float NearFollow = 1.00f, NearHeight = 1.00f, NearAlpha = 1.00f, NearDark = 0.90f;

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
        if (Object.FindFirstObjectByType<ParallaxBG3>() != null) return;
        new GameObject("ParallaxBG3").AddComponent<ParallaxBG3>();
    }

    class Layer
    {
        public Sprite sprite;
        public float follow, heightScale;
        public SpriteRenderer[] tiles;
    }

    System.Collections.Generic.List<Layer> layers = new System.Collections.Generic.List<Layer>();
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.07f, 0.20f);
        }

        if (HideOldBackground) HideOld();

        AddLayer("Art/bg_far",  FarFollow,  FarHeight,  FarAlpha,  FarDark,  -300);
        AddLayer("Art/bg_mid",  MidFollow,  MidHeight,  MidAlpha,  MidDark,  -200);
        AddLayer("Art/bg_near", NearFollow, NearHeight, NearAlpha, NearDark, -100);

        if (layers.Count == 0)
            Debug.LogWarning("ParallaxBG3: не найдено ни одной картинки в Assets/Resources/Art (bg_far, bg_mid, bg_near)");
    }

    void HideOld()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Transform t in all)
        {
            if (t == null || t.IsChildOf(transform)) continue;
            string n = t.name.ToLower();
            if (n.StartsWith("bg") || n.Contains("background") || n.Contains("backdrop") || n.Contains("фон"))
            {
                Debug.Log("ParallaxBG3: скрыт старый фон -> " + t.name);
                t.gameObject.SetActive(false);
            }
        }
    }

    Sprite Load(string path)
    {
        Sprite s = Resources.Load<Sprite>(path);
        if (s != null) return s;
        Texture2D t = Resources.Load<Texture2D>(path);
        if (t != null) return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        return null;
    }

    void AddLayer(string path, float follow, float heightScale, float alpha, float dark, int order)
    {
        Sprite sp = Load(path);
        if (sp == null) { Debug.LogWarning("ParallaxBG3: нет картинки " + path); return; }

        Layer l = new Layer();
        l.sprite = sp; l.follow = follow; l.heightScale = heightScale;
        l.tiles = new SpriteRenderer[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject g = new GameObject("Layer_" + path + "_" + i);
            g.transform.SetParent(transform, false);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            sr.color = new Color(dark, dark, dark, alpha);
            l.tiles[i] = sr;
        }
        layers.Add(l);
    }

    void LateUpdate()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }

        float halfH = cam.orthographic ? cam.orthographicSize : 5f;
        float halfW = halfH * cam.aspect;
        Vector3 cp = cam.transform.position;

        foreach (Layer l in layers)
        {
            float spriteH = l.sprite.bounds.size.y;
            float spriteW = l.sprite.bounds.size.x;
            float scale = (halfH * 2f * l.heightScale) / spriteH;
            float W = spriteW * scale;

            float origin = cp.x * l.follow;
            int kStart = Mathf.FloorToInt((cp.x - halfW - origin) / W + 0.5f);

            for (int i = 0; i < 3; i++)
            {
                int k = kStart + i;
                SpriteRenderer sr = l.tiles[i];
                sr.transform.position = new Vector3(origin + k * W, cp.y, 0f);
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.flipX = (((k % 2) + 2) % 2) == 1;   // зеркалим соседние куски, чтобы не было шва
            }
        }
    }
}
