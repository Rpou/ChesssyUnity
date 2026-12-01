using UnityEngine;

public class ResponsiveGameLayout : MonoBehaviour
{
    private const float Padding = 12f;
    private const float Gap = 12f;
    private const float EvaluationWidth = 40f;
    private const float ResultLineHeight = 36f;

    [SerializeField] private Camera boardCamera;
    [SerializeField] private SpriteRenderer board;
    [SerializeField] private RectTransform evaluationBar;
    [SerializeField] private RectTransform moveLog;
    [SerializeField] private RectTransform winnerText;
    [SerializeField] private RectTransform restartText;

    private RectTransform canvasRect;
    private Vector2 previousSize;

    private void Awake()
    {
        canvasRect = (RectTransform)transform;
    }

    private void LateUpdate()
    {
        UpdateLayout();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (canvasRect != null && isActiveAndEnabled)
        {
            UpdateLayout();
        }
    }

    private void UpdateLayout()
    {
        Vector2 size = canvasRect.rect.size;
        if (size == previousSize || size.x <= 0f || size.y <= 0f)
        {
            return;
        }

        previousSize = size;
        ArrangeLayout(size);
    }

    private void ArrangeLayout(Vector2 size)
    {
        float width = size.x - 2f * Padding;
        float height = size.y - 2f * Padding;
        bool logBesideBoard = width >= height * 1.25f;
        float sideWidth = logBesideBoard ? Mathf.Min(280f, width * 0.3f) + Gap : 0f;
        float belowHeight = logBesideBoard ? 0f : Mathf.Min(220f, height * 0.3f) + Gap;
        float resultsHeight = 2f * ResultLineHeight;
        float boardSize = Mathf.Min(width - EvaluationWidth - Gap - sideWidth,
            height - resultsHeight - belowHeight);
        float boardGroupWidth = EvaluationWidth + Gap + boardSize;
        float left = -(boardGroupWidth + sideWidth) * 0.5f;
        float top = (boardSize + resultsHeight + belowHeight) * 0.5f;
        var boardCenter = new Vector2(left + EvaluationWidth + Gap + boardSize * 0.5f,
            top - boardSize * 0.5f);

        Place(evaluationBar, left + EvaluationWidth * 0.5f, boardCenter.y, EvaluationWidth, boardSize);
        float boardBottom = top - boardSize;
        Place(winnerText, boardCenter.x, boardBottom - ResultLineHeight * 0.5f, boardSize, ResultLineHeight);
        Place(restartText, boardCenter.x, boardBottom - ResultLineHeight * 1.5f, boardSize, ResultLineHeight);

        if (logBesideBoard)
        {
            float logWidth = sideWidth - Gap;
            Place(moveLog, left + boardGroupWidth + Gap + logWidth * 0.5f, boardCenter.y, logWidth, boardSize);
        }
        else
        {
            float logHeight = belowHeight - Gap;
            Place(moveLog, 0f, boardBottom - resultsHeight - Gap - logHeight * 0.5f, boardGroupWidth, logHeight);
        }

        // Match the world-space board to the space reserved for it on the canvas.
        Bounds bounds = board.bounds;
        float worldUnitsPerCanvasUnit = bounds.size.x / boardSize;
        boardCamera.orthographicSize = size.y * worldUnitsPerCanvasUnit * 0.5f;
        boardCamera.transform.position = new Vector3(
            bounds.center.x - boardCenter.x * worldUnitsPerCanvasUnit,
            bounds.center.y - boardCenter.y * worldUnitsPerCanvasUnit,
            boardCamera.transform.position.z);
    }

    private static void Place(RectTransform element, float x, float y, float width, float height)
    {
        element.anchoredPosition = new Vector2(x, y);
        element.sizeDelta = new Vector2(width, height);
    }
}
