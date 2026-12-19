using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EditableGraphTables
{
    /// <summary>Простая редактируемая таблица для списков вершин, связей и VE/LD.</summary>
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
        private string[] headers = Array.Empty<string>();
        private Action onSave;
        private Action onAdd;
        private Action onRemove;
        private int selectedRow = -1;
        private readonly List<int> sourceRowIndices = new List<int>();
        private bool synchronizePackedMirror;
        private int packedMatrixSize;
        private bool synchronizingMirror;
        private Action<string> reportMessage;

        public void Initialize(string title, string[] columnHeaders, List<string[]> rows,
            Action save, Action add, Action remove, bool syncPackedMirror = false, int matrixSize = 0, Action<string> report = null)
        {
            headers = columnHeaders ?? Array.Empty<string>();
            synchronizePackedMirror = syncPackedMirror;
            packedMatrixSize = matrixSize;
            reportMessage = report;
            onSave = save; onAdd = add; onRemove = remove;
            if (titleText != null) titleText.text = title;
            if (saveButton != null) { saveButton.onClick.RemoveAllListeners(); saveButton.onClick.AddListener(() => onSave?.Invoke()); }
            if (addRowButton != null) { addRowButton.onClick.RemoveAllListeners(); addRowButton.onClick.AddListener(() => onAdd?.Invoke()); }
            if (removeLastRowButton != null) { removeLastRowButton.onClick.RemoveAllListeners(); removeLastRowButton.onClick.AddListener(RemoveSelectedRow); }
            if (removeSelectedRowButton != null) { removeSelectedRowButton.onClick.RemoveAllListeners(); removeSelectedRowButton.onClick.AddListener(RemoveSelectedRow); }
            Render(rows);
        }

        public List<string[]> ReadRows()
        {
            var result = new List<string[]>();
            foreach (var row in fields)
            {
                var values = new string[row.Count];
                for (int i = 0; i < row.Count; i++) values[i] = row[i] != null ? row[i].text : string.Empty;
                result.Add(values);
            }
            return result;
        }

        public void SetMessage(string message)
        {
            if (reportMessage != null) reportMessage(message);
            else if (messageText != null) messageText.text = message;
            else Debug.Log(message);
        }

        public void Render(List<string[]> rows)
        {
            if (rowsRoot == null || inputPrefab == null) { Debug.LogError(name + ": назначьте RowsRoot и InputPrefab."); return; }
            for (int i = rowsRoot.childCount - 1; i >= 0; i--) Destroy(rowsRoot.GetChild(i).gameObject);
            fields.Clear();
            selectedRow = -1;
            sourceRowIndices.Clear();
            CreateHeader();
            if (rows == null) return;
            for (int r = 0; r < rows.Count; r++)
            {
                var rowFields = new List<TMP_InputField>();
                for (int c = 0; c < headers.Length; c++)
                {
                    TMP_InputField field = Instantiate(inputPrefab, rowsRoot);
                    field.gameObject.SetActive(true);
                    ConfigureField(field, c * columnWidth, -(r + 1) * rowHeight, rows[r].Length > c ? rows[r][c] : string.Empty);
                    rowFields.Add(field);
                }
                for (int c = 0; c < rowFields.Count; c++)
                {
                    int rowIndex = r;
                    rowFields[c].onSelect.AddListener(_ => SelectRow(rowIndex));
                    if (synchronizePackedMirror && c == 0)
                        rowFields[c].onEndEdit.AddListener(value => SynchronizePackedMirror(rowIndex, value));
                }
                fields.Add(rowFields);
                sourceRowIndices.Add(r);
            }
            ResizeContent(rows.Count + 1);
        }

        public List<int> GetSourceRowIndices() => new List<int>(sourceRowIndices);

        public void AppendRow(string[] values)
        {
            var rows = ReadRows();
            rows.Add(values ?? Array.Empty<string>());
            int nextSource = -1;
            sourceRowIndices.Add(nextSource);
            RenderPreservingSources(rows);
        }

        private void RenderPreservingSources(List<string[]> rows)
        {
            var sources = new List<int>(sourceRowIndices);
            Render(rows);
            sourceRowIndices.Clear();
            sourceRowIndices.AddRange(sources);
            while (sourceRowIndices.Count < rows.Count) sourceRowIndices.Add(-1);
        }

        private void SelectRow(int row)
        {
            selectedRow = row;
            if (messageText != null) messageText.text = "Выбрана строка: " + (row + 1);
        }

        private void RemoveSelectedRow()
        {
            if (selectedRow < 0 || selectedRow >= fields.Count)
            {
                SetMessage("Сначала выберите ячейку строки, которую нужно удалить.");
                return;
            }
            var rows = ReadRows();
            rows.RemoveAt(selectedRow);
            if (selectedRow < sourceRowIndices.Count) sourceRowIndices.RemoveAt(selectedRow);
            var sources = new List<int>(sourceRowIndices);
            selectedRow = -1;
            Render(rows);
            sourceRowIndices.Clear();
            sourceRowIndices.AddRange(sources);
            SetMessage("Строка удалена из таблицы. Нажмите «Сохранить».");
        }


        private void SynchronizePackedMirror(int editedRow, string rawValue)
        {
            if (synchronizingMirror || !synchronizePackedMirror || packedMatrixSize <= 0 || editedRow < 0 || editedRow >= fields.Count)
                return;
            if (!int.TryParse(rawValue, out int value) || editedRow >= fields.Count || fields[editedRow].Count < 2 ||
                !int.TryParse(fields[editedRow][1].text, out int location)) return;

            try
            {
                Scheme3Compressor.DecodeLocation(location, packedMatrixSize, out int row, out int column);
                int mirrorLocation = Scheme3Compressor.EncodeLocation(column, row, packedMatrixSize);
                synchronizingMirror = true;
                if (mirrorLocation == location)
                {
                    SetMessage("Диагональные элементы должны оставаться нулевыми.");
                    fields[editedRow][0].SetTextWithoutNotify("0");
                    return;
                }

                int mirrorRow = -1;
                for (int i = 0; i < fields.Count; i++)
                {
                    if (i != editedRow && fields[i].Count > 1 && int.TryParse(fields[i][1].text, out int candidate) && candidate == mirrorLocation)
                    { mirrorRow = i; break; }
                }

                if (mirrorRow >= 0)
                    fields[mirrorRow][0].SetTextWithoutNotify(value.ToString());
                else
                {
                    var rows = ReadRows();
                    rows.Add(new[] { value.ToString(), mirrorLocation.ToString() });
                    sourceRowIndices.Add(-1);
                    RenderPreservingSources(rows);
                    SetMessage("Зеркальная запись добавлена автоматически.");
                }
            }
            catch (Exception ex) { SetMessage("Не удалось синхронизировать симметричный элемент: " + ex.Message); }
            finally { synchronizingMirror = false; }
        }

        private void CreateHeader()
        {
            for (int c = 0; c < headers.Length; c++)
            {
                TMP_InputField field = Instantiate(inputPrefab, rowsRoot);
                field.gameObject.SetActive(true);
                ConfigureField(field, c * columnWidth, 0, headers[c]);
                field.interactable = false;
                field.textComponent.fontStyle = FontStyles.Bold;
                if (field.targetGraphic is Image headerImage) headerImage.color = new Color(.82f, .86f, .91f);
            }
        }
        private void ConfigureField(TMP_InputField field, float x, float y, string value)
        {
            RectTransform rt = field.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(columnWidth - 3, rowHeight - 3); rt.anchoredPosition = new Vector2(x, y);
            field.text = value ?? string.Empty;
        }
        private void ResizeContent(int rowCount)
        {
            RectTransform rt = rowsRoot;
            rt.sizeDelta = new Vector2(headers.Length * columnWidth, rowCount * rowHeight);
        }
    }
}
