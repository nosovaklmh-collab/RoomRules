using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class HazardsBuilder3
{
    const float FloorTop = -2.75f;

    [MenuItem("Tools/Add Spikes And Enemy (World)")]
    static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "World")
        {
            EditorUtility.DisplayDialog("Hazards", "Открой сцену World и запусти снова.", "OK");
            return;
        }

        GameObject box = GameObject.Find("Box");
        GameObject player = GameObject.Find("Player");
        GameObject canvas = GameObject.Find("Canvas");
        Sprite sprite = (box != null && box.GetComponent<SpriteRenderer>() != null)
            ? box.GetComponent<SpriteRenderer>().sprite : null;
        if (sprite == null || player == null || canvas == null)
        {
            EditorUtility.DisplayDialog("Hazards", "Не нашла Box со спрайтом, Player или Canvas.", "OK");
            return;
        }

        foreach (string n in new[] { "HazardsSection3", "LivesLabel3" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        // жизни у игрока
        PlayerLives3 lives = player.GetComponent<PlayerLives3>();
        if (lives == null) lives = player.AddComponent<PlayerLives3>();

        // шрифт берём у существующей русской надписи
        TMP_FontAsset font = null;
        foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            string p = t.transform.parent != null ? t.transform.parent.name : "";
            if (p == "TouchControls3" || p == "Btn_Restart" || p == "FinishPanel3" || p == "Btn_Again"
                || t.name == "Title" || t.name == "Label" || t.name == "BigRuleText3") continue;
            font = t.font;
            break;
        }

        // надпись «Жизни: 3»
        GameObject lab = new GameObject("LivesLabel3", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(HeartsUI3));
        lab.transform.SetParent(canvas.transform, false);
        RectTransform lr = lab.GetComponent<RectTransform>();
        lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1f, 1f);
        lr.anchoredPosition = new Vector2(-180f, -45f);
        lr.sizeDelta = new Vector2(500f, 90f);
        TextMeshProUGUI tmp = lab.GetComponent<TextMeshProUGUI>();
        tmp.text = "Жизни: 3";
        tmp.fontSize = 60;
        tmp.alignment = TextAlignmentOptions.Right;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        HeartsUI3 hui = lab.GetComponent<HeartsUI3>();
        hui.player = lives;
        hui.label = tmp;

        GameObject root = new GameObject("HazardsSection3");
        Color red = new Color(0.9f, 0.15f, 0.2f);

        // шипы
        Spikes(root.transform, sprite, "Spikes_1", 0.8f, 1.2f, red);
        Spikes(root.transform, sprite, "Spikes_2", 27.2f, 1.5f, red);
        Spikes(root.transform, sprite, "Spikes_3", 45.4f, 1.2f, red);

        // враг
        GameObject e = new GameObject("Enemy_1");
        e.transform.SetParent(root.transform, false);
        e.transform.position = new Vector3(41f, FloorTop + 0.45f, 0f);
        Vector2 ss = sprite.bounds.size;
        e.transform.localScale = new Vector3(0.6f / ss.x, 0.8f / ss.y, 1f);
        SpriteRenderer sr = e.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.95f, 0.3f, 0.55f);
        sr.sortingOrder = 2;
        BoxCollider2D col = e.AddComponent<BoxCollider2D>();
        col.size = ss;
        Rigidbody2D rb = e.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.mass = 5f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Enemy3 en = e.AddComponent<Enemy3>();
        en.player = player.transform;
        en.patrolMinX = 38f; en.patrolMaxX = 43f;
        en.leashMinX = 36.5f; en.leashMaxX = 44.2f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Шипы, враг и жизни добавлены. Нажми Play.");
    }

    static void Spikes(Transform parent, Sprite sprite, string name, float x, float width, Color color)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = new Vector3(x, FloorTop + 0.2f, 0f);
        Vector2 ss = sprite.bounds.size;
        g.transform.localScale = new Vector3(width / ss.x, 0.4f / ss.y, 1f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 1;
        BoxCollider2D col = g.AddComponent<BoxCollider2D>();
        col.size = ss;
        col.isTrigger = true;
        g.AddComponent<Spikes3>();
    }
}