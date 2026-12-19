using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class Juice3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ ----------
    const bool  UseSquash     = true;    // сплющивание и вытягивание героя
    const float SquashAmount  = 1f;      // сила (0.5 = мягче, 1.5 = сильнее)
    const bool  UseRunDust    = true;    // пыль при беге
    const bool  UsePortalGlow = true;    // мерцание у портала
    const bool  UseLeverSparks = true;   // искры у рычага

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
        if (Object.FindFirstObjectByType<Juice3>() != null) return;
        new GameObject("Juice3").AddComponent<Juice3>();
    }

    // ---------------- частицы (простые спрайты) ----------------

    class P
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 pos, vel;
        public float life, max, s0, s1, grav, spin;
        public Color c;
        public bool alive;
    }

    List<P> pool = new List<P>();
    Sprite softSp, starSp;

    // ---------------- игрок ----------------

    Rigidbody2D rb;
    Collider2D col;
    Transform visual;
    Vector3 visualBase;
    float lastUp = 0f, lastSign = 1f;
    float lastJumpTime = -1f;
    float runTimer = 0f;
    float sx = 1f, sy = 1f;

    // ---------------- прочее ----------------

    RoomRuleManager rm1;
    RoomRuleManager2 rm2;
    bool ruleState;
    bool ruleInit = false;
    Transform portalT;
    float portalTimer = 0f;
    float findTimer = 0f;

    void Start()
    {
        softSp = MakeSoft();
        starSp = MakeStar();
        rm1 = Object.FindFirstObjectByType<RoomRuleManager>();
        rm2 = Object.FindFirstObjectByType<RoomRuleManager2>();
    }

    // Update с приоритетом -100: возвращаем героя к нормальному размеру ДО того,
    // как его контроллер запишет разворот
    void Update()
    {
        if (visual != null)
        {
            Vector3 s = visual.localScale;
            visual.localScale = new Vector3(Mathf.Sign(s.x) * visualBase.x, Mathf.Sign(s.y) * visualBase.y, visualBase.z);
        }
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        FindPlayer();
        UpdateParticles(dt);

        if (rb != null) PlayerEffects(dt);
        RuleEffects();
        PortalEffects(dt);
    }

    // ================= ГЕРОЙ =================

    void FindPlayer()
    {
        if (rb != null) return;
        GameObject p = GameObject.Find("Player");
        if (p == null) return;
        rb = p.GetComponent<Rigidbody2D>();
        col = p.GetComponent<Collider2D>();
        if (rb == null || col == null) { rb = null; return; }

        PlayerController2D3 a = p.GetComponent<PlayerController2D3>();
        PlayerController2D b = p.GetComponent<PlayerController2D>();
        PlayerController2D2 c = p.GetComponent<PlayerController2D2>();
        visual = a != null ? a.visualRoot : (b != null ? b.visualRoot : (c != null ? c.visualRoot : null));
        if (visual != null)
        {
            Vector3 s = visual.localScale;
            visualBase = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
        lastUp = 0f;
    }

    void PlayerEffects(float dt)
    {
        float sign = rb.gravityScale >= 0f ? 1f : -1f;
        float vy = rb.linearVelocity.y * sign;     // «вверх» относительно гравитации
        float vx = rb.linearVelocity.x;

        Vector2 feet = new Vector2(col.bounds.center.x, sign > 0f ? col.bounds.min.y : col.bounds.max.y);

        if (sign == lastSign)
        {
            // прыжок
            if (vy > 3f && lastUp < 1.5f && Time.time - lastJumpTime > 0.25f)
            {
                lastJumpTime = Time.time;
                Dust(feet, 4, 0.8f, sign);
                sy = 1f + 0.3f * SquashAmount;
                sx = 1f - 0.18f * SquashAmount;
            }
            // приземление
            if (lastUp < -3f && vy > -0.6f)
            {
                float a = Mathf.Clamp01(-lastUp / 10f);
                Dust(feet, 4 + Mathf.RoundToInt(a * 6f), 0.7f + a, sign);
                sy = 1f - (0.12f + 0.25f * a) * SquashAmount;
                sx = 1f + (0.12f + 0.25f * a) * SquashAmount;
            }
        }
        lastSign = sign;
        lastUp = vy;

        // пыль при беге
        if (UseRunDust && Mathf.Abs(vy) < 0.05f && Mathf.Abs(vx) > 1f)
        {
            runTimer -= dt;
            if (runTimer <= 0f)
            {
                runTimer = 0.17f;
                Vector2 behind = feet + new Vector2(-Mathf.Sign(vx) * 0.15f, 0f);
                Spawn(softSp, behind, new Vector2(-Mathf.Sign(vx) * 0.4f, 0.5f * sign), 0.4f, 0.12f, 0.3f,
                      new Color(0.9f, 0.78f, 0.6f, 0.45f), 0f, 6);
            }
        }

        // пружина: размеры возвращаются к 1
        sx = Mathf.Lerp(sx, 1f, Mathf.Min(1f, 12f * dt));
        sy = Mathf.Lerp(sy, 1f, Mathf.Min(1f, 12f * dt));
        if (UseSquash && visual != null)
        {
            Vector3 s = visual.localScale;
            visual.localScale = new Vector3(s.x * sx, s.y * sy, s.z);
        }
    }

    // облачка пыли по сторонам от ног
    void Dust(Vector2 feet, int count, float power, float sign)
    {
        for (int i = 0; i < count; i++)
        {
            float dir = (i % 2 == 0) ? 1f : -1f;
            float spread = Random.Range(0.3f, 1.2f) * power;
            Vector2 vel = new Vector2(dir * spread, Random.Range(0.2f, 0.9f) * sign);
            Vector2 p = feet + new Vector2(dir * Random.Range(0.02f, 0.18f), 0f);
            Spawn(softSp, p, vel, Random.Range(0.35f, 0.6f), 0.14f, Random.Range(0.35f, 0.55f),
                  new Color(0.92f, 0.8f, 0.62f, 0.6f), 0f, 6);
        }
    }

    // ================= РЫЧАГ =================

    void RuleEffects()
    {
        bool state = (rm1 != null && rm1.isInverted) ||
                     (rm2 != null && rm2.currentMode != GravityMode2.Normal);
        if (!ruleInit) { ruleState = state; ruleInit = true; return; }
        if (state == ruleState) return;
        ruleState = state;

        if (!UseLeverSparks) return;
        GameObject lever = GameObject.Find("Skin_Lever");
        if (lever == null) return;
        Vector2 center = (Vector2)lever.transform.position + new Vector2(0f, 0.45f);

        for (int i = 0; i < 20; i++)
        {
            float a = Random.Range(0f, 6.2832f);
            float sp = Random.Range(1.5f, 4f);
            Color c = Random.value < 0.6f ? new Color(1f, 0.88f, 0.4f, 1f) : new Color(1f, 1f, 1f, 1f);
            Spawn(starSp, center, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp,
                  Random.Range(0.5f, 0.9f), Random.Range(0.12f, 0.25f), 0.02f, c, -3f, 25);
        }
    }

    // ================= ПОРТАЛ =================

    void PortalEffects(float dt)
    {
        if (!UsePortalGlow) return;

        if (portalT == null)
        {
            findTimer -= dt;
            if (findTimer <= 0f)
            {
                findTimer = 0.5f;
                GameObject g = GameObject.Find("Skin_Portal");
                if (g != null) portalT = g.transform;
            }
            return;
        }

        portalTimer -= dt;
        if (portalTimer > 0f) return;
        portalTimer = 0.12f;

        SpriteRenderer sr = portalT.GetComponent<SpriteRenderer>();
        Bounds b = sr != null ? sr.bounds : new Bounds(portalT.position, Vector3.one);
        Vector2 p = new Vector2(b.center.x + Random.Range(-b.extents.x * 0.7f, b.extents.x * 0.7f),
                                b.center.y + Random.Range(-b.extents.y * 0.6f, b.extents.y * 0.3f));

        float r = Random.value;
        Color c = r < 0.4f ? new Color(0.75f, 0.5f, 1f, 1f) : (r < 0.75f ? new Color(0.5f, 0.95f, 1f, 1f) : new Color(1f, 0.9f, 0.5f, 1f));
        Spawn(starSp, p, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.4f, 0.9f)),
              Random.Range(0.8f, 1.3f), Random.Range(0.08f, 0.16f), 0.01f, c, 0f, 25);
    }

    // ================= ЧАСТИЦЫ =================

    void Spawn(Sprite sp, Vector2 pos, Vector2 vel, float life, float s0, float s1, Color c, float grav, int order)
    {
        P p = null;
        foreach (P q in pool) if (!q.alive) { p = q; break; }
        if (p == null)
        {
            if (pool.Count > 200) return;
            p = new P();
            GameObject g = new GameObject("p");
            g.transform.SetParent(transform, false);
            p.t = g.transform;
            p.sr = g.AddComponent<SpriteRenderer>();
            pool.Add(p);
        }
        p.alive = true;
        p.sr.enabled = true;
        p.sr.sprite = sp;
        p.sr.sortingOrder = order;
        p.pos = pos;
        p.vel = vel;
        p.life = p.max = life;
        p.s0 = s0; p.s1 = s1;
        p.grav = grav;
        p.c = c;
        p.spin = Random.Range(-180f, 180f);
        p.t.position = new Vector3(pos.x, pos.y, -0.2f);
    }

    void UpdateParticles(float dt)
    {
        foreach (P p in pool)
        {
            if (!p.alive) continue;
            p.life -= dt;
            if (p.life <= 0f) { p.alive = false; p.sr.enabled = false; continue; }

            float k = 1f - p.life / p.max;               // 0 → 1
            p.vel.y += p.grav * dt;
            p.pos += p.vel * dt;
            p.t.position = new Vector3(p.pos.x, p.pos.y, -0.2f);

            float s = Mathf.Lerp(p.s0, p.s1, k);
            p.t.localScale = new Vector3(s, s, 1f);
            p.t.Rotate(0f, 0f, p.spin * dt);

            Color c = p.c;
            c.a = p.c.a * (1f - k);
            p.sr.color = c;
        }
    }

    // ================= КАРТИНКИ ДЛЯ ЧАСТИЦ =================

    Sprite MakeSoft()
    {
        int S = 64;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        float c = S / 2f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);   // 1 единица = вся картинка
    }

    Sprite MakeStar()
    {
        int S = 64;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        float c = S / 2f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = Mathf.Abs(x + 0.5f - c) / c;
                float v = Mathf.Abs(y + 0.5f - c) / c;
                float a = Mathf.Clamp01((1f - (Mathf.Pow(u, 0.6667f) + Mathf.Pow(v, 0.6667f))) * 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
    }
}