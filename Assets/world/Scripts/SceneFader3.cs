using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneFader3 : MonoBehaviour
{
    private static SceneFader3 inst;
    private Image img;
    private bool loading = false;
    private Coroutine running;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        Ensure();
        inst.FadeIn();
    }

    static void Ensure()
    {
        if (inst != null) return;

        GameObject g = new GameObject("SceneFader3", typeof(Canvas), typeof(SceneFader3));
        DontDestroyOnLoad(g);
        inst = g.GetComponent<SceneFader3>();

        Canvas cv = g.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 1000;

        GameObject i = new GameObject("Black", typeof(RectTransform), typeof(Image));
        i.transform.SetParent(g.transform, false);
        RectTransform r = i.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        inst.img = i.GetComponent<Image>();
        inst.img.color = new Color(0, 0, 0, 1);
        inst.img.raycastTarget = false;

        SceneManager.sceneLoaded += (s, m) =>
        {
            inst.loading = false;
            inst.FadeIn();
        };
    }

    public static void Load(string sceneName)
    {
        Ensure();
        if (inst.loading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Сцена '" + sceneName + "' не добавлена в Build Profiles (File -> Build Profiles).");
            return;
        }
        inst.loading = true;
        Time.timeScale = 1f;
        inst.StartCoroutine(inst.Go(sceneName));
    }

    void FadeIn()
    {
        if (running != null) StopCoroutine(running);
        img.color = new Color(0, 0, 0, 1);
        running = StartCoroutine(Fade(1f, 0f, 0.5f));
    }

    IEnumerator Go(string sceneName)
    {
        if (running != null) StopCoroutine(running);
        yield return Fade(img.color.a, 1f, 0.35f);
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        img.raycastTarget = to > from;   // пока темнеет, нажатия блокируем
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            img.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        img.color = new Color(0, 0, 0, to);
        img.raycastTarget = false;
    }
}