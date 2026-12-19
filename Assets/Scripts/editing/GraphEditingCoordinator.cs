using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using EditableGraphTables;
using MatrixTable;

/// <summary>Единая точка согласования четырёх представлений графа.</summary>
public sealed class GraphEditingCoordinator : MonoBehaviour
{
    [Header("Основные контроллеры")]
    [SerializeField] private GraphMatrixController graphController;
    [SerializeField] private Scheme3Controller schemeController;
    [SerializeField] private MatrixTableController matrixController;
    [Header("Редактируемые таблицы")]
    [SerializeField] private EditableTableView verticesTable;
    [SerializeField] private EditableTableView edgesTable;
    [SerializeField] private EditableTableView packedTable;
    [SerializeField] private Scheme3ManualUIController manualUiController;

    private bool initialized;
    private int[,] immutableOriginalMatrix;
    private string[] immutableOriginalNames;

    private void Awake()
    {
        if (manualUiController == null) manualUiController = FindObjectOfType<Scheme3ManualUIController>();
    }

    private void Update()
    {
        if (!initialized && graphController != null && schemeController != null && graphController.LoadedGraph != null && schemeController.PackedMatrix != null)
        {
            CaptureOriginal(); RefreshAllTables(); initialized = true;
        }
    }

    public void CaptureOriginal()
    {
        if (graphController == null || graphController.Matrix == null) throw new InvalidOperationException("Исходная матрица ещё не загружена.");
        immutableOriginalMatrix = CloneMatrix(graphController.Matrix.Values);
        initialized = true;
        immutableOriginalNames = graphController.LoadedGraph.vertices.Select(v => v.name).ToArray();
        if (matrixController != null) { matrixController.Initialize(immutableOriginalMatrix, schemeController.RestoredMatrix, immutableOriginalNames); matrixController.SetSaveCallback(SaveRestoredMatrix); if (manualUiController != null) matrixController.SetStatusTarget(manualUiController.SharedStatusText); }
    }

    public void RefreshAllTables()
    {
        GraphData g = graphController.LoadedGraph;
        if (verticesTable != null) verticesTable.Initialize("Объекты / вершины", new[] { "Категория", "Название", "Доп. значение" },
            g.vertices.Select(v => new[] { v.category, v.name, v.additionalValue.ToString() }).ToList(), SaveVertices, AddVertex, RemoveVertex, false, 0, Report);
        if (edgesTable != null) edgesTable.Initialize("Связи", new[] { "Откуда", "Куда", "Вес" },
            g.edges.Select(e => new[] { e.from, e.to, e.weight.ToString() }).ToList(), SaveEdges, AddEdge, RemoveEdge, false, 0, Report);
        RefreshPackedTable();
    }

    public void SaveVertices()
    {
        try
        {
            var rows = verticesTable.ReadRows(); var next = new List<VertexData>();
            foreach (var r in rows)
            {
                if (r.Length < 3 || string.IsNullOrWhiteSpace(r[0]) || string.IsNullOrWhiteSpace(r[1])) throw new Exception("Категория и название вершины обязательны.");
                if (!int.TryParse(r[2], out int extra)) throw new Exception("Дополнительное значение должно быть целым числом.");
                next.Add(new VertexData { category = r[0].Trim(), name = r[1].Trim(), additionalValue = extra });
            }
            var old = graphController.LoadedGraph.vertices;
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var retainedIndices = new HashSet<int>();
            List<int> sourceIndices = verticesTable.GetSourceRowIndices();
            for (int i = 0; i < Math.Min(sourceIndices.Count, next.Count); i++)
            {
                int sourceIndex = sourceIndices[i];
                if (sourceIndex >= 0 && sourceIndex < old.Count)
                {
                    retainedIndices.Add(sourceIndex);
                    map[old[sourceIndex].name] = next[i].name;
                }
            }
            var deletedNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < old.Count; i++) if (!retainedIndices.Contains(i)) deletedNames.Add(old[i].name);
            graphController.LoadedGraph.edges.RemoveAll(e => deletedNames.Contains(e.from) || deletedNames.Contains(e.to));
            foreach (var edge in graphController.LoadedGraph.edges)
            {
                if (map.TryGetValue(edge.from, out string from)) edge.from = from;
                if (map.TryGetValue(edge.to, out string to)) edge.to = to;
            }
            graphController.LoadedGraph.vertices = next;
            RebuildFromGraph("Таблица вершин сохранена в рабочую модель.");
        }
        catch (Exception ex) { Report("Сохранение вершин отменено: " + ex.Message); }
    }

    public void SaveEdges()
    {
        try
        {
            var rows = edgesTable.ReadRows(); var next = new List<EdgeData>();
            foreach (var r in rows)
            {
                if (r.Length < 3 || !int.TryParse(r[2], out int w)) throw new Exception("Вес каждой связи должен быть целым числом.");
                next.Add(new EdgeData { from = r[0].Trim(), to = r[1].Trim(), weight = w });
            }
            graphController.LoadedGraph.edges = next;
            RebuildFromGraph("Таблица связей сохранена в рабочую модель.");
        }
        catch (Exception ex) { Report("Сохранение связей отменено: " + ex.Message); }
    }

    public void SavePackedArrays()
    {
        try
        {
            var rows = packedTable.ReadRows(); var ve = new List<int>(); var ld = new List<int>();
            foreach (var r in rows)
            {
                if (r.Length < 2 || !int.TryParse(r[0], out int v) || !int.TryParse(r[1], out int l)) throw new Exception("В каждой строке VE и LD должны быть целыми числами.");
                ve.Add(v); ld.Add(l);
            }
            var packed = new SparseMatrixData(schemeController.PackedMatrix.MatrixSize, ve, ld);
            MakePackedUndirected(packed);
            Scheme3Compressor.ValidatePackedData(packed);
            int[,] matrix = Scheme3Compressor.Decompress(packed);
            ValidateUndirectedMatrix(matrix);
            if (matrix.GetLength(0) != graphController.LoadedGraph.vertices.Count) throw new Exception("Размер VE/LD не совпадает с количеством вершин.");
            schemeController.SetPackedMatrix(packed);
            RebuildGraphFromMatrix(matrix);
            RefreshPackedTable();
            UpdateRestoredMatrix(matrix);
            Report("VE/LD сохранены. Восстановленная матрица и рабочий граф обновлены.");
        }
        catch (Exception ex) { Report("Сохранение VE/LD отменено: " + ex.Message); }
    }

    /// <summary>Кнопка Save рядом с Find/Change: переносит изменения ручного редактора VE/LD в рабочий GraphData.</summary>
    public void SavePackedFromManualEditor()
    {
        try
        {
            int[,] matrix = schemeController.RefreshRestoredMatrix();
            ValidateUndirectedMatrix(matrix);
            if (matrix.GetLength(0) != graphController.LoadedGraph.vertices.Count) throw new Exception("Размер матрицы не совпадает с количеством вершин.");
            RebuildGraphFromMatrix(matrix);
            RefreshPackedTable(); UpdateRestoredMatrix(matrix);
            Report("Изменения Find/Change сохранены в рабочую модель графа.");
        }
        catch (Exception ex) { Report("Сохранение изменений Find/Change отменено: " + ex.Message); }
    }

    public void SaveRestoredMatrix(int[,] editedMatrix)
    {
        try
        {
            ValidateUndirectedMatrix(editedMatrix);
            if (editedMatrix.GetLength(0) != graphController.LoadedGraph.vertices.Count) throw new Exception("Размер матрицы не совпадает с количеством вершин.");
            var packed = Scheme3Compressor.Compress(new AdjacencyMatrix(editedMatrix, graphController.LoadedGraph.vertices));
            schemeController.SetPackedMatrix(packed);
            RebuildGraphFromMatrix(editedMatrix);
            RefreshPackedTable(); UpdateRestoredMatrix(editedMatrix);
            Report("Восстановленная матрица сохранена в VE/LD. Исходная матрица не изменена.");
        }
        catch (Exception ex) { Report("Сохранение матрицы отменено: " + ex.Message); }
    }

    private const string LastExportPathKey = "Scheme3_LastExportedJsonPath";

    public void ImportLastExportedJson()
    {
        string path = PlayerPrefs.GetString(LastExportPathKey, string.Empty);
        ImportJsonFromPath(path);
    }

    public void ImportJsonFromPath(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path)) throw new Exception("Указанный JSON-файл не найден.");
            GraphData imported = JsonUtility.FromJson<GraphData>(System.IO.File.ReadAllText(path));
            if (imported == null || imported.vertices == null || imported.edges == null || imported.vertices.Count == 0 || imported.schemaVersion != 1 || imported.graphType != "undirected") throw new Exception("Структура JSON не соответствует ожидаемой схеме.");
            AdjacencyMatrix m = AdjacencyMatrixBuilder.Build(imported);
            graphController.SetWorkingGraph(imported, m);
            schemeController.SetPackedMatrix(Scheme3Compressor.Compress(m));
            RefreshAllTables(); UpdateRestoredMatrix(schemeController.RestoredMatrix);
            Report("Импортирован отдельный JSON-файл. Исходный JSON проекта не изменён.");
        }
        catch (Exception ex) { Report("Импорт отменён: " + ex.Message); }
    }

    private void RebuildFromGraph(string message)
    {
        AdjacencyMatrix matrix = AdjacencyMatrixBuilder.Build(graphController.LoadedGraph);
        graphController.SetWorkingGraph(graphController.LoadedGraph, matrix);
        SparseMatrixData packed = Scheme3Compressor.Compress(matrix);
        schemeController.SetPackedMatrix(packed);
        RefreshAllTables(); UpdateRestoredMatrix(Scheme3Compressor.Decompress(packed));
        Report(message + " VE/LD пересозданы.");
    }

    private void RebuildGraphFromMatrix(int[,] matrix)
    {
        ValidateUndirectedMatrix(matrix);
        var vertices = graphController.LoadedGraph.vertices;
        if (vertices.Count != matrix.GetLength(0)) throw new Exception("Размер матрицы не совпадает с количеством вершин. Сначала согласуйте таблицу вершин.");
        var edges = new List<EdgeData>();
        for (int i = 0; i < matrix.GetLength(0); i++) for (int j = i + 1; j < matrix.GetLength(1); j++)
            if (matrix[i, j] != 0) edges.Add(new EdgeData { from = vertices[i].name, to = vertices[j].name, weight = matrix[i, j] });
        graphController.LoadedGraph.edges = edges;
        graphController.SetWorkingGraph(graphController.LoadedGraph, new AdjacencyMatrix(matrix, vertices));
        RefreshAllTables();
    }

    private void RefreshPackedTable()
    {
        if (packedTable == null || schemeController.PackedMatrix == null) return;
        var p = schemeController.PackedMatrix; var rows = new List<string[]>();
        for (int i = 0; i < p.VE.Count; i++) rows.Add(new[] { p.VE[i].ToString(), p.LD[i].ToString() });
        packedTable.Initialize("Сжатые массивы VE / LD", new[] { "VE", "LD" }, rows, SavePackedArrays, AddPackedRow, RemovePackedRow, true, p.MatrixSize, Report);
    }
    private void UpdateRestoredMatrix(int[,] matrix) { if (matrixController != null) matrixController.UpdateWorkingData(matrix, graphController.LoadedGraph.vertices.Select(v => v.name).ToArray()); }
    private void AddVertex() { verticesTable.AppendRow(new[] { "Точки", "Новая вершина", "0" }); }
    private void RemoveVertex() { Report("Удаление выполняется кнопкой «Удалить выбранную строку» в таблице."); }
    private void AddEdge() { edgesTable.AppendRow(new[] { "", "", "1" }); }
    private void RemoveEdge() { Report("Удаление выполняется кнопкой «Удалить выбранную строку» в таблице."); }
    private void AddPackedRow() { packedTable.AppendRow(new[] { "1", "1" }); }
    private void RemovePackedRow() { Report("Удаление выполняется кнопкой «Удалить выбранную строку» в таблице."); }

    private static void MakePackedUndirected(SparseMatrixData packed)
    {
        int n = packed.MatrixSize;
        var values = new Dictionary<int, int>();
        for (int i = 0; i < packed.LD.Count; i++) values[packed.LD[i]] = packed.VE[i];
        var additions = new List<KeyValuePair<int, int>>();
        foreach (var item in values.ToArray())
        {
            Scheme3Compressor.DecodeLocation(item.Key, n, out int row, out int column);
            int mirror = Scheme3Compressor.EncodeLocation(column, row, n);
            if (values.ContainsKey(mirror)) values[mirror] = item.Value;
            else additions.Add(new KeyValuePair<int, int>(mirror, item.Value));
        }
        foreach (var item in additions) values[item.Key] = item.Value;
        var ordered = values.OrderBy(x => x.Key).ToList();
        packed.VE.Clear(); packed.LD.Clear();
        foreach (var item in ordered) { packed.VE.Add(item.Value); packed.LD.Add(item.Key); }
    }

    private static void ValidateUndirectedMatrix(int[,] m)
    {
        if (m == null || m.GetLength(0) != m.GetLength(1)) throw new Exception("Матрица должна быть квадратной.");
        int n = m.GetLength(0);
        for (int i = 0; i < n; i++) { if (m[i, i] != 0) throw new Exception("Петли на диагонали не поддерживаются."); for (int j = i + 1; j < n; j++) if (m[i, j] != m[j, i]) throw new Exception("Матрица должна быть симметричной."); }
    }
    private static int[,] CloneMatrix(int[,] a) { var b = new int[a.GetLength(0), a.GetLength(1)]; Array.Copy(a, b, a.Length); return b; }
    private void Report(string s)
    {
        if (manualUiController != null) manualUiController.AppendStatusMessage(s);
        else Debug.LogWarning("GraphEditingCoordinator: назначьте Scheme3ManualUIController для общего поля логов. " + s);
    }
}
