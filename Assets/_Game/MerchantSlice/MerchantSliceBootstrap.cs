using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    public sealed class MerchantSliceBootstrap : MonoBehaviour
    {
        public MerchantTradeSession Session { get; private set; }
        public MerchantMissionState Mission { get; private set; }
        public TransportMode ActiveMode { get; private set; } = TransportMode.OnFoot;

        private MerchantSliceInput _input;
        private MerchantThirdPersonCamera _camCtrl;
        private MerchantWorldArtifacts _world;
        private MerchantSliceHud _hud;
        private MerchantSliceAudio _audio;
        private int _framesRendered;

        public bool IsAudioMuted => _audio != null && _audio.IsMuted;
        public void ToggleAudioMute() => _audio?.ToggleMute();
        public void PlayUiClick() => _audio?.PlayUiClick();

        private void Start()
        {
            Session = new MerchantTradeSession();
            Mission = new MerchantMissionState();

            _input = gameObject.AddComponent<MerchantSliceInput>();
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var cGo = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCam = cGo.AddComponent<Camera>();
                cGo.AddComponent<AudioListener>();
            }
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.66f, 0.82f, 0.94f, 1f);
            mainCam.nearClipPlane = 0.25f;
            mainCam.farClipPlane = 800f;
            mainCam.fieldOfView = 58f;
            _camCtrl = gameObject.AddComponent<MerchantThirdPersonCamera>();

            _world = MerchantWorldBuilder.BuildWorld(transform, _camCtrl);
            _camCtrl.Configure(mainCam, _world.Player.transform, 42f);

            // Wire interactable callbacks
            _world.ThebesMerchant.OnInteractCallback = () =>
            {
                Mission.MarkSpokeToThebesMerchant(Session);
                _hud.OpenThebesMerchantModal();
            };

            _world.Cart.OnInteractRequested = () =>
            {
                // Always open Cart modal when player has goods or empty-handed via E, or let F enter directly
                if (Session.PlayerCargo.TotalItemCount > 0)
                {
                    _hud.OpenCartCargoModal();
                }
                else
                {
                    EnterCart();
                }
            };

            _world.HarborTransfer.OnInteractCallback = () => _hud.OpenHarborTransferModal();
            _world.Boat.OnBoardRequested = EnterBoat;
            _world.MemphisUnload.OnInteractCallback = () => _hud.OpenMemphisUnloadModal();
            _world.MemphisBuyer.OnInteractCallback = () => _hud.OpenMemphisSellModal();

            if (_world.MemphisArrivalZone != null)
            {
                _world.MemphisArrivalZone.OnBoatApproaching += () =>
                {
                    if (ActiveMode == TransportMode.SailingBoat)
                    {
                        _hud?.ShowToast("Approaching Memphis Dock — steer into the glowing harbor zone!", 4.0f);
                    }
                };
                _world.MemphisArrivalZone.OnBoatArrivedOnce += HandleMemphisDockArrival;
            }

            _hud = gameObject.AddComponent<MerchantSliceHud>();
            _hud.Initialize(this, _input);

            _audio = gameObject.AddComponent<MerchantSliceAudio>();
            _audio.Initialize();

            SyncAllCargoVisuals();
            _hud.ShowToast("Welcome to Thebes! Speak to the Merchant to begin your journey.", 4.5f);
        }

        private void Update()
        {
            if (_hud == null || _world == null) return;

            _framesRendered++;
            if (_framesRendered == 5)
            {
                Debug.Log($"[MerchantSliceBootstrap] Frame 5 rendered | Treasury={Session.MoneyDeben}d | Step={Mission.CurrentStep}");
            }

            if (_input.PausePressed)
            {
                if (_hud.IsModalOpen) _hud.CloseModal();
                else _hud.TogglePauseModal();
            }

            // Camera rotation always works when modal closed
            if (!_hud.IsModalOpen)
            {
                _camCtrl.AddLookInput(_input.LookDelta);
            }

            Transform trackedTf = ActiveMode == TransportMode.DrivingCart
                ? _world.Cart.transform
                : (ActiveMode == TransportMode.SailingBoat ? _world.Boat.transform : _world.Player.transform);
            Vector3 posBefore = trackedTf.position;

            switch (ActiveMode)
            {
                case TransportMode.OnFoot:
                    _world.Player.StepOnFoot(_input.MoveAxis, _input.RunHeld);
                    _world.Player.RefreshNearestInteractable(ActiveMode);

                    if (!_hud.IsModalOpen)
                    {
                        if (_input.InteractPressed && _world.Player.NearestInteractable != null)
                        {
                            _world.Player.NearestInteractable.Interact();
                        }
                        else if (_input.VehicleTogglePressed)
                        {
                            TryQuickBoardNearestVehicle();
                        }
                    }
                    _world.Boat.StepBoat(0f, 0f, false);
                    break;

                case TransportMode.DrivingCart:
                    _world.Cart.StepVehicle(_input.MoveAxis.y, _input.MoveAxis.x, _input.BrakeHeld);
                    if (!_hud.IsModalOpen && (_input.InteractPressed || _input.VehicleTogglePressed))
                    {
                        ExitCart();
                    }
                    _world.Boat.StepBoat(0f, 0f, false);
                    break;

                case TransportMode.SailingBoat:
                    _world.Boat.StepBoat(_input.MoveAxis.y, _input.MoveAxis.x, _input.BrakeHeld);
                    if (!_hud.IsModalOpen && (_input.InteractPressed || _input.VehicleTogglePressed))
                    {
                        ExitBoat();
                    }
                    break;
            }

            float dtSafe = Mathf.Max(0.0001f, UnityEngine.Time.deltaTime);
            float moveSpeed = Vector3.Distance(posBefore, trackedTf.position) / dtSafe;
            _audio?.UpdateMovementAndAmbience(trackedTf.position, ActiveMode, moveSpeed, _input.RunHeld);

            Mission.Evaluate(
                Session,
                ActiveMode,
                _world.Cart.IsNearHarbor,
                _world.Boat.IsDockedAtMemphis,
                Vector3.Distance(_world.Player.transform.position, MerchantWorldBuilder.MemphisBuyerPos) <= 36f);

            UpdateObjectiveBeacon();

            string prompt = GetCurrentContextPrompt();
            string distHint = GetDistanceHint();
            _hud.RefreshHud(Session, Mission, ActiveMode, prompt, distHint);
        }

        public void EnterCart()
        {
            if (ActiveMode == TransportMode.DrivingCart) return;
            if (ActiveMode == TransportMode.SailingBoat) ExitBoat();
            if (ActiveMode != TransportMode.OnFoot) return;

            ActiveMode = TransportMode.DrivingCart;
            _world.Player.MountToSeat(_world.Cart.DriverSeat, transform);
            _world.Cart.SetOccupied(true);
            _camCtrl.SetTarget(_world.Cart.transform, TransportMode.DrivingCart);
            _audio?.PlayUiClick();
            _hud.ShowToast("Driving Ox-Cart. Follow the stone road East to Thebes Harbor.");
        }

        public void ExitCart()
        {
            if (ActiveMode != TransportMode.DrivingCart) return;
            ActiveMode = TransportMode.OnFoot;
            _world.Cart.SetOccupied(false);
            _world.Player.DismountSafely(_world.Cart.GetDismountCandidates(), _world.Cart.transform.eulerAngles.y);
            _camCtrl.SetTarget(_world.Player.transform, TransportMode.OnFoot);
            _audio?.PlayUiClick();
        }

        public void EnterBoat()
        {
            if (ActiveMode == TransportMode.SailingBoat) return;
            if (ActiveMode == TransportMode.DrivingCart) ExitCart();
            if (ActiveMode != TransportMode.OnFoot) return;

            if (!_world.Boat.IsDockedAtThebes && !_world.Boat.IsDockedAtMemphis &&
                Vector3.Distance(_world.Player.transform.position, _world.Boat.transform.position) > 8.5f)
            {
                _hud.ShowToast("Move closer to the wooden dock beside the Nile boat.");
                return;
            }

            ActiveMode = TransportMode.SailingBoat;
            _world.Player.MountToSeat(_world.Boat.CaptainSeat, transform);
            _world.Boat.SetOccupied(true);
            _camCtrl.SetTarget(_world.Boat.transform, TransportMode.SailingBoat);
            _audio?.PlayUiClick();
            _hud.ShowToast("Sailing the Nile! Steer North into the glowing Memphis Dock harbor zone.");
        }

        public void ExitBoat()
        {
            if (ActiveMode != TransportMode.SailingBoat) return;
            if (!_world.Boat.IsDockedAtThebes && !_world.Boat.IsDockedAtMemphis)
            {
                _hud.ShowToast("Steer into Thebes Harbor or the glowing Memphis Dock zone to exit.");
                return;
            }

            ActiveMode = TransportMode.OnFoot;
            _world.Boat.SetOccupied(false);
            _world.Player.DismountSafely(_world.Boat.GetDockDismountCandidates(), _world.Boat.transform.eulerAngles.y);
            _camCtrl.SetTarget(_world.Player.transform, TransportMode.OnFoot);
            _audio?.PlayUiClick();
        }

        private void HandleMemphisDockArrival()
        {
            if (Session == null || Mission == null || _world == null) return;
            if (Mission.TryTriggerMemphisArrival(Session))
            {
                _audio?.PlayArrivalConfirm();
                _hud?.ShowToast("Arrived at Memphis Dock! Press E / BOARD to disembark & unload.", 4.5f);
                _hud?.RefreshHud(Session, Mission, ActiveMode, GetCurrentContextPrompt(), GetDistanceHint());
            }
        }

        public void UiBuy(MerchantCommodity commodity, int qty)
        {
            if (Session.TryBuy(commodity, qty, out string err))
            {
                SyncAllCargoVisuals();
                _audio?.PlayCoins();
                _hud.ShowToast($"Purchased {qty} {MerchantCatalog.GetInfo(commodity).DisplayName}.");
            }
            else
            {
                _hud.ShowToast(err);
            }
        }

        public void UiBuyStarterBundle()
        {
            string err2 = string.Empty;
            if (Session.TryBuy(MerchantCommodity.Grain, 2, out string err1) &&
                Session.TryBuy(MerchantCommodity.Timber, 2, out err2))
            {
                SyncAllCargoVisuals();
                _audio?.PlayCoins();
                _hud.ShowToast("Purchased 2 Emmer Grain + 2 Cedar Timber (-64 Deben).");
            }
            else
            {
                _hud.ShowToast(!string.IsNullOrEmpty(err1) ? err1 : err2);
            }
        }

        public void UiLoadCartFromPlayer()
        {
            int moved = Session.TransferAll(Session.PlayerCargo, Session.CartCargo, out string note);
            SyncAllCargoVisuals();
            if (moved > 0) _audio?.PlayCargoTransfer();
            _hud.ShowToast(moved > 0 ? $"Loaded {moved} cargo units onto the Ox-Cart." : (string.IsNullOrEmpty(note) ? "Nothing in satchel to load." : note));
        }

        public void UiTransferToBoat()
        {
            int fromCart = Session.TransferAll(Session.CartCargo, Session.BoatCargo, out _);
            int fromSatchel = Session.TransferAll(Session.PlayerCargo, Session.BoatCargo, out _);
            int total = fromCart + fromSatchel;
            SyncAllCargoVisuals();
            if (total > 0) _audio?.PlayCargoTransfer();
            _hud.ShowToast(total > 0 ? $"Loaded {total} cargo units onto the Nile Felucca." : "No cargo available to load.");
        }

        public void UiUnloadBoatAtMemphis()
        {
            if (!_world.Boat.IsDockedAtMemphis)
            {
                _hud.ShowToast("Dock the Nile Boat at Memphis Pier first.");
                return;
            }
            int moved = Session.TransferAll(Session.BoatCargo, Session.MemphisDockCargo, out _);
            Mission.MarkUnloadedAtMemphis(Session);
            SyncAllCargoVisuals();
            if (moved > 0) _audio?.PlayCargoTransfer();
            _hud.ShowToast(moved > 0 ? $"Unloaded {moved} cargo units onto Memphis Pier!" : "Boat hold is empty.");
        }

        public void UiSellAtMemphis()
        {
            var summary = Session.SellAllAtMemphis(includePlayerSatchel: true);
            if (summary.GrossRevenueDeben > 0)
            {
                Mission.Evaluate(Session, ActiveMode, _world.Cart.IsNearHarbor, _world.Boat.IsDockedAtMemphis, true);
                SyncAllCargoVisuals();
                _audio?.PlayCoins();
                if (Mission.CurrentStep == MerchantMissionStep.Completed) _audio?.PlayMissionComplete();
                _hud.ShowToast($"Sold cargo for +{summary.GrossRevenueDeben} Deben!");
            }
            else
            {
                _hud.ShowToast("No cargo unloaded at Memphis to sell.");
            }
        }

        public void RestartJourney()
        {
            if (ActiveMode == TransportMode.DrivingCart) ExitCart();
            if (ActiveMode == TransportMode.SailingBoat) ExitBoat();

            Session.Reset();
            Mission.Reset();

            var pCc = _world.Player.GetComponent<CharacterController>();
            if (pCc != null) pCc.enabled = false;
            _world.Player.transform.position = MerchantWorldBuilder.PlayerSpawnPos;
            _world.Player.transform.rotation = Quaternion.Euler(0f, 42f, 0f);
            if (pCc != null) pCc.enabled = true;

            var cCc = _world.Cart.GetComponent<CharacterController>();
            if (cCc != null) cCc.enabled = false;
            _world.Cart.transform.position = MerchantWorldBuilder.CartSpawnPos;
            _world.Cart.transform.rotation = Quaternion.Euler(0f, 65f, 0f);
            if (cCc != null) cCc.enabled = true;

            _world.Boat.transform.position = MerchantWorldBuilder.ThebesBoatDockPos;
            _world.Boat.transform.rotation = Quaternion.identity;
            _world.MemphisArrivalZone?.ResetZone();

            SyncAllCargoVisuals();
            _camCtrl.SetTarget(_world.Player.transform, TransportMode.OnFoot);
            _hud.ShowToast("Journey reset. Speak to the Thebes Merchant!");
        }

        private void TryQuickBoardNearestVehicle()
        {
            float dCart = Vector3.Distance(_world.Player.transform.position, _world.Cart.transform.position);
            float dBoat = Vector3.Distance(_world.Player.transform.position, _world.Boat.transform.position);
            if (dBoat <= 7.5f) EnterBoat();
            else if (dCart <= 5.5f) EnterCart();
        }

        private void SyncAllCargoVisuals()
        {
            _world.Cart.SyncCargoVisuals(Session.CartCargo);
            _world.Boat.SyncCargoVisuals(Session.BoatCargo);
        }

        private string GetCurrentContextPrompt()
        {
            if (ActiveMode == TransportMode.DrivingCart) return "[E / EXIT] Dismount Ox-Cart";
            if (ActiveMode == TransportMode.SailingBoat)
            {
                if (_world.Boat.IsDockedAtMemphis) return "Arrived at Memphis Dock — [E / EXIT] Disembark onto Pier";
                if (_world.Boat.IsDockedAtThebes) return "[E / EXIT] Dock & Disembark onto Thebes Pier";
                if (_world.Boat.IsApproachingMemphis) return "Approaching Memphis Dock — Enter the Glowing Harbor Zone";
                return "Sailing Nile (Steer North to Memphis Harbor Zone)";
            }
            return _world.Player.NearestInteractable?.GetPrompt(
                _world.Player, ActiveMode) ?? string.Empty;
        }

        private Vector3 GetObjectiveTargetPos()
        {
            return Mission.CurrentStep switch
            {
                MerchantMissionStep.SpeakToMerchant => MerchantWorldBuilder.ThebesMerchantPos,
                MerchantMissionStep.BuyGoods => MerchantWorldBuilder.ThebesMerchantPos,
                MerchantMissionStep.LoadCart => _world.Cart.transform.position,
                MerchantMissionStep.DriveToHarbor => MerchantWorldBuilder.ThebesHarborTransferPos,
                MerchantMissionStep.TransferToBoat => MerchantWorldBuilder.ThebesHarborTransferPos,
                MerchantMissionStep.BoardBoat => _world.Boat.transform.position,
                MerchantMissionStep.SailToDestination => MerchantWorldBuilder.MemphisBoatDockPos,
                MerchantMissionStep.DockAndUnload => MerchantWorldBuilder.MemphisUnloadPos,
                MerchantMissionStep.SellCargo => MerchantWorldBuilder.MemphisBuyerPos,
                _ => MerchantWorldBuilder.MemphisBuyerPos
            };
        }

        private string GetDistanceHint()
        {
            if (Mission.CurrentStep == MerchantMissionStep.Completed) return "";
            Transform refTf = ActiveMode switch
            {
                TransportMode.DrivingCart => _world.Cart.transform,
                TransportMode.SailingBoat => _world.Boat.transform,
                _ => _world.Player.transform
            };
            Vector3 target = GetObjectiveTargetPos();
            Vector3 delta = target - refTf.position;
            delta.y = 0f;
            return $"Target Distance: {Mathf.RoundToInt(delta.magnitude)} m";
        }

        private void UpdateObjectiveBeacon()
        {
            if (_world.ObjectiveBeacon == null) return;
            bool show = Mission.CurrentStep != MerchantMissionStep.Completed;
            _world.ObjectiveBeacon.gameObject.SetActive(show);
            if (!show) return;
            Vector3 target = GetObjectiveTargetPos();
            _world.ObjectiveBeacon.position = new Vector3(target.x, 5.2f + Mathf.Sin(UnityEngine.Time.time * 2.5f) * 0.45f, target.z);
            _world.ObjectiveBeacon.Rotate(0f, 55f * UnityEngine.Time.deltaTime, 0f, Space.World);
        }
    }
}
