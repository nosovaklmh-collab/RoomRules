using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class TouchInput3
{
    public static bool left, right, jumpDown;
    public static float Horizontal { get { return (right ? 1f : 0f) - (left ? 1f : 0f); } }
}

public class TouchButton3 : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum Kind { Left, Right, Jump, Restart }
    public Kind kind;

    private static Sprite circle;

    void Awake()
    {
        Image img = GetComponent<Image>();
        if (img != null)
        {
            img.sprite = GetCircle();
            img.preserveAspect = true;
            img.color = new Color(1f, 1f, 1f, 0.4f);
        }
    }

    static Sprite GetCircle()
    {
        if (circle != null) return circle;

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
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }

    public void OnPointerDown(PointerEventData e)
    {
        switch (kind)
        {
            case Kind.Left: TouchInput3.left = true; break;
            case Kind.Right: TouchInput3.right = true; break;
            case Kind.Jump: TouchInput3.jumpDown = true; break;
            case Kind.Restart:
                RespawnManager3 rm = FindFirstObjectByType<RespawnManager3>();
                if (rm != null) rm.Respawn();
                break;
        }
    }

    public void OnPointerUp(PointerEventData e) { Release(); }
    public void OnPointerExit(PointerEventData e) { Release(); }
    void OnDisable() { Release(); }

    void Release()
    {
        if (kind == Kind.Left) TouchInput3.left = false;
        if (kind == Kind.Right) TouchInput3.right = false;
    }
}