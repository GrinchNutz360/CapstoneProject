using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HoverCursor : MonoBehaviour
{
    public Texture2D hoverCursor;                       // e.g. a hand or a small glowing dot
    public Vector2 hotspot = new Vector2(16, 16);       // the pixel that counts as the click point
    public Texture2D normalCursor;                      // optional, empty = system default

    static readonly List<RaycastResult> hits = new List<RaycastResult>();
    bool hovering;

    void Update()
    {
        if (EventSystem.current == null) return;

        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        hits.Clear();
        EventSystem.current.RaycastAll(data, hits);

        bool over = false;
        if (hits.Count > 0)
        {
            var b = hits[0].gameObject.GetComponentInParent<Button>();
            over = b != null && b.interactable;
        }

        if (over != hovering)
        {
            hovering = over;
            Cursor.SetCursor(over ? hoverCursor : normalCursor, over ? hotspot : Vector2.zero, CursorMode.Auto);
        }
    }
}