using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelFeedback3 : MonoBehaviour
{
    private RoomRuleManager rule1;     // Level1: обычная <-> перевёрнутая
    private RoomRuleManager2 rule2;    // Level2: обычная <-> лёгкая
    private bool lastInverted;
    private GravityMode2 lastMode;

    private Image flash;
    private Text big;
    private AudioSource src;
    private AudioClip up, down;
    private Color flashColor;
    private float t = 1f;
    private const float Duration = 1.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Install(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        Install(s);
    }

    static void Install(Scene scene)
    {
        if (scene.name != "Level1" && scene.name != "Level2") return;
        if (Object.FindFirstObjectByType<LevelFeedback3>() != null) return;
        new GameObject("LevelFeedback3").AddComponent<LevelFeedback3>();
    }

    void Start()
    {
        rule1 = FindFirstObjectByType<RoomRuleManager>();
        rule2 = FindFirstObjectByType<RoomRuleManager2>();
        if (rule1 != null) lastInverted = rule1.isInverted;
        if (rule2 != null) lastMode = rule2.currentMode;

        src = gameObject.AddComponent<AudioSource>();
        up = MakeSweep(300f, 900f, 0.35f);
        down = MakeSweep(900f, 300f, 0.35f);

        BuildUI();

        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<CameraShake3>() == null)
            cam.gameObject.AddComponent<CameraShake3>();
    }

    void BuildUI()
    {
        GameObject c = new GameObject("FeedbackCanvas3", typeof(Canvas), typeof(CanvasScaler));
        Canvas cv = c.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 90;
        CanvasScaler cs = c.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        GameObject f = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(c.transform, false);
        RectTransform fr = f.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
        flash = f.GetComponent<Image>();
        flash.color = new Color(1, 1, 1, 0);
        flash.raycastTarget = false;

        GameObject tg = new GameObject("BigText", typeof(RectTransform), typeof(Text));
        tg.transform.SetParent(c.transform, false);
        RectTransform tr = tg.GetComponent<RectTransform>();
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.75f);
        tr.sizeDelta = new Vector2(1600f, 200f);
        big = tg.GetComponent<Text>();
        big.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        big.fontSize = 100;
        big.fontStyle = FontStyle.Bold;
        big.alignment = TextAnchor.MiddleCenter;
        big.color = new Color(1, 1, 1, 0);
        big.raycastTarget = false;
    }

    void Update()
    {
        if (rule1 != null && rule1.isInverted != lastInverted)
        {
            lastInverted = rule1.isInverted;
            Trigger(lastInverted ? "ГРАВИТАЦИЯ ПЕРЕВЁРНУТА" : "ОБЫЧНАЯ ГРАВИТАЦИЯ",
                    lastInverted ? new Color(1f, 0.3f, 0.9f) : new Color(1f, 0.6f, 0.2f), lastInverted);
        }

        if (rule2 != null && rule2.currentMode != lastMode)
        {
            lastMode = rule2.currentMode;
            bool low = (lastMode == GravityMode2.Low);
            Trigger(low ? "ЛЁГКАЯ ГРАВИТАЦИЯ" : "ОБЫЧНАЯ ГРАВИТАЦИЯ",
                    low ? new Color(0.3f, 0.9f, 1f) : new Color(1f, 0.6f, 0.2f), low);
        }

        if (t < 1f)
        {
            t += Time.unscaledDeltaTime / Duration;
            float k = Mathf.Clamp01(1f - t);
            flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.45f * k * k);
            big.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 2f));
        }
    }

    void Trigger(string text, Color color, bool upSound)
    {
        flashColor = color;
        big.text = text;
        t = 0f;
        src.PlayOneShot(upSound ? up : down, 0.6f);

        CameraShake3 shake = Camera.main != null ? Camera.main.GetComponent<CameraShake3>() : null;
        if (shake != null) shake.Shake(0.35f, 0.25f);
    }

    AudioClip MakeSweep(float f0, float f1, float seconds)
    {
        int rate = 44100;
        int n = (int)(rate * seconds);
        float[] data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, k) / rate;
            data[i] = Mathf.Sin(phase) * (1f - k) * (1f - k) * 0.5f;
        }
        AudioClip clip = AudioClip.Create("sweep", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

// тряска камеры: такая же по ощущению, как в World
[DefaultExecutionOrder(1000)]
public class CameraShake3 : MonoBehaviour
{
    private float left = 0f;
    private float power = 0f;
    private Vector3 anchor;
    private bool settling = false;

    public void Shake(float duration, float p)
    {
        left = duration;
        power = p;
        settling = true;
    }

    void Update()
    {
        // пока не трясёмся, запоминаем, где камера «стоит»
        if (left <= 0f && !settling) anchor = transform.position;
    }

    void LateUpdate()
    {
        if (left > 0f)
        {
            left -= Time.unscaledDeltaTime;
            Vector3 p = Vector3.Lerp(transform.position, anchor, 4f * Time.deltaTime);
            Vector2 r = Random.insideUnitCircle * power * Mathf.Clamp01(left * 3f);
            transform.position = p + new Vector3(r.x, r.y, 0f);
        }
        else if (settling)
        {
            transform.position = Vector3.Lerp(transform.position, anchor, 8f * Time.deltaTime);
            if ((transform.position - anchor).sqrMagnitude < 0.0001f)
            {
                transform.position = anchor;
                settling = false;
            }
        }
    }
}