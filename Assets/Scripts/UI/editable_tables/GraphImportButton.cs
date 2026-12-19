using UnityEngine;
using UnityEngine.UI;

namespace EditableGraphTables
{
    /// <summary>Импортирует последний JSON, созданный кнопкой Export.</summary>
    public sealed class GraphImportButton : MonoBehaviour
    {
        [SerializeField] private GraphEditingCoordinator coordinator;
        [SerializeField] private Button button;
        private void Awake() { if (button != null) button.onClick.AddListener(Import); }
        public void Import()
        {
            if (coordinator != null) coordinator.ImportLastExportedJson();
            else Debug.LogError("GraphImportButton: не назначен GraphEditingCoordinator.");
        }
    }
}
