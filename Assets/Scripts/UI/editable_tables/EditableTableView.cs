using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EditableGraphTables
{
    /// <summary>Переиспользуемая таблица ввода. При сохранении поля не пересоздаются.</summary>
    public sealed class EditableTableView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform rowsRoot;
        [SerializeField] private TMP_InputField inputPrefab;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button addRowButton;
        [SerializeField] private Button removeLastRowButton;
        [SerializeField] private Button removeSelectedRowButton;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private float rowHeight = 34f;
        [SerializeField] private float columnWidth = 190f;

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
                    RectTransform rt = field.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(c * columnWidth, -(r + 1) * rowHeight);
                }
            }

            while (sourceRowIndices.Count < count) sourceRowIndices.Add(sourceRowIndices.Count);
            if (sourceRowIndices.Count > count) sourceRowIndices.RemoveRange(count, sourceRowIndices.Count - count);
            ResizeContent(count + 1);
            if (selectedRow >= count) selectedRow = -1;
        }

        public void AppendRow(string[] values)
        {
            List<string[]> rows = ReadRows();
            rows.Add(values ?? Array.Empty<string>());
            sourceRowIndices.Add(-1);
            Render(rows);
            sourceRowIndices[sourceRowIndices.Count - 1] = -1;
        }

        private void EnsureHeaderFields()
        {
            while (headerFields.Count < headers.Length)
            {
                TMP_InputField field = Instantiate(inputPrefab, rowsRoot);
                field.gameObject.SetActive(true);
                field.interactable = false;
                field.textComponent.fontStyle = FontStyles.Bold;
                if (field.targetGraphic is Image image) image.color = new Color(.82f, .86f, .91f);
                headerFields.Add(field);
            }

            for (int c = 0; c < headerFields.Count; c++)
            {
                TMP_InputField field = headerFields[c];
                bool active = c < headers.Length;
                field.gameObject.SetActive(active);
                if (!active) continue;
                ConfigureField(field, c * columnWidth, 0f, headers[c], false);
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
                    ConfigureField(field, c * columnWidth, -(rowIndex + 1) * rowHeight, string.Empty, true);
                    row.Add(field);

                    TMP_InputField captured = field;
                    field.onSelect.AddListener(_ => SelectField(captured));
                    if (synchronizePackedMirror && c == 0)
                        field.onEndEdit.AddListener(value => SynchronizePackedMirror(captured, value));
                }
                fields.Add(row);
            }
        }

        private void SelectField(TMP_InputField field)
        {
            for (int r = 0; r < activeRowCount; r++)
            {
                if (fields[r].Contains(field))
                {
                    selectedRow = r;
                    if (messageText != null) messageText.text = "Выбрана строка: " + (r + 1);
                    return;
                }
            }
        }

        private void RemoveSelectedRow()
        {
            if (selectedRow < 0 || selectedRow >= activeRowCount || !fields[selectedRow][0].gameObject.activeSelf)
            {
                SetMessage("Сначала выберите строку, которую нужно удалить.");
                return;
            }

            List<string[]> rows = ReadRows();
            rows.RemoveAt(selectedRow);
            if (selectedRow < sourceRowIndices.Count) sourceRowIndices.RemoveAt(selectedRow);
            int removedIndex = selectedRow;
            selectedRow = -1;
            Render(rows);
            if (removedIndex < sourceRowIndices.Count)
            {
                // Индексы исходных строк после удаления сдвигаются, поэтому
                // сохраняем исходное соответствие для оставшихся записей отдельно.
            }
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

        private void ConfigureField(TMP_InputField field, float x, float y, string value, bool editable)
        {
            RectTransform rt = field.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(columnWidth - 3f, rowHeight - 3f);
            rt.anchoredPosition = new Vector2(x, y);
            field.interactable = editable;
            field.SetTextWithoutNotify(value ?? string.Empty);
        }

        private void ResizeContent(int rowCount)
        {
            rowsRoot.sizeDelta = new Vector2(headers.Length * columnWidth, rowCount * rowHeight);
        }

        private static void BindButton(Button button, Action callback)
        {
            if (button == null) return;
            // Кнопки Save уже связаны с менеджером через persistent OnClick сцены.
            // Не добавляем второй обработчик, иначе каждое сохранение выполняется дважды.
            if (button.onClick.GetPersistentEventCount() > 0) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => callback?.Invoke());
        }
    }
}
