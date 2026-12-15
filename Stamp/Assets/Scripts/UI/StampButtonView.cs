using System;
using System.Collections;
using StampGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StampGame.UI
{
    public class StampButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private GridView previewGrid;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject hintBadge;

        private int _trayIndex;
        private Action<int> _onClicked;
        private Coroutine _animCoroutine;
        private Coroutine _hintPulseCoroutine;

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(int trayIndex, StampData stamp, PaletteData palette, Action<int> onClicked, float entranceDelay = 0f)
        {
            _trayIndex = trayIndex;
            _onClicked = onClicked;

            if (previewGrid != null)
                previewGrid.RenderStampPreview(stamp, palette);

            SetUsed(false);
            SetHintHighlighted(false);

            if (gameObject.activeInHierarchy)
            {
                if (_animCoroutine != null) StopCoroutine(_animCoroutine);
                _animCoroutine = StartCoroutine(UIAnimations.PopIn(GetComponent<RectTransform>(), 0.24f, entranceDelay, 0.55f, 1.08f));
            }
        }

        public void SetUsed(bool used)
        {
            if (button != null)
                button.interactable = !used;

            if (canvasGroup != null)
                canvasGroup.alpha = used ? 0.26f : 1f;

            if (used)
            {
                transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                SetHintHighlighted(false);
            }
            else if (_animCoroutine == null)
            {
                transform.localScale = Vector3.one;
            }
        }

        public void SetHintHighlighted(bool highlighted)
        {
            if (hintBadge == null) return;

            hintBadge.SetActive(highlighted);

            if (_hintPulseCoroutine != null)
            {
                StopCoroutine(_hintPulseCoroutine);
                _hintPulseCoroutine = null;
            }

            if (highlighted && gameObject.activeInHierarchy)
            {
                RectTransform badgeRect = hintBadge.GetComponent<RectTransform>();
                _hintPulseCoroutine = StartCoroutine(UIAnimations.PulseLoop(badgeRect, 0.96f, 1.1f, 4.5f));
            }
            else
            {
                hintBadge.transform.localScale = Vector3.one;
            }
        }

        private void HandleClick()
        {
            if (gameObject.activeInHierarchy)
            {
                if (_animCoroutine != null) StopCoroutine(_animCoroutine);
                _animCoroutine = StartCoroutine(TapPopRoutine());
            }

            _onClicked?.Invoke(_trayIndex);
        }

        private IEnumerator TapPopRoutine()
        {
            const float dur = 0.1f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float scale = 1f - 0.1f * Mathf.Sin(u * Mathf.PI);
                transform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            _animCoroutine = null;
        }
    }
}
