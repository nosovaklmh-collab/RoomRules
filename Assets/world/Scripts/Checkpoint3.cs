using UnityEngine;

public class Checkpoint3 : MonoBehaviour
{
    private bool used = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        RespawnManager3 rm = other.GetComponent<RespawnManager3>();
        if (rm == null) return;
        rm.SetCheckpoint(transform.position + Vector3.up * 0.3f);
        if (!used)
        {
            used = true;
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.4f, 1f, 0.5f);
        }
    }
}
