using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class FinishBuilder3
{
    [MenuItem("Tools/Add Finish Screen (World)")]
    static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "World")
        {
            EditorUtility.DisplayDialog("Finish", "Открой сцену World и запусти снова.", "OK");
            return;
        }

        GameObject canvas = GameObject.Find("Canvas");
        GameObject door = GameObject.Find("Door");
        if (canvas == null || door == null)
        {
            EditorUtility.DisplayDialog("Finish", "Не нашла Canvas или Door.", "OK");
            return;
        }

        GameObject old = GameObject.Find("FinishPanel3");
        if (old != null) Object.DestroyImmediate(old);

        // шрифт берём у уже существующей русской надписи
        TMP_FontAsset font = null;
        foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.transform.IsChildOf(canvas.transform) &&
                t.transform.parent != null && t.transform.parent.name != "TouchControls3" &&
                t.transform.parent.name != "Btn_Restart")
            {
                font = t.font;
                break;
            }
        }

        GameObject panel = new GameObject("FinishPanel3", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
        pr.offsetMin = Vector2.zero; pr.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        MakeText(panel.transform, "Title", "Уровень пройден!", 110, new Vector2(0.5f, 0.62f), new Vector2(1400, 200), font);

        GameObject btn = new GameObject("Btn_Again", typeof(RectTransform), typeof(Image), typeof(RestartScene3));
        btn.transform.SetParent(panel.transform, false);
        RectTransform br = btn.GetComponent<RectTransform>();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.35f);
        br.sizeDelta = new Vector2(520, 170);
        btn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.8f);
        MakeText(btn.transform, "Label", "Заново", 80, new Vector2(0.5f, 0.5f), new Vector2(500, 150), font)
            .color = Color.black;

        panel.SetActive(false);

        // дверь: убираем старый переход на Level1, ставим финальный экран
        LevelExit oldExit = door.GetComponent<LevelExit>();
        if (oldExit != null) Object.DestroyImmediate(oldExit);
        WorldExit3 exit = door.GetComponent<WorldExit3>();
        if (exit == null) exit = door.AddComponent<WorldExit3>();
        exit.finishPanel = panel;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Финальный экран добавлен. Дойди до двери в Play.");
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, int size,
                                    Vector2 anchor, Vector2 boxSize, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = boxSize;
        rt.anchoredPosition = Vector2.zero;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;
        return tmp;
    }
}