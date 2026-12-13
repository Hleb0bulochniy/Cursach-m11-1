using System;
using System.Collections.Generic;

public class GraphConnectivityReport
{
    public int VertexCount { get; private set; }
    public List<int> IsolatedVertices { get; private set; }

    public int IsolatedCount
    {
        get { return IsolatedVertices.Count; }
    }

    public bool HasNoIsolatedVertices
    {
        get { return VertexCount > 0 && IsolatedCount == 0; }
    }

    public GraphConnectivityReport(int vertexCount, List<int> isolatedVertices)
    {
        VertexCount = vertexCount;
        IsolatedVertices = isolatedVertices ?? new List<int>();
    }
}

public static class GraphConnectivityValidator
{
    public static GraphConnectivityReport Analyze(AdjacencyMatrix graph)
    {
        if (graph == null || graph.Values == null)
            throw new ArgumentNullException(nameof(graph));

        int n = graph.Size;
        List<int> isolated = new List<int>();

        for (int row = 0; row < n; row++)
        {
            bool hasConnection = false;

            for (int column = 0; column < n; column++)
            {
                if (graph.Values[row, column] != 0)
                {
                    hasConnection = true;
                    break;
                }
            }

            if (!hasConnection)
                isolated.Add(row + 1);
        }

        return new GraphConnectivityReport(n, isolated);
    }
}
