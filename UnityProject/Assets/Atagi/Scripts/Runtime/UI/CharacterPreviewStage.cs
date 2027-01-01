using UnityEngine;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Живое 3D-превью персонажа для экрана выбора: отдельная камера далеко под сценой
    /// рендерит настоящий префаб «Рыжика» (тот, что собран из FBX) в RenderTexture.
    /// Никаких нарисованных «фото» — на экране ровно твой персонаж.
    /// </summary>
    public sealed class CharacterPreviewStage : MonoBehaviour
    {
        private const float StageDepth = -4000f;

        private Camera _camera;
        private GameObject _model;
        private RenderTexture _texture;

        public RenderTexture Texture { get { return _texture; } }

        public static CharacterPreviewStage Create(string modelResource)
        {
            var go = new GameObject("CharacterPreviewStage");
            go.transform.position = new Vector3(0f, StageDepth, 0f);

            var stage = go.AddComponent<CharacterPreviewStage>();
            stage.Build(modelResource);
            return stage;
        }

        private void Build(string modelResource)
        {
            _texture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
            {
                name = "Atagi_CharacterPreview",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 2
            };
            _texture.Create();

            var cameraGo = new GameObject("PreviewCamera");
            cameraGo.transform.SetParent(transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.15f, -2.35f);
            cameraGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);

            _camera = cameraGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.05f, 0.09f, 0.14f, 1f);
            _camera.fieldOfView = 34f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 25f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.depth = -100;
            _camera.targetTexture = _texture;
            _camera.cullingMask = ~0;

            var keyGo = new GameObject("KeyLight");
            keyGo.transform.SetParent(transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(28f, 32f, 0f);

            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.93f, 0.82f);
            key.intensity = 1.25f;

            var rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.localRotation = Quaternion.Euler(-12f, 200f, 0f);

            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.55f, 0.72f, 1f);
            rim.intensity = 0.85f;

            var fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(transform, false);
            fillGo.transform.localPosition = new Vector3(1.6f, 1.4f, -1.4f);

            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 6f;
            fill.color = new Color(1f, 0.78f, 0.5f);
            fill.intensity = 3.2f;

            GameObject prefab = string.IsNullOrEmpty(modelResource)
                ? null
                : Resources.Load<GameObject>(modelResource);

            if (prefab != null)
            {
                _model = Instantiate(prefab, transform, false);
                _model.name = "PreviewModel";
                _model.transform.localPosition = Vector3.zero;
                _model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                _model = BuildSilhouette();
                _model.transform.SetParent(transform, false);
            }

            // Аниматор в превью не нужен — модель в T-позе стоит ровно.
            var animator = _model.GetComponentInChildren<Animator>();

            if (animator != null)
                animator.enabled = false;
        }

        /// <summary>Заглушка, пока префаб не собран (Atagi → 2).</summary>
        private GameObject BuildSilhouette()
        {
            var root = new GameObject("PreviewSilhouette");

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.9f, 0.62f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            head.transform.localScale = new Vector3(0.34f, 0.38f, 0.34f);

            Material material = CreatePreviewMaterial();

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            var colliders = root.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = material;

            for (int i = 0; i < colliders.Length; i++)
                Destroy(colliders[i].gameObject.GetComponent<Collider>());

            return root;
        }

        private static Material CreatePreviewMaterial()
        {
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Shader shader = pipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader != null ? shader : Shader.Find("Hidden/InternalErrorShader"));
            material.name = "PreviewSilhouette";
            var color = new Color(0.30f, 0.36f, 0.46f, 1f);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);

            return material;
        }

        private void LateUpdate()
        {
            if (_model == null)
                return;

            _model.transform.Rotate(0f, 12f * Time.unscaledDeltaTime, 0f, Space.World);
        }

        private void OnDestroy()
        {
            if (_camera != null)
                _camera.targetTexture = null;

            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}
