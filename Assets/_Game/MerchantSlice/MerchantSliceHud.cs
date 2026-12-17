using System;
using Game.Gameplay.MerchantSlice;
using Game.Presentation.UnityRuntime;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.MerchantSlice
{
    public sealed class MerchantSliceHud : MonoBehaviour
    {
        private enum ModalKind
        {
            None = 0,
            ThebesTrade = 1,
            CartCargo = 2,
            HarborTransfer = 3,
            MemphisUnload = 4,
            MemphisSell = 5,
            PauseMenu = 6
        }

        private sealed class TouchJoystickZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public MerchantSliceInput InputTarget;
            public RectTransform Knob;
            public float Radius = 72f;

            public void OnPointerDown(PointerEventData eventData) => UpdateStick(eventData);
            public void OnDrag(PointerEventData eventData) => UpdateStick(eventData);
            public void OnPointerUp(PointerEventData eventData)
            {
                if (Knob != null) Knob.anchoredPosition = Vector2.zero;
                InputTarget?.SetTouchMove(Vector2.zero);
            }

            private void UpdateStick(PointerEventData eventData)
            {
                var rt = (RectTransform)transform;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out Vector2 local))
                {
                    Vector2 clamped = Vector2.ClampMagnitude(local, Radius);
                    if (Knob != null) Knob.anchoredPosition = clamped;
                    InputTarget?.SetTouchMove(clamped / Radius);
                }
            }
        }

        private sealed class TouchCameraDragZone : MonoBehaviour, IDragHandler
        {
            public MerchantSliceInput InputTarget;
            public void OnDrag(PointerEventData eventData)
            {
                InputTarget?.AddTouchLook(eventData.delta);
            }
        }

        private sealed class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public Action<bool> OnHoldChanged;
            public void OnPointerDown(PointerEventData eventData) => OnHoldChanged?.Invoke(true);
            public void OnPointerUp(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
            public void OnPointerExit(PointerEventData eventData) => OnHoldChanged?.Invoke(false);
        }

        private MerchantSliceBootstrap _app;
        private MerchantSliceInput _input;
        private Font _font;

        private Canvas _canvas;
        private Text _topStatsText;
        private Text _missionTitleText;
        private Text _missionHintText;
        private Text _toastText;
        private GameObject _toastBox;
        private float _toastTimer;

        private GameObject _promptBox;
        private Text _promptText;

        private GameObject _modalRoot;
        private Text _modalTitleText;
        private Text _modalBodyText;
        private Transform _modalButtonsContainer;
        private ModalKind _activeModal = ModalKind.None;

        private GameObject _touchRoot;
        private GameObject _touchFootRoot;
        private GameObject _touchVehicleRoot;
        private Text _touchBoardBtnText;
        private Text _touchInteractBtnText;

        public bool IsModalOpen => _activeModal != ModalKind.None;

        public void Initialize(MerchantSliceBootstrap app, MerchantSliceInput input)
        {
            _app = app;
            _input = input;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            EnsureEventSystem();
            BuildUi();
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            if (_toastBox == null || _toastText == null) return;
            _toastText.text = message;
            _toastBox.SetActive(true);
            _toastTimer = duration;
        }

        public void OpenThebesMerchantModal() { _activeModal = ModalKind.ThebesTrade; RefreshModal(); }
        public void OpenCartCargoModal() { _activeModal = ModalKind.CartCargo; RefreshModal(); }
        public void OpenHarborTransferModal() { _activeModal = ModalKind.HarborTransfer; RefreshModal(); }
        public void OpenMemphisUnloadModal() { _activeModal = ModalKind.MemphisUnload; RefreshModal(); }
        public void OpenMemphisSellModal() { _activeModal = ModalKind.MemphisSell; RefreshModal(); }

        public void TogglePauseModal()
        {
            _activeModal = _activeModal == ModalKind.PauseMenu ? ModalKind.None : ModalKind.PauseMenu;
            RefreshModal();
        }

        public void CloseModal()
        {
            _activeModal = ModalKind.None;
            RefreshModal();
        }

        public void RefreshHud(
            MerchantTradeSession session,
            MerchantMissionState mission,
            TransportMode mode,
            string activePrompt,
            string distanceHint)
        {
            if (session == null || mission == null) return;

            string vehicleStr = mode switch
            {
                TransportMode.DrivingCart => $"Ox-Cart ({session.CartCargo.UsedCapacityUnits}/{session.CartCargo.MaxCapacityUnits})",
                TransportMode.SailingBoat => $"Nile Boat ({session.BoatCargo.UsedCapacityUnits}/{session.BoatCargo.MaxCapacityUnits})",
                _ => $"On Foot | Cart {session.CartCargo.UsedCapacityUnits}/{session.CartCargo.MaxCapacityUnits} | Boat {session.BoatCargo.UsedCapacityUnits}/{session.BoatCargo.MaxCapacityUnits}"
            };

            if (_topStatsText != null)
            {
                _topStatsText.text =
                    $"Deben: {session.MoneyDeben}d   |   Satchel: {session.PlayerCargo.FormatCompactSummary()} ({session.PlayerCargo.UsedCapacityUnits}/{session.PlayerCargo.MaxCapacityUnits})   |   {vehicleStr}";
            }

            if (_missionTitleText != null)
            {
                _missionTitleText.text = mission.GetObjectiveTitle();
            }

            if (_missionHintText != null)
            {
                string distPart = string.IsNullOrEmpty(distanceHint) ? "" : $"\n{distanceHint}";
                _missionHintText.text = $"{mission.GetObjectiveHint()}{distPart}";
            }

            if (_promptBox != null && _promptText != null)
            {
                bool showPrompt = !IsModalOpen && !string.IsNullOrEmpty(activePrompt);
                _promptBox.SetActive(showPrompt);
                if (showPrompt) _promptText.text = activePrompt;
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= UnityEngine.Time.deltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }

            bool touchVisible = _input != null && _input.TouchControlsEnabled && !IsModalOpen;
            if (_touchRoot != null) _touchRoot.SetActive(touchVisible);
            if (_touchFootRoot != null) _touchFootRoot.SetActive(touchVisible && mode == TransportMode.OnFoot);
            if (_touchVehicleRoot != null) _touchVehicleRoot.SetActive(touchVisible && mode != TransportMode.OnFoot);
            if (_touchBoardBtnText != null)
            {
                _touchBoardBtnText.text = mode == TransportMode.OnFoot ? "BOARD" : "EXIT";
            }
            if (_touchInteractBtnText != null)
            {
                _touchInteractBtnText.text = !string.IsNullOrEmpty(activePrompt) ? "USE" : "ACT";
            }

            if (_input != null)
            {
                _input.BlockGameplayInput = IsModalOpen;
            }
        }

        private void RefreshModal()
        {
            if (_modalRoot == null) return;
            bool open = _activeModal != ModalKind.None;
            _modalRoot.SetActive(open);
            if (!open) return;

            for (int i = _modalButtonsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_modalButtonsContainer.GetChild(i).gameObject);
            }

            var session = _app.Session;
            var mission = _app.Mission;

            switch (_activeModal)
            {
                case ModalKind.ThebesTrade:
                    _modalTitleText.text = "Thebes Market — Purchase Cargo";
                    _modalBodyText.text =
                        $"Treasury: {session.MoneyDeben} Deben   |   Satchel: {session.PlayerCargo.UsedCapacityUnits}/{session.PlayerCargo.MaxCapacityUnits} ({session.PlayerCargo.FormatCompactSummary()})\n" +
                        $"• Emmer Grain: Buy 12d (Sells 22d at Memphis, Wt 1) — Bought: {session.PurchasedGrainTotal}\n" +
                        $"• Cedar Timber: Buy 20d (Sells 38d at Memphis, Wt 2) — Bought: {session.PurchasedTimberTotal}\n" +
                        $"• Copper Ingots: Buy 30d (Sells 54d at Memphis, Wt 2) — Bought: {session.PurchasedCopperTotal}";
                    AddModalButton("Buy 1 Emmer Grain (-12d)", () => { _app.UiBuy(MerchantCommodity.Grain, 1); RefreshModal(); });
                    AddModalButton("Buy 1 Cedar Timber (-20d)", () => { _app.UiBuy(MerchantCommodity.Timber, 1); RefreshModal(); });
                    AddModalButton("Buy 1 Copper Ingot (-30d)", () => { _app.UiBuy(MerchantCommodity.Copper, 1); RefreshModal(); });
                    AddModalButton("Starter Bundle (2 Grain + 2 Timber, -64d)", () => { _app.UiBuyStarterBundle(); RefreshModal(); });
                    AddModalButton("Close [Esc]", CloseModal);
                    break;

                case ModalKind.CartCargo:
                    _modalTitleText.text = "Egyptian Ox-Cart";
                    _modalBodyText.text =
                        $"Satchel: {session.PlayerCargo.FormatCompactSummary()} ({session.PlayerCargo.UsedCapacityUnits}/{session.PlayerCargo.MaxCapacityUnits})\n" +
                        $"Ox-Cart Bed: {session.CartCargo.FormatCompactSummary()} ({session.CartCargo.UsedCapacityUnits}/{session.CartCargo.MaxCapacityUnits} cap)";
                    AddModalButton("Load All Satchel Goods onto Cart", () => { _app.UiLoadCartFromPlayer(); RefreshModal(); });
                    AddModalButton("Enter & Drive Ox-Cart", () => { CloseModal(); _app.EnterCart(); });
                    AddModalButton("Close [Esc]", CloseModal);
                    break;

                case ModalKind.HarborTransfer:
                    _modalTitleText.text = "Thebes River Harbor — Dock Transfer";
                    _modalBodyText.text =
                        $"Ox-Cart: {session.CartCargo.FormatCompactSummary()} ({session.CartCargo.UsedCapacityUnits}/{session.CartCargo.MaxCapacityUnits})\n" +
                        $"Nile Boat Hold: {session.BoatCargo.FormatCompactSummary()} ({session.BoatCargo.UsedCapacityUnits}/{session.BoatCargo.MaxCapacityUnits})\n" +
                        $"Satchel: {session.PlayerCargo.FormatCompactSummary()} ({session.PlayerCargo.UsedCapacityUnits}/{session.PlayerCargo.MaxCapacityUnits})";
                    AddModalButton("Transfer All Goods to Nile Boat", () => { _app.UiTransferToBoat(); RefreshModal(); });
                    AddModalButton("Transfer & Board Nile Boat", () => { _app.UiTransferToBoat(); CloseModal(); _app.EnterBoat(); });
                    AddModalButton("Close [Esc]", CloseModal);
                    break;

                case ModalKind.MemphisUnload:
                    _modalTitleText.text = "Memphis Northern Pier — Unload Boat";
                    _modalBodyText.text =
                        $"Boat Hold: {session.BoatCargo.FormatCompactSummary()} ({session.BoatCargo.UsedCapacityUnits}/{session.BoatCargo.MaxCapacityUnits})\n" +
                        $"Memphis Pier Staging: {session.MemphisDockCargo.FormatCompactSummary()} ({session.MemphisDockCargo.UsedCapacityUnits}/{session.MemphisDockCargo.MaxCapacityUnits})";
                    AddModalButton("Unload All Boat Cargo to Pier", () => { _app.UiUnloadBoatAtMemphis(); RefreshModal(); });
                    AddModalButton("Close [Esc]", CloseModal);
                    break;

                case ModalKind.MemphisSell:
                    if (mission.CurrentStep == MerchantMissionStep.Completed)
                    {
                        var s = session.LastSaleSummary;
                        _modalTitleText.text = "Mission Complete — The Merchant's Journey";
                        _modalBodyText.text =
                            $"Cargo Sold: {s.GrainSold} Grain, {s.TimberSold} Timber, {s.CopperSold} Copper\n" +
                            $"Sale Revenue: +{s.GrossRevenueDeben} Deben  |  Completion Bonus: +{s.MissionBonusDeben} Deben\n" +
                            $"Total Spent: {session.TotalSpentDeben} Deben  |  Net Profit: {s.NetProfitDeben} Deben\n" +
                            $"Final Treasury: {session.MoneyDeben} Deben";
                        AddModalButton("Replay Merchant's Journey", () => { CloseModal(); _app.RestartJourney(); });
                        AddModalButton("Continue Free Roam", CloseModal);
                    }
                    else
                    {
                        int readyCount = session.MemphisDockCargo.TotalItemCount + session.PlayerCargo.TotalItemCount;
                        _modalTitleText.text = "Memphis Market Buyer — Sell Cargo";
                        _modalBodyText.text =
                            $"Ready at Pier/Satchel: G:{session.MemphisDockCargo.GetQuantity(MerchantCommodity.Grain) + session.PlayerCargo.GetQuantity(MerchantCommodity.Grain)} " +
                            $"T:{session.MemphisDockCargo.GetQuantity(MerchantCommodity.Timber) + session.PlayerCargo.GetQuantity(MerchantCommodity.Timber)} " +
                            $"C:{session.MemphisDockCargo.GetQuantity(MerchantCommodity.Copper) + session.PlayerCargo.GetQuantity(MerchantCommodity.Copper)}\n" +
                            $"Memphis Prices: Grain 22d | Timber 38d | Copper 54d (+50d Bonus on completion)";
                        if (readyCount > 0)
                        {
                            AddModalButton("Sell All Cargo & Collect Payment", () => { _app.UiSellAtMemphis(); RefreshModal(); });
                        }
                        else
                        {
                            AddModalButton("Unload Boat at Memphis Pier First", CloseModal);
                        }
                        AddModalButton("Close [Esc]", CloseModal);
                    }
                    break;

                case ModalKind.PauseMenu:
                    _modalTitleText.text = "Pause — Merchant's Journey";
                    _modalBodyText.text =
                        $"Treasury: {session.MoneyDeben}d | Current Objective:\n{mission.GetObjectiveTitle()}\n\n" +
                        "PC: WASD Move/Drive | Shift Run | RMB Drag Camera | E Interact | F Board/Exit | Space Brake\n" +
                        "Touch: Left Stick/Pedals | Drag Right Half to Look | USE & BOARD/EXIT";
                    AddModalButton("Resume Journey", CloseModal);
                    AddModalButton($"Audio ({(_app.IsAudioMuted ? "MUTED" : "ON")})", () =>
                    {
                        _app.ToggleAudioMute();
                        RefreshModal();
                    });
                    AddModalButton($"Toggle On-Screen Touch Controls ({(_input.TouchControlsEnabled ? "ON" : "OFF")})", () =>
                    {
                        _input.TouchControlsEnabled = !_input.TouchControlsEnabled;
                        RefreshModal();
                    });
                    AddModalButton("Restart Journey", () => { CloseModal(); _app.RestartJourney(); });
                    AddModalButton("Quit Application", () => Application.Quit());
                    break;
            }
        }

        private void BuildUi()
        {
            var cat = VisualAssetCatalog.Instance;
            var canvasGo = new GameObject("MerchantSliceCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color bgDark = new Color(0.16f, 0.12f, 0.08f, 0.88f);
            Color parchment = new Color(0.95f, 0.90f, 0.78f, 1f);
            Color gold = new Color(0.96f, 0.79f, 0.32f, 1f);

            // Top bar
            var topBar = CreatePanel(canvasGo.transform, "TopStatsBar", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -68f), new Vector2(-180f, -14f), bgDark, cat?.uiPanelBrown);
            _topStatsText = CreateText(topBar.transform, "StatsText", "Deben: 200d", 22, parchment, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-18f, 0f));

            // Pause button (top right)
            CreateButton(canvasGo.transform, "BtnPause", "MENU", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-164f, -68f), new Vector2(-20f, -14f), new Color(0.45f, 0.30f, 0.16f, 0.95f), parchment, 22,
                () => TogglePauseModal());

            // Objective panel (top left below top bar)
            var objBox = CreatePanel(canvasGo.transform, "ObjectiveBox", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -206f), new Vector2(560f, -82f), bgDark, cat?.uiPanelBrown);
            _missionTitleText = CreateText(objBox.transform, "ObjTitle", "Mission", 22, gold, TextAnchor.UpperLeft,
                new Vector2(0f, 0.56f), new Vector2(1f, 1f), new Vector2(14f, 0f), new Vector2(-14f, -8f));
            _missionHintText = CreateText(objBox.transform, "ObjHint", "Hint", 17, parchment, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0.58f), new Vector2(14f, 6f), new Vector2(-14f, 0f));

            // Interaction prompt (bottom center)
            _promptBox = CreatePanel(canvasGo.transform, "PromptBox", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-240f, 130f), new Vector2(240f, 184f), new Color(0.22f, 0.15f, 0.08f, 0.92f), null);
            _promptText = CreateText(_promptBox.transform, "PromptText", "[E] Interact", 22, gold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _promptBox.SetActive(false);

            // Toast notification (top center below top bar)
            _toastBox = CreatePanel(canvasGo.transform, "ToastBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-280f, -138f), new Vector2(280f, -84f), new Color(0.14f, 0.28f, 0.16f, 0.95f), null);
            _toastText = CreateText(_toastBox.transform, "ToastText", "", 20, parchment, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
            _toastBox.SetActive(false);

            // Modal Dialog (center)
            _modalRoot = CreatePanel(canvasGo.transform, "ModalRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-410f, -310f), new Vector2(410f, 310f), new Color(0.18f, 0.13f, 0.09f, 0.97f), cat?.uiPanelBrown);
            _modalTitleText = CreateText(_modalRoot.transform, "ModalTitle", "Title", 28, gold, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.84f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-18f, -10f));
            _modalBodyText = CreateText(_modalRoot.transform, "ModalBody", "Body", 20, parchment, TextAnchor.UpperLeft,
                new Vector2(0f, 0.52f), new Vector2(1f, 0.84f), new Vector2(24f, 0f), new Vector2(-24f, -8f));

            var btnArea = new GameObject("ModalButtons");
            btnArea.transform.SetParent(_modalRoot.transform, false);
            var btnRt = btnArea.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.06f, 0.05f);
            btnRt.anchorMax = new Vector2(0.94f, 0.50f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
            var vlg = btnArea.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            _modalButtonsContainer = btnArea.transform;
            _modalRoot.SetActive(false);

            // Touch Controls Overlay (Right drag look + Left joystick / Vehicle pedals + Action buttons)
            BuildTouchControls(canvasGo.transform, parchment, gold);
        }

        private void BuildTouchControls(Transform canvasTf, Color parchment, Color gold)
        {
            _touchRoot = new GameObject("TouchControlsRoot");
            _touchRoot.transform.SetParent(canvasTf, false);
            var trt = _touchRoot.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            // Right-half invisible camera drag zone (rendered behind touch buttons)
            var dragGo = new GameObject("CameraDragZone");
            dragGo.transform.SetParent(_touchRoot.transform, false);
            var drt = dragGo.AddComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.45f, 0f);
            drt.anchorMax = new Vector2(1f, 0.88f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            var dragImg = dragGo.AddComponent<Image>();
            dragImg.color = new Color(0f, 0f, 0f, 0.001f);
            dragGo.AddComponent<TouchCameraDragZone>().InputTarget = _input;

            // Foot movement virtual joystick (bottom-left)
            _touchFootRoot = new GameObject("TouchFootRoot");
            _touchFootRoot.transform.SetParent(_touchRoot.transform, false);
            var fRt = _touchFootRoot.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            var joyBg = CreatePanel(_touchFootRoot.transform, "JoystickBase", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(44f, 44f), new Vector2(236f, 236f), new Color(0.15f, 0.12f, 0.08f, 0.55f), null);
            var knob = CreatePanel(joyBg.transform, "JoystickKnob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-38f, -38f), new Vector2(38f, 38f), new Color(0.92f, 0.76f, 0.34f, 0.85f), null);
            var jComp = joyBg.AddComponent<TouchJoystickZone>();
            jComp.InputTarget = _input;
            jComp.Knob = knob.GetComponent<RectTransform>();

            // Vehicle steering/throttle controls (bottom-left steer L/R + bottom-right Brake/Accel)
            _touchVehicleRoot = new GameObject("TouchVehicleRoot");
            _touchVehicleRoot.transform.SetParent(_touchRoot.transform, false);
            var vRt = _touchVehicleRoot.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;

            CreateHoldButton(_touchVehicleRoot.transform, "BtnSteerLeft", "< LEFT", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, 48f), new Vector2(164f, 152f), new Color(0.25f, 0.20f, 0.14f, 0.85f), parchment,
                held => _input.SetTouchSteer(held ? -1f : 0f));
            CreateHoldButton(_touchVehicleRoot.transform, "BtnSteerRight", "RIGHT >", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(180f, 48f), new Vector2(308f, 152f), new Color(0.25f, 0.20f, 0.14f, 0.85f), parchment,
                held => _input.SetTouchSteer(held ? 1f : 0f));
            CreateHoldButton(_touchVehicleRoot.transform, "BtnReverse", "REV", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-318f, 48f), new Vector2(-190f, 146f), new Color(0.55f, 0.22f, 0.18f, 0.85f), parchment,
                held => _input.SetTouchAccel(held ? -1f : 0f));
            CreateHoldButton(_touchVehicleRoot.transform, "BtnAccel", "GO / SAIL", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-174f, 48f), new Vector2(-36f, 168f), new Color(0.22f, 0.52f, 0.28f, 0.90f), parchment,
                held => _input.SetTouchAccel(held ? 1f : 0f));

            // Shared bottom-right action buttons: USE + BOARD/EXIT
            var interactBtn = CreateButton(_touchRoot.transform, "BtnTouchInteract", "USE", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-178f, 194f), new Vector2(-36f, 294f), new Color(0.70f, 0.50f, 0.18f, 0.92f), gold, 24,
                () => _input.TriggerTouchInteract());
            _touchInteractBtnText = interactBtn.GetComponentInChildren<Text>();

            var boardBtn = CreateButton(_touchRoot.transform, "BtnTouchBoard", "BOARD", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-334f, 194f), new Vector2(-194f, 294f), new Color(0.24f, 0.44f, 0.62f, 0.92f), parchment, 22,
                () => _input.TriggerTouchVehicle());
            _touchBoardBtnText = boardBtn.GetComponentInChildren<Text>();
        }

        private void AddModalButton(string label, Action onClick)
        {
            CreateButton(_modalButtonsContainer, "ModalBtn", label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.42f, 0.30f, 0.16f, 0.96f), new Color(0.98f, 0.93f, 0.80f), 22, () =>
                {
                    _app?.PlayUiClick();
                    onClick?.Invoke();
                });
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bg, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.AddComponent<Image>();
            img.color = bg;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int size, Color col, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bg, Color textCol, int fontSize, Action onClick)
        {
            var go = CreatePanel(parent, name, aMin, aMax, oMin, oMax, bg, null);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateText(go.transform, "Label", label, fontSize, textCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            return btn;
        }

        private void CreateHoldButton(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bg, Color textCol, Action<bool> onHold)
        {
            var go = CreatePanel(parent, name, aMin, aMax, oMin, oMax, bg, null);
            go.AddComponent<HoldButtonHandler>().OnHoldChanged = onHold;
            CreateText(go.transform, "Label", label, 20, textCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
    }
}
