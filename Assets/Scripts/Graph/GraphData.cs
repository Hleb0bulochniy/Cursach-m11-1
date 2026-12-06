using System;
using System.Collections.Generic;

[Serializable]
public class GraphData
{
    public int schemaVersion;
    public string graphType;
    public List<VertexData> vertices;
    public List<EdgeData> edges;
}

[Serializable]
public class VertexData
{
    public string category;
    public string name;

    // Поле присутствует только у некоторых категорий.
    // Если в JSON его нет, JsonUtility оставит значение равным 0.
    public int additionalValue;
}

[Serializable]
public class EdgeData
{
    public string from;
    public string to;
    public int weight;
}
