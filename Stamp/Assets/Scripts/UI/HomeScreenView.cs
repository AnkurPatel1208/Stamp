using System;
using System.Collections;
using StampGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StampGame.UI
{
    public class HomeScreenView : MonoBehaviour
    {
        [Header("Container")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform mainCard;
        [SerializeField] private RectTransform[] floatingDecor;

        [Header("Animated Emblem")]
        [SerializeField] private GridCellView[] emblemCells;

        [Header("Labels & Buttons")]
        [SerializeField] private Text levelBadgeText;
        [SerializeField] private Button playButton;
        [SerializeField] private Text playButtonText;
        [SerializeField] private Button soundButton;
        [SerializeField] private Text soundButtonText;
        [SerializeField] private Image soundIconImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;
        [SerializeField] private Button removeAdsButton;

        private Coroutine _transitionCoroutine;
        private Coroutine _pulseCoroutine;
        private Coroutine _emblemCoroutine;
        private Coroutine _decorCoroutine;
        private Vector2[] _decorBasePositions;

        public event Action OnPlayClicked;
        public event Action OnSoundToggleClicked;
        public event Action OnRemoveAdsClicked;

        private void Awake()
        {
            if (playButton != null)
                playButton.onClick.AddListener(() => OnPlayClicked?.Invoke());

            if (soundButton != null)
                soundButton.onClick.AddListener(() => OnSoundToggleClicked?.Invoke());

            if (removeAdsButton != null)
                removeAdsButton.onClick.AddListener(() => OnRemoveAdsClicked?.Invoke());

            if (floatingDecor != null && floatingDecor.Length > 0)
            {
                _decorBasePositions = new Vector2[floatingDecor.Length];
                for (int i = 0; i < floatingDecor.Length; i++)
                {
                    if (floatingDecor[i] != null)
                        _decorBasePositions[i] = floatingDecor[i].anchoredPosition;
                }
            }
        }

        public void Show(int currentLevel, bool isMuted, bool adsRemoved, PaletteData palette, bool animate = true)
        {
            gameObject.SetActive(true);

            if (levelBadgeText != null)
                levelBadgeText.text = $"LEVEL {currentLevel}";

            if (playButtonText != null)
                playButtonText.text = currentLevel > 1 ? "CONTINUE" : "PLAY";

            UpdateAudioAndAds(isMuted, adsRemoved);
            RenderEmblem(palette);

            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
            if (_emblemCoroutine != null) StopCoroutine(_emblemCoroutine);
            if (_decorCoroutine != null) StopCoroutine(_decorCoroutine);

            if (animate)
            {
                _transitionCoroutine = StartCoroutine(UIAnimations.FadeCanvasGroup(canvasGroup, 0f, 1f, 0.28f));
                if (mainCard != null) StartCoroutine(UIAnimations.PopIn(mainCard, 0.34f, 0f, 0.90f, 1.03f));
                _emblemCoroutine = StartCoroutine(AnimateEmblemRoutine());
            }
            else if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (playButton != null)
                _pulseCoroutine = StartCoroutine(UIAnimations.PulseLoop(playButton.GetComponent<RectTransform>(), 1f, 1.038f, 2.7f));

            if (floatingDecor != null && floatingDecor.Length > 0)
                _decorCoroutine = StartCoroutine(AnimateDecorRoutine());
        }

        public void Hide(bool animate = true)
        {
            if (_pulseCoroutine != null) { StopCoroutine(_pulseCoroutine); _pulseCoroutine = null; }
            if (_emblemCoroutine != null) { StopCoroutine(_emblemCoroutine); _emblemCoroutine = null; }
            if (_decorCoroutine != null) { StopCoroutine(_decorCoroutine); _decorCoroutine = null; }
            if (playButton != null) playButton.transform.localScale = Vector3.one;

            if (!gameObject.activeSelf) return;

            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);

            if (animate)
            {
                _transitionCoroutine = StartCoroutine(
                    UIAnimations.FadeCanvasGroup(canvasGroup, canvasGroup != null ? canvasGroup.alpha : 1f, 0f, 0.2f, gameObject, false));
            }
            else
            {
                if (canvasGroup != null) canvasGroup.alpha = 0f;
                gameObject.SetActive(false);
            }
        }

        public void UpdateAudioAndAds(bool isMuted, bool adsRemoved)
        {
            if (soundButtonText != null)
                soundButtonText.text = isMuted ? "OFF" : "SOUND";

            if (soundIconImage != null)
            {
                Sprite targetSprite = isMuted ? soundOffSprite : soundOnSprite;
                if (targetSprite != null)
                    soundIconImage.sprite = targetSprite;
            }

            if (removeAdsButton != null)
                removeAdsButton.gameObject.SetActive(!adsRemoved);
        }

        private void RenderEmblem(PaletteData palette)
        {
            if (emblemCells == null || palette == null) return;

            int[] inks = { 0, 1, 2, 3 };
            for (int i = 0; i < emblemCells.Length; i++)
            {
                if (emblemCells[i] != null)
                {
                    emblemCells[i].ResetScale();
                    emblemCells[i].SetInk(inks[i % inks.Length], palette);
                }
            }
        }

        private IEnumerator AnimateEmblemRoutine()
        {
            if (emblemCells == null) yield break;

            for (int i = 0; i < emblemCells.Length; i++)
            {
                if (emblemCells[i] != null)
                    emblemCells[i].PlayStampPunch(i * 0.08f);
            }

            yield return null;
        }

        private IEnumerator AnimateDecorRoutine()
        {
            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < floatingDecor.Length; i++)
                {
                    RectTransform rt = floatingDecor[i];
                    if (rt == null || _decorBasePositions == null || i >= _decorBasePositions.Length) continue;
                    float yOff = Mathf.Sin(t * 1.1f + i * 1.7f) * 18f;
                    float xOff = Mathf.Cos(t * 0.7f + i * 1.3f) * 10f;
                    rt.anchoredPosition = _decorBasePositions[i] + new Vector2(xOff, yOff);
                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + i) * 8f);
                }
                yield return null;
            }
        }
    }
}
