using UnityEngine;

public class LevelExit : MonoBehaviour
{
    public string nextSceneName = "Level2";
    private bool used = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        if (other.CompareTag("Physical"))
        {
            used = true;
            SceneFader3.Load(nextSceneName);
        }
    }
}