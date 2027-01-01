using UnityEngine;

namespace Atagi.Game.Character
{
    /// <summary>
    /// Личность персонажа: ник («Имя_Фамилия») и скин («Рыжик»), плюс 3D-нейм-плейт над головой.
    ///
    /// Нейм-плейт сделан на 3D-мешах (одна-две draw-полосы на игрока, без Canvas на каждого),
    /// всегда развёрнут к камере и автоматически выключается на дистанции — это дешевле и
    /// читаемее world-space Canvas на большом онлайне.
    ///
    /// Если в проекте есть TMP Essentials, можно включить TMP-вариант:
    /// меню <b>Atagi → 4. Включить TMP-нейм-плейты</b> (добавляет символ ATAGI_TMP).
    /// </summary>
    public sealed class PlayerIdentity : MonoBehaviour
    {
        [SerializeField] private string nickname = "Дени_Закри";
        [SerializeField] private string skinTitle = "Рыжик";
        [SerializeField] private Vector3 nameplateOffset = new Vector3(0f, 1.95f, 0f);
        [SerializeField] private float characterSize = 0.019f;
        [SerializeField] private float visibleDistance = 35f;

        private TextMesh _nicknameMesh;
        private TextMesh _nicknameShadow;
        private TextMesh _skinMesh;
        private Transform _plate;
        private Camera _camera;

#if ATAGI_TMP
        private TMPro.TextMeshPro _tmpNickname;
        private TMPro.TextMeshPro _tmpSkin;
#endif

        public string Nickname { get { return nickname; } }
        public string SkinTitle { get { return skinTitle; } }

        private void Awake()
        {
            BuildNameplate();
        }

        public void SetNickname(string value)
        {
            if (!string.IsNullOrEmpty(value))
                nickname = value;

            ApplyText();
        }

        public void SetSkin(string newSkinId, string humanReadableTitle)
        {
            if (!string.IsNullOrEmpty(humanReadableTitle))
                skinTitle = humanReadableTitle;

            ApplyText();
        }

        private void ApplyText()
        {
            if (_nicknameMesh != null)
                _nicknameMesh.text = nickname;

            if (_nicknameShadow != null)
                _nicknameShadow.text = nickname;

            if (_skinMesh != null)
                _skinMesh.text = skinTitle;

#if ATAGI_TMP
            if (_tmpNickname != null)
                _tmpNickname.text = nickname;

            if (_tmpSkin != null)
                _tmpSkin.text = skinTitle;
#endif
        }

        private void BuildNameplate()
        {
            var plateGo = new GameObject("Nameplate");
            plateGo.transform.SetParent(transform, false);
            plateGo.transform.localPosition = nameplateOffset;
            _plate = plateGo.transform;

#if ATAGI_TMP
            if (TMPro.TMP_Settings.defaultFontAsset != null)
            {
                BuildTmpPlate(plateGo.transform);
                return;
            }
#endif

            BuildMeshPlate(plateGo.transform);
        }

        // --- Вариант без TMP: TextMesh (работает всегда) ----------------------
        private void BuildMeshPlate(Transform parent)
        {
            _nicknameShadow = CreateTextMesh("NickShadow", parent, new Vector3(0.012f, -0.012f, 0.012f),
                new Color(0f, 0f, 0f, 0.85f), characterSize);

            _nicknameMesh = CreateTextMesh("Nick", parent, new Vector3(0f, 0f, 0f),
                new Color(0.98f, 0.99f, 1f, 1f), characterSize);

            _skinMesh = CreateTextMesh("Skin", parent, new Vector3(0f, -characterSize * 5.2f, 0f),
                new Color(0.95f, 0.84f, 0.56f, 0.95f), characterSize * 0.68f);

            ApplyText();
        }

        private TextMesh CreateTextMesh(string name, Transform parent, Vector3 localPosition, Color color, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var mesh = go.AddComponent<TextMesh>();
            mesh.font = UI.UiKit.DefaultFont;
            mesh.fontSize = 48;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            mesh.richText = false;
            mesh.text = string.Empty;

            var renderer = go.GetComponent<MeshRenderer>();

            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = mesh.font != null ? mesh.font.material : renderer.sharedMaterial;
            }

            return mesh;
        }

#if ATAGI_TMP
        // --- Вариант TMP: один SDF-меш на текст, чёткий на любой дистанции ---
        private void BuildTmpPlate(Transform parent)
        {
            _tmpNickname = CreateTmpText("Nick", parent, new Vector3(0f, 0f, 0f), 3.2f,
                new Color(0.98f, 0.99f, 1f, 1f));

            _tmpSkin = CreateTmpText("Skin", parent, new Vector3(0f, -0.19f, 0f), 2.1f,
                new Color(0.95f, 0.84f, 0.56f, 0.95f));

            ApplyText();
        }

        private TMPro.TextMeshPro CreateTmpText(string name, Transform parent, Vector3 localPosition, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;

            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.font = TMPro.TMP_Settings.defaultFontAsset;
            tmp.fontSize = size;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            tmp.text = string.Empty;

            var renderer = go.GetComponent<MeshRenderer>();

            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return tmp;
        }
#endif

        private void LateUpdate()
        {
            if (_plate == null)
                return;

            if (_camera == null)
                _camera = Camera.main;

            if (_camera == null)
                return;

            // Билборд: нейм-плейт повторяет поворот камеры — текст всегда читается.
            _plate.rotation = _camera.transform.rotation;

            bool visible = Vector3.Distance(_camera.transform.position, _plate.position) <= visibleDistance;

            if (!visible && _plate.gameObject.activeSelf)
                _plate.gameObject.SetActive(false);
            else if (visible && !_plate.gameObject.activeSelf)
                _plate.gameObject.SetActive(true);
        }
    }
}
