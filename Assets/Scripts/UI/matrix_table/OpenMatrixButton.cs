using UnityEngine;

namespace MatrixTable
{
    /// <summary>Скрипт для кнопки открытия матрицы на основном интерфейсе.</summary>
    public sealed class OpenMatrixButton : MonoBehaviour
    {
        [Header("Панель матрицы")]
        [Tooltip("Перетащите сюда MatrixPanel с компонентом MatrixTablePanelSwitcher.")]
        [SerializeField] private MatrixTablePanelSwitcher matrixPanelSwitcher;

        public void OpenMatrix()
        {
            if (matrixPanelSwitcher == null)
            {
                Debug.LogError("OpenMatrixButton: не назначен объект MatrixPanel.");
                return;
            }
            matrixPanelSwitcher.OpenMatrix();
        }
    }
}
