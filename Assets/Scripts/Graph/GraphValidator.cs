using System;

public static class GraphValidator
{
    public static void Validate(AdjacencyMatrix graphMatrix)
    {
        if (graphMatrix == null)
            throw new ArgumentNullException(nameof(graphMatrix));

        int[,] matrix = graphMatrix.Values;
        int n = graphMatrix.Size;

        if (matrix.GetLength(1) != n)
            throw new InvalidOperationException("Матрица не является квадратной.");

        // Проверка симметричности.
        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (matrix[i, j] != matrix[j, i])
                    throw new InvalidOperationException(
                        "Матрица несимметрична: элементы [" + i + "," + j +
                        "] и [" + j + "," + i + "] различаются.");
            }
        }

        // Для исходных данных без петель главная диагональ должна быть нулевой.
        for (int i = 0; i < n; i++)
        {
            if (matrix[i, i] != 0)
                throw new InvalidOperationException(
                    "На главной диагонали найден ненулевой элемент [" + i + "," + i + "].");
        }
    }

    public static int CountNonZeroElements(AdjacencyMatrix graphMatrix)
    {
        int count = 0;
        int[,] matrix = graphMatrix.Values;

        for (int i = 0; i < graphMatrix.Size; i++)
        {
            for (int j = 0; j < graphMatrix.Size; j++)
            {
                if (matrix[i, j] != 0)
                    count++;
            }
        }

        return count;
    }
}
