using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SpotNavigator;

public class HoverCursor : MonoBehaviour
{
    [Serializable]
    public class CursorEntry
    {
        public CursorType type;
        public Texture2D texture;
        public Vector2 hotspot = new Vector2(16, 16);   // half the image size = centered
    }

    public SpotNavigator nav;
    public List<CursorEntry> cursors = new List<CursorEntry>();
    public CursorType fallback = CursorType.Interact;   // for buttons that aren't exits (app icons)
    public Texture2D normalCursor;                      // optional, empty = system arrow

    static readonly List<RaycastResult> hits = new List<RaycastResult>();
    int shown = -2;

    void Update()
    {
        if (EventSystem.current == null) return;

        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);

        int want = -1;                                   // -1 = normal cursor
        if (hits.Count > 0)
        {
            var b = hits[0].gameObject.GetComponentInParent<Button>();
            if (b != null && b.interactable)
            {
                CursorType t;
                if (!nav.TryGetCursor(b, out t)) t = fallback;
                if (t != CursorType.Default) want = (int)t;
            }
        }

        if (want == shown) return;
        shown = want;

        if (want < 0) { Cursor.SetCursor(normalCursor, Vector2.zero, CursorMode.Auto); return; }

        var entry = cursors.Find(c => (int)c.type == want);
        if (entry != null && entry.texture != null)
            Cursor.SetCursor(entry.texture, entry.hotspot, CursorMode.Auto);
        else
            Cursor.SetCursor(normalCursor, Vector2.zero, CursorMode.Auto);
    }
}