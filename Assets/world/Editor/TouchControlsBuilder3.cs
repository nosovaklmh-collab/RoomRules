using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class TouchControlsBuilder3
{
    [MenuItem("Tools/Add Touch Controls (World)")]
    static void Build()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "World")
        {
            EditorUtility.DisplayDialog("Touch", "Открой сцену World и запусти снова.", "OK");
            return;
        }

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Touch", "В сцене нет Canvas.", "OK");
            return;
        }

        GameObject old = GameObject.Find("TouchControls3");
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject("TouchControls3", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rr = root.GetComponent<RectTransform>();
        rr.anchorMin = Vector2.zero;
        rr.anchorMax = Vector2.one;
        rr.offsetMin = Vector2.zero;
        rr.offsetMax = Vector2.zero;

        MakeButton(root.transform, "Btn_Left", "<", TouchButton3.Kind.Left,
                   new Vector2(0, 0), new Vector2(60, 60), new Vector2(180, 180));
        MakeButton(root.transform, "Btn_Right", ">", TouchButton3.Kind.Right,
                   new Vector2(0, 0), new Vector2(270, 60), new Vector2(180, 180));
        MakeButton(root.transform, "Btn_Jump", "^", TouchButton3.Kind.Jump,
                   new Vector2(1, 0), new Vector2(-60, 60), new Vector2(220, 220));
        MakeButton(root.transform, "Btn_Restart", "R", TouchButton3.Kind.Restart,
                   new Vector2(1, 1), new Vector2(-40, -40), new Vector2(110, 110));

        GameObject player = GameObject.Find("Player");
        if (player != null && player.GetComponent<PlayerController2D3>() == null)
        {
            PlayerController2D2 o = player.GetComponent<PlayerController2D2>();
            PlayerController2D3 n = player.AddComponent<PlayerController2D3>();
            if (o != null)
            {
                n.moveSpeed = o.moveSpeed;
                n.jumpForce = o.jumpForce;
                n.groundLayer = o.groundLayer;
                n.groundCheck = o.groundCheck;
                n.groundCheckRadius = o.groundCheckRadius;
                n.animator = o.animator;
                n.ruleManager = o.ruleManager;
                n.visualRoot = o.visualRoot;
                Object.DestroyImmediate(o);
            }
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Кнопки добавлены. Нажми Play и пощёлкай мышкой по кнопкам.");
    }

    static Sprite GetCircleSprite()
    {
        const string path = "Assets/World/Circle3.png";
        if (!System.IO.File.Exists(path))
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01((r - d) / 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void MakeButton(Transform parent, string name, string label, TouchButton3.Kind kind,
                           Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TouchButton3));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = GetCircleSprite();
        img.preserveAspect = true;
        img.color = new Color(1f, 1f, 1f, 0.4f);
        go.GetComponent<TouchButton3>().kind = kind;

        GameObject t = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        t.transform.SetParent(go.transform, false);
        RectTransform tr = t.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = t.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 90;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }
}