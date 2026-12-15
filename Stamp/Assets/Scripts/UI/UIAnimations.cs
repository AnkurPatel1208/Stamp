using System;
using System.Collections;
using UnityEngine;

namespace StampGame.UI
{
    public static class UIAnimations
    {
        public static IEnumerator FadeCanvasGroup(
            CanvasGroup group,
            float from,
            float to,
            float duration,
            GameObject targetToToggle = null,
            bool activeAtEnd = true,
            Action onComplete = null)
        {
            if (group == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            if (to > 0f && targetToToggle != null && !targetToToggle.activeSelf)
                targetToToggle.SetActive(true);

            group.alpha = from;
            group.blocksRaycasts = to > 0.5f;
            group.interactable = to > 0.5f;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.001f, duration));
                float eased = u * u * (3f - 2f * u);
                group.alpha = Mathf.Lerp(from, to, eased);
                yield return null;
            }

            group.alpha = to;
            if (targetToToggle != null && !activeAtEnd)
                targetToToggle.SetActive(false);

            onComplete?.Invoke();
        }

        public static IEnumerator PopIn(RectTransform target, float duration, float delay = 0f, float startScale = 0.72f, float overshoot = 1.07f)
        {
            if (target == null) yield break;

            target.localScale = Vector3.one * startScale;

            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            float phase1 = duration * 0.6f;
            float phase2 = duration * 0.4f;

            float t = 0f;
            while (t < phase1)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.001f, phase1));
                float eased = 1f - Mathf.Pow(1f - u, 2f);
                float s = Mathf.Lerp(startScale, overshoot, eased);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            t = 0f;
            while (t < phase2)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.001f, phase2));
                float s = Mathf.Lerp(overshoot, 1f, u);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        public static IEnumerator PulseLoop(RectTransform target, float minScale = 1f, float maxScale = 1.045f, float speed = 2.6f)
        {
            if (target == null) yield break;

            float phase = 0f;
            while (true)
            {
                phase += Time.unscaledDeltaTime * speed;
                float wave = (Mathf.Sin(phase) + 1f) * 0.5f;
                float s = Mathf.Lerp(minScale, maxScale, wave);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }
    }
}
