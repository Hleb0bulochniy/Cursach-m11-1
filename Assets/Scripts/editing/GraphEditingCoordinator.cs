using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using EditableGraphTables;
using MatrixTable;

/// <summary>
/// Единственный менеджер рабочей модели: синхронизирует граф, матрицу, VE/LD и UI.
/// Исходная матрица хранится отдельно и никогда не изменяется.
/// </summary>
public sealed class GraphEditingCoordinator : MonoBehaviour
{
    [Header("Модель")]
    [SerializeField] private GraphMatrixController graphController;
    [SerializeField] private Scheme3Controller schemeController;

    [Header("Представления")]
    [SerializeField] private MatrixTableController matrixController;
    [SerializeField] private EditableTableView verticesTable;
    [SerializeField] private EditableTableView edgesTable;
    [SerializeField] private EditableTableView packedTable;
    [SerializeField] private Scheme3ManualUIController manualUiController;

    private const string LastExportPathKey = "Scheme3_LastExportedJsonPath";
    private int[,] originalMatrix;
    private string[] originalNames;
    private SparseMatrixEditor packedEditor;
    private bool initialized;

    public bool IsInitialized => initialized;
    public GraphData WorkingGraph => graphController != null ? graphController.LoadedGraph : null;
    public SparseMatrixData PackedData => schemeController != null ? schemeController.PackedMatrix : null;

    private void Awake()
    {
        if (graphController == null) graphController = FindAnyObjectByType<GraphMatrixController>();
        if (schemeController == null) schemeController = FindAnyObjectByType<Scheme3Controller>();
        if (matrixController == null) matrixController = FindAnyObjectByType<MatrixTableController>();
        if (manualUiController == null) manualUiController = FindAnyObjectByType<Scheme3ManualUIController>();
    }

    /// <summary>Вызывается UI-контроллером один раз после загрузки JSON и компрессии.</summary>
    public void InitializeAfterLoad()
    {
        if (graphController == null || schemeController == null ||
            graphController.LoadedGraph == null || graphController.Matrix == null ||
            schemeController.PackedMatrix == null)
            throw new InvalidOperationException("Перед инициализацией менеджера необходимо загрузить граф и выполнить сжатие.");

        originalMatrix = CloneMatrix(graphController.Matrix.Values);
        originalNames = graphController.LoadedGraph.vertices.Select(v => v.name).ToArray();
        initialized = true;
        packedEditor = new SparseMatrixEditor(schemeController.PackedMatrix);

        if (matrixController != null)
        {
            matrixController.Initialize(originalMatrix, schemeController.RestoredMatrix, originalNames);
            matrixController.SetSaveCallback(SaveRestoredMatrix);
        }
        RefreshAllTables();
    }

    public void CaptureOriginal()
    {
        InitializeAfterLoad();
    }

    public void RefreshAllTables()
    {
        if (!EnsureInitialized()) return;
        RefreshVerticesTable();
        RefreshEdgesTable();
        RefreshPackedTable();
    }

    private void RefreshVerticesTable()
    {
        if (verticesTable == null) return;
        var rows = WorkingGraph.vertices.Select(v =>
            new[] { v.category, v.name, v.additionalValue.ToString() }).ToList();
        verticesTable.Initialize("Объекты / вершины",
            new[] { "Категория", "Название", "Доп. значение" },
            rows, SaveVertices, AddVertex, RemoveVertex, false, 0, Report);
    }

    private void RefreshEdgesTable()
    {
        if (edgesTable == null) return;
        var rows = WorkingGraph.edges.Select(e =>
            new[] { e.from, e.to, e.weight.ToString() }).ToList();
        edgesTable.Initialize("Связи", new[] { "Откуда", "Куда", "Вес" },
            rows, SaveEdges, AddEdge, RemoveEdge, false, 0, Report);
    }

    private void RefreshPackedTable()
    {
        if (packedTable == null || PackedData == null) return;
        var p = PackedData;
        var rows = new List<string[]>(p.NonZeroCount);
        for (int i = 0; i < p.NonZeroCount; i++)
            rows.Add(new[] { p.VE[i].ToString(), p.LD[i].ToString() });

        packedTable.Initialize("Сжатые массивы VE / LD", new[] { "VE", "LD" },
            rows, SavePackedArrays, AddPackedRow, RemovePackedRow, true, p.MatrixSize, Report);
    }

    public void SaveVertices()
    {
        if (!EnsureInitialized() || verticesTable == null) return;
        try
        {
            List<string[]> rows = verticesTable.ReadRows();
            var nextVertices = new List<VertexData>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                string[] r = rows[i];
                if (r.Length < 3 || string.IsNullOrWhiteSpace(r[0]) || string.IsNullOrWhiteSpace(r[1]))
                    throw new InvalidOperationException("Категория и название вершины обязательны.");
                if (!int.TryParse(r[2], out int extra))
                    throw new InvalidOperationException("Дополнительное значение должно быть целым числом.");
                nextVertices.Add(new VertexData { category = r[0].Trim(), name = r[1].Trim(), additionalValue = extra });
            }

            var oldVertices = WorkingGraph.vertices;
            var oldEdges = WorkingGraph.edges;
            var sourceIndices = verticesTable.GetSourceRowIndices();
            var renamed = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < Math.Min(sourceIndices.Count, nextVertices.Count); i++)
            {
                int oldIndex = sourceIndices[i];
                if (oldIndex < 0 || oldIndex >= oldVertices.Count) continue;
                renamed[oldVertices[oldIndex].name] = nextVertices[i].name;
            }

            var nextEdges = new List<EdgeData>(oldEdges.Count);
            foreach (EdgeData edge in oldEdges)
            {
                if (!renamed.TryGetValue(edge.from, out string from) ||
                    !renamed.TryGetValue(edge.to, out string to)) continue;
                nextEdges.Add(new EdgeData { from = from, to = to, weight = edge.weight });
            }

            GraphData candidate = CloneGraph(WorkingGraph);
            candidate.vertices = nextVertices;
            candidate.edges = nextEdges;
            CommitGraph(candidate, "Таблица вершин сохранена.");
            RefreshVerticesTable();
        }
        catch (Exception ex) { Report("Сохранение вершин отменено: " + ex.Message); }
    }

    public void SaveEdges()
    {
        if (!EnsureInitialized() || edgesTable == null) return;
        try
        {
            var nextEdges = new List<EdgeData>();
            foreach (string[] r in edgesTable.ReadRows())
            {
                if (r.Length < 3 || string.IsNullOrWhiteSpace(r[0]) ||
                    string.IsNullOrWhiteSpace(r[1]) || !int.TryParse(r[2], out int weight))
                    throw new InvalidOperationException("Для каждой связи укажите обе вершины и целый вес.");
                nextEdges.Add(new EdgeData { from = r[0].Trim(), to = r[1].Trim(), weight = weight });
            }

            GraphData candidate = CloneGraph(WorkingGraph);
            candidate.edges = nextEdges;
            CommitGraph(candidate, "Таблица связей сохранена.");
        }
        catch (Exception ex) { Report("Сохранение связей отменено: " + ex.Message); }
    }

    public void SavePackedArrays()
    {
        if (!EnsureInitialized() || packedTable == null) return;
        try
        {
            var ve = new List<int>();
            var ld = new List<int>();
            foreach (string[] r in packedTable.ReadRows())
            {
                if (r.Length < 2 || !int.TryParse(r[0], out int value) ||
                    !int.TryParse(r[1], out int location))
                    throw new InvalidOperationException("В каждой строке VE и LD должны быть целыми числами.");
                ve.Add(value);
                ld.Add(location);
            }

            var packed = new SparseMatrixData(PackedData.MatrixSize, ve, ld);
            MakePackedUndirected(packed);
            Scheme3Compressor.ValidatePackedData(packed);
            int[,] matrix = Scheme3Compressor.Decompress(packed);
            ValidateUndirectedMatrix(matrix);
            GraphData candidate = GraphFromMatrix(matrix, WorkingGraph);
            CommitGraph(candidate, "VE/LD сохранены. Рабочий граф и восстановленная матрица обновлены.", packed);
        }
        catch (Exception ex) { Report("Сохранение VE/LD отменено: " + ex.Message); }
    }

    public void SavePackedFromManualEditor()
    {
        if (!EnsureInitialized()) return;
        try
        {
            int[,] matrix = Scheme3Compressor.Decompress(PackedData);
            ValidateUndirectedMatrix(matrix);
            GraphData candidate = GraphFromMatrix(matrix, WorkingGraph);
            CommitGraph(candidate, "Изменения Find/Change сохранены в рабочую модель графа.", PackedData);
        }
        catch (Exception ex) { Report("Сохранение изменений Find/Change отменено: " + ex.Message); }
    }

    public void SaveRestoredMatrix(int[,] editedMatrix)
    {
        if (!EnsureInitialized()) return;
        try
        {
            ValidateUndirectedMatrix(editedMatrix);
            GraphData candidate = GraphFromMatrix(editedMatrix, WorkingGraph);
            SparseMatrixData packed = Scheme3Compressor.Compress(
                new AdjacencyMatrix(editedMatrix, candidate.vertices));
            CommitGraph(candidate, "Восстановленная матрица сохранена в VE/LD. Исходная матрица не изменена.", packed);
        }
        catch (Exception ex) { Report("Сохранение матрицы отменено: " + ex.Message); }
    }

    public void FindPacked(int row, int column)
    {
        if (!EnsureInitialized()) return;
        try
        {
            int value;
            bool found = packedEditor.TryFind(row, column, out value);
            int ld = Scheme3Compressor.EncodeLocation(row - 1, column - 1, PackedData.MatrixSize);
            Report(found
                ? "Элемент [" + row + ", " + column + "] найден: " + value + ", LD = " + ld + "."
                : "Элемент [" + row + ", " + column + "] равен 0; расчётная позиция LD = " + ld + ".");
        }
        catch (Exception ex) { Report("Ошибка поиска: " + ex.Message); }
    }

    public void ChangePacked(int row, int column, int value)
    {
        if (!EnsureInitialized()) return;
        try
        {
            bool exists = packedEditor.TryFind(row, column, out int oldValue);
            if (value == 0)
            {
                if (!exists) { Report("Изменение не выполнено: связь уже отсутствует."); return; }
                packedEditor.Delete(row, column);
                Report("Связь [" + row + ", " + column + "] удалена из VE/LD. Нажмите «Сохранить» для переноса в рабочий граф.");
            }
            else if (exists)
            {
                packedEditor.Change(row, column, value);
                Report("Значение связи [" + row + ", " + column + "] изменено с " + oldValue + " на " + value + ".");
            }
            else
            {
                packedEditor.Add(row, column, value);
                Report("Связь [" + row + ", " + column + "] добавлена со значением " + value + ".");
            }

            schemeController.SetPackedMatrix(PackedData);
            packedEditor = new SparseMatrixEditor(PackedData);
            if (matrixController != null)
                matrixController.UpdateRestoredMatrix(schemeController.RestoredMatrix);
        }
        catch (Exception ex) { Report("Ошибка изменения: " + ex.Message); }
    }

    public void ImportLastExportedJson()
    {
        string path = PlayerPrefs.GetString(LastExportPathKey, string.Empty);
        ImportJsonFromPath(path);
    }

    public void ImportJsonFromPath(string path)
    {
        if (!EnsureReferences()) return;
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new InvalidOperationException("Последний экспортированный JSON не найден. Сначала выполните экспорт.");
            GraphData imported = JsonUtility.FromJson<GraphData>(File.ReadAllText(path));
            if (imported == null || imported.vertices == null || imported.edges == null ||
                imported.vertices.Count == 0 || imported.schemaVersion != 1 || imported.graphType != "undirected")
                throw new InvalidOperationException("Структура JSON не соответствует ожидаемой схеме.");

            AdjacencyMatrix matrix = AdjacencyMatrixBuilder.Build(imported);
            GraphImportValidator.Validate(imported, matrix);
            graphController.SetWorkingGraph(imported, matrix);
            schemeController.SetPackedMatrix(Scheme3Compressor.Compress(matrix));
            InitializeAfterLoad();
            Report("Импортирован последний экспортированный JSON. Исходный файл проекта не изменён.");
        }
        catch (Exception ex) { Report("Импорт JSON отменён: " + ex.Message); }
    }

    private void CommitGraph(GraphData candidate, string message, SparseMatrixData packedOverride = null)
    {
        AdjacencyMatrix matrix = AdjacencyMatrixBuilder.Build(candidate);
        GraphValidator.Validate(matrix);
        SparseMatrixData packed = packedOverride ?? Scheme3Compressor.Compress(matrix);
        Scheme3Compressor.ValidatePackedData(packed);

        graphController.SetWorkingGraph(candidate, matrix);
        schemeController.SetPackedMatrix(packed);
        packedEditor = new SparseMatrixEditor(packed);

        // Исходная матрица не меняется. Меняется только рабочая модель.
        if (matrixController != null)
            matrixController.UpdateWorkingData(matrix.Values, candidate.vertices.Select(v => v.name).ToArray());

        RefreshEdgesTable();
        RefreshPackedTable();
        Report(message + " VE/LD: " + packed.NonZeroCount + " элементов.");
    }

    private GraphData GraphFromMatrix(int[,] matrix, GraphData source)
    {
        if (matrix.GetLength(0) != source.vertices.Count)
            throw new InvalidOperationException("Размер матрицы не совпадает с количеством вершин.");
        var edges = new List<EdgeData>();
        for (int i = 0; i < matrix.GetLength(0); i++)
            for (int j = i + 1; j < matrix.GetLength(1); j++)
                if (matrix[i, j] != 0)
                    edges.Add(new EdgeData { from = source.vertices[i].name, to = source.vertices[j].name, weight = matrix[i, j] });

        GraphData result = CloneGraph(source);
        result.edges = edges;
        return result;
    }

    private void AddVertex() => verticesTable?.AppendRow(new[] { "Точки", "Новая вершина", "0" });
    private void RemoveVertex() => Report("Выберите строку и нажмите кнопку удаления.");
    private void AddEdge() => edgesTable?.AppendRow(new[] { "", "", "1" });
    private void RemoveEdge() => Report("Выберите строку и нажмите кнопку удаления.");
    private void AddPackedRow() => packedTable?.AppendRow(new[] { "1", "1" });
    private void RemovePackedRow() => Report("Выберите строку и нажмите кнопку удаления.");

    private bool EnsureInitialized()
    {
        if (initialized && graphController != null && schemeController != null &&
            graphController.LoadedGraph != null && PackedData != null) return true;
        Report("Менеджер ещё не инициализирован. Перезапустите загрузку исходных данных.");
        return false;
    }

    private bool EnsureReferences() => graphController != null && schemeController != null;

    private void Report(string message)
    {
        if (manualUiController != null) manualUiController.AppendStatusMessage(message);
        else Debug.Log(message);
    }

    private static GraphData CloneGraph(GraphData source)
    {
        return new GraphData
        {
            schemaVersion = source.schemaVersion,
            graphType = source.graphType,
            vertices = source.vertices.Select(v => new VertexData
            { category = v.category, name = v.name, additionalValue = v.additionalValue }).ToList(),
            edges = source.edges.Select(e => new EdgeData
            { from = e.from, to = e.to, weight = e.weight }).ToList()
        };
    }

    private static int[,] CloneMatrix(int[,] source)
    {
        int[,] copy = new int[source.GetLength(0), source.GetLength(1)];
        Array.Copy(source, copy, source.Length);
        return copy;
    }

    private static void MakePackedUndirected(SparseMatrixData packed)
    {
        int n = packed.MatrixSize;
        var values = new Dictionary<int, int>(packed.NonZeroCount);
        for (int i = 0; i < packed.NonZeroCount; i++)
        {
            if (values.ContainsKey(packed.LD[i]))
                throw new InvalidOperationException("В LD обнаружена повторяющаяся позиция: " + packed.LD[i]);
            values.Add(packed.LD[i], packed.VE[i]);
        }

        var additions = new List<KeyValuePair<int, int>>();
        foreach (var item in values.ToArray())
        {
            Scheme3Compressor.DecodeLocation(item.Key, n, out int row, out int column);
            if (row == column)
                throw new InvalidOperationException("Диагональные элементы должны быть нулевыми.");
            int mirror = Scheme3Compressor.EncodeLocation(column, row, n);
            if (values.TryGetValue(mirror, out int mirrorValue))
            {
                // Если пользователь изменил одну сторону, её значение считается основным.
                if (item.Key < mirror) values[mirror] = item.Value;
            }
            else additions.Add(new KeyValuePair<int, int>(mirror, item.Value));
        }
        foreach (var item in additions) values[item.Key] = item.Value;

        var ordered = values.OrderBy(x => x.Key).ToList();
        packed.VE.Clear();
        packed.LD.Clear();
        foreach (var item in ordered) { packed.VE.Add(item.Value); packed.LD.Add(item.Key); }
    }

    private static void ValidateUndirectedMatrix(int[,] matrix)
    {
        if (matrix == null || matrix.GetLength(0) != matrix.GetLength(1))
            throw new InvalidOperationException("Матрица должна быть квадратной.");
        int n = matrix.GetLength(0);
        for (int i = 0; i < n; i++)
        {
            if (matrix[i, i] != 0)
                throw new InvalidOperationException("Главная диагональ должна содержать только нули.");
            for (int j = i + 1; j < n; j++)
                if (matrix[i, j] != matrix[j, i])
                    throw new InvalidOperationException("Матрица должна быть симметричной.");
        }
    }
}
