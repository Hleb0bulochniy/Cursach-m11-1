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
                valueInput.textComponent.fontSize = 13f;
                valueInput.textComponent.fontStyle = FontStyles.Normal;
                valueInput.textComponent.alignment = TextAlignmentOptions.Center;
                valueInput.textComponent.enableAutoSizing = true;
                valueInput.textComponent.fontSizeMin = 10f;
                valueInput.textComponent.fontSizeMax = 13f;
                valueInput.textComponent.enableWordWrapping = false;
                valueInput.textComponent.margin = new Vector4(2f, 1f, 2f, 1f);
                valueInput.caretColor = textColor;
                valueInput.selectionColor = new Color(0.35f, 0.57f, 0.82f, 0.35f);
                if (editable) valueInput.onEndEdit.AddListener(OnEndEdit);
            }
            if (background != null)
            {
                background.color = value == 0 ? zeroColor : nonZeroColor;
                background.raycastTarget = editable;
            }
        }
        private void OnEndEdit(string value) { editCallback?.Invoke(row, column, value); }
    }
}
