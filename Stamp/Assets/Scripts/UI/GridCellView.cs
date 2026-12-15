using System.Collections;
using StampGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StampGame.UI
{
    public class GridCellView : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image symbolImage;

        private int _currentInk = -1;
        private Coroutine _punchCoroutine;

        public int CurrentInk => _currentInk;

        public void SetInk(int inkIndex, PaletteData palette, Color? emptyColorOverride = null)
        {
            _currentInk = inkIndex;

            if (inkIndex < 0 || palette == null)
            {
                if (emptyColorOverride.HasValue)
                    backgroundImage.color = emptyColorOverride.Value;
                else
                    backgroundImage.color = palette != null
                        ? palette.EmptyCellColor
                        : new Color(0.92f, 0.93f, 0.95f, 1f);

                symbolImage.enabled = false;
                symbolImage.sprite = null;
                return;
            }

            InkStyle style = palette.GetInk(inkIndex);
            backgroundImage.color = style.color;

            Sprite sym = palette.GetSymbolSprite(inkIndex);
            symbolImage.sprite = sym;
            symbolImage.color = palette.SymbolTint;
            symbolImage.enabled = sym != null;
        }

        public void ResetScale()
        {
            if (_punchCoroutine != null)
            {
                StopCoroutine(_punchCoroutine);
                _punchCoroutine = null;
            }
            transform.localScale = Vector3.one;
        }

        public void PlayStampPunch(float delay = 0f)
        {
            if (!gameObject.activeInHierarchy) return;

            if (_punchCoroutine != null)
                StopCoroutine(_punchCoroutine);

            _punchCoroutine = StartCoroutine(PunchRoutine(delay));
        }

        public void PlayEntrancePop(float delay = 0f)
        {
            if (!gameObject.activeInHierarchy) return;

            if (_punchCoroutine != null)
                StopCoroutine(_punchCoroutine);

            _punchCoroutine = StartCoroutine(UIAnimations.PopIn(GetComponent<RectTransform>(), 0.22f, delay, 0.65f, 1.08f));
        }

        private IEnumerator PunchRoutine(float delay)
        {
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            const float pressDuration = 0.06f;
            const float bounceDuration = 0.12f;

            float t = 0f;
            while (t < pressDuration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / pressDuration);
                float scale = Mathf.Lerp(0.76f, 1.16f, u);
                transform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            t = 0f;
            while (t < bounceDuration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / bounceDuration);
                float eased = 1f - Mathf.Pow(1f - u, 2f);
                float scale = Mathf.Lerp(1.16f, 1.0f, eased);
                transform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            transform.localScale = Vector3.one;
            _punchCoroutine = null;
        }
    }
}
