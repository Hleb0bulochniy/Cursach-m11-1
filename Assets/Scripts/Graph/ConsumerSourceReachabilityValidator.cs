using System;
using System.Collections.Generic;

/// <summary>
/// Проверяет, может ли каждый потребитель попасть хотя бы к одному источнику,
/// проходя по вершинам категории "Точки".
/// Связи графа рассматриваются как неориентированные.
/// </summary>
public class ConsumerSourceReachabilityReport
{
    public int ConsumerCount { get; private set; }
    public int ReachableConsumerCount { get; private set; }
    public List<string> UnreachableConsumers { get; private set; }
    public Dictionary<string, string> ReachedSources { get; private set; }

    public bool AllConsumersReachSource
    {
        get { return ConsumerCount > 0 && ReachableConsumerCount == ConsumerCount; }
    }

    public ConsumerSourceReachabilityReport(
        int consumerCount,
        int reachableConsumerCount,
        List<string> unreachableConsumers,
        Dictionary<string, string> reachedSources)
    {
        ConsumerCount = consumerCount;
        ReachableConsumerCount = reachableConsumerCount;
        UnreachableConsumers = unreachableConsumers ?? new List<string>();
        ReachedSources = reachedSources ?? new Dictionary<string, string>();
    }
}

public static class ConsumerSourceReachabilityValidator
{
    private const string ConsumerCategory = "Потребители";
    private const string PointCategory = "Точки";
    private const string SourceCategory = "Источники";

    public static ConsumerSourceReachabilityReport Analyze(GraphData graph)
    {
        if (graph == null)
            throw new ArgumentNullException(nameof(graph));

        if (graph.vertices == null || graph.edges == null)
            throw new InvalidOperationException("В исходных данных отсутствует список вершин или связей.");

        int count = graph.vertices.Count;
        Dictionary<string, int> indexByName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            VertexData vertex = graph.vertices[i];
            if (vertex == null || string.IsNullOrEmpty(vertex.name))
                throw new InvalidOperationException("У одной из вершин отсутствует название.");

            indexByName.Add(vertex.name, i);
        }

        List<int>[] adjacency = new List<int>[count];
        for (int i = 0; i < count; i++)
            adjacency[i] = new List<int>();

        for (int i = 0; i < graph.edges.Count; i++)
        {
            EdgeData edge = graph.edges[i];
            int from = indexByName[edge.from];
            int to = indexByName[edge.to];

            adjacency[from].Add(to);
            adjacency[to].Add(from);
        }

        List<int> sources = new List<int>();
        List<int> consumers = new List<int>();

        for (int i = 0; i < count; i++)
        {
            string category = graph.vertices[i].category;
            if (category == SourceCategory)
                sources.Add(i);
            else if (category == ConsumerCategory)
                consumers.Add(i);
        }

        List<string> unreachable = new List<string>();
        Dictionary<string, string> reachedSources = new Dictionary<string, string>(StringComparer.Ordinal);
        int reachableCount = 0;

        for (int i = 0; i < consumers.Count; i++)
        {
            int consumerIndex = consumers[i];
            int sourceIndex = FindReachableSource(graph, adjacency, consumerIndex);

            if (sourceIndex >= 0)
            {
                reachableCount++;
                reachedSources.Add(
                    graph.vertices[consumerIndex].name,
                    graph.vertices[sourceIndex].name);
            }
            else
            {
                unreachable.Add(graph.vertices[consumerIndex].name);
            }
        }

        return new ConsumerSourceReachabilityReport(
            consumers.Count,
            reachableCount,
            unreachable,
            reachedSources);
    }

    private static int FindReachableSource(
        GraphData graph,
        List<int>[] adjacency,
        int consumerIndex)
    {
        Queue<int> queue = new Queue<int>();
        bool[] visited = new bool[graph.vertices.Count];

        visited[consumerIndex] = true;
        queue.Enqueue(consumerIndex);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            for (int i = 0; i < adjacency[current].Count; i++)
            {
                int next = adjacency[current][i];
                if (visited[next])
                    continue;

                string category = graph.vertices[next].category;

                if (category == SourceCategory)
                    return next;

                // Между потребителем и источником разрешено проходить
                // только через промежуточные вершины категории "Точки".
                if (category == PointCategory)
                {
                    visited[next] = true;
                    queue.Enqueue(next);
                }
            }
        }

        return -1;
    }
}
