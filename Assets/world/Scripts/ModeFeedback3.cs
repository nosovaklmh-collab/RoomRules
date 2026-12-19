using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ModeFeedback3 : MonoBehaviour
{
    public RoomRuleManager2 ruleManager;
    public Image flash;
    public TMP_Text bigText;
    public CameraFollow3 cam;

    private GravityMode2 last;
    private float t = 1f;
    private Color flashColor;
    private AudioSource src;
    private AudioClip up, down;
    private const float Duration = 1.2f;

    void Start()
    {
        if (ruleManager != null) last = ruleManager.currentMode;
        src = gameObject.AddComponent<AudioSource>();
        up = MakeSweep(300f, 900f, 0.35f);
        down = MakeSweep(900f, 300f, 0.35f);
        if (flash != null) flash.color = new Color(1, 1, 1, 0);
        if (bigText != null) bigText.color = new Color(1, 1, 1, 0);
    }

    void Update()
    {
        if (ruleManager == null) return;

        if (ruleManager.currentMode != last)
        {
            last = ruleManager.currentMode;
            Trigger();
        }

        if (t < 1f)
        {
            t += Time.unscaledDeltaTime / Duration;
            float k = Mathf.Clamp01(1f - t);
            if (flash != null)
                flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.45f * k * k);
            if (bigText != null)
                bigText.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 2f));
        }
    }

    void Trigger()
    {
        bool low = (last == GravityMode2.Low);
        flashColor = low ? new Color(0.3f, 0.9f, 1f) : new Color(1f, 0.6f, 0.2f);
        if (bigText != null) bigText.text = low ? "ЛЁГКАЯ ГРАВИТАЦИЯ" : "ОБЫЧНАЯ ГРАВИТАЦИЯ";
        t = 0f;
        src.PlayOneShot(low ? up : down, 0.6f);
        if (cam != null) cam.Shake(0.35f, 0.25f);
    }    public void Announce(string big, Color color, bool upSound)
    {
        flashColor = color;
        if (bigText != null) bigText.text = big;
        t = 0f;
        src.PlayOneShot(upSound ? up : down, 0.6f);
        if (cam != null) cam.Shake(0.35f, 0.25f);
        if (ruleManager != null && ruleManager.modeText != null) ruleManager.modeText.text = big;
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
            float freq = Mathf.Lerp(f0, f1, k);
            phase += 2f * Mathf.PI * freq / rate;
            float env = (1f - k) * (1f - k);
            data[i] = Mathf.Sin(phase) * env * 0.5f;
        }
        AudioClip clip = AudioClip.Create("sweep", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}