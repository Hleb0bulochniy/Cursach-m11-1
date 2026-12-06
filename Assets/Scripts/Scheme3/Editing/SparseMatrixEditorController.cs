using System;
using UnityEngine;

public class SparseMatrixEditorController : MonoBehaviour
{
    [SerializeField] private Scheme3Controller scheme3Controller;

    private SparseMatrixEditor editor;

    public void InitializeEditor()
    {
        try
        {
            if (scheme3Controller == null || scheme3Controller.PackedMatrix == null)
                throw new InvalidOperationException(
                    "Сначала выполните сжатие матрицы по схеме III.");

            editor = new SparseMatrixEditor(scheme3Controller.PackedMatrix);
            Debug.Log("Редактор сжатой матрицы инициализирован.");
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка инициализации редактора: " + exception.Message);
        }
    }

    // Тестовый поиск. Координаты задаются с 1.
    public void FindExample(int row, int column)
    {
        if (!EnsureInitialized())
            return;

        try
        {
            int value;
            bool found = editor.TryFind(row, column, out value);

            if (found)
                Debug.Log("Элемент [" + row + ", " + column + "] найден. Значение: " + value);
            else
                Debug.Log("Элемент [" + row + ", " + column + "] равен 0 (не хранится в VE/LD).");
        }
        catch (Exception exception)
        {
            Debug.LogError("Ошибка поиска: " + exception.Message);
        }
    }

    public void AddExample(int row, int column, int value)
    {
        ExecuteOperation("Добавление", delegate { editor.Add(row, column, value); });
    }

    public void ChangeExample(int row, int column, int value)
    {
        ExecuteOperation("Изменение", delegate { editor.Change(row, column, value); });
    }

    public void DeleteExample(int row, int column)
    {
        ExecuteOperation("Удаление", delegate { editor.Delete(row, column); });
    }

    private void ExecuteOperation(string operationName, Action action)
    {
        if (!EnsureInitialized())
            return;

        try
        {
            action();
            Debug.Log(operationName + " выполнено успешно. Ненулевых элементов: " +
                      editor.NonZeroCount);

            // Контроль: после каждой операции проверяем, что сжатая матрица корректна,
            // а восстановленная матрица остаётся симметричной.
            int[,] restored = Scheme3Compressor.Decompress(
                scheme3Controller.PackedMatrix);

            ValidateSymmetry(restored);
        }
        catch (Exception exception)
        {
            Debug.LogError(operationName + ": " + exception.Message);
        }
    }

    private bool EnsureInitialized()
    {
        if (editor != null)
            return true;

        Debug.LogError("Сначала вызовите InitializeEditor().");
        return false;
    }

    private static void ValidateSymmetry(int[,] matrix)
    {
        int n = matrix.GetLength(0);

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                if (matrix[i, j] != matrix[j, i])
                    throw new InvalidOperationException(
                        "После операции нарушена симметричность матрицы.");
            }
        }
    }
}
