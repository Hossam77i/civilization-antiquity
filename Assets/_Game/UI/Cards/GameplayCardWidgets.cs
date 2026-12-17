using System;
using System.Collections.Generic;
using Game.Presentation.Audio;
using Game.Presentation.UI;
using Game.Presentation.UnityRuntime;
using Game.UI.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Cards
{
    /// <summary>
    /// Reusable pooled 3-level visual card deck view fitted cleanly to a 580px-wide inspector body:
    /// Level 1: Scrollable 2-column visual card grid (280x122 tiles with 88x88 baked 3D portrait + status + progress bar + cost)
    /// Level 2: Featured selected-card detail panel (104x104 portrait + description + up to 3 visual stat gauges)
    /// Level 3: Validated real-command action buttons (primary command + secondary / locate button)
    /// Supports instant Arabic RTL mirroring, dynamic EN/AR font switching, and zero steady-state allocations.
    /// </summary>
    public sealed class VisualCardDeckView
    {
        private static readonly Color CardBgNormal = new(0.95f, 0.90f, 0.80f, 1f);
        private static readonly Color CardBgSelected = new(0.99f, 0.95f, 0.84f, 1f);
        private static readonly Color CardBgLocked = new(0.82f, 0.78f, 0.71f, 0.88f);
        private static readonly Color CardBorderNormal = new(0.55f, 0.42f, 0.25f, 0.85f);
        private static readonly Color CardBorderSelected = new(0.88f, 0.66f, 0.16f, 1f);
        private static readonly Color PortraitPedestal = new(0.11f, 0.14f, 0.18f, 1f);
        private static readonly Color InkDark = new(0.16f, 0.11f, 0.06f, 1f);
        private static readonly Color InkMuted = new(0.36f, 0.27f, 0.17f, 1f);
        private static readonly Color DetailPanelBg = new(0.20f, 0.14f, 0.09f, 0.96f);
        private static readonly Color LightGold = new(0.96f, 0.80f, 0.34f, 1f);
        private static readonly Color LightCream = new(0.96f, 0.92f, 0.83f, 1f);

        private sealed class TileSlot
        {
            public GameObject Root;
            public Button Button;
            public Image Background;
            public Outline Border;
            public RectTransform PortraitRect;
            public Image PortraitImage;
            public RectTransform TextColumnRect;
            public Text TitleText;
            public Text StatusText;
            public Text TagText;
            public GameObject BarRoot;
            public RectTransform BarFillRect;
            public Image BarFillImage;
        }

        private sealed class MetricSlot
        {
            public GameObject Root;
            public Text LabelText;
            public Text ValueText;
            public RectTransform FillRect;
            public Image FillImage;
        }

        private readonly VisualAssetCatalog _catalog;
        private Font _font;
        private readonly List<TileSlot> _tiles = new(16);
        private readonly MetricSlot[] _metrics = new MetricSlot[3];

        private RectTransform _gridRect;
        private GridLayoutGroup _gridLayout;
        private ScrollRect _scrollRect;

        // Detail panel (Level 2 & 3)
        private GameObject _detailRoot;
        private RectTransform _detailPortraitRect;
        private Image _detailPortraitImg;
        private RectTransform _detailTextColRect;
        private Text _detailTitleText;
        private Text _detailStatusText;
        private Text _detailDescText;
        private Text _detailHintText;

        private RectTransform _btnPrimaryRect;
        private Button _btnPrimary;
        private Image _btnPrimaryImg;
        private Text _btnPrimaryText;

        private RectTransform _btnSecondaryRect;
        private Button _btnSecondary;
        private Image _btnSecondaryImg;
        private Text _btnSecondaryText;

        private readonly List<GameplayCardItem> _boundItems = new(16);
        private string _selectedCardId = string.Empty;
        private Action _onSelectionChanged;
        private bool _isRtl;

        // Inline Action Preview & duplicate-submit guard
        private GameplayCardAction _previewAction;
        private ActionPreviewData _previewData;
        private int _lastExecuteFrame = -10;

        public GameObject Root { get; private set; }
        public string SelectedCardId => _selectedCardId;
        public bool IsPreviewOpen => _previewAction != null;

        public void CancelPreview()
        {
            if (_previewAction != null)
            {
                _previewAction = null;
                _previewData = null;
                RefreshSelectionVisuals();
            }
        }

        public VisualCardDeckView(
            Transform parent,
            string name,
            VisualAssetCatalog catalog,
            Font font,
            float topInset = 84f,
            float bottomDetailHeight = 304f,
            float drawerHeight = 800f)
        {
            _catalog = catalog;
            _font = font;

            Root = new GameObject(name, typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            var rootRt = Root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.offsetMin = new Vector2(10f, 10f);
            rootRt.offsetMax = new Vector2(-10f, -topInset);

            float usableHeight = Mathf.Max(520f, drawerHeight - topInset - 12f);
            float gridHeight = Mathf.Max(260f, usableHeight - bottomDetailHeight - 8f);
            BuildGridArea(Root.transform, gridHeight);
            BuildDetailArea(Root.transform, bottomDetailHeight);
        }

        private void BuildGridArea(Transform parent, float gridHeight)
        {
            var scrollGo = new GameObject("CardScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 1f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 1f);
            scrollRt.anchoredPosition = new Vector2(0f, 0f);
            scrollRt.sizeDelta = new Vector2(0f, gridHeight);

            var scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.color = new Color(0.14f, 0.10f, 0.06f, 0.16f);

            var contentGo = new GameObject("GridContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _gridRect = contentGo.GetComponent<RectTransform>();
            _gridRect.anchorMin = new Vector2(0f, 1f);
            _gridRect.anchorMax = new Vector2(1f, 1f);
            _gridRect.pivot = new Vector2(0.5f, 1f);
            _gridRect.anchoredPosition = Vector2.zero;
            _gridRect.sizeDelta = new Vector2(0f, gridHeight);

            _gridLayout = contentGo.GetComponent<GridLayoutGroup>();
            _gridLayout.cellSize = new Vector2(356f, 144f);
            _gridLayout.spacing = new Vector2(10f, 10f);
            _gridLayout.padding = new RectOffset(6, 6, 6, 8);
            _gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _gridLayout.constraintCount = 2;
            _gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
            _gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect = scrollGo.GetComponent<ScrollRect>();
            _scrollRect.viewport = scrollRt;
            _scrollRect.content = _gridRect;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
        }

        private void BuildDetailArea(Transform parent, float height)
        {
            _detailRoot = new GameObject("DetailInspectorCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            _detailRoot.transform.SetParent(parent, false);
            var dRt = _detailRoot.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.pivot = new Vector2(0.5f, 0f);
            dRt.anchoredPosition = new Vector2(0f, 0f);
            dRt.sizeDelta = new Vector2(0f, height);

            var dImg = _detailRoot.GetComponent<Image>();
            if (_catalog != null && _catalog.uiPanelBrown != null)
            {
                dImg.sprite = _catalog.uiPanelBrown;
                dImg.type = Image.Type.Sliced;
            }
            dImg.color = DetailPanelBg;

            var dOutline = _detailRoot.GetComponent<Outline>();
            dOutline.effectColor = new Color(0.84f, 0.65f, 0.25f, 0.72f);
            dOutline.effectDistance = new Vector2(1.5f, 1.5f);

            var ped = new GameObject("DetailPortraitPedestal", typeof(RectTransform), typeof(Image), typeof(Outline));
            ped.transform.SetParent(_detailRoot.transform, false);
            _detailPortraitRect = ped.GetComponent<RectTransform>();
            _detailPortraitRect.anchorMin = new Vector2(0f, 1f);
            _detailPortraitRect.anchorMax = new Vector2(0f, 1f);
            _detailPortraitRect.pivot = new Vector2(0f, 1f);
            _detailPortraitRect.anchoredPosition = new Vector2(12f, -12f);
            _detailPortraitRect.sizeDelta = new Vector2(136f, 136f);
            ped.GetComponent<Image>().color = PortraitPedestal;
            var pedOut = ped.GetComponent<Outline>();
            pedOut.effectColor = new Color(0.82f, 0.66f, 0.28f, 0.85f);
            pedOut.effectDistance = new Vector2(1.5f, 1.5f);

            var portGo = new GameObject("DetailPortraitImg", typeof(RectTransform), typeof(Image));
            portGo.transform.SetParent(ped.transform, false);
            var portRt = portGo.GetComponent<RectTransform>();
            portRt.anchorMin = Vector2.zero;
            portRt.anchorMax = Vector2.one;
            portRt.offsetMin = new Vector2(4f, 4f);
            portRt.offsetMax = new Vector2(-4f, -4f);
            _detailPortraitImg = portGo.GetComponent<Image>();
            _detailPortraitImg.preserveAspect = true;

            var colGo = new GameObject("DetailInfoColumn", typeof(RectTransform));
            colGo.transform.SetParent(_detailRoot.transform, false);
            _detailTextColRect = colGo.GetComponent<RectTransform>();
            _detailTextColRect.anchorMin = new Vector2(0f, 1f);
            _detailTextColRect.anchorMax = new Vector2(0f, 1f);
            _detailTextColRect.pivot = new Vector2(0f, 1f);
            _detailTextColRect.anchoredPosition = new Vector2(162f, -8f);
            _detailTextColRect.sizeDelta = new Vector2(566f, 184f);

            _detailTitleText = MakeText(colGo.transform, "DetailTitle", new Vector2(0f, 1f), new Vector2(0.70f, 1f),
                new Vector2(0f, -34f), Vector2.zero, 22, FontStyle.Bold, LightGold, TextAnchor.MiddleLeft);
            _detailTitleText.resizeTextForBestFit = true;
            _detailTitleText.resizeTextMinSize = 17;
            _detailTitleText.resizeTextMaxSize = 22;

            _detailStatusText = MakeText(colGo.transform, "DetailStatus", new Vector2(0.70f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -34f), Vector2.zero, 17, FontStyle.Bold, new Color(0.55f, 0.90f, 0.55f, 1f), TextAnchor.MiddleRight);

            _detailDescText = MakeText(colGo.transform, "DetailDesc", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -104f), new Vector2(0f, -36f), 16, FontStyle.Normal, LightCream, TextAnchor.UpperLeft, true);
            _detailDescText.resizeTextForBestFit = true;
            _detailDescText.resizeTextMinSize = 13;
            _detailDescText.resizeTextMaxSize = 16;

            float slotWidth = 182f;
            for (int i = 0; i < 3; i++)
            {
                _metrics[i] = CreateMetricWidget(colGo.transform, i, slotWidth);
            }

            _detailHintText = MakeText(_detailRoot.transform, "DetailHint", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(14f, 70f), new Vector2(-14f, 98f), 15, FontStyle.Bold, new Color(0.95f, 0.78f, 0.45f, 1f), TextAnchor.MiddleCenter);

            _btnPrimary = CreateActionButton(_detailRoot.transform, "BtnPrimaryAction", true, out _btnPrimaryRect, out _btnPrimaryImg, out _btnPrimaryText);
            _btnSecondary = CreateActionButton(_detailRoot.transform, "BtnSecondaryAction", false, out _btnSecondaryRect, out _btnSecondaryImg, out _btnSecondaryText);
        }

        private MetricSlot CreateMetricWidget(Transform parent, int index, float width)
        {
            var mRoot = new GameObject($"Metric_{index}", typeof(RectTransform));
            mRoot.transform.SetParent(parent, false);
            var rt = mRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(index * (width + 10f), 4f);
            rt.sizeDelta = new Vector2(width, 58f);

            var lbl = MakeText(mRoot.transform, "Lbl", new Vector2(0f, 0.42f), new Vector2(0.58f, 1f),
                Vector2.zero, Vector2.zero, 14, FontStyle.Normal, new Color(0.86f, 0.81f, 0.70f, 1f), TextAnchor.LowerLeft, true);
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 11;
            lbl.resizeTextMaxSize = 14;
            var val = MakeText(mRoot.transform, "Val", new Vector2(0.60f, 0.42f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, 15, FontStyle.Bold, LightGold, TextAnchor.LowerRight);
            val.resizeTextForBestFit = true;
            val.resizeTextMinSize = 12;
            val.resizeTextMaxSize = 15;

            var fill = CreateBar(mRoot.transform, new Vector2(0f, 0f), new Vector2(1f, 0.36f), Vector2.zero, Vector2.zero, out var fillImg);

            return new MetricSlot
            {
                Root = mRoot,
                LabelText = lbl,
                ValueText = val,
                FillRect = fill,
                FillImage = fillImg
            };
        }

        private Button CreateActionButton(Transform parent, string name, bool isPrimary, out RectTransform rt, out Image img, out Text lbl)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = isPrimary ? new Vector2(188f, 12f) : new Vector2(552f, 12f);
            rt.sizeDelta = new Vector2(350f, 58f);

            img = go.GetComponent<Image>();
            var sprite = isPrimary ? _catalog?.uiButtonBrown : _catalog?.uiButtonBlue;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.color = isPrimary ? new Color(0.76f, 0.56f, 0.20f, 1f) : new Color(0.24f, 0.46f, 0.64f, 1f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            lbl = MakeText(go.transform, "Label", Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f),
                18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, true);
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = 14;
            lbl.resizeTextMaxSize = 19;
            return btn;
        }

        private TileSlot GetOrCreateTile(int index)
        {
            if (index < _tiles.Count) return _tiles[index];

            var go = new GameObject($"CardTile_{index}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(_gridRect, false);

            var bg = go.GetComponent<Image>();
            if (_catalog != null && _catalog.uiPanelBeigeLight != null)
            {
                bg.sprite = _catalog.uiPanelBeigeLight;
                bg.type = Image.Type.Sliced;
            }
            bg.color = CardBgNormal;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = CardBorderNormal;
            outline.effectDistance = new Vector2(1.6f, 1.6f);

            var ped = new GameObject("PortraitFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            ped.transform.SetParent(go.transform, false);
            var pedRt = ped.GetComponent<RectTransform>();
            pedRt.anchorMin = new Vector2(0f, 0.5f);
            pedRt.anchorMax = new Vector2(0f, 0.5f);
            pedRt.pivot = new Vector2(0.5f, 0.5f);
            pedRt.anchoredPosition = new Vector2(66f, 0f);
            pedRt.sizeDelta = new Vector2(114f, 114f);
            ped.GetComponent<Image>().color = PortraitPedestal;
            var pedOut = ped.GetComponent<Outline>();
            pedOut.effectColor = new Color(0.62f, 0.48f, 0.24f, 0.85f);
            pedOut.effectDistance = new Vector2(1.2f, 1.2f);

            var imgGo = new GameObject("PortraitSprite", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(ped.transform, false);
            var imgRt = imgGo.GetComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.offsetMin = new Vector2(4f, 4f);
            imgRt.offsetMax = new Vector2(-4f, -4f);
            var portraitImg = imgGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;

            var colGo = new GameObject("Content", typeof(RectTransform));
            colGo.transform.SetParent(go.transform, false);
            var colRt = colGo.GetComponent<RectTransform>();
            colRt.anchorMin = new Vector2(0f, 0f);
            colRt.anchorMax = new Vector2(0f, 1f);
            colRt.pivot = new Vector2(0f, 0.5f);
            colRt.anchoredPosition = new Vector2(134f, 0f);
            colRt.sizeDelta = new Vector2(212f, -14f);

            var title = MakeText(colGo.transform, "Title", new Vector2(0f, 0.56f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero, 18, FontStyle.Bold, InkDark, TextAnchor.UpperLeft, true);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 14;
            title.resizeTextMaxSize = 18;

            var status = MakeText(colGo.transform, "Status", new Vector2(0f, 0.34f), new Vector2(1f, 0.58f),
                Vector2.zero, Vector2.zero, 15, FontStyle.Bold, new Color(0.18f, 0.44f, 0.16f, 1f), TextAnchor.MiddleLeft);

            var fill = CreateBar(colGo.transform, new Vector2(0f, 0.20f), new Vector2(1f, 0.32f), Vector2.zero, Vector2.zero, out var fillImg, out var barRoot);

            var tag = MakeText(colGo.transform, "Tag", new Vector2(0f, 0f), new Vector2(1f, 0.21f),
                Vector2.zero, Vector2.zero, 15, FontStyle.Bold, InkMuted, TextAnchor.LowerLeft);

            int capturedIdx = index;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => SelectIndex(capturedIdx));

            var slot = new TileSlot
            {
                Root = go,
                Button = btn,
                Background = bg,
                Border = outline,
                PortraitRect = pedRt,
                PortraitImage = portraitImg,
                TextColumnRect = colRt,
                TitleText = title,
                StatusText = status,
                TagText = tag,
                BarRoot = barRoot,
                BarFillRect = fill,
                BarFillImage = fillImg
            };
            _tiles.Add(slot);
            return slot;
        }

        public void SetFont(Font f)
        {
            if (f == null || f == _font) return;
            _font = f;
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                if (t.TitleText != null) t.TitleText.font = f;
                if (t.StatusText != null) t.StatusText.font = f;
                if (t.TagText != null) t.TagText.font = f;
            }
            for (int m = 0; m < _metrics.Length; m++)
            {
                if (_metrics[m]?.LabelText != null) _metrics[m].LabelText.font = f;
                if (_metrics[m]?.ValueText != null) _metrics[m].ValueText.font = f;
            }
            if (_detailTitleText != null) _detailTitleText.font = f;
            if (_detailStatusText != null) _detailStatusText.font = f;
            if (_detailDescText != null) _detailDescText.font = f;
            if (_detailHintText != null) _detailHintText.font = f;
            if (_btnPrimaryText != null) _btnPrimaryText.font = f;
            if (_btnSecondaryText != null) _btnSecondaryText.font = f;
        }

        private void SelectIndex(int index)
        {
            if (index < 0 || index >= _boundItems.Count) return;
            _selectedCardId = _boundItems[index].Id;
            _previewAction = null;
            _previewData = null;
            CivilizationUIManager.Instance?.PlayUiCue(UiAudioCue.Select);
            BronzeAgeTheme.TriggerHaptic(false);
            RefreshSelectionVisuals();
            _onSelectionChanged?.Invoke();
        }

        public void SelectById(string cardId)
        {
            if (!string.IsNullOrEmpty(cardId))
            {
                _selectedCardId = cardId;
                _previewAction = null;
                _previewData = null;
            }
        }

        public void SetItems(IReadOnlyList<GameplayCardItem> items, bool isRtl, Action onSelectionChanged = null)
        {
            _isRtl = isRtl;
            _onSelectionChanged = onSelectionChanged;
            _boundItems.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++) _boundItems.Add(items[i]);
            }

            if (_boundItems.Count > 0)
            {
                bool found = false;
                for (int i = 0; i < _boundItems.Count; i++)
                {
                    if (_boundItems[i].Id == _selectedCardId) { found = true; break; }
                }
                if (!found) _selectedCardId = _boundItems[0].Id;
            }
            else
            {
                _selectedCardId = string.Empty;
            }

            _gridLayout.startCorner = isRtl ? GridLayoutGroup.Corner.UpperRight : GridLayoutGroup.Corner.UpperLeft;

            for (int i = 0; i < _boundItems.Count; i++)
            {
                var item = _boundItems[i];
                var tile = GetOrCreateTile(i);
                tile.Root.SetActive(true);

                var sprite = CardPortraitCatalog.GetPortrait(item.PortraitKey);
                tile.PortraitImage.sprite = sprite;
                tile.PortraitImage.color = item.IsLocked ? new Color(0.55f, 0.55f, 0.55f, 0.75f) : Color.white;

                tile.TitleText.text = ShapeText(item.Title, isRtl ? 20 : 0);
                tile.StatusText.text = ShapeText(item.StatusText);
                tile.StatusText.color = item.StatusColor;
                tile.TagText.text = ShapeText(item.CostOrTag);

                tile.BarRoot.SetActive(item.ShowProgress);
                if (item.ShowProgress)
                {
                    SetBarFill(tile.BarFillRect, tile.BarFillImage, Mathf.Clamp01(item.Progress01), item.ProgressTone, isRtl);
                }

                tile.PortraitRect.anchorMin = new Vector2(isRtl ? 1f : 0f, 0.5f);
                tile.PortraitRect.anchorMax = new Vector2(isRtl ? 1f : 0f, 0.5f);
                tile.PortraitRect.anchoredPosition = new Vector2(isRtl ? -66f : 66f, 0f);

                tile.TextColumnRect.anchorMin = new Vector2(isRtl ? 1f : 0f, 0f);
                tile.TextColumnRect.anchorMax = new Vector2(isRtl ? 1f : 0f, 1f);
                tile.TextColumnRect.pivot = new Vector2(isRtl ? 1f : 0f, 0.5f);
                tile.TextColumnRect.anchoredPosition = new Vector2(isRtl ? -134f : 134f, 0f);

                tile.TitleText.alignment = isRtl ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                tile.StatusText.alignment = isRtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                tile.TagText.alignment = isRtl ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            }

            for (int i = _boundItems.Count; i < _tiles.Count; i++)
            {
                _tiles[i].Root.SetActive(false);
            }

            RefreshSelectionVisuals();
        }

        private void RefreshSelectionVisuals()
        {
            GameplayCardItem selected = null;
            for (int i = 0; i < _boundItems.Count; i++)
            {
                var item = _boundItems[i];
                bool isSel = item.Id == _selectedCardId;
                if (isSel) selected = item;

                if (i < _tiles.Count)
                {
                    var tile = _tiles[i];
                    tile.Background.color = isSel ? CardBgSelected : (item.IsLocked || !item.CanAfford ? CardBgLocked : CardBgNormal);
                    tile.Border.effectColor = isSel ? CardBorderSelected : CardBorderNormal;
                    tile.Border.effectDistance = isSel ? new Vector2(2.6f, 2.6f) : new Vector2(1.4f, 1.4f);
                }
            }

            if (selected == null)
            {
                _detailRoot.SetActive(false);
                return;
            }

            _detailRoot.SetActive(true);
            _detailPortraitImg.sprite = CardPortraitCatalog.GetPortrait(selected.PortraitKey);
            _detailPortraitImg.color = selected.IsLocked ? new Color(0.55f, 0.55f, 0.55f, 0.78f) : Color.white;

            _detailPortraitRect.anchorMin = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailPortraitRect.anchorMax = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailPortraitRect.pivot = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailPortraitRect.anchoredPosition = new Vector2(_isRtl ? -12f : 12f, -12f);

            _detailTextColRect.anchorMin = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailTextColRect.anchorMax = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailTextColRect.pivot = new Vector2(_isRtl ? 1f : 0f, 1f);
            _detailTextColRect.anchoredPosition = new Vector2(_isRtl ? -162f : 162f, -8f);

            _detailTitleText.alignment = _isRtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            _detailStatusText.alignment = _isRtl ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            _detailDescText.alignment = _isRtl ? TextAnchor.UpperRight : TextAnchor.UpperLeft;

            var titleRt = _detailTitleText.rectTransform;
            var statusRt = _detailStatusText.rectTransform;
            if (_isRtl)
            {
                titleRt.anchorMin = new Vector2(0.32f, 1f); titleRt.anchorMax = new Vector2(1f, 1f);
                statusRt.anchorMin = new Vector2(0f, 1f); statusRt.anchorMax = new Vector2(0.30f, 1f);
            }
            else
            {
                titleRt.anchorMin = new Vector2(0f, 1f); titleRt.anchorMax = new Vector2(0.68f, 1f);
                statusRt.anchorMin = new Vector2(0.70f, 1f); statusRt.anchorMax = new Vector2(1f, 1f);
            }

            // Inline Action Preview Confirmation Mode
            if (_previewAction != null && _previewData != null)
            {
                for (int m = 0; m < 3; m++) _metrics[m].Root.SetActive(false);

                string previewHdr = LocalizationManager.Instance.T("ui.preview.header", "Preview");
                _detailTitleText.text = ShapeText($"{previewHdr}: {_previewData.ActionTitle}", _isRtl ? 28 : 0);
                _detailStatusText.text = ShapeText(_previewData.IsValid
                    ? LocalizationManager.Instance.T("ui.preview.ready", "Valid Decree")
                    : LocalizationManager.Instance.T("ui.preview.blocked", "Blocked"));
                _detailStatusText.color = _previewData.IsValid ? BronzeAgeTheme.BrightPositive : BronzeAgeTheme.BrightCritical;

                var descRt = _detailDescText.rectTransform;
                descRt.offsetMin = new Vector2(0f, -172f);
                descRt.offsetMax = new Vector2(0f, -36f);

                string costLbl = LocalizationManager.Instance.T("ui.preview.resources", "Resources");
                string effLbl = LocalizationManager.Instance.T("ui.preview.guaranteed", "Guaranteed");
                string estLbl = LocalizationManager.Instance.T("ui.preview.estimate", "Estimate");
                string timeLbl = LocalizationManager.Instance.T("ui.preview.time", "Time");
                string previewBody =
                    $"{costLbl}: {_previewData.RequirementLine}\n" +
                    $"{effLbl}: {_previewData.GuaranteedOutcome}\n" +
                    $"{estLbl}: {_previewData.EstimateOrRisk} · {timeLbl}: {_previewData.TimeEstimate}";
                _detailDescText.text = ShapeText(previewBody, _isRtl ? 42 : 0);
                _detailHintText.text = ShapeText(_previewData.IsValid
                    ? LocalizationManager.Instance.T("ui.preview.confirm_hint", "Verify costs & effects, then Confirm or Cancel.")
                    : _previewData.BlockReason, _isRtl ? 48 : 0);

                var confirmAction = new GameplayCardAction
                {
                    ButtonLabel = LocalizationManager.Instance.T("ui.preview.confirm_btn", "Confirm Order"),
                    Interactable = _previewData.IsValid,
                    IsPrimary = true,
                    Execute = () =>
                    {
                        var act = _previewAction;
                        _previewAction = null;
                        _previewData = null;
                        RefreshSelectionVisuals();
                        act?.Execute?.Invoke();
                    }
                };
                var cancelAction = new GameplayCardAction
                {
                    ButtonLabel = LocalizationManager.Instance.T("ui.preview.cancel_btn", "Cancel"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () =>
                    {
                        _previewAction = null;
                        _previewData = null;
                        CivilizationUIManager.Instance?.PlayUiCue(UiAudioCue.Select);
                        RefreshSelectionVisuals();
                    }
                };
                BindActionButton(_btnPrimary, _btnPrimaryRect, _btnPrimaryImg, _btnPrimaryText, confirmAction, true, false, _isRtl);
                BindActionButton(_btnSecondary, _btnSecondaryRect, _btnSecondaryImg, _btnSecondaryText, cancelAction, false, false, _isRtl);
                return;
            }

            var normalDescRt = _detailDescText.rectTransform;
            normalDescRt.offsetMin = new Vector2(0f, -104f);
            normalDescRt.offsetMax = new Vector2(0f, -36f);

            _detailTitleText.text = ShapeText(selected.Title);
            _detailStatusText.text = ShapeText(selected.StatusText);
            _detailStatusText.color = selected.StatusColor.r < 0.35f && selected.StatusColor.g > 0.35f
                ? new Color(0.56f, 0.92f, 0.52f, 1f)
                : (selected.StatusColor.r > 0.65f && selected.StatusColor.g < 0.35f
                    ? new Color(1.0f, 0.55f, 0.48f, 1f)
                    : LightGold);

            _detailDescText.text = ShapeText(selected.Description, _isRtl ? 46 : 0);
            _detailHintText.text = ShapeText(selected.LockOrCostReason, _isRtl ? 52 : 0);

            for (int m = 0; m < 3; m++)
            {
                if (m < selected.MetricCount)
                {
                    var metric = selected.Metrics[m];
                    _metrics[m].Root.SetActive(true);
                    var mRt = _metrics[m].Root.GetComponent<RectTransform>();
                    mRt.anchoredPosition = new Vector2((_isRtl ? (2 - m) : m) * 192f, 4f);
                    _metrics[m].LabelText.text = ShapeText(metric.Label);
                    _metrics[m].ValueText.text = ShapeText(metric.ValueText);
                    _metrics[m].LabelText.alignment = _isRtl ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
                    _metrics[m].ValueText.alignment = _isRtl ? TextAnchor.LowerLeft : TextAnchor.LowerRight;

                    var lRt = _metrics[m].LabelText.rectTransform;
                    var vRt = _metrics[m].ValueText.rectTransform;
                    if (_isRtl)
                    {
                        vRt.anchorMin = new Vector2(0f, 0.42f); vRt.anchorMax = new Vector2(0.40f, 1f);
                        lRt.anchorMin = new Vector2(0.42f, 0.42f); lRt.anchorMax = new Vector2(1f, 1f);
                    }
                    else
                    {
                        lRt.anchorMin = new Vector2(0f, 0.42f); lRt.anchorMax = new Vector2(0.58f, 1f);
                        vRt.anchorMin = new Vector2(0.60f, 0.42f); vRt.anchorMax = new Vector2(1f, 1f);
                    }

                    SetBarFill(_metrics[m].FillRect, _metrics[m].FillImage, Mathf.Clamp01(metric.Progress01), metric.Tone, _isRtl);
                }
                else
                {
                    _metrics[m].Root.SetActive(false);
                }
            }

            BindActionButton(_btnPrimary, _btnPrimaryRect, _btnPrimaryImg, _btnPrimaryText, selected.PrimaryAction, true,
                selected.SecondaryAction == null, _isRtl);
            BindActionButton(_btnSecondary, _btnSecondaryRect, _btnSecondaryImg, _btnSecondaryText, selected.SecondaryAction, false,
                false, _isRtl);
        }

        private void BindActionButton(
            Button btn,
            RectTransform rt,
            Image img,
            Text lbl,
            GameplayCardAction action,
            bool isPrimary,
            bool fullWidth,
            bool isRtl)
        {
            if (action == null)
            {
                btn.gameObject.SetActive(false);
                return;
            }

            btn.gameObject.SetActive(true);
            btn.interactable = action.Interactable;
            lbl.text = ShapeText(action.ButtonLabel);

            if (fullWidth)
            {
                rt.anchoredPosition = new Vector2(370f, 12f);
                rt.sizeDelta = new Vector2(712f, 58f);
            }
            else
            {
                float x = isPrimary ? (isRtl ? 552f : 188f) : (isRtl ? 188f : 552f);
                rt.anchoredPosition = new Vector2(x, 12f);
                rt.sizeDelta = new Vector2(350f, 58f);
            }

            img.color = !action.Interactable
                ? new Color(0.38f, 0.35f, 0.31f, 0.72f)
                : (isPrimary ? new Color(0.78f, 0.57f, 0.19f, 1f) : new Color(0.24f, 0.46f, 0.64f, 1f));

            btn.onClick.RemoveAllListeners();
            if (action.Interactable && action.Execute != null)
            {
                if (action.PreviewFactory != null && _previewAction != action)
                {
                    btn.onClick.AddListener(() =>
                    {
                        _previewAction = action;
                        _previewData = action.PreviewFactory();
                        CivilizationUIManager.Instance?.PlayUiCue(UiAudioCue.Select);
                        RefreshSelectionVisuals();
                    });
                }
                else
                {
                    btn.onClick.AddListener(() =>
                    {
                        if (UnityEngine.Time.frameCount == _lastExecuteFrame) return;
                        _lastExecuteFrame = UnityEngine.Time.frameCount;
                        BronzeAgeTheme.TriggerHaptic(true);
                        action.Execute();
                    });
                }
            }
        }

        private RectTransform CreateBar(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, out Image fillImg)
        {
            return CreateBar(parent, anchorMin, anchorMax, offsetMin, offsetMax, out fillImg, out _);
        }

        private RectTransform CreateBar(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, out Image fillImg, out GameObject barRoot)
        {
            barRoot = new GameObject("BarBack", typeof(RectTransform), typeof(Image));
            barRoot.transform.SetParent(parent, false);
            var backRt = barRoot.GetComponent<RectTransform>();
            backRt.anchorMin = anchorMin;
            backRt.anchorMax = anchorMax;
            backRt.offsetMin = offsetMin;
            backRt.offsetMax = offsetMax;

            var backImg = barRoot.GetComponent<Image>();
            if (_catalog != null && _catalog.uiBarBackMid != null)
            {
                backImg.sprite = _catalog.uiBarBackMid;
                backImg.type = Image.Type.Sliced;
            }
            backImg.color = new Color(0.22f, 0.17f, 0.12f, 0.92f);

            var fillGo = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barRoot.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            fillImg = fillGo.GetComponent<Image>();
            if (_catalog != null && _catalog.uiBarGreenMid != null)
            {
                fillImg.sprite = _catalog.uiBarGreenMid;
                fillImg.type = Image.Type.Sliced;
            }
            fillImg.color = new Color(0.32f, 0.72f, 0.34f, 1f);
            return fillRt;
        }

        private void SetBarFill(RectTransform fillRt, Image fillImg, float fill01, CardBarTone tone, bool isRtl)
        {
            float clamped = Mathf.Clamp(fill01, 0.02f, 1f);
            if (isRtl)
            {
                fillRt.anchorMin = new Vector2(1f - clamped, 0f);
                fillRt.anchorMax = new Vector2(1f, 1f);
            }
            else
            {
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(clamped, 1f);
            }

            Sprite s = _catalog == null ? null : tone switch
            {
                CardBarTone.Blue => _catalog.uiBarBlueMid,
                CardBarTone.Yellow => _catalog.uiBarYellowMid,
                CardBarTone.Red => _catalog.uiBarYellowMid,
                _ => _catalog.uiBarGreenMid
            };
            if (s != null) fillImg.sprite = s;

            fillImg.color = tone switch
            {
                CardBarTone.Blue => new Color(0.30f, 0.68f, 0.92f, 1f),
                CardBarTone.Yellow => new Color(0.92f, 0.72f, 0.22f, 1f),
                CardBarTone.Red => new Color(0.86f, 0.30f, 0.26f, 1f),
                _ => new Color(0.36f, 0.76f, 0.36f, 1f)
            };
        }

        private Text MakeText(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var txt = go.GetComponent<Text>();
            if (_font != null) txt.font = _font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.supportRichText = false;
            txt.raycastTarget = false;
            return txt;
        }

        private static string ShapeText(string raw, int wrapChars = 0)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            return ArabicTextShaper.Shape(raw, wrapChars);
        }
    }
}
