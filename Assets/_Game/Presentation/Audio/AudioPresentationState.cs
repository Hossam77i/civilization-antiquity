using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Value descriptor for a discrete one-shot audio event request.
    /// Struct is zero-allocation when passed or stored in preallocated ring buffers.
    /// </summary>
    public struct AudioEventCue
    {
        public uint EventId;
        public string AssetId;
        public AudioCategory Category;
        public AudioPriority Priority;
        public Vector3 Position;
        public float Volume;
        public float Pitch;
        public AudioSpatialMode SpatialMode;
        public float MinDistance;
        public float MaxDistance;
        public bool IsValid;
    }

    /// <summary>
    /// Ambient state descriptor representing continuous atmospheric layers.
    /// </summary>
    public sealed class WorldAmbienceDescriptor
    {
        public AudioDiurnalPhase DiurnalPhase { get; set; } = AudioDiurnalPhase.Midday;
        public AudioSeasonPhase Season { get; set; } = AudioSeasonPhase.PeretGrowthSowing;
        public float DesertWindVolume { get; set; } = 0.4f;
        public float RiverFlowVolume { get; set; } = 0.5f;
        public float WildlifeVolume { get; set; } = 0.3f;
        public float InundationSurgeMultiplier { get; set; } = 1.0f;
        public float HeatHazeMuffleFactor { get; set; } = 1.0f;
    }

    /// <summary>
    /// Acoustic profile of a populated settlement zone.
    /// </summary>
    public sealed class SettlementAcousticDescriptor
    {
        public uint SettlementId { get; set; }
        public Vector3 Position { get; set; }
        public int Population { get; set; }
        public float CrowdMurmurVolume { get; set; }
        public float MarketActivityVolume { get; set; }
        public float WorkshopLaborVolume { get; set; }
        public float TempleCeremonyVolume { get; set; }
        public float AgriculturalLaborVolume { get; set; }
    }

    /// <summary>
    /// Acoustic state of military formations in the theater.
    /// </summary>
    public sealed class MilitaryAcousticDescriptor
    {
        public int ActiveBattalions { get; set; }
        public int TotalSoldiers { get; set; }
        public bool IsInCombat { get; set; }
        public Vector3 CenterPosition { get; set; }
        public float MarchingCadenceVolume { get; set; }
        public float ChariotWheelVolume { get; set; }
        public float BattleClatterVolume { get; set; }
    }

    /// <summary>
    /// Acoustic state of riverine commerce and transport.
    /// </summary>
    public sealed class MaritimeAcousticDescriptor
    {
        public int ActiveBarques { get; set; }
        public float OarStrokeVolume { get; set; }
        public float QuayDockingVolume { get; set; }
        public Vector3 BusiestHarborPosition { get; set; }
    }

    /// <summary>
    /// Acoustic state of active monumental construction sites.
    /// </summary>
    public sealed class ConstructionAcousticDescriptor
    {
        public int ActiveProjects { get; set; }
        public float StoneChiselingVolume { get; set; }
        public float TimberScaffoldingVolume { get; set; }
        public float HaulingCadenceVolume { get; set; }
        public Vector3 MajorSitePosition { get; set; }
    }

    /// <summary>
    /// Acoustic state of environmental disasters.
    /// </summary>
    public sealed class DisasterAcousticDescriptor
    {
        public bool HasActiveDisaster { get; set; }
        public string DisasterType { get; set; } = string.Empty;
        public byte SeverityTier { get; set; }
        public Vector3 EpicenterPosition { get; set; }
        public float RushingWaterVolume { get; set; }
        public float SeismicRumbleVolume { get; set; }
        public float FireCracklingVolume { get; set; }
    }

    /// <summary>
    /// Music cue and crossfade presentation state.
    /// </summary>
    public sealed class MusicPresentationDescriptor
    {
        public AudioMusicCue CurrentCue { get; set; } = AudioMusicCue.NormalCivilization;
        public AudioMusicCue TargetCue { get; set; } = AudioMusicCue.NormalCivilization;
        public float CrossfadeBlend { get; set; } = 1.0f; // 1.0 = fully TargetCue
        public float MasterMusicVolume { get; set; } = 0.7f;
    }

    /// <summary>
    /// Complete read-only presentation projection of the simulation's acoustic landscape.
    /// Strictly decoupled from simulation authority and guarantees zero managed heap allocations during steady-state updates.
    /// </summary>
    public sealed class AudioPresentationState
    {
        public WorldAmbienceDescriptor Ambience { get; } = new();
        public MilitaryAcousticDescriptor Military { get; } = new();
        public MaritimeAcousticDescriptor Maritime { get; } = new();
        public ConstructionAcousticDescriptor Construction { get; } = new();
        public DisasterAcousticDescriptor Disaster { get; } = new();
        public MusicPresentationDescriptor Music { get; } = new();

        // Preallocated fixed-capacity buffer for settlement zones
        private readonly Dictionary<uint, SettlementAcousticDescriptor> _settlements = new(64);
        public Dictionary<uint, SettlementAcousticDescriptor> Settlements => _settlements;

        // Preallocated ring buffer for event cues (zero GC allocations)
        public const int MaxPendingEvents = 64;
        private readonly AudioEventCue[] _eventQueue = new AudioEventCue[MaxPendingEvents];
        private int _eventWriteIndex = 0;
        private int _eventReadIndex = 0;
        private int _eventCount = 0;

        public int PendingEventCount => _eventCount;

        public bool EnqueueEvent(AudioEventCue cue)
        {
            if (_eventCount >= MaxPendingEvents)
            {
                // Drop or overwrite oldest if full
                _eventReadIndex = (_eventReadIndex + 1) % MaxPendingEvents;
                _eventCount--;
            }

            _eventQueue[_eventWriteIndex] = cue;
            _eventWriteIndex = (_eventWriteIndex + 1) % MaxPendingEvents;
            _eventCount++;
            return true;
        }

        public bool TryDequeueEvent(out AudioEventCue cue)
        {
            if (_eventCount <= 0)
            {
                cue = default;
                return false;
            }

            cue = _eventQueue[_eventReadIndex];
            _eventQueue[_eventReadIndex] = default;
            _eventReadIndex = (_eventReadIndex + 1) % MaxPendingEvents;
            _eventCount--;
            return true;
        }

        public void ClearEvents()
        {
            for (int i = 0; i < MaxPendingEvents; i++)
            {
                _eventQueue[i] = default;
            }
            _eventWriteIndex = 0;
            _eventReadIndex = 0;
            _eventCount = 0;
        }

        public SettlementAcousticDescriptor GetOrCreateSettlement(uint settlementId)
        {
            if (!_settlements.TryGetValue(settlementId, out var desc))
            {
                desc = new SettlementAcousticDescriptor { SettlementId = settlementId };
                _settlements[settlementId] = desc;
            }
            return desc;
        }
    }
}
