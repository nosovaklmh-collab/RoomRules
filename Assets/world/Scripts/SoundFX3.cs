using UnityEngine;

public class SoundFX3 : MonoBehaviour
{
    // ---------- НАСТРОЙКИ ----------
    const float MusicVolume = 0.25f;   // громкость музыки
    const float SfxVolume = 0.6f;      // громкость звуков

    static SoundFX3 inst;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        GameObject g = new GameObject("SoundFX3");
        DontDestroyOnLoad(g);
        inst = g.AddComponent<SoundFX3>();
    }

    AudioSource music, sfx;
    AudioClip jumpClip, landClip, dieClip;
    Rigidbody2D rb;
    float lastUp = 0f;
    float lastSign = 1f;
    float lastJumpTime = -1f;
    Vector2 lastPos;
    bool muted = false;

    void Start()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        music.volume = MusicVolume;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        jumpClip = MakeJump();
        landClip = MakeLand();
        dieClip = MakeDie();

        // своя музыка: положи файл в Assets/Resources/Music и назови theme
        AudioClip theme = Resources.Load<AudioClip>("Music/theme");
        music.clip = theme != null ? theme : MakePad();
        music.Play();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            muted = !muted;
            AudioListener.volume = muted ? 0f : 1f;
        }

        if (rb == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null)
            {
                rb = p.GetComponent<Rigidbody2D>();
                if (rb != null) { lastPos = rb.position; lastUp = 0f; }
            }
            return;
        }

        float sign = rb.gravityScale >= 0f ? 1f : -1f;
        float vy = rb.linearVelocity.y * sign;   // «вверх» относительно гравитации

        if (sign == lastSign)
        {
            // прыжок
            if (vy > 3f && lastUp < 1.5f && Time.time - lastJumpTime > 0.25f)
            {
                sfx.PlayOneShot(jumpClip, SfxVolume);
                lastJumpTime = Time.time;
            }
            // приземление
            if (lastUp < -3f && vy > -0.6f)
                sfx.PlayOneShot(landClip, SfxVolume * Mathf.Clamp01(-lastUp / 9f));
        }
        lastSign = sign;
        lastUp = vy;

        // резкий скачок позиции = возврат на чекпойнт
        if ((rb.position - lastPos).magnitude > 3f)
            sfx.PlayOneShot(dieClip, SfxVolume);
        lastPos = rb.position;
    }

    // ---------------- генерация звуков ----------------

    const int SR = 22050;

    AudioClip MakeJump()
    {
        int n = (int)(SR * 0.16f);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float f = Mathf.Lerp(320f, 760f, p);
            phase += 2f * Mathf.PI * f / SR;
            d[i] = Mathf.Sin(phase) * Mathf.Pow(1f - p, 1.5f) * 0.6f;
        }
        return MakeClip("jump", d);
    }

    AudioClip MakeLand()
    {
        int n = (int)(SR * 0.12f);
        float[] d = new float[n];
        System.Random r = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float thud = Mathf.Sin(2f * Mathf.PI * 90f * i / SR) * Mathf.Pow(1f - p, 2f);
            float noise = ((float)r.NextDouble() * 2f - 1f) * Mathf.Pow(1f - p, 3f) * 0.3f;
            d[i] = (thud * 0.7f + noise);
        }
        return MakeClip("land", d);
    }

    AudioClip MakeDie()
    {
        int n = (int)(SR * 0.45f);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float p = i / (float)n;
            float f = Mathf.Lerp(520f, 90f, p);
            phase += 2f * Mathf.PI * f / SR;
            float s = Mathf.Sin(phase);
            d[i] = (Mathf.Sign(s) * 0.25f + s * 0.4f) * (1f - p);
        }
        return MakeClip("die", d);
    }

    // спокойная фоновая мелодия: тёплый аккорд + редкие «звоночки»
    AudioClip MakePad()
    {
        float len = 16f;
        int n = (int)(SR * len);
        float[] d = new float[n];

        float[] chord = { 110f, 164.8125f, 220f, 261.625f };
        float[] penta = { 440f, 523.25f, 587.33f, 659.25f, 783.99f };
        int[] seq = { 2, 4, 3, 1, 4, 2, 0, 3 };

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float s = 0f;
            foreach (float f in chord)
            {
                float ff = Mathf.Round(f * 16f) / 16f;   // чтобы цикл стыковался без щелчка
                s += Mathf.Sin(2f * Mathf.PI * ff * t) * 0.25f;
                s += Mathf.Sin(2f * Mathf.PI * (ff + 0.0625f) * t) * 0.15f;
            }
            s *= 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);

            int k = Mathf.Min((int)(t / 2f), 7);
            float t0 = k * 2f;
            float env = Mathf.Exp(-3f * (t - t0));
            s += Mathf.Sin(2f * Mathf.PI * penta[seq[k]] * (t - t0)) * 0.18f * env;

            d[i] = Mathf.Clamp(s * 0.35f, -1f, 1f);
        }
        return MakeClip("pad", d);
    }

    AudioClip MakeClip(string name, float[] data)
    {
        AudioClip c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }
}