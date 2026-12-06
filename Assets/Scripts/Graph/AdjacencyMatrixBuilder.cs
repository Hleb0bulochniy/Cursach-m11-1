using System;
using System.Collections.Generic;

public static class AdjacencyMatrixBuilder
{
    public static AdjacencyMatrix Build(GraphData graph)
    {
        if (graph == null)
            throw new ArgumentNullException(nameof(graph));

        int vertexCount = graph.vertices.Count;
        int[,] matrix = new int[vertexCount, vertexCount];

        // Название вершины -> индекс строки/столбца матрицы.
        Dictionary<string, int> indexByName =
            new Dictionary<string, int>(StringComparer.Ordinal);

        for (int i = 0; i < vertexCount; i++)
        {
            VertexData vertex = graph.vertices[i];

            if (vertex == null || string.IsNullOrWhiteSpace(vertex.name))
                throw new InvalidOperationException(
                    "У вершины с индексом " + i + " отсутствует название.");

            if (indexByName.ContainsKey(vertex.name))
                throw new InvalidOperationException(
                    "Обнаружено повторяющееся название вершины: " + vertex.name);

            indexByName.Add(vertex.name, i);
        }

        // Для неориентированного графа каждая связь заполняет две ячейки.
        // Индексы в C# начинаются с 0, в пояснениях к матрице можно считать с 1.
        HashSet<string> processedEdges = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < graph.edges.Count; i++)
        {
            EdgeData edge = graph.edges[i];

            if (edge == null)
                throw new InvalidOperationException("Пустая связь в списке edges.");

            if (!indexByName.TryGetValue(edge.from, out int fromIndex))
                throw new InvalidOperationException(
                    "Вершина '" + edge.from + "' из связи №" + (i + 1) +
                    " отсутствует в списке vertices.");

            if (!indexByName.TryGetValue(edge.to, out int toIndex))
                throw new InvalidOperationException(
                    "Вершина '" + edge.to + "' из связи №" + (i + 1) +
                    " отсутствует в списке vertices.");

            if (fromIndex == toIndex)
                throw new InvalidOperationException(
                    "Обнаружена петля у вершины '" + edge.from + "'.");

            if (edge.weight == 0)
                throw new InvalidOperationException(
                    "Вес связи №" + (i + 1) + " равен нулю.");

            int first = Math.Min(fromIndex, toIndex);
            int second = Math.Max(fromIndex, toIndex);
            string edgeKey = first + ":" + second;

            if (!processedEdges.Add(edgeKey))
                throw new InvalidOperationException(
                    "Повторная связь между вершинами '" + edge.from +
                    "' и '" + edge.to + "'.");

            matrix[fromIndex, toIndex] = edge.weight;
            matrix[toIndex, fromIndex] = edge.weight;
        }

        return new AdjacencyMatrix(matrix, graph.vertices);
    }
}
