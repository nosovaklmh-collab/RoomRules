using UnityEngine;

public class Spikes3 : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other) { Try(other); }
    void OnTriggerStay2D(Collider2D other) { Try(other); }

    void Try(Collider2D other)
    {
        PlayerLives3 lives = other.GetComponent<PlayerLives3>();
        if (lives != null) lives.Hit();
    }
}