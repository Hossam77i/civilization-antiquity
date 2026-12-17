using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    /// <summary>
    /// Audio controller for the 3D Merchant Vertical Slice backed strictly by curated CC0
    /// audio assets under Resources/Audio/. No harsh procedural synthesis is used.
    /// </summary>
    public sealed class MerchantSliceAudio : MonoBehaviour
    {
        private AudioSource _musicSource;
        private AudioSource _windSource;
        private AudioSource _waterSource;
        private AudioSource _bazaarSource;
        private AudioSource _sfxSource;
        private AudioSource _foleySource;

        private AudioClip _footstep1;
        private AudioClip _footstep2;
        private AudioClip _coinsClip;
        private AudioClip _cargoClip;
        private AudioClip _cartCreakClip;
        private AudioClip _boatWaterClip;
        private AudioClip _oarStrokeClip;
        private AudioClip _uiClickClip;
        private AudioClip _confirmOrderClip;
        private AudioClip _missionCompleteClip;

        private float _stepTimer;
        private float _cartTimer;
        private float _boatTimer;
        private bool _altFootstep;

        public bool IsMuted { get; private set; }
        public int LoadedClipsCount { get; private set; }

        public void Initialize()
        {
            if (FindObjectOfType<AudioListener>() == null)
            {
                var cam = Camera.main;
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                else gameObject.AddComponent<AudioListener>();
            }

            _musicSource = CreateSource("BGM_Egyptian", true, 0.24f);
            _windSource = CreateSource("AMB_DesertWind", true, 0.14f);
            _waterSource = CreateSource("AMB_NileWater", true, 0.04f);
            _bazaarSource = CreateSource("AMB_MarketBazaar", true, 0.06f);
            _sfxSource = CreateSource("SFX_OneShot", false, 0.75f);
            _foleySource = CreateSource("SFX_Foley", false, 0.55f);

            int loaded = 0;
            loaded += AssignLoop(_musicSource, "Audio/Music/ThemeNormalCivilization");
            loaded += AssignLoop(_windSource, "Audio/Ambience/DesertWind");
            loaded += AssignLoop(_waterSource, "Audio/Water/NileFlow");
            loaded += AssignLoop(_bazaarSource, "Audio/Settlement/CrowdMurmur");

            _footstep1 = LoadClip("Audio/Merchant/FootstepSand1", ref loaded);
            _footstep2 = LoadClip("Audio/Merchant/FootstepSand2", ref loaded);
            _coinsClip = LoadClip("Audio/Merchant/CoinsTrade", ref loaded);
            _cargoClip = LoadClip("Audio/Merchant/CargoLoad", ref loaded);
            _cartCreakClip = LoadClip("Audio/Merchant/CartCreak", ref loaded);
            _boatWaterClip = LoadClip("Audio/Merchant/BoatWater", ref loaded);
            _oarStrokeClip = LoadClip("Audio/Maritime/OarStroke", ref loaded);
            _uiClickClip = LoadClip("Audio/UI/ButtonSelect", ref loaded);
            _confirmOrderClip = LoadClip("Audio/UI/ConfirmOrder", ref loaded);
            _missionCompleteClip = LoadClip("Audio/Merchant/MissionComplete", ref loaded);
            LoadedClipsCount = loaded;

            Debug.Log($"[MerchantSliceAudio] Initialized with {LoadedClipsCount} curated CC0 audio clips.");
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
            PlayUiClick();
        }

        public void UpdateMovementAndAmbience(Vector3 listenerWorldPos, TransportMode mode, float moveSpeed, bool isRunning)
        {
            float dt = UnityEngine.Time.deltaTime;

            // Spatialized proximity blending for Nile water (channel x = 42..98)
            if (_waterSource != null && _waterSource.clip != null)
            {
                float distToRiver = listenerWorldPos.x < 42f ? (42f - listenerWorldPos.x)
                    : (listenerWorldPos.x > 98f ? (listenerWorldPos.x - 98f) : 0f);
                float waterFactor = 1f - Mathf.Clamp01(distToRiver / 55f);
                float targetWaterVol = mode == TransportMode.SailingBoat ? 0.28f : Mathf.Lerp(0.02f, 0.24f, waterFactor);
                _waterSource.volume = Mathf.Lerp(_waterSource.volume, targetWaterVol, 1f - Mathf.Exp(-4f * dt));
            }

            // Proximity blending for settlement bazaar murmur (Thebes around (-20, 0) & Memphis around (112, 268))
            if (_bazaarSource != null && _bazaarSource.clip != null)
            {
                float dThebes = Vector2.Distance(new Vector2(listenerWorldPos.x, listenerWorldPos.z), new Vector2(-18f, 0f));
                float dMemphis = Vector2.Distance(new Vector2(listenerWorldPos.x, listenerWorldPos.z), new Vector2(114f, 268f));
                float nearestTown = Mathf.Min(dThebes, dMemphis);
                float townFactor = 1f - Mathf.Clamp01(nearestTown / 45f);
                _bazaarSource.volume = Mathf.Lerp(_bazaarSource.volume, Mathf.Lerp(0.01f, 0.14f, townFactor), 1f - Mathf.Exp(-4f * dt));
            }

            // Movement-driven real foley cadence
            switch (mode)
            {
                case TransportMode.OnFoot:
                    if (moveSpeed > 0.6f)
                    {
                        _stepTimer -= dt;
                        if (_stepTimer <= 0f)
                        {
                            _stepTimer = isRunning ? 0.29f : 0.43f;
                            PlayFoley(_altFootstep ? _footstep2 : _footstep1, isRunning ? 0.42f : 0.32f, 0.94f, 1.06f);
                            _altFootstep = !_altFootstep;
                        }
                    }
                    else
                    {
                        _stepTimer = 0.06f;
                    }
                    break;

                case TransportMode.DrivingCart:
                    if (moveSpeed > 0.9f)
                    {
                        _cartTimer -= dt;
                        if (_cartTimer <= 0f)
                        {
                            _cartTimer = Mathf.Lerp(1.1f, 0.65f, Mathf.Clamp01(moveSpeed / 10f));
                            PlayFoley(_cartCreakClip, 0.34f, 0.90f, 1.05f);
                        }
                    }
                    else
                    {
                        _cartTimer = 0.15f;
                    }
                    break;

                case TransportMode.SailingBoat:
                    if (moveSpeed > 0.8f)
                    {
                        _boatTimer -= dt;
                        if (_boatTimer <= 0f)
                        {
                            _boatTimer = 1.05f;
                            PlayFoley(_altFootstep ? _boatWaterClip : _oarStrokeClip, 0.35f, 0.92f, 1.06f);
                            _altFootstep = !_altFootstep;
                        }
                    }
                    else
                    {
                        _boatTimer = 0.2f;
                    }
                    break;
            }
        }

        public void PlayCoins()
        {
            PlayOneShot(_coinsClip, 0.62f, 0.96f, 1.04f);
        }

        public void PlayCargoTransfer()
        {
            PlayOneShot(_cargoClip, 0.60f, 0.94f, 1.06f);
        }

        public void PlayUiClick()
        {
            PlayOneShot(_uiClickClip, 0.36f, 0.98f, 1.02f);
        }

        public void PlayArrivalConfirm()
        {
            PlayOneShot(_confirmOrderClip != null ? _confirmOrderClip : _missionCompleteClip, 0.65f, 1f, 1f);
        }

        public void PlayMissionComplete()
        {
            PlayOneShot(_missionCompleteClip, 0.72f, 1f, 1f);
        }

        private AudioSource CreateSource(string childName, bool loop, float vol)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = vol;
            return src;
        }

        private static int AssignLoop(AudioSource src, string resourcePath)
        {
            if (src == null) return 0;
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null) return 0;
            src.clip = clip;
            src.Play();
            return 1;
        }

        private static AudioClip LoadClip(string resourcePath, ref int loaded)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null) loaded++;
            return clip;
        }

        private void PlayOneShot(AudioClip clip, float volume, float minPitch, float maxPitch)
        {
            if (clip == null || _sfxSource == null || IsMuted) return;
            _sfxSource.pitch = Random.Range(minPitch, maxPitch);
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void PlayFoley(AudioClip clip, float volume, float minPitch, float maxPitch)
        {
            if (clip == null || _foleySource == null || IsMuted) return;
            _foleySource.pitch = Random.Range(minPitch, maxPitch);
            _foleySource.PlayOneShot(clip, volume);
        }
    }
}
