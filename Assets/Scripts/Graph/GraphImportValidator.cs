using System;
using System.Collections.Generic;

public static class GraphImportValidator
{
    public static GraphImportValidationReport Validate(GraphData source, AdjacencyMatrix matrix)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (matrix == null) throw new ArgumentNullException(nameof(matrix));

        GraphImportValidationReport report = new GraphImportValidationReport();

        GraphValidator.Validate(matrix);
        report.AddPassed("Матрица квадратная, симметричная; главная диагональ нулевая.");

        ValidateMatrixAgainstEdges(source, matrix);
        report.AddPassed("Матрица соответствует исходному списку связей.");

        GraphConnectivityReport connectivity = GraphConnectivityValidator.Analyze(matrix);
        report.Connectivity = connectivity;
        if (connectivity.HasNoIsolatedVertices)
            report.AddPassed("У каждой вершины есть хотя бы одна связь.");
        else
            report.AddWarning("Есть вершины без связей. Проверка носит информационный характер.");

        // Диагностическая проверка: её результат не влияет на загрузку,
        // сжатие, редактирование и экспорт матрицы.
        ConsumerSourceReachabilityReport reachability =
            ConsumerSourceReachabilityValidator.Analyze(source);
        report.ConsumerSourceReachability = reachability;

        if (reachability.AllConsumersReachSource)
            report.AddPassed("Каждый потребитель может дойти до источника через точки.");
        else
            report.AddWarning("Не для каждого потребителя найден путь к источнику через точки. " +
                "Данные всё равно будут загружены и обработаны.");

        ValidateScheme3RoundTrip(matrix);
        report.AddPassed("Проверка схемы III пройдена: VE/LD восстановили исходную матрицу без отличий.");

        return report;
    }

    private static void ValidateMatrixAgainstEdges(GraphData source, AdjacencyMatrix matrix)
    {
        if (source.vertices.Count != matrix.Size)
            throw new InvalidOperationException("Количество вершин не совпадает с размером матрицы.");

        Dictionary<string, int> indexByName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < source.vertices.Count; i++)
            indexByName.Add(source.vertices[i].name, i);

        int expectedNonZero = source.edges.Count * 2;
        int actualNonZero = GraphValidator.CountNonZeroElements(matrix);
        if (actualNonZero != expectedNonZero)
            throw new InvalidOperationException("Количество ненулевых ячеек матрицы (" +
                actualNonZero + ") не равно удвоенному количеству исходных связей (" +
                expectedNonZero + "). Возможны потерянные или лишние связи.");

        for (int i = 0; i < source.edges.Count; i++)
        {
            EdgeData edge = source.edges[i];
            int from = indexByName[edge.from];
            int to = indexByName[edge.to];
            if (matrix.Values[from, to] != edge.weight || matrix.Values[to, from] != edge.weight)
                throw new InvalidOperationException("Связь №" + (i + 1) +
                    " не совпадает с соответствующими ячейками матрицы.");
        }
    }

    private static void ValidateScheme3RoundTrip(AdjacencyMatrix source)
    {
        SparseMatrixData packed = Scheme3Compressor.Compress(source);
        Scheme3Compressor.ValidatePackedData(packed);

        if (packed.VE.Count != GraphValidator.CountNonZeroElements(source))
            throw new InvalidOperationException("Количество элементов VE не равно количеству ненулевых элементов матрицы.");

        for (int i = 0; i < packed.LD.Count; i++)
        {
            int row, column;
            Scheme3Compressor.DecodeLocation(packed.LD[i], packed.MatrixSize, out row, out column);
            int encoded = Scheme3Compressor.EncodeLocation(row, column, packed.MatrixSize);
            if (encoded != packed.LD[i])
                throw new InvalidOperationException("Ошибка преобразования LD в координаты и обратно. Позиция: " + packed.LD[i]);
        }

        int[,] restored = Scheme3Compressor.Decompress(packed);
        string message;
        if (!MatrixComparison.AreEqual(source.Values, restored, out message))
            throw new InvalidOperationException("Матрица после восстановления не совпадает с исходной. " + message);
    }
}
