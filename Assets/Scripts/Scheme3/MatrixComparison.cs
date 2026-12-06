using System;

public static class MatrixComparison
{
    public static bool AreEqual(int[,] first, int[,] second, out string message)
    {
        if (first == null || second == null)
        {
            message = "Одна из матриц не задана.";
            return false;
        }

        if (first.GetLength(0) != second.GetLength(0) ||
            first.GetLength(1) != second.GetLength(1))
        {
            message = "Размеры матриц различаются.";
            return false;
        }

        int rows = first.GetLength(0);
        int columns = first.GetLength(1);

        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < columns; j++)
            {
                if (first[i, j] != second[i, j])
                {
                    message = "Различие найдено в ячейке [" + i + ", " + j +
                              "]: исходное значение = " + first[i, j] +
                              ", восстановленное = " + second[i, j] + ".";
                    return false;
                    // aa
                }
            }
        }

        message = "Матрицы полностью совпадают.";
        return true;
    }
}
