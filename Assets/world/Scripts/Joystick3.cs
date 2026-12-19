using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class Joystick3 : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform knob;
    public float radius = 85f;
    public float deadZone = 0.25f;

    private RectTransform baseRect;
    private static Sprite circle;

    void Awake()
    {
        baseRect = GetComponent<RectTransform>();
    }

    public void OnPointerDown(PointerEventData e) { Move(e); }
    public void OnDrag(PointerEventData e) { Move(e); }
    public void OnPointerUp(PointerEventData e) { ResetStick(); }
    void OnDisable() { ResetStick(); }

    void Move(PointerEventData e)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, e.pressEventCamera, out local))
            return;

        Vector2 v = Vector2.ClampMagnitude(local, radius);
        if (knob != null) knob.anchoredPosition = v;

        float x = v.x / radius;
        TouchInput3.left = x < -deadZone;
        TouchInput3.right = x > deadZone;
    }

    void ResetStick()
    {
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        TouchInput3.left = false;
        TouchInput3.right = false;
    }

    // ---- автоматическая установка в уровнях ----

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

    static bool IsLevel(string n)
    {
        return n == "Level1" || n == "Level2" || n == "World";
    }

    static void Install(Scene scene)
    {
        if (!IsLevel(scene.name)) return;
        if (GameObject.Find("TouchCanvas3") != null) return;

        // свои кнопки рисуем на собственном холсте: так размеры одинаковые во всех сценах
        GameObject canvasGo = new GameObject("TouchCanvas3", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas cv = canvasGo.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 100;
        CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // старые кнопки прячем
        foreach (string n in new[] { "Btn_Left", "Btn_Right", "Btn_Jump", "Btn_Restart" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) old.SetActive(false);
        }

        // --- джойстик ---
        GameObject b = new GameObject("Joystick3", typeof(RectTransform), typeof(Image), typeof(Joystick3));
        b.transform.SetParent(canvasGo.transform, false);
        RectTransform br = b.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0f, 0f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.anchoredPosition = new Vector2(250f, 250f);
        br.sizeDelta = new Vector2(320f, 320f);
        Image bi = b.GetComponent<Image>();
        bi.sprite = GetCircle();
        bi.color = new Color(1f, 1f, 1f, 0.25f);

        GameObject k = new GameObject("Knob", typeof(RectTransform), typeof(Image));
        k.transform.SetParent(b.transform, false);
        RectTransform kr = k.GetComponent<RectTransform>();
        kr.anchorMin = kr.anchorMax = new Vector2(0.5f, 0.5f);
        kr.pivot = new Vector2(0.5f, 0.5f);
        kr.anchoredPosition = Vector2.zero;
        kr.sizeDelta = new Vector2(140f, 140f);
        Image ki = k.GetComponent<Image>();
        ki.sprite = GetCircle();
        ki.color = new Color(1f, 1f, 1f, 0.7f);
        ki.raycastTarget = false;

        b.GetComponent<Joystick3>().knob = kr;

        // --- кнопка прыжка и кнопка R ---
        MakeButton(canvasGo.transform, "JumpButton3", "^", true,
                   new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(220f, 220f));
        MakeButton(canvasGo.transform, "RestartButton3", "R", false,
                   new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(110f, 110f));
    }

    static void MakeButton(Transform parent, string name, string label, bool isJump,
                           Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(RuntimeButton3));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = GetCircle();
        img.color = new Color(1f, 1f, 1f, 0.4f);
        go.GetComponent<RuntimeButton3>().isJump = isJump;

        GameObject t = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        t.transform.SetParent(go.transform, false);
        RectTransform tr = t.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = isJump ? 100 : 70;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    static Sprite GetCircle()
    {
        if (circle != null) return circle;

        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float rad = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rad, rad));
                float a = Mathf.Clamp01((rad - d) / 1.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }
}

// кнопка прыжка / кнопка R, создаётся из кода
public class RuntimeButton3 : MonoBehaviour, IPointerDownHandler
{
    public bool isJump;

    public void OnPointerDown(PointerEventData e)
    {
        if (isJump)
        {
            TouchInput3.jumpDown = true;
            return;
        }

        RespawnManager3 rm = Object.FindFirstObjectByType<RespawnManager3>();
        if (rm != null) rm.Respawn();                                  // World: к флажку
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name); // Level1/2: заново
        }
    }
}