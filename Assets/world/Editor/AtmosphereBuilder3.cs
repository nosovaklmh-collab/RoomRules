using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class AtmosphereBuilder3
{
    [MenuItem("Tools/Add Atmosphere (World)")]
    static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "World")
        {
            EditorUtility.DisplayDialog("Atmosphere", "Открой сцену World и запусти снова.", "OK");
            return;
        }

        GameObject canvas = GameObject.Find("Canvas");
        RoomRuleManager2 rule = Object.FindFirstObjectByType<RoomRuleManager2>();
        CameraFollow3 cam = Object.FindFirstObjectByType<CameraFollow3>();
        if (canvas == null || rule == null)
        {
            EditorUtility.DisplayDialog("Atmosphere", "Не нашла Canvas или RoomRuleManager.", "OK");
            return;
        }

        foreach (string n in new[] { "FlashPanel3", "BigRuleText3", "ModeFeedback3" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

        // шрифт берём у существующей русской надписи
        TMP_FontAsset font = null;
        foreach (TMP_Text t in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            string p = t.transform.parent != null ? t.transform.parent.name : "";
            if (p == "TouchControls3" || p == "Btn_Restart" || p == "FinishPanel3" || p == "Btn_Again"
                || t.name == "Title" || t.name == "Label") continue;
            font = t.font;
            break;
        }

        // вспышка на весь экран
        GameObject flashGo = new GameObject("FlashPanel3", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvas.transform, false);
        RectTransform fr = flashGo.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
        Image flashImg = flashGo.GetComponent<Image>();
        flashImg.color = new Color(1, 1, 1, 0);
        flashImg.raycastTarget = false;
        flashGo.transform.SetAsFirstSibling();

        // крупная надпись
        GameObject textGo = new GameObject("BigRuleText3", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(canvas.transform, false);
        RectTransform tr = textGo.GetComponent<RectTransform>();
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.75f);
        tr.sizeDelta = new Vector2(1600, 200);
        tr.anchoredPosition = Vector2.zero;
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 100;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1, 1, 1, 0);
        tmp.raycastTarget = false;
        if (font != null) tmp.font = font;

        // сам скрипт эффектов
        GameObject fb = new GameObject("ModeFeedback3");
        ModeFeedback3 mf = fb.AddComponent<ModeFeedback3>();
        mf.ruleManager = rule;
        mf.flash = flashImg;
        mf.bigText = tmp;
        mf.cam = cam;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Атмосфера добавлена. Нажми Play и коснись рычага.");
    }
}