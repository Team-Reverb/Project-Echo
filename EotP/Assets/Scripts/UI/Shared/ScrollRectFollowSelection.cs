using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(ScrollRect))]
public class ScrollRectFollowSelection : MonoBehaviour
{
    [SerializeField] private float scrollSpeed = 12f;

    private ScrollRect scrollRect;
    private RectTransform content;
    private RectTransform viewport;
    private GameObject lastSelected;
    private bool scrolling;
    private float target;

    void Awake()
    {
        scrollRect = GetComponent<ScrollRect>();
        content = scrollRect.content;
        viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)transform;
    }

    // Update is called once per frame
    void Update()
    {
        if (EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != lastSelected)
        {
            lastSelected = selected;
            StartScrollTo(selected);
        }

        if (scrolling) ScrollTowardTarget();
    }

    void StartScrollTo(GameObject selected)
    {
        if (selected == null || content == null) return;
        if (!selected.transform.IsChildOf(content)) return;

        RectTransform item = selected.transform as RectTransform;
        if (item == null) return;

        Vector2 center = content.InverseTransformPoint(item.TransformPoint(item.rect.center));

        if (scrollRect.horizontal)
        {
            float scrollable = content.rect.width - viewport.rect.width;
            if (scrollable <= 0f) return;

            float fromLeft = center.x - content.rect.xMin;
            target = Mathf.Clamp01((fromLeft - viewport.rect.width / 2f) / scrollable);
        }
        else
        {
            float scrollable = content.rect.height - viewport.rect.height;
            if (scrollable <= 0f) return;

            float fromTop = content.rect.yMax - center.y;
            target = 1f - Mathf.Clamp01((fromTop - viewport.rect.height / 2f) / scrollable);
        }

        scrolling = true;
    }

    void ScrollTowardTarget()
    {
        bool horizontal = scrollRect.horizontal;
        float current = horizontal ? scrollRect.horizontalNormalizedPosition : scrollRect.verticalNormalizedPosition;
        float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-scrollSpeed * Time.unscaledDeltaTime));

        if (Mathf.Abs(next - target) < 0.001f)
        {
            next = target;
            scrolling = false;
        }

        if (horizontal) scrollRect.horizontalNormalizedPosition = next;
        else scrollRect.verticalNormalizedPosition = next;
    }
}
