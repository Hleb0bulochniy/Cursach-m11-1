using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MatrixTable
{
    public sealed class MatrixTableHeaderCell : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text labelText;

        public RectTransform RectTransform => (RectTransform)transform;

        public void Configure(string label, float width, float height, Color bg, Color fg)
        {
            RectTransform.sizeDelta = new Vector2(width, height);
            if (labelText != null)
            {
                labelText.text = label;
                labelText.color = fg;
                labelText.fontSize = 12f;
                labelText.fontStyle = FontStyles.Bold;
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.enableAutoSizing = true;
                labelText.fontSizeMin = 9f;
                labelText.fontSizeMax = 12f;
                labelText.enableWordWrapping = true;
                labelText.overflowMode = TextOverflowModes.Ellipsis;
                labelText.margin = new Vector4(3f, 3f, 3f, 3f);
            }

            if (background != null)
                background.color = bg;
        }
    }
}
