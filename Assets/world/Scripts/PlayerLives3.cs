using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerLives3 : MonoBehaviour
{
    public int maxLives = 3;
    public event System.Action<int> OnLivesChanged;

    private int lives;
    private float invulnerableUntil = 0f;
    private bool dead = false;

    void Awake()
    {
        lives = maxLives;
    }

    void Start()
    {
        if (OnLivesChanged != null) OnLivesChanged(lives);
    }

    public void Hit()
    {
        if (dead || Time.unscaledTime < invulnerableUntil) return;
        invulnerableUntil = Time.unscaledTime + 1f;

        lives--;
        if (OnLivesChanged != null) OnLivesChanged(lives);

        ModeFeedback3 fb = FindFirstObjectByType<ModeFeedback3>();
        Color red = new Color(1f, 0.2f, 0.25f);

        if (lives <= 0)
        {
            dead = true;
            if (fb != null) fb.Announce("ИГРА ОКОНЧЕНА", red, false);
            PlayerController2D3 pc = GetComponent<PlayerController2D3>();
            if (pc != null) pc.enabled = false;
            StartCoroutine(RestartLevel());
        }
        else
        {
            if (fb != null) fb.Announce("ЖИЗНЬ ПОТЕРЯНА", red, false);
            RespawnManager3 rm = GetComponent<RespawnManager3>();
            if (rm != null) rm.Respawn();
        }
    }

    IEnumerator RestartLevel()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}