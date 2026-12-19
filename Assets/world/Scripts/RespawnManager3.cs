using System.Collections.Generic;
using UnityEngine;

public class RespawnManager3 : MonoBehaviour
{
    public Vector2 spawnPoint;
    public float killY = -7f;
    public float killTopY = 9f;

    private Rigidbody2D rb;
    private readonly Dictionary<Rigidbody2D, Vector3> boxStart = new Dictionary<Rigidbody2D, Vector3>();

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (spawnPoint == Vector2.zero) spawnPoint = transform.position;

        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("Physical"))
        {
            if (obj == gameObject) continue;
            Rigidbody2D r = obj.GetComponent<Rigidbody2D>();
            if (r != null) boxStart[r] = obj.transform.position;
        }
    }

    void Update()
    {
        if (transform.position.y < killY || transform.position.y > killTopY || Input.GetKeyDown(KeyCode.R))
            Respawn();
    }

    public void SetCheckpoint(Vector2 point)
    {
        spawnPoint = point;
    }

    public void Respawn()
    {
        transform.position = spawnPoint;
        rb.linearVelocity = Vector2.zero;

        // если упали «вверх» (перевёрнутая гравитация) - возвращаем нормальную
        if (rb.gravityScale < 0f)
        {
            RoomRuleManager2 rule = FindFirstObjectByType<RoomRuleManager2>();
            rb.gravityScale = (rule != null && rule.currentMode == GravityMode2.Low) ? 0.3f : 1f;
        }

        foreach (var pair in boxStart)
        {
            if (pair.Key == null) continue;
            pair.Key.transform.position = pair.Value;
            pair.Key.linearVelocity = Vector2.zero;
            pair.Key.angularVelocity = 0f;
        }
    }
}