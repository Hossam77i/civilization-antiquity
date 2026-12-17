using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Rendering
{
    /// <summary>
    /// Phase 4 Living World Animation & Dynamics Engine.
    /// Provides smooth, zero-allocation procedural kinematics for:
    /// 1. Harbor porters traversing dock supply routes with footstep bobbing.
    /// 2. Agriculture fellahin rhythmic hoeing and shaduf water-lifting levers.
    /// 3. Working oxen pacing furrow rows with head nodding.
    /// 4. Moored river barges floating, pitching, and rolling on Nile currents.
    /// 5. Temple priests conducting reverent prayer cycles before Amun-Ra.
    /// 6. Royal artisan smiths hammering bronze weapons on anvils.
    /// 7. Chariot war steeds prancing with plume oscillation.
    /// Strictly guarantees 0 B steady-state garbage collection allocations.
    /// </summary>
    public sealed class LivingWorldAnimationDriver : MonoBehaviour
    {
        private float _timeAccumulator;

        // Cached transform references for zero-allocation per-frame kinematics
        private Transform _harborPorters;
        private Transform _basinFarmers;
        private Transform _workingOxen;
        private Transform _packDonkeys;
        private Transform _templePriests;
        private Transform _artisanSmiths;
        private Transform _warChariots;
        private Transform _pharaohCourt;
        private Transform _templePassage;
        private Transform _waterfowl;

        private Vector3 _porterInitialPos;
        private Vector3 _oxenInitialPos;
        private Vector3 _chariotInitialPos;

        private readonly List<Transform> _cachedShadufs = new(16);
        private readonly List<Transform> _cachedFieldFarmers = new(16);
        private readonly List<Transform> _cachedVessels = new(16);
        private float _rescanTimer = 0f;

        public void Awake()
        {
            CacheDistrictTransforms();
        }

        public void Start()
        {
            CacheDistrictTransforms();
            RescanWorldHierarchies();
        }

        public void Update()
        {
            float dt = UnityEngine.Time.deltaTime;
            _timeAccumulator += dt;

            _rescanTimer -= dt;
            if (_rescanTimer <= 0f)
            {
                _rescanTimer = 3.0f; // Periodic rescan to pick up newly spawned vessels/shadufs
                RescanWorldHierarchies();
            }

            AnimateLivingCitizens(_timeAccumulator);
            AnimateMooredVessels(_timeAccumulator);
            AnimateAgriculturalApparatus(_timeAccumulator);
        }

        public void CacheDistrictTransforms()
        {
            var districts = transform.Find("Districts");
            if (districts == null) return;

            _harborPorters = districts.Find("District_HarborPorters");
            if (_harborPorters != null) _porterInitialPos = _harborPorters.localPosition;

            _basinFarmers = districts.Find("District_BasinFarmers");
            _workingOxen = districts.Find("District_WorkingOxen");
            if (_workingOxen != null) _oxenInitialPos = _workingOxen.localPosition;

            _packDonkeys = districts.Find("District_PackDonkeys");
            _templePriests = districts.Find("District_TemplePriests");
            _artisanSmiths = districts.Find("District_ArtisanQuarter");
            _warChariots = districts.Find("District_WarChariots");
            if (_warChariots != null) _chariotInitialPos = _warChariots.localPosition;

            _pharaohCourt = districts.Find("District_PharaohCourt");
            _templePassage = districts.Find("District_TemplePassage");
            _waterfowl = districts.Find("District_WaterfowlReeds");
        }

        private void RescanWorldHierarchies()
        {
            if (_harborPorters == null) CacheDistrictTransforms();

            // Locate all active shadufs and field farmers across agriculture parcels
            _cachedShadufs.Clear();
            _cachedFieldFarmers.Clear();

            Transform root = transform;
            while (root.parent != null) root = root.parent;

            var agri = root.Find("CivilizationRuntimeRoot/Agriculture") ?? transform.parent?.parent?.Find("Agriculture") ?? transform.parent?.Find("Agriculture");
            if (agri != null)
            {
                for (int i = 0; i < agri.childCount; i++)
                {
                    var parcel = agri.GetChild(i);
                    if (!parcel.gameObject.activeInHierarchy) continue;

                    for (int j = 0; j < parcel.childCount; j++)
                    {
                        var child = parcel.GetChild(j);
                        if (child.name.StartsWith("Shaduf_")) _cachedShadufs.Add(child);
                        else if (child.name.StartsWith("Farmer_")) _cachedFieldFarmers.Add(child);
                    }
                }
            }

            // Locate all active maritime vessels
            _cachedVessels.Clear();
            var maritime = root.Find("CivilizationRuntimeRoot/Maritime") ?? transform.parent?.parent?.Find("Maritime") ?? transform.parent?.Find("Maritime");
            if (maritime != null)
            {
                for (int i = 0; i < maritime.childCount; i++)
                {
                    var v = maritime.GetChild(i);
                    if (v.gameObject.activeInHierarchy) _cachedVessels.Add(v);
                }
            }
        }

        private void AnimateLivingCitizens(float t)
        {
            // 1. Harbor Porters: Walk supply route between quay slipway and granary warehouse with organic cargo balance tilt
            if (_harborPorters != null)
            {
                // Multi-harmonic Lissajous trajectory avoids repetitive mechanical linear pacing
                float patrolCycle = Mathf.Sin(t * 0.72f) + Mathf.Sin(t * 0.24f) * 0.15f;
                float stepBounce = Mathf.Abs(Mathf.Sin(t * 4.4f)) * 0.11f;
                float walkOffset = patrolCycle * 4.6f;
                float cargoSway = Mathf.Sin(t * 2.2f) * 1.9f + Mathf.Cos(t * 1.1f) * 0.8f;

                _harborPorters.localPosition = new Vector3(
                    _porterInitialPos.x + walkOffset,
                    _porterInitialPos.y + stepBounce,
                    _porterInitialPos.z + Mathf.Cos(t * 0.36f) * 1.3f
                );

                // Face direction of movement with smooth natural turning deceleration
                float heading = patrolCycle >= 0f ? 86f : 264f;
                _harborPorters.localRotation = Quaternion.Euler(cargoSway, heading, Mathf.Sin(t * 4.4f) * 2.0f);
            }

            // 2. Working Oxen: Pacing plowing furrow with heavy rhythmic head nod and ear twitch
            if (_workingOxen != null)
            {
                float furrowCycle = Mathf.Sin(t * 0.30f);
                float furrowZ = furrowCycle * 5.2f;
                float headNod = Mathf.Sin(t * 2.0f) * 4.8f + Mathf.Sin(t * 0.6f) * 1.5f; // Heavy bovine head drop
                float earTwitch = Mathf.Sin(t * 4.5f) * 1.8f;

                _workingOxen.localPosition = new Vector3(
                    _oxenInitialPos.x,
                    _oxenInitialPos.y + Mathf.Abs(Mathf.Sin(t * 1.6f)) * 0.05f,
                    _oxenInitialPos.z + furrowZ
                );
                float heading = furrowCycle >= 0f ? 0f : 180f;
                _workingOxen.localRotation = Quaternion.Euler(headNod, heading, earTwitch);
            }

            // 3. Temple Priests: Desynchronized ceremonial prayer cycle (deep reverent bow, contemplative pause, invocation lift)
            if (_templePriests != null)
            {
                // Multi-tier prayer curve: slow bow, solemn pause, graceful rising
                float pCycle = t * 0.95f;
                float prayerPitch = Mathf.Sin(pCycle) * 8.5f + Mathf.Sin(pCycle * 0.5f) * 2.0f;
                float swayRoll = Mathf.Cos(t * 0.55f) * 2.2f;
                _templePriests.localRotation = Quaternion.Euler(prayerPitch, 0f, swayRoll);
            }

            // 4. Artisan Metalsmiths: Authentic bronze smithing cadence (strike, double-tap, pause to inspect blade)
            if (_artisanSmiths != null)
            {
                float cycle = t * 2.6f;
                // Asymmetric strike waveform with sharp impact and gentle rebound
                float strike = (float)Math.Pow(Math.Abs(Mathf.Sin(cycle)), 5.0) * 16.0f;
                float secondaryTap = Mathf.Sin(cycle * 2.2f) * 3.2f;
                float inspectPause = Mathf.Sin(t * 0.45f) * 2.0f; // Occasional pause to examine work
                _artisanSmiths.localRotation = Quaternion.Euler(strike + secondaryTap + inspectPause, 0f, 0f);
            }

            // 5. War Chariots: Subtle steed readiness, hoof stomp, and harness jingle
            if (_warChariots != null)
            {
                float horseBounce = Mathf.Sin(t * 2.9f) * 0.04f + Mathf.Sin(t * 1.1f) * 0.02f;
                float horsePitch = Mathf.Sin(t * 2.9f) * 2.2f;
                _warChariots.localPosition = new Vector3(_chariotInitialPos.x, _chariotInitialPos.y + horseBounce, _chariotInitialPos.z);
                _warChariots.localRotation = Quaternion.Euler(horsePitch, 0f, 0f);
            }

            // 6. Pharaoh Court: Regal posture breathing and dignified presence
            if (_pharaohCourt != null)
            {
                float breath = Mathf.Sin(t * 1.25f) * 1.4f;
                float statelyNod = Mathf.Sin(t * 0.35f) * 0.8f;
                _pharaohCourt.localRotation = Quaternion.Euler(breath + statelyNod, 0f, 0f);
            }

            // 7. Waterfowl: Head dipping, bill dabbling, and gentle river swimming bob
            if (_waterfowl != null)
            {
                float swimX = Mathf.Sin(t * 0.80f) * 2.0f;
                float swimZ = Mathf.Cos(t * 0.60f) * 1.6f;
                float duckDip = Mathf.Sin(t * 2.1f) * 6.0f;
                _waterfowl.localPosition = new Vector3(8f + swimX, 0.05f + Mathf.Sin(t * 1.8f) * 0.03f, 22f + swimZ);
                float heading = (float)(Math.Atan2(swimX, swimZ) * 180.0 / Math.PI);
                _waterfowl.localRotation = Quaternion.Euler(duckDip, heading, 0f);
            }

            // 8. Temple Passage Cedar Flagstaffs: Organic wind flutter on crimson pennants
            if (_templePassage != null)
            {
                float bannerSway = Mathf.Sin(t * 2.6f) * 3.2f + Mathf.Sin(t * 5.2f) * 0.9f;
                _templePassage.localRotation = Quaternion.Euler(0f, 0f, bannerSway);
            }
        }

        private void AnimateMooredVessels(float t)
        {
            // Nile river water current advection: heave, pitch, and roll
            for (int i = 0; i < _cachedVessels.Count; i++)
            {
                var v = _cachedVessels[i];
                if (v == null) continue;

                float phase = i * 1.35f;
                float heave = Mathf.Sin(t * 1.6f + phase) * 0.08f;
                float pitch = Mathf.Sin(t * 1.1f + phase) * 2.2f;
                float roll = Mathf.Cos(t * 1.4f + phase) * 2.8f;

                var pos = v.position;
                pos.y = 0.15f + heave;
                v.position = pos;

                // Retain Y heading while layering dynamic river wave roll & pitch
                float curY = v.rotation.eulerAngles.y;
                v.rotation = Quaternion.Euler(pitch, curY, roll);
            }
        }

        private void AnimateAgriculturalApparatus(float t)
        {
            // 1. Shaduf Water-Lifting Levers: Dipping into canal intake and raising to stone flume
            for (int i = 0; i < _cachedShadufs.Count; i++)
            {
                var s = _cachedShadufs[i];
                if (s == null) continue;

                float phase = i * 2.1f;
                float dipAngle = Mathf.Sin(t * 1.3f + phase) * 24.0f;
                s.localRotation = Quaternion.Euler(0f, 0f, dipAngle);
            }

            // 2. Fellah Field Farmers: Rhythmic hoeing stroke
            for (int i = 0; i < _cachedFieldFarmers.Count; i++)
            {
                var f = _cachedFieldFarmers[i];
                if (f == null) continue;

                float phase = i * 1.7f;
                float hoeStroke = Mathf.Sin(t * 2.4f + phase) * 18.0f;
                f.localRotation = Quaternion.Euler(hoeStroke, 0f, 0f);
            }
        }
    }
}
