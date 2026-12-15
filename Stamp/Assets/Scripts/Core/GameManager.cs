using System;
using System.Collections;
using System.Collections.Generic;
using StampGame.Audio;
using StampGame.Monetization;
using StampGame.UI;
using UnityEngine;

namespace StampGame.Core
{
    public class GameManager : MonoBehaviour
    {
        private struct MoveSnapshot
        {
            public int trayIndex;
            public int[] previousGrid;
        }

        [Header("Data")]
        [SerializeField] private PaletteData palette;

        [Header("Views, Audio & Monetization")]
        [SerializeField] private HomeScreenView homeScreen;
        [SerializeField] private GridView targetGridView;
        [SerializeField] private GridView playerGridView;
        [SerializeField] private GameUI gameUI;
        [SerializeField] private SoundManager soundManager;
        [SerializeField] private AdsManager adsManager;
        [SerializeField] private IAPManager iapManager;
        [SerializeField] private AnalyticsManager analyticsManager;

        private int _currentLevelNumber = 1;
        private LevelData _currentLevel;
        private int[] _playerGrid;
        private bool[] _usedStamps;
        private readonly Stack<MoveSnapshot> _undoStack = new Stack<MoveSnapshot>();
        private bool _levelCompleted;
        private bool _hintUsedThisLevel;
        private Coroutine _winSequenceCoroutine;

        private void OnEnable()
        {
            if (homeScreen != null)
            {
                homeScreen.OnPlayClicked += StartGameFromHome;
                homeScreen.OnSoundToggleClicked += ToggleSound;
                homeScreen.OnRemoveAdsClicked += RequestRemoveAds;
            }

            if (gameUI != null)
            {
                gameUI.OnHomeRequested += ReturnToHome;
                gameUI.OnUndoRequested += Undo;
                gameUI.OnRestartRequested += RestartLevel;
                gameUI.OnHintRequested += RequestHint;
                gameUI.OnNextLevelRequested += NextLevel;
                gameUI.OnSoundToggleRequested += ToggleSound;
                gameUI.OnRemoveAdsRequested += RequestRemoveAds;
            }

            if (iapManager != null)
                iapManager.OnAdsRemovedChanged += HandleAdsRemovedChanged;
        }

        private void OnDisable()
        {
            if (homeScreen != null)
            {
                homeScreen.OnPlayClicked -= StartGameFromHome;
                homeScreen.OnSoundToggleClicked -= ToggleSound;
                homeScreen.OnRemoveAdsClicked -= RequestRemoveAds;
            }

            if (gameUI != null)
            {
                gameUI.OnHomeRequested -= ReturnToHome;
                gameUI.OnUndoRequested -= Undo;
                gameUI.OnRestartRequested -= RestartLevel;
                gameUI.OnHintRequested -= RequestHint;
                gameUI.OnNextLevelRequested -= NextLevel;
                gameUI.OnSoundToggleRequested -= ToggleSound;
                gameUI.OnRemoveAdsRequested -= RequestRemoveAds;
            }

            if (iapManager != null)
                iapManager.OnAdsRemovedChanged -= HandleAdsRemovedChanged;
        }

        private void Start()
        {
            if (analyticsManager == null)
                analyticsManager = FindAnyObjectByType<AnalyticsManager>();

            if (palette == null || targetGridView == null || playerGridView == null || gameUI == null)
            {
                Debug.LogError("[Stamp] GameManager is missing scene references.");
                return;
            }

            bool muted = SaveManager.IsSoundMuted();
            if (soundManager != null) soundManager.SetMuted(muted);
            StampHaptics.SyncFromSave();
            gameUI.SetSoundMuted(muted);
            gameUI.SetAdsRemoved(SaveManager.AreAdsRemoved());

            _currentLevelNumber = SaveManager.GetCurrentLevel();

            if (homeScreen != null)
            {
                gameUI.ShowGameplay(false, false);
                homeScreen.Show(_currentLevelNumber, muted, SaveManager.AreAdsRemoved(), palette, true);
            }
            else
            {
                gameUI.ShowGameplay(true, false);
                LoadLevel(_currentLevelNumber);
            }
        }

        public void StartGameFromHome()
        {
            StampHaptics.PlaySelection();
            _currentLevelNumber = SaveManager.GetCurrentLevel();
            if (homeScreen != null) homeScreen.Hide(true);
            gameUI.ShowGameplay(true, true);
            LoadLevel(_currentLevelNumber);
        }

        public void ReturnToHome()
        {
            StampHaptics.PlaySelection();
            if (_winSequenceCoroutine != null)
            {
                StopCoroutine(_winSequenceCoroutine);
                _winSequenceCoroutine = null;
            }

            gameUI.ShowWinPanel(false, false);
            gameUI.ShowGameplay(false, true);

            if (homeScreen != null)
            {
                homeScreen.Show(
                    SaveManager.GetCurrentLevel(),
                    SaveManager.IsSoundMuted(),
                    SaveManager.AreAdsRemoved(),
                    palette,
                    true);
            }
        }

        public void LoadLevel(int levelNumber)
        {
            if (_winSequenceCoroutine != null)
            {
                StopCoroutine(_winSequenceCoroutine);
                _winSequenceCoroutine = null;
            }

            _currentLevelNumber = Mathf.Max(1, levelNumber);
            SaveManager.SetCurrentLevel(_currentLevelNumber);

            _currentLevel = LevelGenerator.Generate(_currentLevelNumber, palette.InkCount);
            _hintUsedThisLevel = false;

            gameUI.SetLevelNumber(_currentLevelNumber);
            gameUI.ShowWinPanel(false, false);

            targetGridView.RenderGrid(_currentLevel.targetGrid, palette, true);
            gameUI.BuildStampTray(_currentLevel.trayStamps, palette, ApplyStamp);
            ResetPlayerState();
            if (analyticsManager != null) analyticsManager.TrackLevelStart(_currentLevelNumber);
        }

        private void ResetPlayerState()
        {
            _playerGrid = new int[StampData.CellCount];
            Array.Fill(_playerGrid, -1);

            _usedStamps = new bool[_currentLevel.trayStamps.Length];
            _undoStack.Clear();
            _levelCompleted = false;

            playerGridView.ClearGrid(palette);
            RefreshUI();
        }

        public void ApplyStamp(int trayIndex)
        {
            if (_levelCompleted || _currentLevel == null) return;
            if (trayIndex < 0 || trayIndex >= _currentLevel.trayStamps.Length) return;
            if (_usedStamps[trayIndex]) return;

            int[] previous = new int[StampData.CellCount];
            Array.Copy(_playerGrid, previous, StampData.CellCount);

            _undoStack.Push(new MoveSnapshot
            {
                trayIndex = trayIndex,
                previousGrid = previous
            });

            _usedStamps[trayIndex] = true;
            StampData stamp = _currentLevel.trayStamps[trayIndex];
            stamp.ApplyTo(_playerGrid);

            playerGridView.RenderGridWithStampEffect(_playerGrid, stamp, palette);
            if (soundManager != null) soundManager.PlayStamp();
            StampHaptics.PlayStamp();

            RefreshUI();

            if (CheckWin())
            {
                _levelCompleted = true;
                SaveManager.SetCurrentLevel(_currentLevelNumber + 1);
                if (analyticsManager != null) analyticsManager.TrackLevelComplete(_currentLevelNumber, _undoStack.Count);
                RefreshUI();
                _winSequenceCoroutine = StartCoroutine(WinCelebrationSequence());
            }
        }

        private IEnumerator WinCelebrationSequence()
        {
            if (soundManager != null) soundManager.PlayWin();
            StampHaptics.PlayWin();
            playerGridView.PlayWinCelebration();
            yield return new WaitForSecondsRealtime(0.42f);
            gameUI.ShowWinPanel(true, true);
            _winSequenceCoroutine = null;
        }

        public void Undo()
        {
            if (_levelCompleted || _undoStack.Count == 0) return;

            MoveSnapshot last = _undoStack.Pop();
            Array.Copy(last.previousGrid, _playerGrid, StampData.CellCount);
            _usedStamps[last.trayIndex] = false;

            playerGridView.RenderGrid(_playerGrid, palette);
            if (soundManager != null) soundManager.PlayUndo();
            StampHaptics.PlayUndo();
            if (analyticsManager != null) analyticsManager.TrackUndoUsed(_currentLevelNumber);
            RefreshUI();
        }

        public void RestartLevel()
        {
            if (_levelCompleted) return;
            if (_undoStack.Count > 0)
            {
                if (soundManager != null) soundManager.PlayUndo();
                StampHaptics.PlayUndo();
                if (analyticsManager != null) analyticsManager.TrackRestartUsed(_currentLevelNumber);
            }
            ResetPlayerState();
        }

        public void RequestHint()
        {
            if (_levelCompleted || _hintUsedThisLevel || _currentLevel == null) return;
            StampHaptics.PlaySelection();

            if (adsManager != null)
                adsManager.ShowRewardedHint(RevealLastStampHint);
            else
                RevealLastStampHint();
        }

        private void RevealLastStampHint()
        {
            if (_currentLevel == null || _levelCompleted) return;
            _hintUsedThisLevel = true;
            gameUI.HighlightHintStamp(_currentLevel.LastStampTrayIndex);
            StampHaptics.PlaySelection();
            if (analyticsManager != null) analyticsManager.TrackHintUsed(_currentLevelNumber);
            RefreshUI();
        }

        public void NextLevel()
        {
            StampHaptics.PlaySelection();
            int nextLevel = _currentLevelNumber + 1;

            if (adsManager != null && adsManager.ShouldShowInterstitialForCompletedLevel(_currentLevelNumber))
            {
                adsManager.ShowInterstitial(() => LoadLevel(nextLevel));
            }
            else
            {
                LoadLevel(nextLevel);
            }
        }

        public void ToggleSound()
        {
            StampHaptics.PlaySelection();
            bool newMuted = !SaveManager.IsSoundMuted();
            SaveManager.SetSoundMuted(newMuted);
            if (soundManager != null) soundManager.SetMuted(newMuted);
            gameUI.SetSoundMuted(newMuted);
            if (homeScreen != null)
                homeScreen.UpdateAudioAndAds(newMuted, SaveManager.AreAdsRemoved());
        }

        public void RequestRemoveAds()
        {
            if (iapManager != null)
                iapManager.PurchaseRemoveAds();
        }

        private void HandleAdsRemovedChanged(bool adsRemoved)
        {
            gameUI.SetAdsRemoved(adsRemoved);
            if (homeScreen != null)
                homeScreen.UpdateAudioAndAds(SaveManager.IsSoundMuted(), adsRemoved);
        }

        [ContextMenu("Reset Saved Progress (Keep IAP)")]
        private void ResetSavedProgressContext()
        {
            SaveManager.ResetProgress();
            Debug.Log("[Stamp] Saved progress reset to Level 1.");
        }

        [ContextMenu("Reset Remove Ads State (Testing)")]
        private void ResetRemoveAdsContext()
        {
            SaveManager.SetAdsRemoved(false);
            HandleAdsRemovedChanged(false);
            Debug.Log("[Stamp] Remove Ads state reset for testing.");
        }

        private void RefreshUI()
        {
            bool active = !_levelCompleted;
            gameUI.UpdateStampStates(_usedStamps, active && _undoStack.Count > 0, active && _undoStack.Count > 0);
            gameUI.SetHintAvailable(active && !_hintUsedThisLevel);
        }

        private bool CheckWin()
        {
            for (int i = 0; i < StampData.CellCount; i++)
            {
                if (_playerGrid[i] != _currentLevel.targetGrid[i])
                    return false;
            }
            return true;
        }
    }
}
