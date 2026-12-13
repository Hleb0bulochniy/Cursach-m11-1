using TMPro;
using UnityEngine;

namespace MatrixTable
{
    public sealed class MatrixTableController : MonoBehaviour
    {
        [Header("Связь с отображением")]
        [SerializeField] private MatrixTableView tableView;
        [SerializeField] private TMP_Text statusText;

        private int[,] originalMatrix;
        private int[,] restoredMatrix;
        private string[] vertexNames;
        private bool isShowingRestoredMatrix;
        private bool hasData;

        private void OnEnable()
        {
            // MatrixPanel может быть выключен при запуске. При открытии показываем уже подготовленные данные.
            if (hasData)
                DisplayCurrentMatrix();
        }

        public void Initialize(int[,] original, int[,] restored, string[] names)
        {
            if (original == null || restored == null || names == null)
                throw new System.ArgumentNullException("Для инициализации таблицы нужны обе матрицы и названия вершин.");

            if (original.GetLength(0) != original.GetLength(1) ||
                restored.GetLength(0) != restored.GetLength(1) ||
                original.GetLength(0) != restored.GetLength(0) ||
                names.Length != original.GetLength(0))
                throw new System.ArgumentException("Размеры матриц и количество названий вершин не совпадают.");

            originalMatrix = original;
            restoredMatrix = restored;
            vertexNames = (string[])names.Clone();
            isShowingRestoredMatrix = false;
            hasData = true;

            if (gameObject.activeInHierarchy)
                DisplayCurrentMatrix();

            Debug.Log("MatrixTableController: получены матрицы " +
                      original.GetLength(0) + " × " + original.GetLength(1) + ".");
        }

        public void SetOriginalData(int[,] matrix, string[] names)
        {
            if (matrix == null || names == null || matrix.GetLength(0) != names.Length)
                throw new System.ArgumentException("Матрица и названия вершин не согласованы.");

            originalMatrix = matrix;
            vertexNames = (string[])names.Clone();
            hasData = restoredMatrix != null;
        }

        public void SetRestoredData(int[,] matrix)
        {
            UpdateRestoredMatrix(matrix);
        }

        public void UpdateRestoredMatrix(int[,] updatedMatrix)
        {
            if (updatedMatrix == null)
                throw new System.ArgumentNullException(nameof(updatedMatrix));

            if (vertexNames == null || updatedMatrix.GetLength(0) != updatedMatrix.GetLength(1) ||
                updatedMatrix.GetLength(0) != vertexNames.Length)
                throw new System.ArgumentException("Новая матрица не соответствует размеру таблицы.");

            restoredMatrix = updatedMatrix;
            hasData = originalMatrix != null;

            if (isShowingRestoredMatrix && gameObject.activeInHierarchy)
                DisplayCurrentMatrix();

            Debug.Log("MatrixTableController: восстановленная матрица обновлена.");
        }

        public void ShowOriginalMatrix()
        {
            if (!CanShow(originalMatrix)) return;
            isShowingRestoredMatrix = false;
            DisplayCurrentMatrix();
        }

        public void ShowRestoredMatrix()
        {
            if (!CanShow(restoredMatrix)) return;
            isShowingRestoredMatrix = true;
            DisplayCurrentMatrix();
        }

        private void DisplayCurrentMatrix()
        {
            int[,] selected = isShowingRestoredMatrix ? restoredMatrix : originalMatrix;
            if (!CanShow(selected)) return;

            tableView.SetData(
                selected,
                vertexNames,
                isShowingRestoredMatrix ? "Восстановленная матрица" : "Исходная матрица смежности");

            if (statusText != null)
                statusText.text = isShowingRestoredMatrix
                    ? "Отображается восстановленная матрица из VE и LD."
                    : "Отображается исходная матрица смежности.";
        }

        private bool CanShow(int[,] data)
        {
            if (tableView == null)
            {
                Debug.LogError("MatrixTableController: не назначен MatrixTableView.");
                return false;
            }

            if (!hasData || data == null)
            {
                if (statusText != null) statusText.text = "Матрица ещё не подготовлена.";
                Debug.LogWarning("MatrixTableController: матрица ещё не подготовлена.");
                return false;
            }

            if (vertexNames == null || vertexNames.Length != data.GetLength(0))
            {
                Debug.LogError("MatrixTableController: названия вершин не соответствуют матрице.");
                return false;
            }

            return true;
        }
    }
}
