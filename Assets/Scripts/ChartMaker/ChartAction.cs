using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ChartAction : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerMoveHandler,
    IPointerClickHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IScrollHandler
{
    private enum PositionCorrectionMode
    {
        None = 0,
        Left = 1,
        Right = 2,
        Special = 3
    }

    [SerializeField] private Camera inputCamera;
    [SerializeField] private ChartScroll chartScroll;
    [SerializeField] private PositionCorrectionMode positionCorrectionMode;
    [SerializeField, Min(0f)] private float inputPaddingBelowJudgeLine;

    private BoxCollider2D chartCollider;
    private Vector2 placementMin;
    private Vector2 placementMax;

    public Vector2 LastNormalizedPosition { get; private set; }
    public bool IsHovered { get; private set; }
    public bool IsSpecialField =>
        positionCorrectionMode == PositionCorrectionMode.Special;
    public bool? PositionCorrection => positionCorrectionMode switch
    {
        PositionCorrectionMode.Left => false,
        PositionCorrectionMode.Right => true,
        _ => null
    };

    public event Action<ChartAction> PointerEntered;
    public event Action<ChartAction> PointerExited;
    public event Action<ChartAction, Vector2, bool?> NormalizedPositionChanged;
    public event Action<ChartAction, Vector2, bool?> PositionClicked;
    public event Action<ChartAction, Vector2, bool?> DragStarted;
    public event Action<ChartAction, Vector2, bool?> PositionDragged;
    public event Action<ChartAction, Vector2, bool?> DragEnded;

    private void Awake()
    {
        chartCollider = GetComponent<BoxCollider2D>();
        Vector2 halfSize = chartCollider.size * 0.5f;
        placementMin = chartCollider.offset - halfSize;
        placementMax = chartCollider.offset + halfSize;
        if (inputPaddingBelowJudgeLine > 0f && TryGetComponent(out Graphic graphic))
        {
            Vector4 padding = graphic.raycastPadding;
            padding.y -= inputPaddingBelowJudgeLine;
            graphic.raycastPadding = padding;
        }

        if (!inputCamera)
        {
            inputCamera = Camera.main;
        }

        if (!chartScroll)
        {
            chartScroll = FindFirstObjectByType<ChartScroll>();
        }

        if (!inputCamera)
        {
            Debug.LogError("ChartAction requires an input camera.", this);
            enabled = false;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!TryUpdatePosition(eventData.position))
        {
            return;
        }

        IsHovered = true;
        NotifyPositionChanged();
        PointerEntered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsHovered = false;
        PointerExited?.Invoke(this);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!IsHovered || !TryUpdatePosition(eventData.position))
        {
            return;
        }

        NotifyPositionChanged();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        TryReadPosition(eventData.position);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !TryUpdatePosition(eventData.pressPosition, true))
        {
            return;
        }

        DragStarted?.Invoke(
            this,
            LastNormalizedPosition,
            PositionCorrection);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !TryUpdatePosition(eventData.position, false))
        {
            return;
        }

        PositionDragged?.Invoke(
            this,
            LastNormalizedPosition,
            PositionCorrection);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        TryUpdatePosition(eventData.position, false);
        DragEnded?.Invoke(
            this,
            LastNormalizedPosition,
            PositionCorrection);
    }

    public void OnScroll(PointerEventData eventData)
    {
        chartScroll?.RequestPointerScroll(eventData);
        eventData.Use();
    }

    private void OnDisable()
    {
        if (!IsHovered)
        {
            return;
        }

        IsHovered = false;
        PointerExited?.Invoke(this);
    }

    /// <summary>
    /// 화면 좌표를 이 입력 영역 내부의 0~1 좌표로 변환하고 클릭 이벤트를 보냅니다.
    /// </summary>
    public bool TryReadPosition(Vector2 screenPosition)
    {
        if (!TryUpdatePosition(screenPosition))
        {
            return false;
        }

        PositionClicked?.Invoke(
            this,
            LastNormalizedPosition,
            PositionCorrection);
        return true;
    }

    private void NotifyPositionChanged()
    {
        NormalizedPositionChanged?.Invoke(
            this,
            LastNormalizedPosition,
            PositionCorrection);
    }

    private bool TryUpdatePosition(
        Vector2 screenPosition,
        bool requireInsideInputArea = true)
    {
        // Input modules can flush pointer events after cameras have been suspended or destroyed.
        if (!isActiveAndEnabled || !inputCamera || !inputCamera.isActiveAndEnabled || !chartCollider)
        {
            return false;
        }

        Ray ray = inputCamera.ScreenPointToRay(screenPosition);
        Plane colliderPlane = new Plane(transform.forward, transform.position);

        if (!colliderPlane.Raycast(ray, out float distance))
        {
            return false;
        }

        Vector3 localPosition = transform.InverseTransformPoint(ray.GetPoint(distance));
        if (requireInsideInputArea && (!chartCollider.enabled ||
            localPosition.x < placementMin.x || localPosition.x > placementMax.x ||
            localPosition.y < placementMin.y - inputPaddingBelowJudgeLine || localPosition.y > placementMax.y))
        {
            return false;
        }

        // Normalize against the original chart area so the extra space maps to Y=0.
        LastNormalizedPosition = new Vector2(
            Mathf.InverseLerp(placementMin.x, placementMax.x, localPosition.x),
            Mathf.InverseLerp(placementMin.y, placementMax.y, localPosition.y));
        return true;
    }
}
