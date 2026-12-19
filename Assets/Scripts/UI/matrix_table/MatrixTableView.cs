using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MatrixTable
{
    public sealed class MatrixTableView : MonoBehaviour
    {
        [Header("1. Основная область таблицы")]
        [Tooltip("ScrollRect компонента BodyScrollView — прокрутка тела матрицы.")]
        [SerializeField] private ScrollRect bodyScrollRect;
        [Tooltip("BodyContent внутри Viewport — сюда создаются видимые ячейки.")]
        [SerializeField] private RectTransform bodyContent;

        [Header("2. Заголовки строк и столбцов")]
        [Tooltip("ColumnHeaderContent внутри ColumnHeaderViewport.")]
        [SerializeField] private RectTransform columnHeaderContent;
        [Tooltip("RowHeaderContent внутри RowHeaderViewport.")]
        [SerializeField] private RectTransform rowHeaderContent;

        [Header("3. Префабы ячеек")]
        [Tooltip("Префаб MatrixCell из папки Prefabs.")]
        [SerializeField] private MatrixTableCell cellPrefab;
        [Tooltip("Префаб MatrixHeaderCell из папки Prefabs.")]
        [SerializeField] private MatrixTableHeaderCell headerPrefab;

        [Header("4. Информационные надписи")]
        [Tooltip("TMP-текст TitleText — название матрицы.")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("TMP-текст SizeText — размер матрицы.")]
        [SerializeField] private TMP_Text sizeText;

        [Header("5. Размеры ячеек и заголовков")]
        [SerializeField, Min(24)] private float cellWidth = 58f;
        [SerializeField, Min(20)] private float cellHeight = 34f;
        [SerializeField, Min(80)] private float rowHeaderWidth = 230f;
        [SerializeField, Min(40)] private float columnHeaderHeight = 58f;

        [Header("6. Цвета")]
        [SerializeField] private Color zeroColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color nonZeroColor = new Color(0.84f, 0.92f, 0.87f, 1f);
        [SerializeField] private Color headerColor = new Color(0.88f, 0.91f, 0.95f, 1f);
        [SerializeField] private Color textColor = new Color(0.12f, 0.14f, 0.18f, 1f);

        private int[,] matrix;
        private string[] vertexNames;
        private readonly List<MatrixTableCell> visibleCells = new List<MatrixTableCell>();
        private readonly List<MatrixTableHeaderCell> columnHeaders = new List<MatrixTableHeaderCell>();
        private readonly List<MatrixTableHeaderCell> rowHeaders = new List<MatrixTableHeaderCell>();
        private bool layoutInitialized;
        private bool hasData;
        private int lastMatrixSize = -1;
        private bool editable;
        private Action<int,int,string> onCellEdited;
        private int previousFirstRow = -1;
        private int previousFirstColumn = -1;
        private int previousVisibleRows = -1;
        private int previousVisibleColumns = -1;

        private void Awake()
        {
            if (bodyScrollRect != null)
                bodyScrollRect.onValueChanged.AddListener(OnScrollChanged);
        }

        private void OnDestroy()
        {
            if (bodyScrollRect != null)
                bodyScrollRect.onValueChanged.RemoveListener(OnScrollChanged);
        }

        public void SetData(int[,] sourceMatrix, string[] names, string title)
        {
            if (sourceMatrix == null || sourceMatrix.GetLength(0) == 0 ||
                sourceMatrix.GetLength(0) != sourceMatrix.GetLength(1))
            {
                Debug.LogError("MatrixTableView: требуется непустая квадратная матрица.");
                return;
            }

            int n = sourceMatrix.GetLength(0);
            if (names == null || names.Length != n)
            {
                Debug.LogError("MatrixTableView: число названий вершин должно совпадать с размером матрицы.");
                return;
            }

            if (bodyScrollRect == null || bodyContent == null ||
                columnHeaderContent == null || rowHeaderContent == null ||
                cellPrefab == null || headerPrefab == null)
            {
                Debug.LogError("MatrixTableView: не все ссылки назначены в Inspector.");
                return;
            }

            bool sizeChanged = !hasData || lastMatrixSize != n;
            bool namesChanged = sizeChanged || vertexNames == null;
            if (!namesChanged)
            {
                for (int i = 0; i < n; i++)
                    if (!string.Equals(vertexNames[i], names[i], StringComparison.Ordinal))
                    { namesChanged = true; break; }
            }

            matrix = sourceMatrix;
            vertexNames = (string[])names.Clone();
            hasData = true;
            lastMatrixSize = n;

            if (titleText != null) titleText.text = title;
            if (sizeText != null) sizeText.text = n + " × " + n;

            if (namesChanged) RebuildHeaders();
            previousFirstRow = previousFirstColumn = -1;
            previousVisibleRows = previousVisibleColumns = -1;

            if (!layoutInitialized)
            {
                Canvas.ForceUpdateCanvases();
                layoutInitialized = true;
            }
            if (sizeChanged) bodyScrollRect.normalizedPosition = new Vector2(0f, 1f);
            SyncHeaders();
            RefreshVisibleCells(true);
        }

        public void SetEditable(bool canEdit, Action<int,int,string> callback) { editable = canEdit; onCellEdited = callback; RefreshVisibleCells(true); }

        public void RefreshData()
        {
            if (matrix != null)
                RefreshVisibleCells(true);
        }

        private void RebuildHeaders()
        {
            int n = matrix.GetLength(0);
            SetContentSize(bodyContent, n * cellWidth, n * cellHeight);
            SetContentSize(columnHeaderContent, n * cellWidth, columnHeaderHeight);
            SetContentSize(rowHeaderContent, rowHeaderWidth, n * cellHeight);

            while (columnHeaders.Count < n)
                columnHeaders.Add(Instantiate(headerPrefab, columnHeaderContent));
            while (rowHeaders.Count < n)
                rowHeaders.Add(Instantiate(headerPrefab, rowHeaderContent));

            for (int i = 0; i < columnHeaders.Count; i++)
            {
                bool active = i < n;
                columnHeaders[i].gameObject.SetActive(active);
                rowHeaders[i].gameObject.SetActive(active);
                if (!active) continue;

                // В узком заголовке столбца оставляем только номер; полное имя видно слева.
                string columnLabel = (i + 1).ToString();
                string rowLabel = (i + 1) + " — " + vertexNames[i];
                MatrixTableHeaderCell column = columnHeaders[i];
                column.Configure(columnLabel, cellWidth, columnHeaderHeight, headerColor, textColor);
                SetTopLeftPosition(column.RectTransform, i * cellWidth, 0f);

                MatrixTableHeaderCell row = rowHeaders[i];
                row.Configure(rowLabel, rowHeaderWidth, cellHeight, headerColor, textColor);
                SetTopLeftPosition(row.RectTransform, 0f, i * cellHeight);
            }
        }

        private void OnScrollChanged(Vector2 _)
        {
            SyncHeaders();
            RefreshVisibleCells(false);
        }

        private void SyncHeaders()
        {
            if (bodyContent == null) return;
            Vector2 p = bodyContent.anchoredPosition;
            if (columnHeaderContent != null)
                columnHeaderContent.anchoredPosition = new Vector2(p.x, 0f);
            if (rowHeaderContent != null)
                rowHeaderContent.anchoredPosition = new Vector2(0f, p.y);
        }

        private void RefreshVisibleCells(bool force)
        {
            if (matrix == null || bodyScrollRect == null || bodyContent == null) return;

            RectTransform viewport = bodyScrollRect.viewport != null
                ? bodyScrollRect.viewport
                : (RectTransform)bodyScrollRect.transform;

            Vector2 p = bodyContent.anchoredPosition;
            int n = matrix.GetLength(0);
            int firstColumn = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, -p.x) / cellWidth), 0, n - 1);
            int firstRow = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, p.y) / cellHeight), 0, n - 1);
            int visibleColumns = Mathf.Min(Mathf.CeilToInt(viewport.rect.width / cellWidth) + 2, n - firstColumn);
            int visibleRows = Mathf.Min(Mathf.CeilToInt(viewport.rect.height / cellHeight) + 2, n - firstRow);

            if (!force && firstRow == previousFirstRow && firstColumn == previousFirstColumn &&
                visibleRows == previousVisibleRows && visibleColumns == previousVisibleColumns)
                return;

            previousFirstRow = firstRow;
            previousFirstColumn = firstColumn;
            previousVisibleRows = visibleRows;
            previousVisibleColumns = visibleColumns;

            int required = visibleRows * visibleColumns;
            while (visibleCells.Count < required)
                visibleCells.Add(Instantiate(cellPrefab, bodyContent));

            int index = 0;
            for (int r = 0; r < visibleRows; r++)
            {
                for (int c = 0; c < visibleColumns; c++)
                {
                    int row = firstRow + r;
                    int column = firstColumn + c;
                    MatrixTableCell cell = visibleCells[index++];
                    cell.gameObject.SetActive(true);
                    cell.Configure(cellWidth, cellHeight, matrix[row, column], zeroColor, nonZeroColor, textColor, row, column, editable, onCellEdited);
                    SetTopLeftPosition(cell.RectTransform, column * cellWidth, row * cellHeight);
                }
            }

            for (; index < visibleCells.Count; index++)
                visibleCells[index].gameObject.SetActive(false);
        }

        private static void SetContentSize(RectTransform rect, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void SetTopLeftPosition(RectTransform rect, float x, float y)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        private static void DestroyChildren(RectTransform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(child);
                else UnityEngine.Object.DestroyImmediate(child);
            }
        }
    }
}
