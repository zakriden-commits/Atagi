using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Atagi.Game.UI
{
    /// <summary>
    /// Полноэкранное затемнение (чёрный слой) с плавными переходами.
    /// Используется между экранами: выбор персонажа → заставка → игра.
    /// </summary>
    public sealed class ScreenFader : MonoBehaviour
    {
        private Canvas _canvas;
        private Image _image;
        private Coroutine _routine;

        public static ScreenFader Create(string name = "ScreenFader")
        {
            var existing = FindAnyObjectByType<ScreenFader>();

            if (existing != null)
                return existing;

            var go = new GameObject(name);
            var fader = go.AddComponent<ScreenFader>();
            fader.Build();
            return fader;
        }

        private void Build()
        {
            _canvas = UiKit.CreateCanvas("FadeCanvas", 900);
            _canvas.transform.SetParent(transform, false);

            _image = UiKit.CreateImage("Black", _canvas.transform, UiKit.WhiteSprite, Color.black);
            UiKit.Stretch(_image.rectTransform);
            _image.raycastTarget = false;
        }

        /// <summary>Мгновенно поставить прозрачность (0 — прозрачно, 1 — чёрный экран).</summary>
        public void SetAlpha(float alpha)
        {
            if (_image == null)
                Build();

            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            SetAlphaInternal(alpha);
        }

        /// <summary>Убрать чёрный экран (появление картинки).</summary>
        public void FadeIn(float duration = 0.5f, Action onDone = null)
        {
            StartFade(0f, duration, onDone);
        }

        /// <summary>Закрыть экран чёрным (потухание).</summary>
        public void FadeOut(float duration = 0.5f, Action onDone = null)
        {
            StartFade(1f, duration, onDone);
        }

        private void StartFade(float target, float duration, Action onDone)
        {
            if (_image == null)
                Build();

            if (_routine != null)
                StopCoroutine(_routine);

            _routine = StartCoroutine(FadeRoutine(target, Mathf.Max(0.01f, duration), onDone));
        }

        private IEnumerator FadeRoutine(float target, float duration, Action onDone)
        {
            float start = _image.color.a;
            float time = 0f;

            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                SetAlphaInternal(Mathf.Lerp(start, target, Mathf.Clamp01(time / duration)));
                yield return null;
            }

            SetAlphaInternal(target);
            _routine = null;

            if (onDone != null)
                onDone();
        }

        private void SetAlphaInternal(float alpha)
        {
            Color color = _image.color;
            color.a = Mathf.Clamp01(alpha);
            _image.color = color;

            bool blocks = color.a > 0.02f;
            _image.raycastTarget = blocks;

            if (_canvas != null && !_canvas.gameObject.activeSelf)
                _canvas.gameObject.SetActive(true);
        }
    }
}
