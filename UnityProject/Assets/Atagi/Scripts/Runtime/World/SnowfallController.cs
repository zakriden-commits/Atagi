using UnityEngine;

namespace Atagi.Game.World
{
    /// <summary>
    /// Процедурный снег вокруг игрока (зимняя атмосфера без VFX-ассетов).
    /// Частицы эмитятся в мировой системе координат, эмиттер следует за игроком —
    /// поэтому снег «бесконечный» и не требует размеченной карты.
    /// </summary>
    public sealed class SnowfallController : MonoBehaviour
    {
        [SerializeField] private Transform follow;
        [SerializeField] private float radius = 22f;
        [SerializeField] private float particlesPerSecond = 320f;
        [SerializeField] private float fallSpeed = 1.7f;
        [SerializeField] private float height = 9f;
        [SerializeField] private Vector2 wind = new Vector2(-0.45f, -0.15f);

        private ParticleSystem _system;

        private void Awake()
        {
            Build();
        }

        private void Start()
        {
            if (follow == null)
                follow = ResolvePlayer();
        }

        private void LateUpdate()
        {
            if (follow == null)
                follow = ResolvePlayer();

            Vector3 anchor = follow != null ? follow.position : transform.position;
            transform.position = anchor + Vector3.up * height;
        }

        private static Transform ResolvePlayer()
        {
            var motor = Object.FindFirstObjectByType<Atagi.Game.Character.PlayerMotor>();
            if (motor != null)
                return motor.transform;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? player.transform : null;
        }

        private void Build()
        {
            var go = new GameObject("SnowParticles");
            go.transform.SetParent(transform, false);

            _system = go.AddComponent<ParticleSystem>();
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(fallSpeed * 0.7f, fallSpeed * 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.075f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2500;
            main.gravityModifier = 0.02f;

            ParticleSystem.EmissionModule emission = _system.emission;
            emission.rateOverTime = particlesPerSecond;

            ParticleSystem.ShapeModule shape = _system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 2f, 0.2f, radius * 2f);

            ParticleSystem.VelocityOverLifetimeModule velocity = _system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x * 0.5f, wind.x);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.y * 0.5f, wind.y);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _system.Play();
        }

        private static Material CreateMaterial()
        {
            bool urpActive = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;

            Shader shader = urpActive
                ? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                : Shader.Find("Particles/Standard Unlit");

            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            Texture2D texture = CreateSoftDot(32);

            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);

            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", texture);

            material.renderQueue = 3000;
            return material;
        }

        private static Texture2D CreateSoftDot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Atagi_SnowDot"
            };

            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            float radius = size * 0.5f - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - distance) / Mathf.Max(1f, radius * 0.5f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
