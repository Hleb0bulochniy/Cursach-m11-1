using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MatrixTable;

public sealed class Scheme3ManualUIController : MonoBehaviour
{
    [Header("Контроллеры")]
    [SerializeField] private GraphMatrixController graphController;
    [SerializeField] private Scheme3Controller scheme3Controller;
    [SerializeField] private MatrixTableController matrixTableController;
    [SerializeField] private GraphEditingCoordinator editingManager;

    [Header("Поле логов")]
    [SerializeField] private TMP_Text outputText; // Оставлено для совместимости со сценой; больше не используется как таблица данных.
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private ScrollRect commentScrollRect;

    [Header("Поля ручного редактора VE/LD")]
    [SerializeField] private TMP_InputField columnInput;
    [SerializeField] private TMP_InputField rowInput;
    [SerializeField] private TMP_InputField newValueInput;

    [Header("Экспорт")]
    [SerializeField] private string exportFilePrefix = "graph_data_updated";

    private const string LastExportPathKey = "Scheme3_LastExportedJsonPath";
    private const int MaxLogLines = 150;
    private readonly StringBuilder logBuilder = new StringBuilder(4096);
    private int logLineCount;

    public TMP_Text SharedStatusText => statusText;

    private void Start()
    {
        if (editingManager == null) editingManager = FindAnyObjectByType<GraphEditingCoordinator>();
        if (outputText != null) outputText.text = string.Empty;
        SetStatus("Запуск системы.");
        InitializeProgram();
    }

    public void InitializeProgram()
    {
        try
        {
            if (graphController == null || scheme3Controller == null)
                throw new InvalidOperationException("Не назначены GraphMatrixController или Scheme3Controller.");

            graphController.LoadAndBuildMatrix();
            if (graphController.Matrix == null || graphController.LoadedGraph == null)
                throw new InvalidOperationException("Не удалось загрузить исходный JSON и построить матрицу.");

            scheme3Controller.CompressAndCheck();
            if (scheme3Controller.PackedMatrix == null)
                throw new InvalidOperationException("Не удалось выполнить сжатие по схеме III.");

            if (editingManager == null)
                editingManager = FindAnyObjectByType<GraphEditingCoordinator>();
            if (editingManager == null)
                throw new InvalidOperationException("В сцене отсутствует GraphEditingCoordinator.");

            editingManager.InitializeAfterLoad();

            GraphData graph = graphController.LoadedGraph;
            SetStatus("Данные загружены. Вершин: " + graph.vertices.Count +
                "; связей: " + graph.edges.Count +
                "; ненулевых элементов VE/LD: " + scheme3Controller.PackedMatrix.NonZeroCount + ".");
            if (graphController.ValidationReport != null)
                SetStatus(graphController.ValidationReport.ToString());
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка инициализации: " + ex.Message);
            Debug.LogException(ex);
        }
    }

    // Кнопки переключения представлений оставлены для совместимости с текущей сценой.
    // Данные теперь отображаются в редактируемых таблицах, а не формируются как длинный текст.
    public void ShowObjects()
    {
        if (graphController.LoadedGraph != null)
            SetStatus("Таблица объектов: " + graphController.LoadedGraph.vertices.Count + " записей.");
    }

    public void ShowConnections()
    {
        if (graphController.LoadedGraph != null)
            SetStatus("Таблица связей: " + graphController.LoadedGraph.edges.Count + " записей.");
    }

    public void ShowArrays()
    {
        if (scheme3Controller.PackedMatrix != null)
            SetStatus("Массивы VE/LD: " + scheme3Controller.PackedMatrix.NonZeroCount + " записей.");
    }

    public void FindInVeLd()
    {
        if (!TryReadCoordinates(out int row, out int column)) return;
        if (editingManager != null) editingManager.FindPacked(row, column);
    }

    public void ApplyChange()
    {
        if (!TryReadCoordinates(out int row, out int column) ||
            newValueInput == null || !int.TryParse(newValueInput.text, out int value))
        {
            SetStatus("Введите целые значения строки, столбца и нового элемента.");
            return;
        }
        if (editingManager != null) editingManager.ChangePacked(row, column, value);
    }

    public void ExportUpdatedJson()
    {
        try
        {
            if (graphController == null || graphController.LoadedGraph == null ||
                graphController.Matrix == null)
                throw new InvalidOperationException("Нет актуальной рабочей модели для экспорта.");

            GraphData source = graphController.LoadedGraph;
            int[,] matrix = graphController.Matrix.Values;
            var exportData = new GraphData
            {
                schemaVersion = source.schemaVersion,
                graphType = "undirected",
                vertices = new System.Collections.Generic.List<VertexData>(source.vertices),
                edges = new System.Collections.Generic.List<EdgeData>()
            };

            for (int i = 0; i < matrix.GetLength(0); i++)
            {
                for (int j = i + 1; j < matrix.GetLength(1); j++)
                {
                    if (matrix[i, j] != matrix[j, i])
                        throw new InvalidOperationException("Рабочая матрица несимметрична: экспорт отменён.");
                    if (matrix[i, j] != 0)
                        exportData.edges.Add(new EdgeData
                        {
                            from = source.vertices[i].name,
                            to = source.vertices[j].name,
                            weight = matrix[i, j]
                        });
                }
            }

            string fileName = exportFilePrefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".json";
            string path = Path.Combine(Application.persistentDataPath, fileName);
            File.WriteAllText(path, JsonUtility.ToJson(exportData, true), new UTF8Encoding(false));
            PlayerPrefs.SetString(LastExportPathKey, path);
            PlayerPrefs.Save();
            SetStatus("Экспорт завершён: " + fileName + ". Вершин: " +
                exportData.vertices.Count + "; связей: " + exportData.edges.Count + ".");
        }
        catch (Exception ex)
        {
            SetStatus("Ошибка экспорта: " + ex.Message);
            Debug.LogException(ex);
        }
    }

    public void AppendStatusMessage(string value) => SetStatus(value);

    private bool TryReadCoordinates(out int row, out int column)
    {
        row = 0;
        column = 0;
        if (rowInput == null || columnInput == null ||
            !int.TryParse(rowInput.text, out row) ||
            !int.TryParse(columnInput.text, out column))
        {
            SetStatus("Введите целые координаты строки и столбца.");
            return false;
        }
        int size = scheme3Controller != null && scheme3Controller.PackedMatrix != null
            ? scheme3Controller.PackedMatrix.MatrixSize : 0;
        if (row < 1 || column < 1 || row > size || column > size)
        {
            SetStatus("Координаты должны находиться в диапазоне от 1 до " + size + ".");
            return false;
        }
        return true;
    }

    private void SetStatus(string message)
    {
        string entry = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message;
        Debug.Log(entry);
        if (statusText == null) return;

        if (logLineCount >= MaxLogLines)
        {
            string current = statusText.text;
            int firstBreak = current.IndexOf('\n');
            statusText.text = firstBreak >= 0 ? current.Substring(firstBreak + 1) : string.Empty;
            logLineCount = Mathf.Max(0, logLineCount - 1);
        }

        statusText.text = string.IsNullOrEmpty(statusText.text)
            ? entry : statusText.text + "\n" + entry;
        logLineCount++;

        // Не вызываем Canvas.ForceUpdateCanvases дважды на каждую запись:
        // это принудительно перестраивало весь Canvas при каждом сохранении.
        if (commentScrollRect != null)
            commentScrollRect.verticalNormalizedPosition = 0f;
    }
}
