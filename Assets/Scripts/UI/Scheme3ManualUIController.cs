using EditableGraphTables;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MatrixTable;
public class Scheme3ManualUIController : MonoBehaviour
{
    [Header("Существующие контроллеры проекта")]
    [SerializeField] private GraphMatrixController graphController;
    [SerializeField] private Scheme3Controller scheme3Controller;

    [Header("Таблица матрицы")]
    [SerializeField] private MatrixTableController matrixTableController;

    [Header("Левая часть: текст внутри Scroll View")]
    [SerializeField] private TMP_Text outputText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private ScrollRect commentScrollRect;

    [Header("Правая часть: поля ввода")]
    [SerializeField] private TMP_InputField columnInput;
    [SerializeField] private TMP_InputField rowInput;
    [SerializeField] private TMP_InputField newValueInput;

    [Header("Экспорт")]
    [SerializeField] private string exportFilePrefix = "graph_data_updated";

    private SparseMatrixEditor editor;
    private const int CategoryWidth = 16;
    private const int NameWidth = 46;
    private const int ValueWidth = 12;
    private const string LastExportPathKey = "Scheme3_LastExportedJsonPath";

    public TMP_Text SharedStatusText => statusText;

    private void Start()
    {
        SetStatus("Программа запущена.");
        InitializeProgram();
    }
    public void InitializeProgram()
    {
        try
        {
            SetStatus("Начата загрузка исходных данных.");
            if (graphController == null || scheme3Controller == null)
                throw new InvalidOperationException("Не назначены GraphMatrixController или Scheme3Controller.");

            graphController.LoadAndBuildMatrix();
            if (graphController.Matrix == null)
                throw new InvalidOperationException("Матрица не построена. Проверьте исходный JSON и Console.");

            scheme3Controller.CompressAndCheck();
            if (scheme3Controller.PackedMatrix == null)
                throw new InvalidOperationException("Не удалось выполнить сжатие по схеме III.");

            editor = new SparseMatrixEditor(scheme3Controller.PackedMatrix);
            InitializeMatrixTable();
            string validationDetails = graphController.ValidationReport != null
                ? "\n\n" + graphController.ValidationReport.ToString()
                : "";
            SetStatus("Исходные данные успешно загружены. Вершин: " + graphController.LoadedGraph.vertices.Count +
                      "; связей: " + graphController.LoadedGraph.edges.Count +
                      "; ненулевых элементов: " + editor.NonZeroCount + "." + validationDetails);
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка инициализации: " + ex.Message);
            Debug.LogException(ex);
        }
    }
    public void ShowObjects()
    {
        if (!EnsureData()) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("ОБЪЕКТЫ");
        sb.AppendLine(Pad("№", 6) + Pad("Категория", CategoryWidth) + Pad("Название", NameWidth) + Pad("Значение", ValueWidth));
        sb.AppendLine(new string('-', 6 + CategoryWidth + NameWidth + ValueWidth));

        List<VertexData> vertices = graphController.LoadedGraph.vertices;
        for (int i = 0; i < vertices.Count; i++)
        {
            VertexData vertex = vertices[i];
            string additional = vertex.additionalValue == 0 ? "—" : vertex.additionalValue.ToString();
            sb.AppendLine(Pad((i + 1).ToString(), 6) +
                          Pad(vertex.category, CategoryWidth) +
                          Pad(vertex.name, NameWidth) +
                          Pad(additional, ValueWidth));
        }

        SetOutput(sb.ToString());
        SetStatus("Показано объектов: " + vertices.Count + ". Номер объекта соответствует номеру строки/столбца матрицы.");
    }
    public void ShowConnections()
    {
        if (!EnsureData()) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("ИСХОДНЫЕ СВЯЗИ");
        sb.AppendLine(Pad("№", 6) + Pad("Откуда", NameWidth) + Pad("Куда", NameWidth) + Pad("Вес", ValueWidth));
        sb.AppendLine(new string('-', 6 + NameWidth * 2 + ValueWidth));

        List<EdgeData> edges = graphController.LoadedGraph.edges;
        for (int i = 0; i < edges.Count; i++)
        {
            EdgeData edge = edges[i];
            sb.AppendLine(Pad((i + 1).ToString(), 6) + Pad(edge.from, NameWidth) +
                          Pad(edge.to, NameWidth) + Pad(edge.weight.ToString(), ValueWidth));
        }

        SetOutput(sb.ToString());
        SetStatus("Показано исходных связей: " + edges.Count + ". Обратные записи не дублируются.");
    }
    public void ShowArrays()
    {
        if (!EnsureData()) return;

        SparseMatrixData packed = scheme3Controller.PackedMatrix;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("СЖАТОЕ ПРЕДСТАВЛЕНИЕ — СХЕМА III");
        sb.AppendLine("Размер матрицы: " + packed.MatrixSize + " x " + packed.MatrixSize);
        sb.AppendLine("Ненулевых элементов: " + packed.NonZeroCount);
        sb.AppendLine();
        sb.AppendLine(Pad("№", 8) + Pad("VE", 18) + "LD");
        sb.AppendLine(new string('-', 38));

        for (int i = 0; i < packed.VE.Count; i++)
            sb.AppendLine(Pad((i + 1).ToString(), 8) + Pad(packed.VE[i].ToString(), 18) + packed.LD[i]);

        SetOutput(sb.ToString());
        SetStatus("Выведены массивы VE и LD: по " + packed.VE.Count + " элементов.");
    }
    public void FindInVeLd()
    {
        if (!EnsureEditor()) return;
        int row, column;
        if (!TryReadCoordinates(out row, out column)) return;

        try
        {
            int value;
            bool found = editor.TryFind(row, column, out value);
            int lambda = Scheme3Compressor.EncodeLocation(row - 1, column - 1, editor.Size);
            if (found)
                SetStatus("Элемент [" + row + ", " + column + "] найден: значение " + value + ", LD = " + lambda + ".");
            else
                SetStatus("Элемент [" + row + ", " + column + "] равен 0 и не хранится в VE/LD. Расчётная позиция LD = " + lambda + ".");
        }
        catch (Exception ex) { SetStatus("Ошибка поиска: " + ex.Message); }
    }
    public void ApplyChange()
    {
        if (!EnsureEditor()) return;

        int row, column;
        if (!TryReadCoordinates(out row, out column) || !TryReadValue(out int value))
            return;

        try
        {
            bool exists = editor.TryFind(row, column, out int oldValue);

            if (value == 0)
            {
                if (!exists)
                {
                    SetStatus("Изменение не выполнено: связь уже отсутствует (значение равно 0).");
                    return;
                }

                editor.Delete(row, column);
                AfterEdit("Связь удалена", row, column, 0);
                return;
            }

            if (exists)
            {
                editor.Change(row, column, value);
                AfterEdit("Значение связи изменено с " + oldValue, row, column, value);
            }
            else
            {
                editor.Add(row, column, value);
                AfterEdit("Новая связь добавлена", row, column, value);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка изменения: " + ex.Message);
            Debug.LogException(ex);
        }
    }
    public void ExportUpdatedJson()
    {
        if (!EnsureEditor()) return;
        try
        {
            SparseMatrixData packed = scheme3Controller.PackedMatrix;
            int[,] matrix = Scheme3Compressor.Decompress(packed);
            List<VertexData> vertices = graphController.LoadedGraph.vertices;

            if (matrix.GetLength(0) != vertices.Count)
                throw new InvalidOperationException("Размер матрицы не совпадает с количеством вершин.");

            GraphData exportData = new GraphData
            {
                schemaVersion = graphController.LoadedGraph.schemaVersion,
                graphType = "undirected",
                vertices = new List<VertexData>(vertices),
                edges = new List<EdgeData>()
            };
            for (int i = 0; i < matrix.GetLength(0); i++)
            {
                for (int j = i + 1; j < matrix.GetLength(1); j++)
                {
                    if (matrix[i, j] != 0)
                    {
                        if (matrix[i, j] != matrix[j, i])
                            throw new InvalidOperationException("Матрица несимметрична: экспорт отменён.");

                        exportData.edges.Add(new EdgeData
                        {
                            from = vertices[i].name,
                            to = vertices[j].name,
                            weight = matrix[i, j]
                        });
                    }
                }
            }

            string fileName = exportFilePrefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json";
            string path = Path.Combine(Application.persistentDataPath, fileName);
            string json = JsonUtility.ToJson(exportData, true);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            PlayerPrefs.SetString(LastExportPathKey, path);
            PlayerPrefs.Save();

            SetStatus("Экспорт завершён. Файл: " + fileName + "\nПуть: " + path +
                      "\nВершин: " + exportData.vertices.Count + "; связей: " + exportData.edges.Count + ".");
            Debug.Log("JSON экспортирован: " + path);
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка экспорта: " + ex.Message);
            Debug.LogException(ex);
        }
    }

    private void AfterEdit(string message, int row, int column, int value)
    {
        int[,] matrix = scheme3Controller.RefreshRestoredMatrix();
        for (int i = 0; i < matrix.GetLength(0); i++)
        {
            if (matrix[i, i] != 0) throw new InvalidOperationException("Обнаружен ненулевой элемент на диагонали.");
            for (int j = i + 1; j < matrix.GetLength(1); j++)
                if (matrix[i, j] != matrix[j, i])
                    throw new InvalidOperationException("После операции нарушена симметричность матрицы.");
        }

        if (matrixTableController != null)
            matrixTableController.UpdateRestoredMatrix(matrix);

        string result = message + ": [" + row + ", " + column + "]";
        if (value != 0) result += ", новое значение: " + value;
        result += ". VE/LD содержат " + editor.NonZeroCount + " элементов.";
        SetStatus(result);
    }

    private void InitializeMatrixTable()
    {
        if (matrixTableController == null)
        {
            Debug.LogWarning("MatrixTableController не назначен. Таблица матрицы не будет получать данные.");
            return;
        }

        int count = graphController.LoadedGraph.vertices.Count;
        string[] names = new string[count];

        for (int i = 0; i < count; i++)
            names[i] = graphController.LoadedGraph.vertices[i].name;

        matrixTableController.Initialize(
            graphController.Matrix.Values,
            scheme3Controller.RestoredMatrix,
            names);
    }

    private bool EnsureData()
    {
        if (graphController == null || scheme3Controller == null)
        {
            SetStatus("Назначьте GraphMatrixController и Scheme3Controller в Inspector.");
            return false;
        }
        if (graphController.LoadedGraph == null || graphController.Matrix == null || scheme3Controller.PackedMatrix == null)
        {
            SetStatus("Данные ещё не готовы. Повторная попытка инициализации.");
            InitializeProgram();
        }
        return graphController.LoadedGraph != null && graphController.Matrix != null && scheme3Controller.PackedMatrix != null;
    }

    private bool EnsureEditor()
    {
        if (!EnsureData()) return false;
        if (editor == null) editor = new SparseMatrixEditor(scheme3Controller.PackedMatrix);
        return true;
    }

    private bool TryReadCoordinates(out int row, out int column)
    {
        row = 0; column = 0;
        if (rowInput == null || columnInput == null)
        {
            SetStatus("Не назначены поля строки и столбца.");
            return false;
        }
        if (!int.TryParse(rowInput.text, out row) || !int.TryParse(columnInput.text, out column))
        {
            SetStatus("Введите целые числа в поля строки и столбца.");
            return false;
        }
        if (row < 1 || column < 1 || row > editor.Size || column > editor.Size)
        {
            SetStatus("Координаты должны быть от 1 до " + editor.Size + ".");
            return false;
        }
        return true;
    }

    private bool TryReadValue(out int value)
    {
        value = 0;
        if (newValueInput == null || !int.TryParse(newValueInput.text, out value))
        {
            SetStatus("Введите целое число в поле нового значения.");
            return false;
        }
        return true;
    }

    private void SetOutput(string value)
    {
        if (outputText != null) outputText.text = value;
        else Debug.LogWarning("Не назначено текстовое поле вывода Scroll View.");
    }

    public void AppendStatusMessage(string value) { SetStatus(value); }

    private void SetStatus(string value)
    {
        string entry = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + value;
        if (statusText != null)
            statusText.text = string.IsNullOrEmpty(statusText.text) ? entry : statusText.text + "\n" + entry;
        Debug.Log(entry);
        if (commentScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            commentScrollRect.verticalNormalizedPosition = 0f;
            Canvas.ForceUpdateCanvases();
        }
    }

    private static string Pad(string value, int width)
    {
        value = value ?? string.Empty;
        if (value.Length > width - 1) value = value.Substring(0, width - 2) + "…";
        return value.PadRight(width);
    }
}
