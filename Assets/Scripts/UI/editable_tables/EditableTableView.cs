using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EditableGraphTables
{
    /// <summary>
    /// Таблица редактирования данных. Визуальный стиль задаётся централизованно здесь,
    /// поэтому создаваемые во время выполнения ячейки выглядят так же, как интерфейс сцены.
    /// </summary>
    public sealed class EditableTableView : MonoBehaviour
    {
        [Header("Ссылки UI")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform rowsRoot;
        [SerializeField] private TMP_InputField inputPrefab;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button addRowButton;
        [SerializeField] private Button removeLastRowButton;
        [SerializeField] private Button removeSelectedRowButton;
        [SerializeField] private TMP_Text messageText;

        [Header("Размеры таблицы")]
        [SerializeField, Min(28f)] private float rowHeight = 38f;
        [SerializeField, Min(90f)] private float columnWidth = 190f;
        [SerializeField] private bool fitColumnsToViewport = true;
        [SerializeField, Min(80f)] private float minColumnWidth = 150f;
        [SerializeField, Min(100f)] private float maxColumnWidth = 360f;
        [SerializeField, Min(8f)] private float cellFontSize = 14f;
        [SerializeField, Min(8f)] private float headerFontSize = 14f;
        [SerializeField, Min(0f)] private float cellPadding = 9f;

        [Header("Цветовая тема таблиц")]
        [SerializeField] private Color headerBackground = new Color(0.88f, 0.91f, 0.95f, 1f);
        [SerializeField] private Color headerText = new Color(0.12f, 0.17f, 0.25f, 1f);
        [SerializeField] private Color rowBackground = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color alternateRowBackground = new Color(0.96f, 0.97f, 0.98f, 1f);
        [SerializeField] private Color cellText = new Color(0.12f, 0.14f, 0.18f, 1f);
        [SerializeField] private Color cellBorder = new Color(0.82f, 0.85f, 0.89f, 1f);
        [SerializeField] private Color selectedCellBackground = new Color(0.88f, 0.93f, 1f, 1f);

        private readonly List<List<TMP_InputField>> fields = new List<List<TMP_InputField>>();
        private readonly List<TMP_InputField> headerFields = new List<TMP_InputField>();
        private readonly List<int> sourceRowIndices = new List<int>();
        private string[] headers = Array.Empty<string>();
        private Action onSave;
        private Action onAdd;
        private Action onRemove;
        private Action<string> reportMessage;
        private int selectedRow = -1;
        private int activeRowCount;
        private bool synchronizePackedMirror;
        private int packedMatrixSize;
        private bool synchronizingMirror;
        private float[] resolvedColumnWidths = Array.Empty<float>();

        public void Initialize(string title, string[] columnHeaders, List<string[]> rows,
            Action save, Action add, Action remove, bool syncPackedMirror = false,
            int matrixSize = 0, Action<string> report = null)
        {
            headers = columnHeaders ?? Array.Empty<string>();
            synchronizePackedMirror = syncPackedMirror;
            packedMatrixSize = matrixSize;
            reportMessage = report;
            onSave = save;
            onAdd = add;
            onRemove = remove;

            if (titleText != null) titleText.text = title;
            BindButton(saveButton, () => onSave?.Invoke());
            BindButton(addRowButton, () => onAdd?.Invoke());
            BindButton(removeLastRowButton, RemoveSelectedRow);
            BindButton(removeSelectedRowButton, RemoveSelectedRow);

            ResolveColumnWidths();
            sourceRowIndices.Clear();
            if (rows != null)
                for (int i = 0; i < rows.Count; i++) sourceRowIndices.Add(i);
            selectedRow = -1;
            Render(rows);
        }

        public List<string[]> ReadRows()
        {
            var result = new List<string[]>(activeRowCount);
            for (int rowIndex = 0; rowIndex < activeRowCount; rowIndex++)
            {
                List<TMP_InputField> row = fields[rowIndex];
                var values = new string[row.Count];
                for (int i = 0; i < row.Count; i++)
                    values[i] = row[i] != null ? row[i].text : string.Empty;
                result.Add(values);
            }
            return result;
        }

        public List<int> GetSourceRowIndices() => new List<int>(sourceRowIndices);

        public void SetMessage(string message)
        {
            if (reportMessage != null) reportMessage(message);
            else if (messageText != null) messageText.text = message;
            else Debug.Log(message);
        }

        public void Render(List<string[]> rows)
        {
            if (rowsRoot == null || inputPrefab == null)
            {
                Debug.LogError(name + ": назначьте RowsRoot и InputPrefab.");
                return;
            }

            ResolveColumnWidths();
            EnsureHeaderFields();
            int count = rows != null ? rows.Count : 0;
            activeRowCount = count;
            EnsureDataRows(count);

            for (int r = 0; r < fields.Count; r++)
            {
                bool active = r < count;
                List<TMP_InputField> rowFields = fields[r];
                for (int c = 0; c < rowFields.Count; c++)
                {
                    TMP_InputField field = rowFields[c];
                    field.gameObject.SetActive(active);
                    if (!active) continue;

                    string value = rows[r] != null && rows[r].Length > c ? rows[r][c] : string.Empty;
                    field.SetTextWithoutNotify(value ?? string.Empty);
                    ConfigureField(field, c, r, true);
                }
            }

            while (sourceRowIndices.Count < count) sourceRowIndices.Add(sourceRowIndices.Count);
            if (sourceRowIndices.Count > count) sourceRowIndices.RemoveRange(count, sourceRowIndices.Count - count);
            ResizeContent(count + 1);
            if (selectedRow >= count) selectedRow = -1;
            ApplySelectionStyle();
        }

        public void AppendRow(string[] values)
        {
            List<string[]> rows = ReadRows();
            rows.Add(values ?? Array.Empty<string>());
            sourceRowIndices.Add(-1);
            Render(rows);
            sourceRowIndices[sourceRowIndices.Count - 1] = -1;
        }

        private void ResolveColumnWidths()
        {
            resolvedColumnWidths = new float[headers.Length];
            float availableWidth = 0f;
            if (fitColumnsToViewport && rowsRoot != null && rowsRoot.parent is RectTransform parent)
                availableWidth = parent.rect.width;

            float width = columnWidth;
            if (availableWidth > 0f && headers.Length > 0)
                width = Mathf.Clamp(availableWidth / headers.Length, minColumnWidth, maxColumnWidth);

            for (int i = 0; i < resolvedColumnWidths.Length; i++)
                resolvedColumnWidths[i] = width;
        }

        private float GetColumnX(int column)
        {
            float x = 0f;
            for (int i = 0; i < column && i < resolvedColumnWidths.Length; i++) x += resolvedColumnWidths[i];
            return x;
        }

        private void EnsureHeaderFields()
        {
            while (headerFields.Count < headers.Length)
            {
                TMP_InputField field = Instantiate(inputPrefab, rowsRoot);
                field.gameObject.SetActive(true);
                field.interactable = false;
                headerFields.Add(field);
            }

            for (int c = 0; c < headerFields.Count; c++)
            {
                TMP_InputField field = headerFields[c];
                bool active = c < headers.Length;
                field.gameObject.SetActive(active);
                if (!active) continue;
                field.SetTextWithoutNotify(headers[c]);
                ConfigureField(field, c, -1, false);
            }
        }

        private void EnsureDataRows(int requiredRows)
        {
            while (fields.Count < requiredRows)
            {
                int rowIndex = fields.Count;
                var row = new List<TMP_InputField>(headers.Length);
                for (int c = 0; c < headers.Length; c++)
                {
                    TMP_InputField field = Instantiate(inputPrefab, rowsRoot);
                    field.gameObject.SetActive(true);
                    ConfigureField(field, c, rowIndex, true);
                    row.Add(field);

                    TMP_InputField captured = field;
                    field.onSelect.AddListener(_ => SelectField(captured));
                    if (synchronizePackedMirror && c == 0)
                        field.onEndEdit.AddListener(value => SynchronizePackedMirror(captured, value));
                }
                fields.Add(row);
            }
        }

        private void ConfigureField(TMP_InputField field, int column, int row, bool editable)
        {
            RectTransform rt = field.GetComponent<RectTransform>();
            float width = column < resolvedColumnWidths.Length ? resolvedColumnWidths[column] : columnWidth;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.sizeDelta = new Vector2(Mathf.Max(40f, width - 2f), rowHeight - 2f);
            rt.anchoredPosition = new Vector2(GetColumnX(column), row < 0 ? 0f : -(row + 1) * rowHeight);

            field.interactable = editable;
            field.readOnly = !editable;
            field.transition = Selectable.Transition.ColorTint;
            field.SetTextWithoutNotify(field.text ?? string.Empty);
            field.caretColor = cellText;
            field.selectionColor = new Color(0.35f, 0.57f, 0.82f, 0.35f);

            if (field.targetGraphic is Image image)
            {
                image.color = row < 0 ? headerBackground : (row % 2 == 0 ? rowBackground : alternateRowBackground);
                image.raycastTarget = true;
                image.preserveAspect = false;
            }

            if (field.textComponent != null)
            {
                TMP_Text text = field.textComponent;
                text.fontSize = row < 0 ? headerFontSize : cellFontSize;
                text.color = row < 0 ? headerText : cellText;
                text.fontStyle = row < 0 ? FontStyles.Bold : FontStyles.Normal;
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.enableAutoSizing = true;
                text.fontSizeMin = Mathf.Max(9f, (row < 0 ? headerFontSize : cellFontSize) - 2f);
                text.fontSizeMax = row < 0 ? headerFontSize : cellFontSize;
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.margin = new Vector4(cellPadding, 1f, cellPadding, 1f);
            }

            // У исходного шаблона не всегда есть визуальная граница, поэтому добавляем тонкий Outline.
            Outline outline = field.GetComponent<Outline>();
            if (outline == null) outline = field.gameObject.AddComponent<Outline>();
            outline.effectColor = cellBorder;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;
        }

        private void SelectField(TMP_InputField field)
        {
            for (int r = 0; r < activeRowCount; r++)
            {
                if (fields[r].Contains(field))
                {
                    selectedRow = r;
                    ApplySelectionStyle();
                    if (messageText != null) messageText.text = "Выбрана строка: " + (r + 1);
                    return;
                }
            }
        }

        private void ApplySelectionStyle()
        {
            for (int r = 0; r < activeRowCount; r++)
            {
                for (int c = 0; c < fields[r].Count; c++)
                {
                    TMP_InputField field = fields[r][c];
                    if (field == null || field.targetGraphic is not Image image) continue;
                    image.color = r == selectedRow ? selectedCellBackground :
                        (r % 2 == 0 ? rowBackground : alternateRowBackground);
                }
            }
        }

        private void RemoveSelectedRow()
        {
            if (selectedRow < 0 || selectedRow >= activeRowCount || fields[selectedRow].Count == 0 ||
                !fields[selectedRow][0].gameObject.activeSelf)
            {
                SetMessage("Сначала выберите строку, которую нужно удалить.");
                return;
            }

            List<string[]> rows = ReadRows();
            rows.RemoveAt(selectedRow);
            if (selectedRow < sourceRowIndices.Count) sourceRowIndices.RemoveAt(selectedRow);
            selectedRow = -1;
            Render(rows);
            SetMessage("Строка удалена из таблицы. Нажмите «Сохранить».");
        }

        private void SynchronizePackedMirror(TMP_InputField editedField, string rawValue)
        {
            if (synchronizingMirror || !synchronizePackedMirror || packedMatrixSize <= 0 ||
                !int.TryParse(rawValue, out int value)) return;

            int editedRow = -1;
            for (int r = 0; r < activeRowCount; r++)
                if (fields[r].Contains(editedField)) { editedRow = r; break; }
            if (editedRow < 0 || fields[editedRow].Count < 2 ||
                !int.TryParse(fields[editedRow][1].text, out int location)) return;

            try
            {
                Scheme3Compressor.DecodeLocation(location, packedMatrixSize, out int row, out int column);
                int mirrorLocation = Scheme3Compressor.EncodeLocation(column, row, packedMatrixSize);
                synchronizingMirror = true;

                if (mirrorLocation == location)
                {
                    editedField.SetTextWithoutNotify("0");
                    SetMessage("Диагональные элементы должны оставаться нулевыми.");
                    return;
                }

                for (int r = 0; r < activeRowCount; r++)
                {
                    if (r == editedRow) continue;
                    if (int.TryParse(fields[r][1].text, out int candidate) && candidate == mirrorLocation)
                    {
                        fields[r][0].SetTextWithoutNotify(value.ToString());
                        return;
                    }
                }

                List<string[]> rows = ReadRows();
                rows.Add(new[] { value.ToString(), mirrorLocation.ToString() });
                sourceRowIndices.Add(-1);
                Render(rows);
                sourceRowIndices[sourceRowIndices.Count - 1] = -1;
                SetMessage("Зеркальная запись добавлена автоматически.");
            }
            catch (Exception ex)
            {
                SetMessage("Не удалось синхронизировать симметричный элемент: " + ex.Message);
            }
            finally { synchronizingMirror = false; }
        }

        private void ResizeContent(int rowCount)
        {
            float totalWidth = 0f;
            for (int i = 0; i < resolvedColumnWidths.Length; i++) totalWidth += resolvedColumnWidths[i];
            rowsRoot.sizeDelta = new Vector2(totalWidth, rowCount * rowHeight);
        }

        private static void BindButton(Button button, Action callback)
        {
            if (button == null) return;
            if (button.onClick.GetPersistentEventCount() > 0) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => callback?.Invoke());
        }
    }
}
