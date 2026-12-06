using System;
using UnityEngine;

public class GraphMatrixController : MonoBehaviour
{
    private TextAsset graphJson;

    public GraphData LoadedGraph { get; private set; }
    public AdjacencyMatrix Matrix { get; private set; }

    public void LoadAndBuildMatrix()
    {
        graphJson = Resources.Load<TextAsset>("graph_data");

        if (graphJson == null)
        {
            Debug.LogError("Не удалось найти graph_data.json в папке Resources.");
            return;
        }

        try
        {
            LoadedGraph = GraphJsonLoader.Load(graphJson);
            Matrix = AdjacencyMatrixBuilder.Build(LoadedGraph);
            GraphValidator.Validate(Matrix);

            int nonZeroCount = GraphValidator.CountNonZeroElements(Matrix);

            Debug.Log("Граф успешно загружен.");
            Debug.Log("Количество вершин: " + Matrix.Size);
            Debug.Log("Количество исходных связей: " + LoadedGraph.edges.Count);
            Debug.Log("Количество ненулевых элементов матрицы: " + nonZeroCount);
            Debug.Log("Матрица симметрична, проверка пройдена.");
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка построения матрицы: " + exception.Message);
        }
    }
}
