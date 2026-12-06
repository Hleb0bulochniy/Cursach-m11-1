using System;
using System.Collections.Generic;

public static class Scheme3Compressor
{
    // Упаковка по схеме III Тьюарсона.
    // В учебнике i и j начинаются с 1.
    // Обход выполняется по столбцам, внутри столбца — по строкам.
    public static SparseMatrixData Compress(AdjacencyMatrix source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        int n = source.Size;
        int[,] matrix = source.Values;

        List<int> values = new List<int>();
        List<int> locations = new List<int>();

        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int value = matrix[i, j];

                if (value != 0)
                {
                    // Перевод индексов C# (0-based) в индексы учебника (1-based).
                    int textbookI = i + 1;
                    int textbookJ = j + 1;

                    int lambda = textbookI + (textbookJ - 1) * n;

                    values.Add(value);
                    locations.Add(lambda);
                }
            }
        }

        return new SparseMatrixData(n, values, locations);
    }

    // Восстановление координат по линейной позиции LD.
    // Возвращаем индексы C# (0-based), чтобы их можно было использовать в массиве.
    public static void DecodeLocation(int lambda, int n, out int row, out int column)
    {
        if (n <= 0)
            throw new ArgumentOutOfRangeException(nameof(n));

        if (lambda < 1 || lambda > n * n)
            throw new ArgumentOutOfRangeException(nameof(lambda),
                "LD должен находиться в диапазоне от 1 до n*n.");

        // j = ceil(lambda / n), целочисленная формула для положительных чисел.
        int textbookColumn = (lambda + n - 1) / n;
        int textbookRow = lambda - (textbookColumn - 1) * n;

        row = textbookRow - 1;
        column = textbookColumn - 1;
    }

    // Обратное преобразование координат в линейную позицию LD.
    // На вход подаются индексы C# (0-based).
    public static int EncodeLocation(int row, int column, int n)
    {
        if (n <= 0)
            throw new ArgumentOutOfRangeException(nameof(n));

        if (row < 0 || row >= n || column < 0 || column >= n)
            throw new ArgumentOutOfRangeException("Координаты находятся за пределами матрицы.");

        int textbookI = row + 1;
        int textbookJ = column + 1;

        return textbookI + (textbookJ - 1) * n;
    }

    // Распаковка VE и LD обратно в квадратную матрицу.
    public static int[,] Decompress(SparseMatrixData packed)
    {
        if (packed == null)
            throw new ArgumentNullException(nameof(packed));

        ValidatePackedData(packed);

        int n = packed.MatrixSize;
        int[,] result = new int[n, n];

        for (int k = 0; k < packed.NonZeroCount; k++)
        {
            int row;
            int column;
            DecodeLocation(packed.LD[k], n, out row, out column);

            result[row, column] = packed.VE[k];
        }

        return result;
    }

    // Проверка корректности сжатого представления.
    public static void ValidatePackedData(SparseMatrixData packed)
    {
        if (packed == null)
            throw new ArgumentNullException(nameof(packed));

        if (packed.VE == null || packed.LD == null)
            throw new InvalidOperationException("VE и LD должны быть инициализированы.");

        if (packed.VE.Count != packed.LD.Count)
            throw new InvalidOperationException("Размеры VE и LD не совпадают.");

        int maxLocation = packed.MatrixSize * packed.MatrixSize;
        int previousLocation = 0;

        for (int k = 0; k < packed.NonZeroCount; k++)
        {
            if (packed.VE[k] == 0)
                throw new InvalidOperationException(
                    "В VE не должно быть нулевых значений. Индекс: " + k);

            int location = packed.LD[k];

            if (location < 1 || location > maxLocation)
                throw new InvalidOperationException(
                    "Недопустимая позиция LD: " + location);

            if (location <= previousLocation)
                throw new InvalidOperationException(
                    "Значения LD должны строго возрастать и не повторяться.");

            previousLocation = location;
        }
    }
}
