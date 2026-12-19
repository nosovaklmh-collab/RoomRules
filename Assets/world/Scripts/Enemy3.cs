using UnityEngine;

public class Enemy3 : MonoBehaviour
{
    public Transform player;
    public float patrolMinX, patrolMaxX;   // где ходит
    public float leashMinX, leashMaxX;     // дальше этого не уходит даже в погоне
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 2.5f;
    public float visionRange = 5f;

    private enum State { Patrol, Chase, Search }
    private State state = State.Patrol;
    private Rigidbody2D rb;
    private float patrolDir = 1f;
    private float searchTimer = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (player == null)
        {
            RespawnManager3 p = FindFirstObjectByType<RespawnManager3>();
            if (p != null) player = p.transform;
        }
    }

    void FixedUpdate()
    {
        if (player == null) return;

        float dx = player.position.x - transform.position.x;
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool sees = Mathf.Abs(dx) < visionRange && dy < 2f;

        switch (state)
        {
            case State.Patrol:
                if (transform.position.x >= patrolMaxX) patrolDir = -1f;
                else if (transform.position.x <= patrolMinX) patrolDir = 1f;
                Walk(patrolDir, patrolSpeed);
                if (sees) state = State.Chase;
                break;

            case State.Chase:
                Walk(Mathf.Sign(dx), chaseSpeed);
                if (Mathf.Abs(dx) > visionRange * 1.5f || dy >= 3f)
                {
                    state = State.Search;
                    searchTimer = 1.5f;
                }
                break;

            case State.Search:
                Walk(0f, 0f);
                searchTimer -= Time.fixedDeltaTime;
                if (sees) state = State.Chase;
                else if (searchTimer <= 0f) state = State.Patrol;
                break;
        }
    }

    void Walk(float dir, float speed)
    {
        float x = transform.position.x;
        if ((x <= leashMinX && dir < 0f) || (x >= leashMaxX && dir > 0f)) dir = 0f;
        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
    }

    void OnCollisionEnter2D(Collision2D c) { Touch(c); }
    void OnCollisionStay2D(Collision2D c) { Touch(c); }

    void Touch(Collision2D c)
    {
        PlayerLives3 lives = c.gameObject.GetComponent<PlayerLives3>();
        if (lives != null) lives.Hit();
    }
}