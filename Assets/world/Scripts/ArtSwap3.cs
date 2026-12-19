using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ArtSwap3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ ----------
    const float TileUnits = 3f;          // сколько единиц мира занимает одна плитка пола
    const float LedgePx = 175f;          // высота верхней кромки на картинке (пиксели)
    const float PlatformHeight = 1.1f;   // толщина парящей платформы
    const float LeverHeight = 1.3f;      // высота рычага
    const float PortalMinHeight = 2.2f;  // минимальная высота портала-двери
    const bool EnemyFacesRight = true;   // если голем смотрит не в ту сторону, поставь false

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
        if (Object.FindFirstObjectByType<ArtSwap3>() != null) return;
        new GameObject("ArtSwap3").AddComponent<ArtSwap3>();
    }

    Sprite groundSp, platformSp, boxSp, portalSp, leverSp, spikesSp, enemySp;
    List<SpriteRenderer> levers = new List<SpriteRenderer>();
    List<Transform> portals = new List<Transform>();
    List<Vector3> portalBase = new List<Vector3>();
    RoomRuleManager rm1;
    RoomRuleManager2 rm2;

    IEnumerator Start()
    {
        yield return new WaitForFixedUpdate();   // ждём, пока физика посчитает границы объектов

        rm1 = Object.FindFirstObjectByType<RoomRuleManager>();
        rm2 = Object.FindFirstObjectByType<RoomRuleManager2>();

        LoadSprites();
        SwapColliders();
        SwapDoorsAndLevers();
        SwapSpikes();
        SwapEnemies();
    }

    // ---------------- загрузка картинок ----------------

    Texture2D Tex(string n)
    {
        Texture2D t = Resources.Load<Texture2D>("Art/" + n);
        if (t == null) Debug.LogWarning("ArtSwap3: нет картинки Art/" + n);
        return t;
    }

    void LoadSprites()
    {
        Texture2D t;

        t = Tex("tile_ground");
        if (t != null)
            groundSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f),
                t.width / TileUnits, 0, SpriteMeshType.FullRect, new Vector4(0, 0, 0, LedgePx));

        t = Tex("tile_platform");
        if (t != null)
            platformSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f),
                t.height / PlatformHeight, 0, SpriteMeshType.FullRect, new Vector4(330, 0, 330, 0));

        t = Tex("box");
        if (t != null) boxSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);

        t = Tex("portal");
        if (t != null) portalSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);

        t = Tex("lever");
        if (t != null) leverSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);

        t = Tex("spikes");
        if (t != null) spikesSp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);

        t = Tex("enemy");
        if (t != null) enemySp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------------- помощники ----------------

    static float Inv(float v) { return Mathf.Abs(v) < 0.0001f ? 1f : 1f / v; }

    void HideRenderers(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.enabled = false;
    }

    bool RendBounds(Transform t, out Bounds b)
    {
        b = new Bounds(t.position, Vector3.zero);
        bool has = false;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return has;
    }

    bool AnyBounds(Transform t, out Bounds b)
    {
        if (RendBounds(t, out b)) return true;
        Collider2D c = t.GetComponentInChildren<Collider2D>();
        if (c != null) { b = c.bounds; return true; }
        return false;
    }

    SpriteRenderer Skin(string name, Sprite sp, Transform parent, Vector3 pos, int order,
                        SpriteDrawMode mode, Vector2 worldSize)
    {
        GameObject g = new GameObject(name);
        if (parent != null)
        {
            g.transform.SetParent(parent, false);
            Vector3 ls = parent.lossyScale;
            g.transform.localScale = new Vector3(Inv(ls.x), Inv(ls.y), 1f);
        }
        else g.transform.SetParent(transform, false);
        g.transform.position = pos;

        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;

        if (mode == SpriteDrawMode.Simple)
        {
            Vector2 sz = sp.bounds.size;
            Vector3 s = g.transform.localScale;
            g.transform.localScale = new Vector3(s.x * worldSize.x / sz.x, s.y * worldSize.y / sz.y, 1f);
        }
        else
        {
            sr.drawMode = mode;
            if (mode == SpriteDrawMode.Tiled) sr.tileMode = SpriteTileMode.Continuous;
            sr.size = worldSize;
        }
        return sr;
    }

    bool HasAncestorIn(Transform t, List<Transform> list)
    {
        Transform p = t.parent;
        while (p != null)
        {
            if (list.Contains(p)) return true;
            p = p.parent;
        }
        return false;
    }

    // ---------------- пол, стены, платформы, ящики ----------------

    void SwapColliders()
    {
        Collider2D[] all = Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
        HashSet<GameObject> done = new HashSet<GameObject>();

        foreach (Collider2D c in all)
        {
            if (c == null || c.isTrigger) continue;
            GameObject go = c.gameObject;
            if (done.Contains(go)) continue;

            string n = go.name.ToLower();
            if (n.Contains("player") || n.Contains("border") || n.Contains("kill")) continue;
            if (c.GetComponentInParent<Enemy3>() != null) continue;

            Bounds b = c.bounds;
            if (b.size.x < 0.05f || b.size.y < 0.05f) continue;
            if (b.size.x > 150f || b.size.y > 60f) continue;   // огромные объекты не трогаем, чтобы Unity не зависала

            // --- ящик ---
            if (go.CompareTag("Physical"))
            {
                if (boxSp == null) continue;
                Transform host = c.attachedRigidbody != null ? c.attachedRigidbody.transform : c.transform;
                HideRenderers(host.gameObject);
                Skin("Skin_Box", boxSp, host, new Vector3(b.center.x, b.center.y, host.position.z),
                     3, SpriteDrawMode.Simple, new Vector2(b.size.x, b.size.y));
                done.Add(go);
                continue;
            }

            // меняем только то, что реально нарисовано, и не двигается само
            if (c.GetComponentInChildren<Renderer>() == null) continue;
            if (n.Contains("lever") || n.StartsWith("door") || n.Contains("button") || n.Contains("zone") || n.Contains("check")) continue;
            if (c.attachedRigidbody != null && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;

            bool ceiling = n.Contains("ceiling");
            bool floating = b.size.y <= 1.5f && b.min.y > -2.5f && b.size.x <= 12f && !ceiling;

            Rigidbody2D rb = c.attachedRigidbody;
            Transform parent = (rb != null && rb.bodyType != RigidbodyType2D.Static) ? c.transform : null;

            if (floating)
            {
                if (platformSp == null) continue;
                HideRenderers(go);
                float w = Mathf.Max(b.size.x + 0.4f, 2.0f);
                Skin("Skin_Platform", platformSp, parent,
                     new Vector3(b.center.x, b.max.y - PlatformHeight / 2f + 0.08f, 0.3f),
                     1, SpriteDrawMode.Sliced, new Vector2(w, PlatformHeight));
            }
            else
            {
                if (groundSp == null) continue;
                HideRenderers(go);
                SpriteRenderer sr = Skin("Skin_Ground", groundSp, parent,
                     new Vector3(b.center.x, b.center.y, 0.3f),
                     1, SpriteDrawMode.Tiled, new Vector2(b.size.x, b.size.y));
                sr.flipY = ceiling;
            }
            done.Add(go);
        }
    }

    // ---------------- дверь-портал и рычаг ----------------

    void SwapDoorsAndLevers()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        List<Transform> doors = new List<Transform>();
        List<Transform> lvs = new List<Transform>();

        foreach (Transform t in all)
        {
            if (t == null || t.IsChildOf(transform)) continue;
            string n = t.name.ToLower();
            if (n.StartsWith("door")) doors.Add(t);
            else if (n.Contains("lever") || n.Contains("gravitybutton")) lvs.Add(t);
        }

        foreach (Transform d in doors)
        {
            if (HasAncestorIn(d, doors) || portalSp == null) continue;
            Bounds b;
            if (!AnyBounds(d, out b)) continue;

            float h = Mathf.Max(b.size.y, PortalMinHeight);
            if (h > 4f) h = 2.6f;
            float w = h * (portalSp.bounds.size.x / portalSp.bounds.size.y);

            HideRenderers(d.gameObject);
            SpriteRenderer sr = Skin("Skin_Portal", portalSp, null,
                new Vector3(b.center.x, b.min.y + h / 2f, 0.2f), 2, SpriteDrawMode.Simple, new Vector2(w, h));
            portals.Add(sr.transform);
            portalBase.Add(sr.transform.localScale);
        }

        // все части рычага (основание, ручка, кнопка) собираем в один рычаг
        List<Bounds> groupB = new List<Bounds>();
        List<List<Transform>> groups = new List<List<Transform>>();
        foreach (Transform l in lvs)
        {
            if (HasAncestorIn(l, lvs)) continue;
            Bounds b;
            if (!AnyBounds(l, out b)) continue;

            int found = -1;
            for (int i = 0; i < groupB.Count; i++)
                if (Mathf.Abs(groupB[i].center.x - b.center.x) < 2.5f &&
                    Mathf.Abs(groupB[i].center.y - b.center.y) < 3f) { found = i; break; }

            if (found < 0)
            {
                groupB.Add(b);
                groups.Add(new List<Transform> { l });
            }
            else
            {
                Bounds gb = groupB[found];
                gb.Encapsulate(b);
                groupB[found] = gb;
                groups[found].Add(l);
            }
        }

        if (leverSp == null) return;
        for (int i = 0; i < groups.Count; i++)
        {
            foreach (Transform t in groups[i]) HideRenderers(t.gameObject);
            Bounds b = groupB[i];
            float h = LeverHeight;
            float w = h * (leverSp.bounds.size.x / leverSp.bounds.size.y);
            SpriteRenderer sr = Skin("Skin_Lever", leverSp, null,
                new Vector3(b.center.x, b.min.y + h / 2f, 0.2f), 2, SpriteDrawMode.Simple, new Vector2(w, h));
            levers.Add(sr);
        }
    }

    // ---------------- шипы ----------------

    void SwapSpikes()
    {
        if (spikesSp == null) return;
        Spikes3[] all = Object.FindObjectsByType<Spikes3>(FindObjectsSortMode.None);
        float aspect = spikesSp.bounds.size.x / spikesSp.bounds.size.y;

        foreach (Spikes3 s in all)
        {
            Collider2D c = s.GetComponent<Collider2D>();
            if (c == null) continue;
            Bounds b = c.bounds;
            float w = b.size.x;
            float h = Mathf.Max(b.size.y, w / aspect);

            HideRenderers(s.gameObject);
            Skin("Skin_Spikes", spikesSp, null,
                new Vector3(b.center.x, b.min.y + h / 2f, 0.2f), 2, SpriteDrawMode.Simple, new Vector2(w, h));
        }
    }

    // ---------------- враг-голем ----------------

    void SwapEnemies()
    {
        if (enemySp == null) return;
        Enemy3[] all = Object.FindObjectsByType<Enemy3>(FindObjectsSortMode.None);
        float aspect = enemySp.bounds.size.x / enemySp.bounds.size.y;

        foreach (Enemy3 e in all)
        {
            Collider2D c = e.GetComponent<Collider2D>();
            Bounds b;
            if (c != null) b = c.bounds;
            else if (!RendBounds(e.transform, out b)) continue;

            float h = Mathf.Clamp(b.size.y * 1.15f, 0.9f, 1.6f);
            float w = h * aspect;

            HideRenderers(e.gameObject);
            SpriteRenderer sr = Skin("Skin_Enemy", enemySp, e.transform,
                new Vector3(b.center.x, b.min.y + h / 2f, e.transform.position.z),
                4, SpriteDrawMode.Simple, new Vector2(w, h));

            EnemyAnim3 anim = sr.gameObject.AddComponent<EnemyAnim3>();
            anim.sr = sr;
            anim.target = e.transform;
            anim.facesRight = EnemyFacesRight;
        }
    }

    // ---------------- анимация ----------------

    void Update()
    {
        // рычаг «переключается»: зеркалится вместе со сменой правила
        bool active = (rm1 != null && rm1.isInverted) ||
                      (rm2 != null && rm2.currentMode != GravityMode2.Normal);
        foreach (SpriteRenderer sr in levers)
            if (sr != null) sr.flipX = active;

        // портал слегка «дышит»
        for (int i = 0; i < portals.Count; i++)
        {
            if (portals[i] == null) continue;
            float k = 1f + Mathf.Sin(Time.time * 2f) * 0.02f;
            Vector3 b = portalBase[i];
            portals[i].localScale = new Vector3(b.x * k, b.y * k, 1f);
        }
    }
}

// оживляет голема: поворачивает по направлению движения, «пружинит» при ходьбе, краснеет рядом с игроком
public class EnemyAnim3 : MonoBehaviour
{
    public SpriteRenderer sr;
    public Transform target;
    public bool facesRight = true;

    Vector3 last;
    Vector3 baseScale;
    float phase;
    Transform player;
    float anger = 0f;

    void Start()
    {
        baseScale = transform.localScale;
        last = target.position;
        PlayerLives3 pl = Object.FindFirstObjectByType<PlayerLives3>();
        if (pl != null) player = pl.transform;
    }

    void LateUpdate()
    {
        if (sr == null || target == null) return;

        float dx = target.position.x - last.x;
        last = target.position;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float speed = Mathf.Abs(dx) / dt;

        if (Mathf.Abs(dx) > 0.0005f)
            sr.flipX = facesRight ? dx < 0f : dx > 0f;

        phase += dt * (5f + speed * 2f);
        float k = Mathf.Sin(phase) * 0.05f * Mathf.Clamp01(speed);
        transform.localScale = new Vector3(baseScale.x * (1f - k * 0.5f), baseScale.y * (1f + k), baseScale.z);

        float want = 0f;
        if (player != null && Vector2.Distance(player.position, target.position) < 5f) want = 1f;
        anger = Mathf.MoveTowards(anger, want, dt * 3f);
        sr.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.55f, 1f), anger);
    }
}