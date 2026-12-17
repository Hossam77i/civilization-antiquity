using System;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Pre-warmed pool of reusable AudioSource emitters.
    /// Strictly eliminates per-frame Instantiate and Destroy overhead.
    /// Zero steady-state managed heap allocations.
    /// </summary>
    public sealed class AudioEmitterPool
    {
        public const int DefaultPoolCapacity = 64;

        private readonly AudioSource[] _pool;
        private readonly bool[] _inUse;
        private readonly Transform _poolRoot;
        private readonly int _capacity;

        public int Capacity => _capacity;
        public int InUseCount { get; private set; }

        public AudioEmitterPool(Transform parent, int capacity = DefaultPoolCapacity)
        {
            _capacity = Math.Max(16, Math.Min(capacity, AudioVoiceManager.AbsoluteMaxVoices));
            _pool = new AudioSource[_capacity];
            _inUse = new bool[_capacity];

            var rootGo = new GameObject("AudioEmitterPool");
            if (parent != null)
            {
                rootGo.transform.SetParent(parent, false);
            }
            _poolRoot = rootGo.transform;

            PrewarmPool();
        }

        private void PrewarmPool()
        {
            for (int i = 0; i < _capacity; i++)
            {
                var emitterGo = new GameObject($"Emitter_{i:D2}");
                emitterGo.transform.SetParent(_poolRoot, false);
                var src = emitterGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1.0f; // 3D by default
                src.minDistance = 5f;
                src.maxDistance = 250f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                _pool[i] = src;
                _inUse[i] = false;
            }
            InUseCount = 0;
        }

        public AudioSource AcquireEmitter()
        {
            for (int i = 0; i < _capacity; i++)
            {
                if (!_inUse[i])
                {
                    _inUse[i] = true;
                    InUseCount++;
                    var emitter = _pool[i];
                    ResetEmitter(emitter);
                    return emitter;
                }
            }

            return null; // Pool exhausted
        }

        public void ReleaseEmitter(AudioSource emitter)
        {
            if (emitter == null) return;

            for (int i = 0; i < _capacity; i++)
            {
                if (_pool[i] == emitter)
                {
                    if (_inUse[i])
                    {
                        _inUse[i] = false;
                        InUseCount = Math.Max(0, InUseCount - 1);
                        ResetEmitter(emitter);
                    }
                    return;
                }
            }
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < _capacity; i++)
            {
                if (_pool[i] != null)
                {
                    ResetEmitter(_pool[i]);
                }
                _inUse[i] = false;
            }
            InUseCount = 0;
        }

        private static void ResetEmitter(AudioSource emitter)
        {
            if (emitter == null) return;
            emitter.Stop();
            emitter.clip = null;
            emitter.volume = 1.0f;
            emitter.pitch = 1.0f;
            emitter.loop = false;
            emitter.spatialBlend = 1.0f;
            emitter.minDistance = 5f;
            emitter.maxDistance = 250f;
            emitter.transform.localPosition = Vector3.zero;
        }
    }
}
