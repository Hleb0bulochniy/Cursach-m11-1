using UnityEngine;

namespace MatrixTable
{
    /// <summary>Переключает основной интерфейс и панель матрицы.</summary>
    public sealed class MatrixTablePanelSwitcher : MonoBehaviour
    {
        [Header("Объект основного интерфейса")]
        [Tooltip("Перетащите сюда общий объект, внутри которого находятся остальные элементы интерфейса.")]
        [SerializeField] private GameObject mainInterfaceRoot;

        public void OpenMatrix()
        {
            if (mainInterfaceRoot != null) mainInterfaceRoot.SetActive(false);
            gameObject.SetActive(true);
        }

        public void CloseMatrix()
        {
            gameObject.SetActive(false);
            if (mainInterfaceRoot != null) mainInterfaceRoot.SetActive(true);
        }

        public void SetMainInterfaceRoot(GameObject root)
        {
            mainInterfaceRoot = root;
        }
    }
}
