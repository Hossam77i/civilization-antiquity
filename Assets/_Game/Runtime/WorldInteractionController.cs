using System;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.World;
using Game.UI;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Master player input and world interaction controller.
    /// Translates desktop mouse/keyboard and mobile touch gestures into:
    /// 1. Smooth Camera manipulation (Pan, Zoom, Rotate, Focus)
    /// 2. Raycast-based entity selection (Settlement, Army, Project, Resource)
    /// 3. Map layer visual filtering
    /// Strictly guarantees: Input -> Raycast -> Stable Simulation ID -> Read Model -> UI Inspector.
    /// </summary>
    public sealed class WorldInteractionController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        private CivilizationCameraController _camera;
        private SelectionManager _selection;

        public float KeyPanSpeed = 150f;
        public float DragPanSensitivity = 0.5f;
        public float ScrollZoomSensitivity = 25f;
        public float TouchPinchSensitivity = 0.1f;
        public float SelectionRadiusWorld = 35f;
        public float CameraSensitivityMultiplier { get; set; } = 1.0f;

        public bool IsPlacementModeActive { get; set; }
        public float IgnorePlacementInputUntil { get; set; }
        public Action<Vector3> OnPlacementWorldSample { get; set; }
        public Action<Vector3> OnPlacementWorldTap { get; set; }
        public Transform LastSelectedTransform => _lastSelectedTransform;

        private Vector2 _lastMousePosition;
        private bool _isDragging;
        private Vector2 _touch0StartPos;
        private float _touch0MaxMove;
        private int _touchMaxCount;
        private float _lastTapTime = -10f;
        private Vector2 _lastTapPos;
        private Transform _lastSelectedTransform;
        private readonly RaycastHit[] _rayHits = new RaycastHit[16];

        public bool IsInitialized => _presentation != null;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _camera = presentation.Camera;
            _selection = presentation.Selection;
            CameraSensitivityMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat("civ.cam_sens", 1.0f), 0.5f, 2.0f);
        }

        public void Update()
        {
            UpdateInteraction(UnityEngine.Time.deltaTime);
        }

        public void UpdateInteraction(float deltaRealSeconds)
        {
            if (_camera == null) return;

            try
            {
                // 1. Mobile touch input
                if (Input.touchCount == 1)
                {
                    var touch = Input.GetTouch(0);
                    if (touch.phase == TouchPhase.Began)
                    {
                        _touch0StartPos = touch.position;
                        _touch0MaxMove = 0f;
                        _touchMaxCount = 1;
                    }
                    else if (touch.phase == TouchPhase.Moved)
                    {
                        float d = (_touch0StartPos - touch.position).magnitude;
                        if (d > _touch0MaxMove) _touch0MaxMove = d;

                        if (IsPlacementModeActive && (CivilizationUIManager.Instance == null || !CivilizationUIManager.Instance.IsPointerOverUI(touch.position)))
                        {
                            if (UnityEngine.Time.unscaledTime >= IgnorePlacementInputUntil && TrySampleGround(touch.position, out Vector3 wp))
                                OnPlacementWorldSample?.Invoke(wp);
                        }
                        else if (_touchMaxCount == 1 && (CivilizationUIManager.Instance == null || !CivilizationUIManager.Instance.IsPointerOverUI(touch.position)))
                        {
                            float factor = DragPanSensitivity * CameraSensitivityMultiplier * (_camera.ZoomDistance / 300f);
                            _camera.Pan(-touch.deltaPosition.x * factor, -touch.deltaPosition.y * factor);
                            _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
                        }
                    }
                    else if (touch.phase == TouchPhase.Ended)
                    {
                        if (_touchMaxCount == 1 && _touch0MaxMove < 26f &&
                            (CivilizationUIManager.Instance == null || !CivilizationUIManager.Instance.IsPointerOverUI(touch.position)))
                        {
                            ProcessPointerClick(touch.position);
                        }
                        _touchMaxCount = 0;
                    }
                }
                else if (Input.touchCount >= 2)
                {
                    _touchMaxCount = Math.Max(_touchMaxCount, Input.touchCount);
                    var t0 = Input.GetTouch(0);
                    var t1 = Input.GetTouch(1);
                    var t0Prev = t0.position - t0.deltaPosition;
                    var t1Prev = t1.position - t1.deltaPosition;
                    float prevDist = (t0Prev - t1Prev).magnitude;
                    float curDist = (t0.position - t1.position).magnitude;
                    float pinchDelta = prevDist - curDist;
                    _camera.Zoom(pinchDelta * TouchPinchSensitivity * CameraSensitivityMultiplier);
                    _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
                }

                // 2. Mouse input (desktop & editor only when no active touch)
                if (Input.touchCount == 0)
                {
                    bool isPointerOverUi = CivilizationUIManager.Instance != null && CivilizationUIManager.Instance.IsPointerOverUI(Input.mousePosition);
                    HandleMouseInput(Input.mousePosition, isPointerOverUi, Input.mouseScrollDelta.y);
                }

                // 3. Keyboard input
                HandleKeyboardInput(deltaRealSeconds);
            }
            catch (Exception)
            {
                // Resilient fallback if input system backend is reinitializing
            }
        }

        public void HandleKeyboardInput(float deltaRealSeconds)
        {
            if (_camera == null || deltaRealSeconds <= 0f) return;

            float moveX = 0f;
            float moveY = 0f;

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveY += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveY -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;

            if (moveX != 0f || moveY != 0f)
            {
                float speed = KeyPanSpeed * (_camera.ZoomDistance / 200f) * deltaRealSeconds;
                _camera.Pan(moveX * speed, moveY * speed);
                _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            }

            // Keyboard rotation
            if (Input.GetKey(KeyCode.Q))
            {
                _camera.Rotate(-45f * deltaRealSeconds);
                _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            }
            if (Input.GetKey(KeyCode.E))
            {
                _camera.Rotate(45f * deltaRealSeconds);
                _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            }
        }

        public void HandleMouseInput(Vector2 mousePosition, bool isPointerOverUi, float scrollWheelDelta)
        {
            if (_camera == null || isPointerOverUi) return;

            // Zoom via scroll wheel
            if (Math.Abs(scrollWheelDelta) > 0.001f)
            {
                _camera.Zoom(-scrollWheelDelta * ScrollZoomSensitivity);
                _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            }

            // Pan via mouse drag (Right click or Middle click)
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                _isDragging = true;
                _lastMousePosition = mousePosition;
            }
            else if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            {
                _isDragging = false;
            }

            if (_isDragging && (Input.GetMouseButton(1) || Input.GetMouseButton(2)))
            {
                Vector2 delta = mousePosition - _lastMousePosition;
                _lastMousePosition = mousePosition;

                float factor = DragPanSensitivity * CameraSensitivityMultiplier * (_camera.ZoomDistance / 300f);
                _camera.Pan(-delta.x * factor, -delta.y * factor);
            }

            if (IsPlacementModeActive && Input.GetMouseButton(0) && UnityEngine.Time.unscaledTime >= IgnorePlacementInputUntil)
            {
                if (TrySampleGround(mousePosition, out Vector3 wp))
                    OnPlacementWorldSample?.Invoke(wp);
            }

            // Selection via Left Click
            if (Input.GetMouseButtonDown(0))
            {
                ProcessPointerClick(mousePosition);
            }
        }

        private bool TrySampleGround(Vector2 screenPosition, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            var unityCam = UnityEngine.Camera.main;
            if (unityCam == null) return false;
            Ray ray = unityCam.ScreenPointToRay(new Vector3(screenPosition.x, screenPosition.y, 0f));
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (groundPlane.Raycast(ray, out float enter))
            {
                hitPoint = ray.GetPoint(enter);
                hitPoint.y = Game.Presentation.UnityRuntime.Terrain.NileGeography.SampleGroundHeight(hitPoint.x, hitPoint.z);
                return true;
            }
            return false;
        }

        private static int GetEntityPickPriority(SelectionEntityType t) => t switch
        {
            SelectionEntityType.CitizenWorker => 100,
            SelectionEntityType.LivestockAnimal => 95,
            SelectionEntityType.Building => 90,
            SelectionEntityType.Infrastructure => 88,
            SelectionEntityType.MilitaryFormation => 86,
            SelectionEntityType.MonumentProject => 85,
            SelectionEntityType.AgriculturalRegion => 82,
            SelectionEntityType.TradeRoute or SelectionEntityType.Fleet => 80,
            SelectionEntityType.ResourceSite => 75,
            SelectionEntityType.Settlement => 20,
            _ => 0
        };

        /// <summary>
        /// Translates a screen point into a world position and selects the corresponding entity.
        /// Checks settlements, agricultural field parcels, monument sites, and Nile trade quays.
        /// Unselects and closes inspectors if clicking on empty terrain.
        /// </summary>
        public bool ProcessPointerClick(Vector2 screenPosition)
        {
            if (CivilizationUIManager.Instance != null && CivilizationUIManager.Instance.IsPointerOverUI(screenPosition))
            {
                return false;
            }

            if (_presentation == null) return false;

            if (IsPlacementModeActive)
            {
                if (UnityEngine.Time.unscaledTime < IgnorePlacementInputUntil)
                    return true;
                if (TrySampleGround(screenPosition, out Vector3 placePt))
                {
                    OnPlacementWorldSample?.Invoke(placePt);
                    OnPlacementWorldTap?.Invoke(placePt);
                    return true;
                }
                return false;
            }

            var world = _presentation.AuthoritativeWorld;
            if (world == null) return false;

            float clickWorldX = _camera.Position.X;
            float clickWorldY = _camera.Position.Y;

            bool isDoubleTap = (UnityEngine.Time.unscaledTime - _lastTapTime) < 0.38f &&
                               (_lastTapPos - screenPosition).magnitude < 48f;
            _lastTapTime = UnityEngine.Time.unscaledTime;
            _lastTapPos = screenPosition;

            // Raycast against 3D colliders with forgiving mobile thumb tolerance + priority scoring
            var unityCam = UnityEngine.Camera.main;
            if (unityCam != null)
            {
                WorldEntityIdentifier bestIdent = null;
                int bestPriority = -1;
                float bestDist = float.MaxValue;
                Vector3 bestPoint = Vector3.zero;
                bool hasAnyHitPoint = false;

                Vector2[] probeOffsets =
                {
                    Vector2.zero,
                    new Vector2(18f, 0f), new Vector2(-18f, 0f),
                    new Vector2(0f, 18f), new Vector2(0f, -18f)
                };

                for (int p = 0; p < probeOffsets.Length; p++)
                {
                    Ray ray = unityCam.ScreenPointToRay(new Vector3(screenPosition.x + probeOffsets[p].x, screenPosition.y + probeOffsets[p].y, 0f));
                    int hitCount = Physics.RaycastNonAlloc(ray, _rayHits, 1600f);
                    for (int h = 0; h < hitCount; h++)
                    {
                        var hit = _rayHits[h];
                        if (hit.collider == null) continue;
                        if (p == 0 && !hasAnyHitPoint)
                        {
                            clickWorldX = hit.point.x;
                            clickWorldY = hit.point.z;
                            hasAnyHitPoint = true;
                        }

                        var ident = hit.collider.GetComponent<WorldEntityIdentifier>()
                                 ?? hit.collider.GetComponentInParent<WorldEntityIdentifier>();
                        if (ident == null || ident.SimulationEntityId == 0 || ident.EntityType == SelectionEntityType.None) continue;

                        int prio = GetEntityPickPriority(ident.EntityType);
                        // Slight penalty for off-center thumb rays so direct center clicks always win cleanly
                        int adjustedPrio = p == 0 ? prio : prio - 12;
                        if (adjustedPrio > bestPriority || (adjustedPrio == bestPriority && hit.distance < bestDist))
                        {
                            bestPriority = adjustedPrio;
                            bestDist = hit.distance;
                            bestIdent = ident;
                            bestPoint = hit.point;
                        }
                    }

                    // Skip corner thumb probes if center ray already hit a specific non-Settlement entity cleanly
                    if (p == 0 && bestIdent != null && bestPriority > 25) break;
                }

                if (bestIdent != null)
                {
                    _lastSelectedTransform = bestIdent.transform;
                    _selection?.Select(bestIdent.EntityType, bestIdent.SimulationEntityId, bestIdent.SecondaryId, bestIdent.CategoryTag);
                    _selection?.SetWorldPoint(bestPoint.x, bestPoint.z);
                    if (isDoubleTap)
                    {
                        _camera.FocusOn(new MapPoint2D(bestPoint.x, bestPoint.z), Mathf.Clamp(_camera.ZoomDistance, 28f, 52f));
                    }
                    return true;
                }

                if (!hasAnyHitPoint)
                {
                    Ray centerRay = unityCam.ScreenPointToRay(new Vector3(screenPosition.x, screenPosition.y, 0f));
                    Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
                    if (groundPlane.Raycast(centerRay, out float enter))
                    {
                        Vector3 hitPoint = centerRay.GetPoint(enter);
                        clickWorldX = hitPoint.x;
                        clickWorldY = hitPoint.z;
                    }
                }
            }

            _lastSelectedTransform = null;
            float clickRadiusSq = SelectionRadiusWorld * SelectionRadiusWorld;

            // 0. Check iconic Nile Landmarks (Fayum Oasis & Memphis/Saqqara) cleanly
            Vector2 fayum = Game.Presentation.UnityRuntime.Terrain.NileGeography.FayumCenter;
            if ((fayum.x - clickWorldX) * (fayum.x - clickWorldX) + (fayum.y - clickWorldY) * (fayum.y - clickWorldY) < clickRadiusSq)
            {
                _selection?.Select(SelectionEntityType.ResourceSite, 9001, 1, "FayumOasis");
                _selection?.SetWorldPoint(fayum.x, fayum.y);
                return true;
            }
            Vector2 memphis = Game.Presentation.UnityRuntime.Terrain.NileGeography.MemphisCenter;
            Vector2 saqqara = Game.Presentation.UnityRuntime.Terrain.NileGeography.SaqqaraCenter;
            if ((memphis.x - clickWorldX) * (memphis.x - clickWorldX) + (memphis.y - clickWorldY) * (memphis.y - clickWorldY) < clickRadiusSq ||
                (saqqara.x - clickWorldX) * (saqqara.x - clickWorldX) + (saqqara.y - clickWorldY) * (saqqara.y - clickWorldY) < clickRadiusSq)
            {
                _selection?.Select(SelectionEntityType.ResourceSite, 9002, 1, "MemphisSaqqara");
                _selection?.SetWorldPoint(memphis.x, memphis.y);
                return true;
            }

            // 1. Check settlements first (within 35m)
            uint bestSettlementId = 0;
            float bestSettlementDistSq = clickRadiusSq;

            foreach (var settlement in world.Settlements)
            {
                var pos = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetSettlementWorldPosition(settlement.SettlementId);
                float dx = pos.x - clickWorldX;
                float dy = pos.y - clickWorldY;
                float dSq = dx * dx + dy * dy;

                if (dSq < bestSettlementDistSq)
                {
                    bestSettlementDistSq = dSq;
                    bestSettlementId = settlement.SettlementId;
                }
            }

            if (bestSettlementId > 0)
            {
                _selection?.SelectSettlement(bestSettlementId);
                return true;
            }

            // 2. Check agricultural field parcels (within 35m)
            if (world.Parcels != null && world.Parcels.Count > 0)
            {
                uint bestParcelId = 0;
                float bestParcelDistSq = clickRadiusSq;

                for (int i = 0; i < world.Parcels.Count; i++)
                {
                    var p = world.Parcels[i];
                    var farmPos = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetFarmPlotPosition(i);
                    float px = farmPos.x;
                    float py = farmPos.y;

                    float dx = px - clickWorldX;
                    float dy = py - clickWorldY;
                    float dSq = dx * dx + dy * dy;

                    if (dSq < bestParcelDistSq)
                    {
                        bestParcelDistSq = dSq;
                        bestParcelId = p.ParcelId;
                    }
                }

                if (bestParcelId > 0)
                {
                    _selection?.SelectAgriculturalRegion(bestParcelId);
                    return true;
                }
            }

            // 3. Check monument construction sites (within 35m)
            if (world.Monuments != null && world.Monuments.Projects.Count > 0)
            {
                uint bestProjId = 0;
                float bestProjDistSq = clickRadiusSq;

                for (int i = 0; i < world.Monuments.Projects.Count; i++)
                {
                    var proj = world.Monuments.Projects[i];
                    var basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(proj.SettlementId);
                    var sitePos = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetMonumentWorldPosition(basePos, proj.ProjectId);
                    float mx = sitePos.x;
                    float my = sitePos.y;

                    float dx = mx - clickWorldX;
                    float dy = my - clickWorldY;
                    float dSq = dx * dx + dy * dy;

                    if (dSq < bestProjDistSq)
                    {
                        bestProjDistSq = dSq;
                        bestProjId = proj.ProjectId;
                    }
                }

                if (bestProjId > 0)
                {
                    _selection?.SelectMonument(bestProjId);
                    return true;
                }
            }

            // 4. Check military formations (aligned with MilitaryRuntimeBridge positions)
            if (world.Formations != null && world.Formations.Count > 0)
            {
                uint bestFormationId = 0;
                float bestFormDistSq = clickRadiusSq;

                for (int i = 0; i < world.Formations.Count; i++)
                {
                    var f = world.Formations[i];
                    var fBase = MapCoordinateConverter.GetHistoricalSettlementPosition(f.SettlementId);
                    float fx = fBase.X + 28f;
                    float fz = fBase.Y + 38f;
                    if (Game.Presentation.UnityRuntime.Terrain.NileGeography.IsInRiverChannel(fx, fz, 12f))
                    {
                        fx = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverCenterX(fz)
                           + Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverHalfWidth(fz) + 26f;
                    }

                    float dx = fx - clickWorldX;
                    float dy = fz - clickWorldY;
                    float dSq = dx * dx + dy * dy;
                    if (dSq < bestFormDistSq)
                    {
                        bestFormDistSq = dSq;
                        bestFormationId = f.FormationId;
                    }
                }

                if (bestFormationId > 0)
                {
                    _selection?.SelectFormation(bestFormationId);
                    return true;
                }
            }

            // 5. Check Nile Trade Wharves & Maritime Quays (Thebes quay at East Bank edge)
            float thebesQuayX = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverCenterX(0f)
                              + Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverHalfWidth(0f) + 0.5f;
            float hdx = thebesQuayX - clickWorldX;
            float hdy = 0f - clickWorldY;
            if (hdx * hdx + hdy * hdy < clickRadiusSq)
            {
                _selection?.SelectTradeRoute(1);
                return true;
            }

            // 6. Clicked empty terrain -> Deselect entity and close open inspectors!
            _selection?.ClearSelection();
            CivilizationUIManager.Instance?.CloseAllFloatingModals();
            return false;
        }

        public void SelectSettlementById(uint settlementId)
        {
            _selection?.SelectSettlement(settlementId);
        }

        public void SelectAgriculturalParcelById(uint parcelId)
        {
            _selection?.SelectAgriculturalRegion(parcelId);
        }

        public void SelectBuildingSite(uint projectId)
        {
            _selection?.SelectMonument(projectId);
        }

        public void ToggleMapLayer(MapLayerType layer)
        {
            _presentation?.MapLayers?.ToggleLayer(layer);
        }
    }
}
