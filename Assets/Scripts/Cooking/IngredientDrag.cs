using UnityEngine;
using UnityEngine.EventSystems;

public class IngredientDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rectTransform;
    private Canvas canvas;
    private Transform trayParent;
    private Vector2 trayPosition;
    private int traySiblingIndex;

    public RectTransform cookingArea;
    public bool IsPlaced { get; private set; }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        trayParent = transform.parent;
        trayPosition = rectTransform.anchoredPosition;
        traySiblingIndex = transform.GetSiblingIndex();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (canvas == null || cookingArea == null) return;
        if (transform.parent == trayParent)
        {
            trayPosition = rectTransform.anchoredPosition;
            traySiblingIndex = transform.GetSiblingIndex();
        }
        IsPlaced = false;
        transform.SetParent(canvas.transform, true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (canvas != null && cookingArea != null)
            rectTransform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (canvas == null || cookingArea == null) return;
        bool inside = RectTransformUtility.RectangleContainsScreenPoint(
            cookingArea,
            eventData.position,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera);

        if (inside)
        {
            transform.SetParent(cookingArea, true);
            IsPlaced = true;
        }
        else
        {
            transform.SetParent(trayParent, false);
            rectTransform.anchoredPosition = trayPosition;
            transform.SetSiblingIndex(traySiblingIndex);
            IsPlaced = false;
        }
    }
}
