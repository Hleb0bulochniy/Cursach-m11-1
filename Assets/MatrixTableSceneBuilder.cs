using System.IO;
using MatrixTable;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MatrixTable.Editor
{
    public static class MatrixTableSceneBuilder
    {
        private const string Root = "Assets/MatrixTable";
        private const string Prefabs = Root + "/Prefabs";
        private const string Scenes = Root + "/Scenes";

        [MenuItem("Matrix Table/Create Full UI Scene")]
        public static void CreateScene()
        {
            EnsureFolders();

            GameObject cellPrefabObject = CreateCellPrefab();
            GameObject headerPrefabObject = CreateHeaderPrefab();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = CreateUI("MatrixPanel", canvasObject.transform);
            Stretch(panel);
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.94f, 0.95f, 0.97f);

            TMP_Text title = CreateText("TitleText", panel, "Матрица смежности", 26, FontStyles.Bold, TextAlignmentOptions.Left);
            SetRect(title.rectTransform, new Vector2(24, -18), new Vector2(600, 42), new Vector2(0, 1), new Vector2(0, 1));

            TMP_Text size = CreateText("SizeText", panel, "— × —", 16, FontStyles.Normal, TextAlignmentOptions.Right);
            SetRect(size.rectTransform, new Vector2(-224, -22), new Vector2(180, 34), new Vector2(1, 1), new Vector2(1, 1));

            Button closeButton = CreateButton("CloseMatrixButton", panel, "Закрыть матрицу");
            SetRect((RectTransform)closeButton.transform, new Vector2(-24, -18), new Vector2(190, 42), new Vector2(1, 1), new Vector2(1, 1));

            Button originalButton = CreateButton("ShowOriginalButton", panel, "Исходная матрица");
            SetRect((RectTransform)originalButton.transform, new Vector2(24, -76), new Vector2(220, 42), new Vector2(0, 1), new Vector2(0, 1));

            Button restoredButton = CreateButton("ShowRestoredButton", panel, "Восстановленная матрица");
            SetRect((RectTransform)restoredButton.transform, new Vector2(256, -76), new Vector2(250, 42), new Vector2(0, 1), new Vector2(0, 1));

            Button saveRestoredButton = CreateButton("SaveRestoredMatrixButton", panel, "Сохранить матрицу");
            SetRect((RectTransform)saveRestoredButton.transform, new Vector2(520, -76), new Vector2(210, 42), new Vector2(0, 1), new Vector2(0, 1));

            TMP_Text status = CreateText("StatusText", panel, "Матрица пока не загружена.", 14, FontStyles.Normal, TextAlignmentOptions.Left);
            SetRect(status.rectTransform, new Vector2(750, -78), new Vector2(600, 36), new Vector2(0, 1), new Vector2(0, 1));

            const float left = 24f;
            const float top = 140f;
            const float rowHeaderWidth = 210f;
            const float colHeaderHeight = 68f;
            const float right = 24f;
            const float bottom = 24f;
            const float canvasW = 1600f;
            const float canvasH = 900f;
            float bodyW = canvasW - left - rowHeaderWidth - right;
            float bodyH = canvasH - top - colHeaderHeight - bottom;

            RectTransform corner = CreateUI("CornerHeader", panel);
            SetRect(corner, new Vector2(left, -top), new Vector2(rowHeaderWidth, colHeaderHeight), new Vector2(0, 1), new Vector2(0, 1));
            Image cornerImage = corner.gameObject.AddComponent<Image>();
            cornerImage.color = new Color(0.78f, 0.81f, 0.86f);
            TMP_Text cornerText = CreateText("CornerLabel", corner, "Вершина", 16, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(cornerText.rectTransform);

            RectTransform columnViewport = CreateUI("ColumnHeaderViewport", panel);
            SetRect(columnViewport, new Vector2(left + rowHeaderWidth, -top), new Vector2(bodyW, colHeaderHeight), new Vector2(0, 1), new Vector2(0, 1));
            columnViewport.gameObject.AddComponent<RectMask2D>();
            Image columnBg = columnViewport.gameObject.AddComponent<Image>();
            columnBg.color = Color.white;

            RectTransform columnContent = CreateUI("ColumnHeaderContent", columnViewport);
            SetRect(columnContent, Vector2.zero, new Vector2(0, colHeaderHeight), new Vector2(0, 1), new Vector2(0, 1));

            RectTransform rowViewport = CreateUI("RowHeaderViewport", panel);
            SetRect(rowViewport, new Vector2(left, -(top + colHeaderHeight)), new Vector2(rowHeaderWidth, bodyH), new Vector2(0, 1), new Vector2(0, 1));
            rowViewport.gameObject.AddComponent<RectMask2D>();
            Image rowBg = rowViewport.gameObject.AddComponent<Image>();
            rowBg.color = Color.white;

            RectTransform rowContent = CreateUI("RowHeaderContent", rowViewport);
            SetRect(rowContent, Vector2.zero, new Vector2(rowHeaderWidth, 0), new Vector2(0, 1), new Vector2(0, 1));

            RectTransform scrollRoot = CreateUI("BodyScrollView", panel);
            SetRect(scrollRoot, new Vector2(left + rowHeaderWidth, -(top + colHeaderHeight)), new Vector2(bodyW, bodyH), new Vector2(0, 1), new Vector2(0, 1));
            Image scrollBg = scrollRoot.gameObject.AddComponent<Image>();
            scrollBg.color = Color.white;
            ScrollRect scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = true;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = CreateUI("Viewport", scrollRoot);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = Color.white;

            RectTransform bodyContent = CreateUI("BodyContent", viewport);
            SetRect(bodyContent, Vector2.zero, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 1));
            scrollRect.viewport = viewport;
            scrollRect.content = bodyContent;

            Scrollbar vertical = CreateScrollbar("VerticalScrollbar", panel, true);
            SetRect((RectTransform)vertical.transform, new Vector2(-8, -(top + colHeaderHeight)), new Vector2(16, bodyH), new Vector2(1, 1), new Vector2(1, 1));
            scrollRect.verticalScrollbar = vertical;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            Scrollbar horizontal = CreateScrollbar("HorizontalScrollbar", panel, false);
            SetRect((RectTransform)horizontal.transform, new Vector2(left + rowHeaderWidth, 8), new Vector2(bodyW, 16), new Vector2(0, 0), new Vector2(0, 0));
            scrollRect.horizontalScrollbar = horizontal;
            scrollRect.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            GameObject tableObject = new GameObject("MatrixTableView", typeof(RectTransform), typeof(MatrixTableView));
            tableObject.transform.SetParent(panel, false);
            MatrixTableView view = tableObject.GetComponent<MatrixTableView>();

            SerializedObject so = new SerializedObject(view);
            so.FindProperty("bodyScrollRect").objectReferenceValue = scrollRect;
            so.FindProperty("bodyContent").objectReferenceValue = bodyContent;
            so.FindProperty("columnHeaderContent").objectReferenceValue = columnContent;
            so.FindProperty("rowHeaderContent").objectReferenceValue = rowContent;
            so.FindProperty("cellPrefab").objectReferenceValue = cellPrefabObject.GetComponent<MatrixTableCell>();
            so.FindProperty("headerPrefab").objectReferenceValue = headerPrefabObject.GetComponent<MatrixTableHeaderCell>();
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("sizeText").objectReferenceValue = size;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject controllerObject = new GameObject("MatrixTableController", typeof(RectTransform), typeof(MatrixTableController));
            controllerObject.transform.SetParent(panel, false);
            MatrixTableController controller = controllerObject.GetComponent<MatrixTableController>();
            MatrixTablePanelSwitcher panelSwitcher = panel.gameObject.AddComponent<MatrixTablePanelSwitcher>();
            SerializedObject controllerSO = new SerializedObject(controller);
            controllerSO.FindProperty("tableView").objectReferenceValue = view;
            controllerSO.FindProperty("statusText").objectReferenceValue = status;
            controllerSO.FindProperty("saveRestoredButton").objectReferenceValue = saveRestoredButton;
            controllerSO.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(originalButton.onClick, controller.ShowOriginalMatrix);
            UnityEventTools.AddPersistentListener(restoredButton.onClick, controller.ShowRestoredMatrix);
            UnityEventTools.AddPersistentListener(closeButton.onClick, panelSwitcher.CloseMatrix);

            // Панель копируется в основную сцену и изначально скрыта.
            panel.gameObject.SetActive(false);

            string scenePath = Scenes + "/MatrixTableDemo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = controllerObject;
            EditorUtility.DisplayDialog("Matrix Table", "Готовая сцена создана:\n" + scenePath +
                "\n\nСкопируйте MatrixPanel в Canvas основной сцены. Назначьте основной интерфейс в MatrixTablePanelSwitcher и подключите кнопку открытия через OpenMatrixButton.", "OK");
        }

        private static GameObject CreateCellPrefab()
        {
            GameObject go = new GameObject("MatrixCell", typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(MatrixTableCell));
            Image image = go.GetComponent<Image>(); image.color = Color.white;
            RectTransform textViewport = CreateUI("Text Area", go.transform); Stretch(textViewport);
            textViewport.offsetMin = new Vector2(3, 1); textViewport.offsetMax = new Vector2(-3, -1);
            TMP_Text text = CreateText("Text", textViewport, "0", 14, FontStyles.Normal, TextAlignmentOptions.Center); Stretch(text.rectTransform);
            TMP_InputField input = go.GetComponent<TMP_InputField>();
            input.targetGraphic = image; input.textViewport = textViewport; input.textComponent = text;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            SerializedObject so = new SerializedObject(go.GetComponent<MatrixTableCell>());
            so.FindProperty("background").objectReferenceValue = image;
            so.FindProperty("valueInput").objectReferenceValue = input;
            so.ApplyModifiedPropertiesWithoutUndo();
            string path = Prefabs + "/MatrixCell.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go); return prefab;
        }

        private static GameObject CreateHeaderPrefab()
        {
            GameObject go = new GameObject("MatrixHeaderCell", typeof(RectTransform), typeof(Image), typeof(MatrixTableHeaderCell));
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.86f, 0.88f, 0.92f);
            TMP_Text text = CreateText("Label", go.transform, "Вершина", 12, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Ellipsis;

            SerializedObject so = new SerializedObject(go.GetComponent<MatrixTableHeaderCell>());
            so.FindProperty("background").objectReferenceValue = image;
            so.FindProperty("labelText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = Prefabs + "/MatrixHeaderCell.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Scrollbar CreateScrollbar(string name, Transform parent, bool vertical)
        {
            RectTransform root = CreateUI(name, parent);
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.86f, 0.87f, 0.89f);

            RectTransform slidingArea = CreateUI("Sliding Area", root);
            Stretch(slidingArea);
            RectTransform handle = CreateUI("Handle", slidingArea);
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.45f, 0.48f, 0.53f);
            Stretch(handle);

            Scrollbar scrollbar = root.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = vertical ? Scrollbar.Direction.BottomToTop : Scrollbar.Direction.LeftToRight;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;
            scrollbar.size = 0.2f;
            return scrollbar;
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            RectTransform rt = CreateUI(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0.18f, 0.36f, 0.62f);
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            TMP_Text text = CreateText("Label", rt, label, 15, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            text.color = Color.white;
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = new Color(0.12f, 0.14f, 0.18f);
            text.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            return text;
        }

        private static RectTransform CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 position, Vector2 size, Vector2 anchor, Vector2 pivot)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/MatrixTable"))
                AssetDatabase.CreateFolder("Assets", "MatrixTable");
            if (!AssetDatabase.IsValidFolder(Root + "/Runtime"))
                AssetDatabase.CreateFolder(Root, "Runtime");
            if (!AssetDatabase.IsValidFolder(Root + "/Editor"))
                AssetDatabase.CreateFolder(Root, "Editor");
            if (!AssetDatabase.IsValidFolder(Prefabs))
                AssetDatabase.CreateFolder(Root, "Prefabs");
            if (!AssetDatabase.IsValidFolder(Scenes))
                AssetDatabase.CreateFolder(Root, "Scenes");
        }
    }
}