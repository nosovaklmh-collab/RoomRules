using UnityEngine;
using TMPro;

public class HeartsUI3 : MonoBehaviour
{
    public PlayerLives3 player;
    public TMP_Text label;

    void OnEnable()
    {
        if (player != null) player.OnLivesChanged += Show;
    }

    void OnDisable()
    {
        if (player != null) player.OnLivesChanged -= Show;
    }

    void Show(int lives)
    {
        if (label != null) label.text = "Жизни: " + lives;
    }
}