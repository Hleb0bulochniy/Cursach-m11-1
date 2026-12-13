using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MatrixTable
{
    public sealed class MatrixTableCell : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text valueText;

        public RectTransform RectTransform => (RectTransform)transform;

        public void Configure(float width, float height, int value, Color zeroColor, Color nonZeroColor, Color textColor)
        {
            RectTransform.sizeDelta = new Vector2(width, height);
            if (valueText != null)
            {
                valueText.text = value.ToString();
                valueText.color = textColor;
            }

            if (background != null)
                background.color = value == 0 ? zeroColor : nonZeroColor;
        }
    }
}
