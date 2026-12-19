using UnityEngine;

public class CameraFollow3 : MonoBehaviour
{
    public Transform player;
    public float smoothSpeed = 4f;
    public Vector2 offset = new Vector2(2f, 1.5f);
    public float minX = -4f;

    private float shakeLeft = 0f;
    private float shakePower = 0f;

    void Start()
    {
        if (player != null) Snap();
    }

    public void Snap()
    {
        transform.position = new Vector3(Mathf.Max(minX, player.position.x + offset.x),
                                         player.position.y + offset.y, -10f);
    }

    public void Shake(float duration, float power)
    {
        shakeLeft = duration;
        shakePower = power;
    }

    void LateUpdate()
    {
        if (player == null) return;
        Vector3 target = new Vector3(Mathf.Max(minX, player.position.x + offset.x),
                                     player.position.y + offset.y, -10f);
        transform.position = Vector3.Lerp(transform.position, target, smoothSpeed * Time.deltaTime);

        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.unscaledDeltaTime;
            Vector2 r = Random.insideUnitCircle * shakePower * Mathf.Clamp01(shakeLeft * 3f);
            transform.position += new Vector3(r.x, r.y, 0f);
        }
    }
}