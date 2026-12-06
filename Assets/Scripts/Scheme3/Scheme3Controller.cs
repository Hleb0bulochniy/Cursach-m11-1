using System;
using UnityEngine;

public class Scheme3Controller : MonoBehaviour
{
    [SerializeField] private GraphMatrixController graphController;

    public SparseMatrixData PackedMatrix { get; private set; }
    public int[,] RestoredMatrix { get; private set; }

    // Можно привязать к отдельной кнопке "Сжать по схеме III".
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
}
