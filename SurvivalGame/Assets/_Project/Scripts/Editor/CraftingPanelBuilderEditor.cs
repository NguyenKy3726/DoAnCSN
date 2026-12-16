using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor tự động dựng toàn bộ cây UI CraftingPanel (Bước 10.3)
    /// và nối sẵn mọi tham chiếu MVP cho CraftingPanelView & CraftingPresenter trên Canvas.
    /// </summary>
    public static class CraftingPanelBuilderEditor
    {
        private static readonly string[] TabLabels =
        {
            "T0: Tay không",
            "T1: Bàn",
            "T2: Nhà máy",
            "T3: Lab",
            "T4: Đe"
        };

        [MenuItem("SurvivalGame/UI Setup/Tạo CraftingPanel (Bước 10.3)")]
        public static void BuildCraftingPanel()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Thiếu Canvas", "Không tìm thấy Canvas nào trong Scene hiện tại!", "OK");
                return;
            }

            // Kiểm tra tránh tạo trùng CraftingPanel
            Transform existing = canvas.transform.Find("CraftingPanel");
            if (existing != null)
            {
                bool replace = EditorUtility.DisplayDialog(
                    "CraftingPanel đã tồn tại",
                    "Trong Canvas đã có sẵn CraftingPanel. Bạn có muốn xóa cái cũ và tạo mới lại từ đầu không?",
                    "Tạo lại mới",
                    "Hủy");

                if (!replace) return;
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            TMP_FontAsset uiFont = FindPreferredFont(canvas);

            // 1. Khung chính CraftingPanel (580x400, giữa màn hình)
            GameObject panelRoot = CreateUIObject("CraftingPanel", canvas.transform);
            Undo.RegisterCreatedObjectUndo(panelRoot, "Create CraftingPanel");
            RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
            SetAnchorCenter(panelRect, new Vector2(580f, 400f), Vector2.zero);

            Image panelBg = panelRoot.AddComponent<Image>();
            panelBg.color = new Color(0.09f, 0.11f, 0.15f, 0.94f);
            panelBg.raycastTarget = true;

            // 2. Thanh tiêu đề (HeaderRow)
            GameObject headerRow = CreateUIObject("HeaderRow", panelRoot.transform);
            RectTransform headerRect = headerRow.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -8f);
            headerRect.sizeDelta = new Vector2(-24f, 38f);

            TMP_Text headerTitleText = CreateTMP(
                "HeaderTitleText", headerRow.transform, uiFont,
                "CHẾ TẠO — Đang tại: Tay không (T0)", 16f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetStretchOffsets(headerTitleText.rectTransform, 4f, 185f, 0f, 0f);

            TMP_Text spBalanceText = CreateTMP(
                "SPBalanceText", headerRow.transform, uiFont,
                "SP: 0", 16f, new Color(1f, 0.88f, 0.4f),
                TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorRightMiddle(spBalanceText.rectTransform, new Vector2(96f, 32f), new Vector2(-80f, 0f));

            Button closeButton = CreateButton(
                "CloseButton", headerRow.transform, uiFont,
                "Đóng", 14f, new Color(0.65f, 0.22f, 0.22f, 1f), Color.white, out _);
            SetAnchorRightMiddle(closeButton.GetComponent<RectTransform>(), new Vector2(70f, 30f), Vector2.zero);

            // 3. Hàng 5 nút Tab lọc Tier 0 -> 4 (TierTabsRow)
            GameObject tabsRow = CreateUIObject("TierTabsRow", panelRoot.transform);
            RectTransform tabsRect = tabsRow.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0f, 1f);
            tabsRect.anchorMax = new Vector2(1f, 1f);
            tabsRect.pivot = new Vector2(0.5f, 1f);
            tabsRect.anchoredPosition = new Vector2(0f, -52f);
            tabsRect.sizeDelta = new Vector2(-24f, 34f);

            HorizontalLayoutGroup tabsLayout = tabsRow.AddComponent<HorizontalLayoutGroup>();
            tabsLayout.spacing = 6f;
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = true;

            Button[] tabButtons = new Button[5];
            Image[] tabBackgrounds = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                Button btn = CreateButton(
                    $"Tab_T{i}", tabsRow.transform, uiFont,
                    TabLabels[i], 13f, new Color(0.18f, 0.2f, 0.25f, 1f), Color.white, out _);
                tabButtons[i] = btn;
                tabBackgrounds[i] = btn.GetComponent<Image>();
            }

            // 4. Vùng cuộn danh sách công thức (RecipeScrollView -> RecipeListContainer)
            GameObject scrollObj = CreateUIObject("RecipeScrollView", panelRoot.transform);
            SetStretchOffsets(scrollObj.GetComponent<RectTransform>(), 12f, 12f, 94f, 12f);

            Image scrollBg = scrollObj.AddComponent<Image>();
            scrollBg.color = new Color(0.06f, 0.07f, 0.1f, 0.85f);
            scrollObj.AddComponent<RectMask2D>();

            ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 25f;

            GameObject containerObj = CreateUIObject("RecipeListContainer", scrollObj.transform);
            RectTransform containerRect = containerObj.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 1f);
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.pivot = new Vector2(0.5f, 1f);
            containerRect.anchoredPosition = Vector2.zero;
            containerRect.sizeDelta = Vector2.zero;

            VerticalLayoutGroup listLayout = containerObj.AddComponent<VerticalLayoutGroup>();
            listLayout.padding = new RectOffset(8, 8, 8, 8);
            listLayout.spacing = 8f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;

            ContentSizeFitter fitter = containerObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = containerRect;
            scrollRect.viewport = scrollObj.GetComponent<RectTransform>();

            // Chữ báo trống khi bậc đó chưa có công thức
            TMP_Text emptyStateText = CreateTMP(
                "EmptyStateText", scrollObj.transform, uiFont,
                "Chưa có công thức ở bậc này.", 15f, new Color(0.7f, 0.72f, 0.78f),
                TextAlignmentOptions.Center, FontStyles.Italic);
            SetStretchOffsets(emptyStateText.rectTransform, 12f, 12f, 12f, 12f);

            // 5. Dòng mẫu RecipeRow_Template (nằm ngoài container, ẩn mặc định)
            CraftingRecipeRowView rowTemplate = CreateRecipeRowTemplate(panelRoot.transform, uiFont);
            rowTemplate.gameObject.SetActive(false);

            // 6. Gắn & nối dây CraftingPanelView trên Canvas
            CraftingPanelView panelView = canvas.GetComponent<CraftingPanelView>();
            if (panelView == null)
                panelView = Undo.AddComponent<CraftingPanelView>(canvas.gameObject);

            SerializedObject viewSO = new SerializedObject(panelView);
            viewSO.FindProperty("_panelRoot").objectReferenceValue = panelRoot;
            viewSO.FindProperty("_headerTitleText").objectReferenceValue = headerTitleText;
            viewSO.FindProperty("_spBalanceText").objectReferenceValue = spBalanceText;
            viewSO.FindProperty("_closeButton").objectReferenceValue = closeButton;
            viewSO.FindProperty("_recipeListContainer").objectReferenceValue = containerObj.transform;
            viewSO.FindProperty("_recipeRowTemplate").objectReferenceValue = rowTemplate;
            viewSO.FindProperty("_emptyStateText").objectReferenceValue = emptyStateText;

            SerializedProperty tabBtnsProp = viewSO.FindProperty("_tierTabButtons");
            tabBtnsProp.arraySize = tabButtons.Length;
            for (int i = 0; i < tabButtons.Length; i++)
                tabBtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];

            SerializedProperty tabBgsProp = viewSO.FindProperty("_tierTabBackgrounds");
            tabBgsProp.arraySize = tabBackgrounds.Length;
            for (int i = 0; i < tabBackgrounds.Length; i++)
                tabBgsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabBackgrounds[i];

            viewSO.ApplyModifiedPropertiesWithoutUndo();

            // 7. Gắn & nối dây CraftingPresenter trên Canvas
            CraftingPresenter presenter = canvas.GetComponent<CraftingPresenter>();
            if (presenter == null)
                presenter = Undo.AddComponent<CraftingPresenter>(canvas.gameObject);

            PlayerCraftingController playerCrafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            PlayerInventoryController playerInventory = Object.FindFirstObjectByType<PlayerInventoryController>();

            SerializedObject presenterSO = new SerializedObject(presenter);
            presenterSO.FindProperty("_view").objectReferenceValue = panelView;
            presenterSO.FindProperty("_playerCrafting").objectReferenceValue = playerCrafting;
            presenterSO.FindProperty("_playerInventory").objectReferenceValue = playerInventory;
            presenterSO.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = panelRoot;

            Debug.Log("[CraftingPanelBuilder] Đã tạo xong CraftingPanel và nối đủ CraftingPanelView + CraftingPresenter trên Canvas!");
        }

        private static CraftingRecipeRowView CreateRecipeRowTemplate(Transform parent, TMP_FontAsset uiFont)
        {
            GameObject rowObj = CreateUIObject("RecipeRow_Template", parent);
            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(540f, 68f);

            LayoutElement le = rowObj.AddComponent<LayoutElement>();
            le.minHeight = 68f;
            le.preferredHeight = 68f;

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.color = new Color(0.15f, 0.17f, 0.22f, 0.95f);
            rowBg.raycastTarget = false;

            // Icon bên trái (46x46)
            GameObject iconObj = CreateUIObject("Icon", rowObj.transform);
            RectTransform iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(10f, 0f);
            iconRect.sizeDelta = new Vector2(46f, 46f);
            Image iconImage = iconObj.AddComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            // Tên thành phẩm (nửa trên bên phải Icon)
            TMP_Text titleText = CreateTMP(
                "TitleText", rowObj.transform, uiFont,
                "Tên vật phẩm", 15f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            titleText.rectTransform.offsetMin = new Vector2(66f, 0f);
            titleText.rectTransform.offsetMax = new Vector2(-150f, 0f);

            // Danh sách nguyên liệu (nửa dưới bên phải Icon)
            TMP_Text ingredientsText = CreateTMP(
                "IngredientsText", rowObj.transform, uiFont,
                "Gỗ: 0/5", 13f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            ingredientsText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            ingredientsText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            ingredientsText.rectTransform.offsetMin = new Vector2(66f, 0f);
            ingredientsText.rectTransform.offsetMax = new Vector2(-150f, 0f);

            // Chi phí SP (góc trên bên phải)
            TMP_Text spCostText = CreateTMP(
                "SPCostText", rowObj.transform, uiFont,
                "SP: 0", 12f, new Color(1f, 0.88f, 0.4f),
                TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            spCostText.rectTransform.anchorMin = new Vector2(1f, 1f);
            spCostText.rectTransform.anchorMax = new Vector2(1f, 1f);
            spCostText.rectTransform.pivot = new Vector2(1f, 1f);
            spCostText.rectTransform.anchoredPosition = new Vector2(-10f, -4f);
            spCostText.rectTransform.sizeDelta = new Vector2(132f, 20f);

            // Nút Chế tạo (góc dưới bên phải)
            Button craftButton = CreateButton(
                "CraftButton", rowObj.transform, uiFont,
                "Chế tạo", 13f, new Color(0.2f, 0.52f, 0.3f, 1f), Color.white, out TMP_Text craftBtnLabel);
            RectTransform btnRect = craftButton.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(1f, 0f);
            btnRect.anchorMax = new Vector2(1f, 0f);
            btnRect.pivot = new Vector2(1f, 0f);
            btnRect.anchoredPosition = new Vector2(-10f, 6f);
            btnRect.sizeDelta = new Vector2(132f, 34f);

            CraftingRecipeRowView rowView = rowObj.AddComponent<CraftingRecipeRowView>();
            SerializedObject rowSO = new SerializedObject(rowView);
            rowSO.FindProperty("_iconImage").objectReferenceValue = iconImage;
            rowSO.FindProperty("_titleText").objectReferenceValue = titleText;
            rowSO.FindProperty("_ingredientsText").objectReferenceValue = ingredientsText;
            rowSO.FindProperty("_spCostText").objectReferenceValue = spCostText;
            rowSO.FindProperty("_craftButton").objectReferenceValue = craftButton;
            rowSO.FindProperty("_craftButtonLabel").objectReferenceValue = craftBtnLabel;
            rowSO.ApplyModifiedPropertiesWithoutUndo();

            return rowView;
        }

        private static TMP_FontAsset FindPreferredFont(Canvas canvas)
        {
            TMP_Text[] existingTexts = canvas.GetComponentsInChildren<TMP_Text>(true);
            TMP_FontAsset fallback = null;

            foreach (TMP_Text t in existingTexts)
            {
                if (t == null || t.font == null) continue;
                if (fallback == null) fallback = t.font;

                // Ưu tiên lấy font tiếng Việt (khác font mặc định LiberationSans)
                if (!t.font.name.Contains("LiberationSans"))
                    return t.font;
            }

            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTMP(
            string name, Transform parent, TMP_FontAsset font,
            string text, float fontSize, Color color,
            TextAlignmentOptions alignment, FontStyles style)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            string name, Transform parent, TMP_FontAsset font,
            string label, float fontSize, Color bgColor, Color textColor,
            out TMP_Text labelComponent)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            labelComponent = CreateTMP(
                "Label", go.transform, font,
                label, fontSize, textColor,
                TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(labelComponent.rectTransform, 4f, 4f, 2f, 2f);

            return btn;
        }

        private static void SetAnchorCenter(RectTransform rt, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void SetAnchorRightMiddle(RectTransform rt, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void SetStretchOffsets(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}