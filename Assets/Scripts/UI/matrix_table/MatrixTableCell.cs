using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MatrixTable
{
    public sealed class MatrixTableCell : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_InputField valueInput;
        private int row, column;
        private Action<int, int, string> editCallback;
        public RectTransform RectTransform => (RectTransform)transform;

        public void Configure(float width, float height, int value, Color zeroColor, Color nonZeroColor, Color textColor,
            int matrixRow = -1, int matrixColumn = -1, bool editable = false, Action<int,int,string> onEdit = null)
        {
            RectTransform.sizeDelta = new Vector2(width, height);
            row = matrixRow; column = matrixColumn; editCallback = onEdit;
            if (valueInput != null)
            {
                valueInput.onEndEdit.RemoveAllListeners();
                valueInput.SetTextWithoutNotify(value.ToString());
                valueInput.interactable = editable;
                valueInput.textComponent.color = textColor;
                if (editable) valueInput.onEndEdit.AddListener(OnEndEdit);
            }
            if (background != null) background.color = value == 0 ? zeroColor : nonZeroColor;
        }
        private void OnEndEdit(string value) { editCallback?.Invoke(row, column, value); }
    }
}
