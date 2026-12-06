using System.Collections.Generic;

public class AdjacencyMatrix
{
    public int[,] Values { get; private set; }
    public List<VertexData> Vertices { get; private set; }

    public int Size
    {
        get { return Values.GetLength(0); }
    }

    public AdjacencyMatrix(int[,] values, List<VertexData> vertices)
    {
        Values = values;
        Vertices = vertices;
    }

    public int GetValue(int row, int column)
    {
        return Values[row, column];
    }
}
