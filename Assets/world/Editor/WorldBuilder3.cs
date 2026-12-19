using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class WorldBuilder3
{
    const float FloorTop = -2.75f;
    const float StartX   = -7.5f;
    const float LeverX   = -5.0f;
    const float Wall1X = -2.0f, Wall1Top = 0.2f;
    const float PitFrom = 3.0f, PitTo = 8.0f;
    const float Box1X = 14f, Stopper1X = 18f, Plat1From = 18.5f, Plat1To = 23.5f, Plat1Top = 1.85f;
    const float Box2X = 30f, Wall2X = 34f, Wall2Top = 1.9f;
    const float DoorX = 42f;
    const float WorldEnd = 46f;

    static readonly Color Blue = new Color(0.35f, 0.55f, 0.9f);

    [MenuItem("Tools/Build World (one long level)")]
    static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "Level2")
        {
      if (!EditorSceneManager.SaveOpenScenes()) return;

            string src = scene.path;
            string dst = src.Replace("Level2.unity", "World.unity");
            if (!System.IO.File.Exists(dst)) AssetDatabase.CopyAsset(src, dst);
            scene = EditorSceneManager.OpenScene(dst, OpenSceneMode.Single);
        }
        else if (scene.name != "World")
        {
            EditorUtility.DisplayDialog("World", "Открой сцену Level2 (или World) и запусти снова.", "OK");
            return;
        }

        GameObject boxObj = GameObject.Find("Box");
        Sprite sprite = null;
        if (boxObj != null && boxObj.GetComponent<SpriteRenderer>() != null)
            sprite = boxObj.GetComponent<SpriteRenderer>().sprite;
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("World", "Не нашла Box со спрайтом в сцене.", "OK");
            return;
        }

        GameObject old = GameObject.Find("WorldPuzzle");
        if (old != null) Object.DestroyImmediate(old);
        foreach (string n in new[] { "Box_World2" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!g.scene.IsValid() || g.scene != scene) continue;
            if (g.name == "floor" || g.name == "floor (1)" || g.name == "Platform_Door" ||
                g.name.StartsWith("platform_6x2x2"))
                g.SetActive(false);
        }

        GameObject root = new GameObject("WorldPuzzle");
        int ground = LayerMask.NameToLayer("Ground");
        if (ground < 0) ground = 0;

        Floor(root.transform, sprite, ground, -10f, PitFrom);
        Floor(root.transform, sprite, ground, PitTo, WorldEnd);
        Block(root.transform, sprite, "Border_Left", new Vector2(-10.25f, 0f), new Vector2(0.5f, 12f), Blue, 0);
        Block(root.transform, sprite, "Border_Right", new Vector2(WorldEnd + 0.25f, 0f), new Vector2(0.5f, 12f), Blue, 0);

        float h1 = Wall1Top - FloorTop;
        Block(root.transform, sprite, "Wall_1", new Vector2(Wall1X, FloorTop + h1 / 2f), new Vector2(0.5f, h1), Blue, 0);

        Block(root.transform, sprite, "Stopper_1", new Vector2(Stopper1X, FloorTop + 0.3f), new Vector2(0.4f, 0.6f), Blue, 0);
        Block(root.transform, sprite, "Platform_1", new Vector2((Plat1From + Plat1To) / 2f, Plat1Top - 0.25f),
              new Vector2(Plat1To - Plat1From, 0.5f), Blue, 0);
        float ph = Plat1Top - FloorTop - 0.5f;
        Block(root.transform, sprite, "Platform_1_Support", new Vector2(Plat1From - 0.25f, FloorTop + ph / 2f),
              new Vector2(0.5f, ph), Blue, 0);

        float h2 = Wall2Top - FloorTop;
        Block(root.transform, sprite, "Wall_2", new Vector2(Wall2X, FloorTop + h2 / 2f), new Vector2(0.5f, h2), Blue, 0);

        Flag(root.transform, sprite, "Checkpoint_Start", new Vector2(StartX, FloorTop + 0.4f));
        Flag(root.transform, sprite, "Checkpoint_2", new Vector2(PitTo + 1.5f, FloorTop + 0.4f));
        Flag(root.transform, sprite, "Checkpoint_3", new Vector2(Plat1To + 2f, FloorTop + 0.4f));

        GameObject button = GameObject.Find("GravityButton");
        if (button != null)
        {
            float dx = LeverX - button.transform.position.x;
            button.transform.position += new Vector3(dx, 0f, 0f);
            GameObject model = GameObject.Find("lever_floor_base_blue");
            if (model != null) model.transform.position += new Vector3(dx, 0f, 0f);
        }
        else Debug.LogWarning("GravityButton не найден");

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.position = new Vector3(StartX, -2f, 0f);
            RespawnManager3 rm = player.GetComponent<RespawnManager3>();
            if (rm == null) rm = player.AddComponent<RespawnManager3>();
            rm.spawnPoint = new Vector2(StartX, -2f);
            rm.killY = -7f;
        }

        boxObj.transform.position = new Vector3(Box1X, -2f, 0f);
        boxObj.layer = ground;
        GameObject box2 = Object.Instantiate(boxObj);
        box2.name = "Box_World2";
        box2.transform.position = new Vector3(Box2X, -2f, 0f);

        GameObject door = GameObject.Find("Door");
        if (door != null)
        {
            door.transform.position = new Vector3(DoorX, FloorTop + 0.9f, door.transform.position.z);
            LevelExit exit = door.GetComponent<LevelExit>();
            if (exit != null) exit.nextSceneName = "Level1";
        }

        Camera cam = Camera.main;
        if (cam != null && player != null)
        {
            cam.orthographic = true;
            CameraFollow3 cf = cam.GetComponent<CameraFollow3>();
            if (cf == null) cf = cam.gameObject.AddComponent<CameraFollow3>();
            cf.player = player.transform;
            CameraFollow old1 = cam.GetComponent<CameraFollow>();
            if (old1 != null) old1.enabled = false;
        }

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool has = false;
        foreach (var s in list) if (s.path == scene.path) has = true;
        if (!has) { list.Add(new EditorBuildSettingsScene(scene.path, true)); EditorBuildSettings.scenes = list.ToArray(); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("World построен и сохранён. Нажми Play.");
    }

    static void Floor(Transform parent, Sprite sprite, int layer, float x0, float x1)
    {
        Block(parent, sprite, "Floor_" + x0 + "_" + x1,
              new Vector2((x0 + x1) / 2f, FloorTop - 1.5f), new Vector2(x1 - x0, 3f), Blue, layer);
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
