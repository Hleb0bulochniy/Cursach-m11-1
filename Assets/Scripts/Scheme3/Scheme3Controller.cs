using System;
using UnityEngine;

public class Scheme3Controller : MonoBehaviour
{
    [SerializeField] private GraphMatrixController graphController;

    public SparseMatrixData PackedMatrix { get; private set; }
    public int[,] RestoredMatrix { get; private set; }
    public void SetPackedMatrix(SparseMatrixData packed)
    {
        Scheme3Compressor.ValidatePackedData(packed);
        PackedMatrix = packed;
        RestoredMatrix = Scheme3Compressor.Decompress(packed);
    }

    public void CompressAndCheck()
    {
        try
        {
            if (graphController == null || graphController.Matrix == null)
                throw new InvalidOperationException(
                    "Сначала загрузите исходные данные и постройте матрицу смежности.");

            PackedMatrix = Scheme3Compressor.Compress(graphController.Matrix);
            Scheme3Compressor.ValidatePackedData(PackedMatrix);

            RestoredMatrix = Scheme3Compressor.Decompress(PackedMatrix);

            string comparisonMessage;
            bool matricesEqual = MatrixComparison.AreEqual(
                graphController.Matrix.Values,
                RestoredMatrix,
                out comparisonMessage);

            Debug.Log("Сжатие по схеме III завершено.");
            Debug.Log("Размер матрицы: " + PackedMatrix.MatrixSize + " x " +
                      PackedMatrix.MatrixSize);
            Debug.Log("Количество элементов VE: " + PackedMatrix.VE.Count);
            Debug.Log("Количество элементов LD: " + PackedMatrix.LD.Count);
            Debug.Log("Проверка восстановления: " + comparisonMessage);

            if (!matricesEqual)
                Debug.LogError("Проверка не пройдена: данные изменились при сжатии.");
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка схемы III: " + exception.Message);
        }
    }
    /// <summary>Повторно восстанавливает матрицу из актуальных массивов VE и LD.</summary>
    public int[,] RefreshRestoredMatrix()
    {
        if (PackedMatrix == null)
            throw new InvalidOperationException("Сначала выполните сжатие матрицы по схеме III.");

        Scheme3Compressor.ValidatePackedData(PackedMatrix);
        RestoredMatrix = Scheme3Compressor.Decompress(PackedMatrix);
        Debug.Log("Восстановленная матрица обновлена из актуальных VE и LD.");
        return RestoredMatrix;
    }

}
