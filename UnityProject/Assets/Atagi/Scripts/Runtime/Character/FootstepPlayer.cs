using System;
using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Звуки шагов, синхронизированные с движением персонажа.
    ///
    /// Шаг проигрывается не «по таймеру», а по пройденной дистанции:
    /// накопили длину шага (walk ~1.9 м, run ~2.7 м) → играем клип.
    /// Поэтому звук автоматически попадает в фазу анимации при любой скорости,
    /// на любом клипе ходьбы/бега и при ускорении.
    ///
    /// Если библиотека клипов не задана — звуки синтезируются (ProceduralFootsteps),
    /// так что шаги слышны даже на пустом проекте.
    /// </summary>
    public sealed class FootstepPlayer : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private FootstepLibrary library;
        [SerializeField] private Transform feetAnchor;

        [Header("Настройки")]
        [SerializeField] private float walkStride = 1.9f;
        [SerializeField] private float runStride = 2.7f;
        [SerializeField] private float minSpeed = 0.2f;
        [SerializeField] private float volume = 0.8f;
        [SerializeField] private int sourcePoolSize = 4;
        [SerializeField] private LayerMask surfaceMask = ~0;
        [SerializeField] private bool generatePlaceholders = true;

        private AudioSource[] _pool;
        private int _nextSource;
        private float _accumulatedDistance;
        private FootstepSurface _lastSurface = FootstepSurface.Snow;
        private readonly System.Collections.Generic.Dictionary<FootstepSurface, AudioClip[]> _procedural =
            new System.Collections.Generic.Dictionary<FootstepSurface, AudioClip[]>();
        private AudioClip _proceduralJump;
        private AudioClip _proceduralLanding;
        private bool _subscribed;

        public FootstepSurface CurrentSurface => _lastSurface;

        private void Awake()
        {
            if (motor == null)
                motor = GetComponent<PlayerMotor>();

            if (feetAnchor == null)
                feetAnchor = transform;

            EnsurePool();
        }

        private void OnEnable()
        {
            if (_subscribed || motor == null)
                return;

            motor.Jumped += HandleJumped;
            motor.Landed += HandleLanded;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed || motor == null)
                return;

            motor.Jumped -= HandleJumped;
            motor.Landed -= HandleLanded;
            _subscribed = false;
        }

        private void Update()
        {
            if (motor == null)
                return;

            float speed = motor.PlanarSpeed;

            if (!motor.IsGrounded || speed < minSpeed)
            {
                // Стоя на месте накапливаем половину, чтобы первый шаг не был «двойным».
                _accumulatedDistance = Mathf.Max(0f, _accumulatedDistance - Time.deltaTime * 0.5f);
                return;
            }

            _lastSurface = DetectSurface();

            float t = Mathf.InverseLerp(2.2f, 5.6f, speed);
            float stride = Mathf.Lerp(walkStride, runStride, t);

            _accumulatedDistance += motor.HorizontalDistanceThisFrame;

            if (_accumulatedDistance < stride)
                return;

            _accumulatedDistance -= stride;
            PlayStep(_lastSurface, Mathf.Lerp(0.85f, 1f, t));
        }

        private void PlayStep(FootstepSurface surface, float intensity)
        {
            float volumeScale = 1f;
            var pitchRange = new Vector2(0.93f, 1.07f);

            AudioClip clip = null;
            if (library != null)
                clip = library.PickClip(surface, out volumeScale, out pitchRange);

            if (clip == null)
            {
                clip = GetProcedural(surface);
                volumeScale = 1f;
                pitchRange = new Vector2(0.93f, 1.07f);
            }

            if (clip == null)
                return;

            float pitch = UnityEngine.Random.Range(pitchRange.x, pitchRange.y);
            Play(clip, volumeScale * intensity, pitch);
        }

        private void HandleJumped()
        {
            if (generatePlaceholders && _proceduralJump == null)
                _proceduralJump = ProceduralFootsteps.CreateJump(Environment.TickCount);

            if (_proceduralJump != null)
                Play(_proceduralJump, 0.6f, UnityEngine.Random.Range(0.98f, 1.05f));
        }

        private void HandleLanded(float impact)
        {
            if (generatePlaceholders && _proceduralLanding == null)
                _proceduralLanding = ProceduralFootsteps.CreateLanding(Environment.TickCount ^ 0x5A3);

            if (_proceduralLanding == null)
                return;

            float loudness = Mathf.Clamp01(impact / 8f);
            Play(_proceduralLanding, 0.45f + loudness * 0.55f, UnityEngine.Random.Range(0.95f, 1.05f));
        }

        private AudioClip GetProcedural(FootstepSurface surface)
        {
            if (!generatePlaceholders)
                return null;

            AudioClip[] clips;
            if (!_procedural.TryGetValue(surface, out clips))
            {
                // Снег — больше вариантов (самая частая поверхность), остальные — по два.
                int variants = surface == FootstepSurface.Snow ? 4 : 2;
                clips = new AudioClip[variants];

                for (int i = 0; i < variants; i++)
                    clips[i] = ProceduralFootsteps.Create(surface, 1000 + (int)surface * 97 + i * 37);

                _procedural[surface] = clips;
            }

            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }

        private FootstepSurface DetectSurface()
        {
            Vector3 origin = (feetAnchor != null ? feetAnchor.position : transform.position) + Vector3.up * 0.45f;

            RaycastHit hit;
            if (!Physics.Raycast(origin, Vector3.down, out hit, 1.8f, surfaceMask, QueryTriggerInteraction.Ignore))
                return FootstepSurface.Snow;

            FootstepSurfaceTag tag = hit.collider.GetComponentInParent<FootstepSurfaceTag>();
            if (tag != null)
                return tag.Surface;

            // var — потому что в Unity 6 тип переименован (PhysicMaterial → PhysicsMaterial).
            var material = hit.collider.sharedMaterial;
            if (material != null)
            {
                string name = material.name.ToLowerInvariant();
                if (name.Contains("wood") || name.Contains("дерев"))
                    return FootstepSurface.Wood;
                if (name.Contains("stone") || name.Contains("камен") || name.Contains("concrete"))
                    return FootstepSurface.Stone;
                if (name.Contains("ice") || name.Contains("лёд") || name.Contains("лед"))
                    return FootstepSurface.Ice;
                if (name.Contains("grass") || name.Contains("трав"))
                    return FootstepSurface.Grass;
            }

            return FootstepSurface.Snow;
        }

        private void EnsurePool()
        {
            if (_pool != null && _pool.Length > 0)
                return;

            int count = Mathf.Clamp(sourcePoolSize, 1, 8);
            _pool = new AudioSource[count];

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FootstepSource_" + i);
                go.transform.SetParent(transform, false);

                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 1.5f;
                source.maxDistance = 28f;
                source.dopplerLevel = 0f;
                source.bypassReverbZones = true;

                _pool[i] = source;
            }
        }

        private void OnDestroy()
        {
            // Процедурные клипы созданы в рантайме — освобождаем явно.
            foreach (AudioClip[] clips in _procedural.Values)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null)
                        Destroy(clips[i]);
                }
            }

            _procedural.Clear();

            if (_proceduralJump != null)
                Destroy(_proceduralJump);

            if (_proceduralLanding != null)
                Destroy(_proceduralLanding);
        }

        private void Play(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null)
                return;

            EnsurePool();

            AudioSource source = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % _pool.Length;

            source.transform.position = feetAnchor != null ? feetAnchor.position : transform.position;
            source.clip = clip;
            source.pitch = pitch;
            source.volume = Mathf.Clamp01(volume * volumeScale);
            source.Play();
        }
    }
}
