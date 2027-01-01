using Atagi.Game.Core;
using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Визуал «Рыжика». Подставляет настоящую Humanoid-модель из
    /// <c>Resources/Atagi/Characters/&lt;id&gt;</c> (Mixamo / CC0 FBX или готовый префаб),
    /// а если модели ещё нет в проекте — нейтральную капсулу-заглушку.
    ///
    /// Кубического «человека из примитивов» больше нет ни в одном режиме.
    /// Физику держит CharacterController на корне, коллайдеры модели отключаются.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerView : MonoBehaviour
    {
        /// <summary>Путь к модели скина по умолчанию (Resources).</summary>
        public const string DefaultModelResource = "Atagi/Characters/Ryzhik";

        /// <summary>Путь к Animator Controller по умолчанию (Resources).</summary>
        public const string DefaultControllerResource = "Atagi/Characters/RyzhikController";

        [SerializeField] private string modelResource = DefaultModelResource;
        [SerializeField] private RuntimeAnimatorController controller;
        [SerializeField] private Vector3 modelOffset = Vector3.zero;
        [SerializeField] private float modelYaw = 180f;
        [SerializeField] private Color placeholderColor = new Color(0.80f, 0.42f, 0.24f, 1f);

        private GameObject _model;
        private GameObject _placeholder;
        private Animator _animator;
        private PlayerMotor _motor;
        private float _backwardsTimer;

        /// <summary>Настоящая модель загружена из проекта.</summary>
        public bool UsesRealModel => _model != null;

        /// <summary>Аниматор персонажа (может быть null, пока модель не подставлена).</summary>
        public Animator Animator => _animator;

        public string ModelResource
        {
            get { return modelResource; }
            set { modelResource = value; }
        }

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            Build();
        }

        /// <summary>
        /// Самопроверка ориентации: Mixamo-модели приходят и лицом вперёд, и спиной —
        /// угадывать нельзя. Если персонаж стабильно идёт «спиной» по направлению движения,
        /// модель автоматически разворачивается на 180° (один раз, с записью в лог).
        /// </summary>
        private void LateUpdate()
        {
            if (_model == null)
                return;

            if (_motor == null)
                _motor = GetComponent<PlayerMotor>();

            if (_motor == null)
                return;

            Vector3 velocity = _motor.Velocity;
            velocity.y = 0f;

            if (velocity.sqrMagnitude < 0.36f)
            {
                _backwardsTimer = Mathf.Max(0f, _backwardsTimer - Time.deltaTime * 0.6f);
                return;
            }

            Vector3 modelForward = _model.transform.forward;
            modelForward.y = 0f;

            if (modelForward.sqrMagnitude < 0.0001f)
                return;

            float dot = Vector3.Dot(velocity.normalized, modelForward.normalized);

            if (dot < -0.4f)
            {
                _backwardsTimer += Time.deltaTime;

                if (_backwardsTimer > 0.4f)
                {
                    _backwardsTimer = 0f;
                    modelYaw += 180f;
                    _model.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
                    AtagiLog.Info("[Atagi] Модель идёт спиной вперёд — развернул её на 180° (modelYaw = " + modelYaw + ").");
                }
            }
            else
            {
                _backwardsTimer = Mathf.Max(0f, _backwardsTimer - Time.deltaTime * 2f);
            }
        }

        /// <summary>Собрать визуал: модель из Resources либо капсула-заглушка.</summary>
        public void Build()
        {
            GameObject prefab = null;

            if (!string.IsNullOrEmpty(modelResource))
                prefab = Resources.Load<GameObject>(modelResource);

            if (prefab != null)
            {
                AttachModel(prefab);
            }
            else
            {
                EnsurePlaceholder();
                AtagiLog.Warn("[Atagi] Модель «Рыжика» не найдена в Resources/" + modelResource +
                              ". Пока используется капсула-заглушка. " +
                              "Скачайте Humanoid-FBX и выполните меню Atagi → 2 (см. docs/ASSET_IMPORT_PLAYBOOK.md).");
            }
        }

        /// <summary>Подставить готовый префаб модели (из кода или из инспектора).</summary>
        public void AttachModel(GameObject prefab)
        {
            if (prefab == null)
                return;

            if (_model != null)
                Destroy(_model);

            _model = Instantiate(prefab, transform, false);
            _model.name = "Model_" + prefab.name;
            _model.transform.localPosition = modelOffset;
            _model.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
            _model.transform.localScale = Vector3.one;

            // Физика персонажа — CharacterController на корне, коллайдеры мешей гасим.
            var colliders = _model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            _animator = _model.GetComponentInChildren<Animator>();

            if (_animator == null)
                _animator = GetComponent<Animator>();

            if (_animator != null)
            {
                _animator.applyRootMotion = false;

                if (controller != null)
                {
                    _animator.runtimeAnimatorController = controller;
                }
                else
                {
                    var loaded = Resources.Load<RuntimeAnimatorController>(DefaultControllerResource);

                    if (loaded != null)
                        _animator.runtimeAnimatorController = loaded;
                }
            }

            if (_placeholder != null)
            {
                Destroy(_placeholder);
                _placeholder = null;
            }

            AtagiLog.Info("[Atagi] Модель «Рыжика» подставлена: " + prefab.name +
                          (_animator != null && _animator.runtimeAnimatorController != null
                              ? ", Animator: " + _animator.runtimeAnimatorController.name
                              : ", Animator НЕ назначен — анимации не будут играть"));
        }

        /// <summary>Подставить Animator Controller во время выполнения.</summary>
        public void SetController(RuntimeAnimatorController animatorController)
        {
            controller = animatorController;

            if (_animator != null)
                _animator.runtimeAnimatorController = animatorController;
        }

        private void EnsurePlaceholder()
        {
            if (_placeholder != null)
                return;

            _placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _placeholder.name = "Ryzhik_Placeholder";

            var capsuleCollider = _placeholder.GetComponent<Collider>();

            if (capsuleCollider != null)
                Destroy(capsuleCollider);

            _placeholder.transform.SetParent(transform, false);
            _placeholder.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            _placeholder.transform.localRotation = Quaternion.identity;
            _placeholder.transform.localScale = new Vector3(0.62f, 0.9f, 0.62f);

            var meshRenderer = _placeholder.GetComponent<MeshRenderer>();

            if (meshRenderer != null)
                meshRenderer.sharedMaterial = CreatePlaceholderMaterial();
        }

        private Material CreatePlaceholderMaterial()
        {
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Shader shader = pipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader != null ? shader : Shader.Find("Hidden/InternalErrorShader"));
            material.name = "Ryzhik_Placeholder";

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", placeholderColor);
            else if (material.HasProperty("_Color"))
                material.SetColor("_Color", placeholderColor);

            return material;
        }

        private void OnDestroy()
        {
            if (_placeholder != null)
            {
                var meshRenderer = _placeholder.GetComponent<MeshRenderer>();

                if (meshRenderer != null && meshRenderer.sharedMaterial != null)
                    Destroy(meshRenderer.sharedMaterial);
            }
        }
    }
}
