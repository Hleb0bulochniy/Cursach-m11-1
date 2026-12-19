using System;
using TMPro;
using UnityEngine;

namespace EditableGraphTables
{
    /// <summary>Единая точка вывода логов в один TMP_Text.</summary>
    public sealed class TMPStatusBridge : MonoBehaviour
    {
        [SerializeField] private TMP_Text target;
        [SerializeField] private bool addTimestamp = true;
        public static TMPStatusBridge Instance { get; private set; }
        public TMP_Text Target => target;

        private void Awake()
        {
            Instance = this;
            if (target == null) Debug.LogError("TMPStatusBridge: назначьте общий TextMeshPro - Text (UI) в поле Target.");
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Set(string message)
        {
            string line = addTimestamp ? "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message : message;
            if (target != null)
            {
                target.text = string.IsNullOrEmpty(target.text) ? line : target.text + "\n" + line;
            }
            Debug.Log(line);
        }
        public static void Write(string message)
        {
            if (Instance != null) Instance.Set(message);
            else Debug.Log(message);
        }
    }
}
