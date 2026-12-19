using EditableGraphTables;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace MatrixTable
{
    public sealed class MatrixTableController : MonoBehaviour
    {
        [Header("Связь с отображением")]
        [SerializeField] private MatrixTableView tableView;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button saveRestoredButton;
        private int[,] pendingRestoredMatrix;
        private System.Action<int[,]> saveCallback;

        private int[,] originalMatrix;
        private int[,] restoredMatrix;
        private string[] vertexNames;
        private bool isShowingRestoredMatrix;
        private bool hasData;
        private string[] originalVertexNames;

        private void Awake()
        {
            if (saveRestoredButton != null) saveRestoredButton.onClick.AddListener(SavePendingRestoredMatrix);
        }

        public void SetSaveCallback(System.Action<int[,]> callback) { saveCallback = callback; }
        public void SetStatusTarget(TMP_Text target) { statusText = target; }
        public void SavePendingRestoredMatrix()
        {
            if (!isShowingRestoredMatrix) { SetStatus("Исходная матрица доступна только для просмотра."); return; }
            if (pendingRestoredMatrix == null) return;
            saveCallback?.Invoke(Clone(pendingRestoredMatrix));
            pendingRestoredMatrix = null;
        }
        private void OnCellEdited(int row, int column, string raw)
        {
            if (!isShowingRestoredMatrix) return;
            if (!int.TryParse(raw, out int value)) { SetStatus("Введите целое число."); DisplayCurrentMatrix(); return; }
            if (row == column && value != 0) { SetStatus("Диагональные элементы должны быть равны нулю."); DisplayCurrentMatrix(); return; }
            restoredMatrix[row, column] = value;
            if (row != column) restoredMatrix[column, row] = value;
            pendingRestoredMatrix = Clone(restoredMatrix);
            if (tableView != null) tableView.RefreshData();
            SetStatus("Есть несохранённые изменения. Нажмите «Сохранить матрицу».");
        }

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

            originalMatrix = Clone(original);
            restoredMatrix = Clone(restored);
            originalVertexNames = (string[])names.Clone();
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

            originalMatrix = Clone(matrix);
            originalVertexNames = (string[])names.Clone();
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

            restoredMatrix = Clone(updatedMatrix);
            pendingRestoredMatrix = null;
            hasData = originalMatrix != null;

            if (isShowingRestoredMatrix && gameObject.activeInHierarchy)
                DisplayCurrentMatrix();

            Debug.Log("MatrixTableController: восстановленная матрица обновлена.");
        }


        public void UpdateWorkingData(int[,] matrix, string[] names)
        {
            if (matrix == null || names == null || matrix.GetLength(0) != matrix.GetLength(1) || matrix.GetLength(0) != names.Length)
                throw new System.ArgumentException("Рабочая матрица и названия вершин не согласованы.");
            restoredMatrix = Clone(matrix);
            pendingRestoredMatrix = null;
            vertexNames = (string[])names.Clone();
            hasData = originalMatrix != null;
            if (isShowingRestoredMatrix && gameObject.activeInHierarchy) DisplayCurrentMatrix();
        }

        public bool IsShowingRestoredMatrix { get { return isShowingRestoredMatrix; } }
        private static int[,] Clone(int[,] source)
        {
            int[,] copy = new int[source.GetLength(0), source.GetLength(1)];
            System.Array.Copy(source, copy, source.Length); return copy;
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
                isShowingRestoredMatrix ? vertexNames : originalVertexNames,
                isShowingRestoredMatrix ? "Восстановленная матрица" : "Исходная матрица смежности");
            tableView.SetEditable(isShowingRestoredMatrix, OnCellEdited);

            SetStatus(isShowingRestoredMatrix
                ? "Отображается восстановленная матрица из VE и LD."
                : "Отображается исходная матрица смежности.");
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
            else Debug.Log(message);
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

            string[] names = data == originalMatrix ? originalVertexNames : vertexNames;
            if (names == null || names.Length != data.GetLength(0))
            {
                Debug.LogError("MatrixTableController: названия вершин не соответствуют выбранной матрице.");
                return false;
            }

            return true;
        }
    }
}
