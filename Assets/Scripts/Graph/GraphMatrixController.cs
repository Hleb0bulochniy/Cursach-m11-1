using System;
using UnityEngine;

public class GraphMatrixController : MonoBehaviour
{
    [SerializeField] private TextAsset graphJson;

    public GraphData LoadedGraph { get; private set; }
    public AdjacencyMatrix Matrix { get; private set; }
    public GraphImportValidationReport ValidationReport { get; private set; }

    public void SetWorkingGraph(GraphData graph, AdjacencyMatrix matrix)
    {
        if (graph == null || matrix == null) throw new ArgumentNullException("Рабочий граф и матрица обязательны.");
        LoadedGraph = graph; Matrix = matrix;
    }

    public void LoadAndBuildMatrix()
    {
        LoadedGraph = null;
        Matrix = null;
        ValidationReport = null;

        try
        {
            GraphData loaded = GraphJsonLoader.Load(graphJson);
            AdjacencyMatrix built = AdjacencyMatrixBuilder.Build(loaded);
            GraphImportValidationReport report = GraphImportValidator.Validate(loaded, built);
            LoadedGraph = loaded;
            Matrix = built;
            ValidationReport = report;

            Debug.Log("Импорт JSON завершён. Вершин: " + Matrix.Size +
                      "; исходных связей: " + LoadedGraph.edges.Count + ".");
            if (report.AllChecksPassed)
                Debug.Log(report.ToString());
            else
                Debug.LogWarning(report.ToString());
        }
        catch (Exception exception)
        {
            LoadedGraph = null;
            Matrix = null;
            ValidationReport = null;
            Debug.LogError("Импорт не пройден: " + exception.Message);
        }
    }
}
