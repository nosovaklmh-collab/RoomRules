using UnityEngine;
using TMPro;

public class WorldExit3 : MonoBehaviour
{
    public GameObject finishPanel;
    private bool done = false;
    private float shownAt = 0f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        if (other.GetComponent<RespawnManager3>() == null) return;
        done = true;
        shownAt = Time.unscaledTime;

        if (finishPanel != null)
        {
            finishPanel.SetActive(true);
            foreach (TMP_Text t in finishPanel.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "Label") t.text = "В меню";
        }
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (!done) return;
        if (Time.unscaledTime - shownAt < 0.7f) return;

        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 ||
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            done = false;
            SceneFader3.Load("Menu");
        }
    }
}