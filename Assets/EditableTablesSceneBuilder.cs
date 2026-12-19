using EditableGraphTables;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EditableGraphTables.Editor
{
    public static class EditableTablesSceneBuilder
    {
        [MenuItem("Graph Tables/Create Editable Tables Scene")]
        public static void CreateScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGO.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900);

            TMP_InputField template = CreateInput(canvasGO.transform, "InputTemplate", 180, 32, "");
            template.gameObject.SetActive(false);
            CreateTablePanel(canvasGO.transform, "VerticesTablePanel", "Объекты / вершины", new Vector2(20, -100), new Vector2(500, 720), template);
            CreateTablePanel(canvasGO.transform, "EdgesTablePanel", "Связи", new Vector2(550, -100), new Vector2(500, 720), template);
            CreateTablePanel(canvasGO.transform, "PackedTablePanel", "Массивы VE / LD", new Vector2(1080, -100), new Vector2(500, 720), template);

            string path = "Assets/EditableGraphTables/Scenes";
            EnsureFolder("Assets", "EditableGraphTables"); EnsureFolder("Assets/EditableGraphTables", "Scenes");
            EditorSceneManager.SaveScene(scene, path + "/EditableTablesDemo.unity");
            EditorUtility.DisplayDialog("Editable Graph Tables", "Создана сцена с тремя редактируемыми таблицами. Скопируйте панели в Canvas основной сцены и назначьте ссылки в GraphEditingCoordinator.", "OK");
        }

        private static void CreateTablePanel(Transform parent, string name, string title, Vector2 pos, Vector2 size, TMP_InputField template)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(EditableTableView)); panel.transform.SetParent(parent, false);
            RectTransform pr = panel.GetComponent<RectTransform>(); pr.anchorMin = pr.anchorMax = new Vector2(0, 1); pr.pivot = new Vector2(0, 1); pr.anchoredPosition = pos; pr.sizeDelta = size;
            panel.GetComponent<Image>().color = new Color(.94f,.95f,.97f);
            TMP_Text titleText = CreateText("Title", panel.transform, title, 22, FontStyles.Bold); SetRect(titleText.rectTransform, new Vector2(12,-10), new Vector2(size.x-24,38));
            Button save = CreateButton("SaveButton", panel.transform, "Сохранить", new Vector2(12,-58), new Vector2(140,36));
            Button add = CreateButton("AddRowButton", panel.transform, "Добавить строку", new Vector2(162,-58), new Vector2(150,36));
            Button remove = CreateButton("RemoveRowButton", panel.transform, "Удалить выбранную", new Vector2(322,-58), new Vector2(165,36));
            TMP_Text message = CreateText("Message", panel.transform, "Изменения не сохранены", 13, FontStyles.Normal); SetRect(message.rectTransform, new Vector2(12,-100), new Vector2(size.x-24,28));
            GameObject scrollGO = new GameObject("RowsScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect)); scrollGO.transform.SetParent(panel.transform,false);
            RectTransform sr = scrollGO.GetComponent<RectTransform>(); sr.anchorMin=sr.anchorMax=new Vector2(0,1); sr.pivot=new Vector2(0,1); sr.anchoredPosition=new Vector2(12,-136); sr.sizeDelta=new Vector2(size.x-24,size.y-150);
            scrollGO.GetComponent<Image>().color=Color.white; ScrollRect scroll=scrollGO.GetComponent<ScrollRect>(); scroll.horizontal=true; scroll.vertical=true;
            GameObject viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)); viewport.transform.SetParent(scrollGO.transform,false); Stretch(viewport.GetComponent<RectTransform>()); viewport.GetComponent<Image>().color=Color.white;
            GameObject content=new GameObject("RowsRoot",typeof(RectTransform)); content.transform.SetParent(viewport.transform,false); RectTransform cr=content.GetComponent<RectTransform>(); cr.anchorMin=cr.anchorMax=new Vector2(0,1); cr.pivot=new Vector2(0,1); cr.anchoredPosition=Vector2.zero;
            scroll.viewport=viewport.GetComponent<RectTransform>(); scroll.content=cr;
            Scrollbar vertical = CreateScrollbar("VerticalScrollbar", panel.transform, true);
            SetRect(vertical.GetComponent<RectTransform>(), new Vector2(size.x - 26, -136), new Vector2(14, size.y - 150));
            Scrollbar horizontal = CreateScrollbar("HorizontalScrollbar", panel.transform, false);
            SetRect(horizontal.GetComponent<RectTransform>(), new Vector2(12, -size.y + 8), new Vector2(size.x - 44, 14));
            scroll.verticalScrollbar = vertical; scroll.horizontalScrollbar = horizontal;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            EditableTableView view=panel.GetComponent<EditableTableView>(); SerializedObject so=new SerializedObject(view);
            so.FindProperty("titleText").objectReferenceValue=titleText; so.FindProperty("rowsRoot").objectReferenceValue=cr; so.FindProperty("inputPrefab").objectReferenceValue=template;
            so.FindProperty("saveButton").objectReferenceValue=save; so.FindProperty("addRowButton").objectReferenceValue=add; so.FindProperty("removeLastRowButton").objectReferenceValue=remove; so.FindProperty("messageText").objectReferenceValue=message; so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Scrollbar CreateScrollbar(string name, Transform parent, bool vertical)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Scrollbar)); root.transform.SetParent(parent, false);
            Image bg = root.GetComponent<Image>(); bg.color = new Color(.84f,.86f,.89f);
            GameObject sliding = new GameObject("Sliding Area", typeof(RectTransform)); sliding.transform.SetParent(root.transform,false); Stretch(sliding.GetComponent<RectTransform>());
            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(sliding.transform,false); Stretch(handle.GetComponent<RectTransform>());
            Image hi = handle.GetComponent<Image>(); hi.color = new Color(.42f,.46f,.52f);
            Scrollbar bar = root.GetComponent<Scrollbar>(); bar.direction = vertical ? Scrollbar.Direction.BottomToTop : Scrollbar.Direction.LeftToRight; bar.handleRect = handle.GetComponent<RectTransform>(); bar.targetGraphic = hi; bar.size = .18f;
            return bar;
        }
        private static TMP_InputField CreateInput(Transform parent,string name,float w,float h,string value)
        {
            GameObject go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(TMP_InputField)); go.transform.SetParent(parent,false); Image bg=go.GetComponent<Image>(); bg.color=Color.white;
            GameObject area=new GameObject("Text Area",typeof(RectTransform),typeof(RectMask2D)); area.transform.SetParent(go.transform,false); Stretch(area.GetComponent<RectTransform>());
            TMP_Text text=CreateText("Text",area.transform,value,14,FontStyles.Normal); Stretch(text.rectTransform);
            TMP_InputField input=go.GetComponent<TMP_InputField>(); input.targetGraphic=bg; input.textViewport=area.GetComponent<RectTransform>(); input.textComponent=text; input.text=value; input.contentType=TMP_InputField.ContentType.Standard;
            RectTransform rt=go.GetComponent<RectTransform>(); rt.sizeDelta=new Vector2(w,h); return input;
        }
        private static TMP_Text CreateText(string name,Transform parent,string value,float size,FontStyles style)
        { GameObject go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); go.transform.SetParent(parent,false); TMP_Text t=go.GetComponent<TMP_Text>(); t.text=value;t.fontSize=size;t.fontStyle=style;t.color=new Color(.12f,.14f,.18f);t.raycastTarget=false;if(TMP_Settings.defaultFontAsset!=null)t.font=TMP_Settings.defaultFontAsset;return t; }
        private static Button CreateButton(string name,Transform parent,string label,Vector2 pos,Vector2 size)
        { GameObject go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);SetRect(go.GetComponent<RectTransform>(),pos,size);go.GetComponent<Image>().color=new Color(.18f,.36f,.62f); Button b=go.GetComponent<Button>(); TMP_Text t=CreateText("Label",go.transform,label,14,FontStyles.Bold);Stretch(t.rectTransform);t.color=Color.white;return b; }
        private static void SetRect(RectTransform rt,Vector2 pos,Vector2 size){rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);rt.anchoredPosition=pos;rt.sizeDelta=size;}
        private static void Stretch(RectTransform rt){rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;}
        private static void EnsureFolder(string parent,string child){if(!AssetDatabase.IsValidFolder(parent+"/"+child))AssetDatabase.CreateFolder(parent,child);}
    }
}
