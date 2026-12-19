using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class CeilingBuilder3
{
    const float FloorTop = -2.75f;
    const float PitFrom = 50f, PitTo = 70f;
    const float CeilFrom = 48f, CeilTo = 74f, CeilBottom = 1.25f;
    const float DoorX = 76f, EndX = 78f;

    static readonly Color Blue = new Color(0.35f, 0.55f, 0.9f);

    [MenuItem("Tools/Add Ceiling Section (World)")]
    static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "World")
        {
            EditorUtility.DisplayDialog("Ceiling", "Открой сцену World и запусти снова.", "OK");
            return;
        }

        GameObject box = GameObject.Find("Box");
        Sprite sprite = (box != null && box.GetComponent<SpriteRenderer>() != null)
            ? box.GetComponent<SpriteRenderer>().sprite : null;
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Ceiling", "Не нашла Box со спрайтом.", "OK");
            return;
        }

        GameObject old = GameObject.Find("CeilingSection3");
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject("CeilingSection3");
        int ground = LayerMask.NameToLayer("Ground");
        if (ground < 0) ground = 0;

        Block(root.transform, sprite, "Floor_46_50", new Vector2((45.9f + PitFrom) / 2f, FloorTop - 1.5f),
              new Vector2(PitFrom - 45.9f, 3f), Blue, ground);
        Block(root.transform, sprite, "Floor_70_78", new Vector2((PitTo + EndX) / 2f, FloorTop - 1.5f),
              new Vector2(EndX - PitTo, 3f), Blue, ground);
        Block(root.transform, sprite, "Ceiling_5", new Vector2((CeilFrom + CeilTo) / 2f, CeilBottom + 0.5f),
              new Vector2(CeilTo - CeilFrom, 1f), Blue, ground);

        GameObject border = GameObject.Find("Border_Right");
        if (border != null) border.transform.position = new Vector3(EndX + 0.25f, border.transform.position.y, 0f);

        GameObject door = GameObject.Find("Door");
        if (door != null) door.transform.position = new Vector3(DoorX, door.transform.position.y, door.transform.position.z);

        float zoneH = CeilBottom - FloorTop;
        Zone(root.transform, sprite, "Zone_Flip", new Vector2(48.5f, FloorTop + zoneH / 2f), new Vector2(1f, zoneH),
             -1f, "ГРАВИТАЦИЯ ПЕРЕВЁРНУТА", new Color(1f, 0.3f, 0.9f));
        Zone(root.transform, sprite, "Zone_Normal", new Vector2(71.5f, FloorTop + zoneH / 2f), new Vector2(1f, zoneH),
             1f, "ОБЫЧНАЯ ГРАВИТАЦИЯ", new Color(1f, 0.6f, 0.2f));

        Flag(root.transform, sprite, "Checkpoint_4", new Vector2(47f, FloorTop + 0.4f));
        Flag(root.transform, sprite, "Checkpoint_5", new Vector2(74.5f, FloorTop + 0.4f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Потолочный участок добавлен. Нажми Play.");
    }

    static void Zone(Transform parent, Sprite sprite, string name, Vector2 center, Vector2 size,
                     float scale, string text, Color color)
    {
        GameObject g = Block(parent, sprite, name, center, size, new Color(color.r, color.g, color.b, 0.18f), 0);
        g.GetComponent<BoxCollider2D>().isTrigger = true;
        g.GetComponent<SpriteRenderer>().sortingOrder = 0;
        GravityZone3 z = g.AddComponent<GravityZone3>();
        z.gravityScale = scale;
        z.bigText = text;
        z.color = color;
    }

    static void Flag(Transform parent, Sprite sprite, string name, Vector2 pos)
    {
        GameObject g = Block(parent, sprite, name, pos, new Vector2(0.15f, 0.8f), new Color(1f, 0.85f, 0.2f), 0);
        g.GetComponent<BoxCollider2D>().isTrigger = true;
        g.GetComponent<SpriteRenderer>().sortingOrder = 0;
        g.AddComponent<Checkpoint3>();
    }

    static GameObject Block(Transform parent, Sprite sprite, string name, Vector2 center, Vector2 size, Color color, int layer)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        Vector2 ss = sprite.bounds.size;
        go.transform.localScale = new Vector3(size.x / ss.x, size.y / ss.y, 1f);
        go.layer = layer;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 1;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = ss;
        return go;
    }
}