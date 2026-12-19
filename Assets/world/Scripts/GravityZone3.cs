using UnityEngine;

public class GravityZone3 : MonoBehaviour
{
    public float gravityScale = -1f;
    public string bigText = "ГРАВИТАЦИЯ ПЕРЕВЁРНУТА";
    public Color color = new Color(1f, 0.3f, 0.9f);

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<RespawnManager3>() == null) return;
        Rigidbody2D rb = other.attachedRigidbody;
        if (rb == null) return;

        float target = gravityScale;
        if (target > 0f)
        {
            RoomRuleManager2 rule = FindFirstObjectByType<RoomRuleManager2>();
            target = (rule != null && rule.currentMode == GravityMode2.Low) ? 0.3f : 1f;
        }
        if (Mathf.Approximately(rb.gravityScale, target)) return;

        rb.gravityScale = target;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);

        ModeFeedback3 fb = FindFirstObjectByType<ModeFeedback3>();
        if (fb != null) fb.Announce(bigText, color, gravityScale < 0f);
    }
}