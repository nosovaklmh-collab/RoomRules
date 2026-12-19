using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Editor-only helper. Run it ONCE with the Level2 scene open: Tools -> Build Level2 Hard Puzzle.
// It is safe to run again: it removes what it built last time and rebuilds from scratch.
//
// Puzzle (numbers are derived from the project: gravity -9.81, Level2 jumpForce 5):
//   normal gravity jump height = 1.27, low gravity (0.3) jump height = 4.25
//   1. The lever (gravity button) is moved to the START zone. Walking over it switches Normal <-> Low.
//   2. A tall wall (top 2.95 above floor) blocks the way. Only a LOW gravity jump clears it.
//   3. In the middle zone the player has to push the Box right until it stops at a low stopper.
//   4. The door platform is 4.6 above the floor: a low jump from the floor reaches 4.25 (not enough),
//      a low jump from the top of the Box reaches 5.4 (enough). So: Low gravity + Box are both required.
//   5. The stopper and the wall are on the Default layer, so the player cannot jump off them
//      (no shortcut), and the stopper keeps the Box from being pushed under the platform (no soft-lock).
public static class Level2HardBuilder
{
    // ---------- numbers you can tune (world units) ----------
    const float FloorTop      = -2.75f; // top surface of the floor
    const float WallX         = -2.5f;  // tall wall between start zone and middle zone
    const float WallTop       = 0.2f;   // top of the wall (2.95 above the floor)
    const float WallWidth     = 0.5f;
    const float StopperX      = 3.0f;   // low block that stops the Box
    const float StopperHeight = 0.6f;
    const float StopperWidth  = 0.4f;
    const float ButtonX       = -5.0f;  // lever / gravity button position
    const float PlayerStartX  = -7.5f;
    const float BoxStartX     = 0.0f;
    const float PlatformTop   = 1.85f;  // top surface of the door platform

    [MenuItem("Tools/Build Level2 Hard Puzzle")]
    static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Level2")
        {
            EditorUtility.DisplayDialog("Level2 Hard Puzzle",
                "Open the Level2 scene first (Assets/Scenes/Level2), then run this again.", "OK");
            return;
        }

        Sprite sprite = GetSprite();
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("Level2 Hard Puzzle", "Could not find a square sprite.", "OK");
            return;
        }

        // remove the result of a previous run
        GameObject old = GameObject.Find("HardPuzzle");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject("HardPuzzle");
        Undo.RegisterCreatedObjectUndo(root, "Build Level2 Hard Puzzle");

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) groundLayer = 0;

        // ---- new blocks (Default layer on purpose: the player can not jump off them) ----
        float wallHeight = WallTop - FloorTop;
        MakeBlock(root.transform, "Wall_Start",
            new Vector2(WallX, FloorTop + wallHeight / 2f),
            new Vector2(WallWidth, wallHeight),
            new Color(0.35f, 0.55f, 0.9f), 0, sprite);

        MakeBlock(root.transform, "Box_Stopper",
            new Vector2(StopperX, FloorTop + StopperHeight / 2f),
            new Vector2(StopperWidth, StopperHeight),
            new Color(0.35f, 0.55f, 0.9f), 0, sprite);

        // ---- move the existing objects ----
        GameObject button = GameObject.Find("GravityButton");
        if (button != null)
        {
            Vector3 delta = new Vector3(ButtonX - button.transform.position.x, 0f, 0f);
            Undo.RecordObject(button.transform, "Move GravityButton");
            button.transform.position += delta;

            // the 3D lever model is a separate object, move it by the same amount
            GameObject leverModel = GameObject.Find("lever_floor_base_blue");
            if (leverModel != null)
            {
                Undo.RecordObject(leverModel.transform, "Move lever model");
                leverModel.transform.position += delta;
            }
        }
        else Debug.LogWarning("GravityButton not found - move it to x = " + ButtonX + " by hand.");

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            Undo.RecordObject(player.transform, "Move Player");
            player.transform.position = new Vector3(PlayerStartX, -2f, 0f);
        }

        GameObject box = GameObject.Find("Box");
        if (box != null)
        {
            Undo.RecordObject(box.transform, "Move Box");
            box.transform.position = new Vector3(BoxStartX, -2f, 0f);
            box.layer = groundLayer; // the player must be able to jump off the Box
        }
        else Debug.LogWarning("Box not found.");

        GameObject platform = GameObject.Find("Platform_Door");
        GameObject door = GameObject.Find("Door");
        if (platform != null)
        {
            float oldTop = platform.transform.position.y + platform.transform.localScale.y / 2f;
            float shift = PlatformTop - oldTop;

            Undo.RecordObject(platform.transform, "Raise Platform_Door");
            platform.transform.position += new Vector3(0f, shift, 0f);

            if (door != null)
            {
                Undo.RecordObject(door.transform, "Raise Door");
                door.transform.position += new Vector3(0f, shift, 0f);
            }
        }
        else Debug.LogWarning("Platform_Door not found.");

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("Level2 hard puzzle built. Save the scene (Cmd/Ctrl+S) and test it.");
    }

    static GameObject MakeBlock(Transform parent, string name, Vector2 center, Vector2 size,
                                Color color, int layer, Sprite sprite)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);

        Vector2 spriteSize = sprite.bounds.size;
        go.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        go.layer = layer;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 1;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = spriteSize;
        col.offset = Vector2.zero;
        return go;
    }

    // A sprite that lives in an asset file, so it is saved with the scene
    // (sprites created at runtime from a Texture2D are NOT saved - that was the "transparent Box" bug).
    static Sprite GetSprite()
    {
        GameObject box = GameObject.Find("Box");
        if (box != null)
        {
            SpriteRenderer sr = box.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }

        Sprite builtin = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png");
        if (builtin != null) return builtin;

        const string path = "Assets/Level2/WhiteSquare.png";
        if (!System.IO.File.Exists(path))
        {
            Texture2D tex = new Texture2D(4, 4);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}