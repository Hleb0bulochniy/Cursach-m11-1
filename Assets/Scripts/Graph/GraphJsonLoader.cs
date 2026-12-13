using System;
using UnityEngine;

public static class GraphJsonLoader
{
    public static GraphData Load(TextAsset jsonFile)
    {
        if (jsonFile == null)
            throw new ArgumentNullException(nameof(jsonFile), "JSON-файл не назначен.");

        GraphData data;

        try
        {
            data = JsonUtility.FromJson<GraphData>(jsonFile.text);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Не удалось прочитать JSON-файл: " + exception.Message, exception);
        }

        ValidateStructure(data);
        return data;
    }

    private static void ValidateStructure(GraphData data)
    {
        if (data == null)
            throw new InvalidOperationException("JSON пустой или имеет неверную структуру.");

        if (data.vertices == null || data.vertices.Count == 0)
            throw new InvalidOperationException("В JSON отсутствует список вершин.");

        if (data.edges == null)
            throw new InvalidOperationException("В JSON отсутствует список связей.");

        if (data.schemaVersion != 1)
            throw new InvalidOperationException(
                "Неподдерживаемая версия JSON. Ожидалась schemaVersion = 1.");

        if (data.graphType != "undirected")
            throw new InvalidOperationException(
                "Ожидался неориентированный граф (graphType = undirected).");
    }
}
