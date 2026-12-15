using System;
using System.Collections;
using System.Collections.Generic;
using StampGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace StampGame.UI
{
    public class GameUI : MonoBehaviour
    {
        [Header("Gameplay Root")]
        [SerializeField] private GameObject gameplayRoot;
        [SerializeField] private CanvasGroup gameplayCanvasGroup;

        [Header("HUD")]
        [SerializeField] private Text levelText;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private Text soundButtonText;
        [SerializeField] private Image soundIconImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;
        [SerializeField] private Button removeAdsButton;

        [Header("Stamp Tray")]
        [SerializeField] private Transform stampTrayContainer;
        [SerializeField] private StampButtonView stampButtonPrefab;

        [Header("Action Buttons")]
        [SerializeField] private Button undoButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button hintButton;

        [Header("Win Overlay & Celebration")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private CanvasGroup winCanvasGroup;
        [SerializeField] private RectTransform winCardTransform;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private RectTransform confettiContainer;
        [SerializeField] private Sprite confettiSprite;

        private readonly List<StampButtonView> _spawnedButtons = new List<StampButtonView>();
        private Coroutine _gameplayFadeCoroutine;
        private Coroutine _winFadeCoroutine;
        private Coroutine _confettiCoroutine;

        public event Action OnHomeRequested;
        public event Action OnUndoRequested;
        public event Action OnRestartRequested;
        public event Action OnHintRequested;
        public event Action OnNextLevelRequested;
        public event Action OnSoundToggleRequested;
        public event Action OnRemoveAdsRequested;

        private void Awake()
        {
            if (homeButton != null)
                homeButton.onClick.AddListener(() => OnHomeRequested?.Invoke());

            if (undoButton != null)
                undoButton.onClick.AddListener(() => OnUndoRequested?.Invoke());

            if (restartButton != null)
                restartButton.onClick.AddListener(() => OnRestartRequested?.Invoke());

            if (hintButton != null)
                hintButton.onClick.AddListener(() => OnHintRequested?.Invoke());

            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(() => OnNextLevelRequested?.Invoke());

            if (soundButton != null)
                soundButton.onClick.AddListener(() => OnSoundToggleRequested?.Invoke());

            if (removeAdsButton != null)
                removeAdsButton.onClick.AddListener(() => OnRemoveAdsRequested?.Invoke());
        }

        public void ShowGameplay(bool show, bool animate = true)
        {
            GameObject target = gameplayRoot != null ? gameplayRoot : gameObject;

            if (_gameplayFadeCoroutine != null)
                StopCoroutine(_gameplayFadeCoroutine);

            if (show)
            {
                target.SetActive(true);
                if (animate && gameplayCanvasGroup != null)
                    _gameplayFadeCoroutine = StartCoroutine(UIAnimations.FadeCanvasGroup(gameplayCanvasGroup, 0f, 1f, 0.25f));
                else if (gameplayCanvasGroup != null)
                {
                    gameplayCanvasGroup.alpha = 1f;
                    gameplayCanvasGroup.blocksRaycasts = true;
                    gameplayCanvasGroup.interactable = true;
                }
            }
            else
            {
                if (animate && gameplayCanvasGroup != null && target.activeSelf)
                {
                    _gameplayFadeCoroutine = StartCoroutine(
                        UIAnimations.FadeCanvasGroup(gameplayCanvasGroup, gameplayCanvasGroup.alpha, 0f, 0.18f, target, false));
                }
                else
                {
                    if (gameplayCanvasGroup != null) gameplayCanvasGroup.alpha = 0f;
                    target.SetActive(false);
                }
            }
        }

        public void SetLevelNumber(int levelNumber)
        {
            if (levelText != null)
                levelText.text = $"LEVEL {levelNumber}";
        }

        public void SetSoundMuted(bool muted)
        {
            if (soundButtonText != null)
                soundButtonText.text = muted ? "OFF" : "SFX";

            if (soundIconImage != null)
            {
                Sprite targetSprite = muted ? soundOffSprite : soundOnSprite;
                if (targetSprite != null)
                    soundIconImage.sprite = targetSprite;
            }
        }

        public void SetAdsRemoved(bool adsRemoved)
        {
            if (removeAdsButton != null)
                removeAdsButton.gameObject.SetActive(!adsRemoved);
        }

        public void SetHintAvailable(bool available)
        {
            if (hintButton != null)
                hintButton.interactable = available;
        }

        public void HighlightHintStamp(int trayIndex)
        {
            for (int i = 0; i < _spawnedButtons.Count; i++)
            {
                _spawnedButtons[i].SetHintHighlighted(i == trayIndex);
            }
        }

        public void ShowWinPanel(bool show, bool animate = true)
        {
            if (winPanel == null) return;

            if (_winFadeCoroutine != null) StopCoroutine(_winFadeCoroutine);
            if (_confettiCoroutine != null) StopCoroutine(_confettiCoroutine);

            if (show)
            {
                if (winPanel.transform.parent != transform)
                    winPanel.transform.SetParent(transform, false);
                winPanel.transform.SetAsLastSibling();
                winPanel.SetActive(true);
                if (animate && winCanvasGroup != null)
                {
                    _winFadeCoroutine = StartCoroutine(UIAnimations.FadeCanvasGroup(winCanvasGroup, 0f, 1f, 0.22f));
                    if (winCardTransform != null)
                        StartCoroutine(UIAnimations.PopIn(winCardTransform, 0.30f, 0f, 0.78f, 1.06f));
                    if (confettiContainer != null && confettiSprite != null)
                        _confettiCoroutine = StartCoroutine(PlayConfettiRoutine());
                }
                else if (winCanvasGroup != null)
                {
                    winCanvasGroup.alpha = 1f;
                    winCanvasGroup.blocksRaycasts = true;
                    winCanvasGroup.interactable = true;
                }
            }
            else
            {
                ClearConfetti();
                winPanel.SetActive(false);
                if (winCanvasGroup != null) winCanvasGroup.alpha = 0f;
            }
        }

        private void ClearConfetti()
        {
            if (confettiContainer == null) return;
            for (int i = confettiContainer.childCount - 1; i >= 0; i--)
                Destroy(confettiContainer.GetChild(i).gameObject);
        }

        private IEnumerator PlayConfettiRoutine()
        {
            ClearConfetti();

            Color[] colors =
            {
                new Color(0.93f, 0.29f, 0.31f, 1f),
                new Color(0.20f, 0.49f, 0.93f, 1f),
                new Color(0.96f, 0.74f, 0.16f, 1f),
                new Color(0.18f, 0.75f, 0.49f, 1f),
                new Color(0.58f, 0.33f, 0.87f, 1f),
                new Color(0.97f, 0.49f, 0.16f, 1f)
            };

            const int count = 26;
            RectTransform[] dots = new RectTransform[count];
            Image[] imgs = new Image[count];
            Vector2[] velocities = new Vector2[count];

            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(confettiContainer, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                float size = UnityEngine.Random.Range(14f, 26f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(-40f, 80f));

                Image img = go.GetComponent<Image>();
                img.sprite = confettiSprite;
                img.color = colors[i % colors.Length];
                img.raycastTarget = false;

                float angle = UnityEngine.Random.Range(25f, 155f) * Mathf.Deg2Rad;
                float speed = UnityEngine.Random.Range(420f, 920f);
                velocities[i] = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
                dots[i] = rt;
                imgs[i] = img;
            }

            const float duration = 1.45f;
            float t = 0f;
            while (t < duration)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float fade = Mathf.Clamp01(1f - Mathf.Max(0f, (t - 0.85f) / 0.6f));

                for (int i = 0; i < count; i++)
                {
                    if (dots[i] == null) continue;
                    velocities[i].y -= 1350f * dt;
                    dots[i].anchoredPosition += velocities[i] * dt;
                    Color c = imgs[i].color;
                    c.a = fade;
                    imgs[i].color = c;
                }
                yield return null;
            }

            ClearConfetti();
            _confettiCoroutine = null;
        }

        public void BuildStampTray(StampData[] stamps, PaletteData palette, Action<int> onStampClicked)
        {
            for (int i = _spawnedButtons.Count - 1; i >= 0; i--)
            {
                if (_spawnedButtons[i] != null)
                    Destroy(_spawnedButtons[i].gameObject);
            }
            _spawnedButtons.Clear();

            if (stamps == null || stampTrayContainer == null || stampButtonPrefab == null)
                return;

            for (int i = 0; i < stamps.Length; i++)
            {
                StampButtonView btn = Instantiate(stampButtonPrefab, stampTrayContainer);
                btn.name = $"StampButton_{i}";
                btn.Bind(i, stamps[i], palette, onStampClicked, i * 0.045f);
                _spawnedButtons.Add(btn);
            }
        }

        public void UpdateStampStates(bool[] usedStamps, bool canUndo, bool canRestart)
        {
            for (int i = 0; i < _spawnedButtons.Count; i++)
            {
                bool used = usedStamps != null && i < usedStamps.Length && usedStamps[i];
                _spawnedButtons[i].SetUsed(used);
            }

            if (undoButton != null)
                undoButton.interactable = canUndo;

            if (restartButton != null)
                restartButton.interactable = canRestart;
        }
    }
}
