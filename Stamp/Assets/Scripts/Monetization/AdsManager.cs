using System;
using System.Collections;
using GameAnalyticsSDK;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using StampGame.Audio;
using StampGame.Core;
using UnityEngine;

namespace StampGame.Monetization
{
    public class AdsManager : MonoBehaviour
    {
        private const string TestAndroidInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        private const string TestIosInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        private const string TestAndroidRewardedId = "ca-app-pub-3940256099942544/5224354917";
        private const string TestIosRewardedId = "ca-app-pub-3940256099942544/1712485313";
        private const string InterstitialPlacement = "level_complete";
        private const string RewardedHintPlacement = "hint_reward";

        [Header("AdMob Ad Unit IDs")]
        [SerializeField] private string androidInterstitialId = "Interstitial_Android";
        [SerializeField] private string iosInterstitialId = "Interstitial_iOS";
        [SerializeField] private string androidRewardedId = "Rewarded_Android";
        [SerializeField] private string iosRewardedId = "Rewarded_iOS";

        [Header("Settings")]
        [SerializeField] private int interstitialEveryNLevels = 4;
        [SerializeField] private bool useGoogleTestAdUnitIds = false;
        [SerializeField] private bool simulateAdsInEditor = true;
        [SerializeField] private float simulatedAdDuration = 0.35f;

        [Header("Analytics & Audio")]
        [SerializeField] private AnalyticsManager analyticsManager;
        [SerializeField] private SoundManager soundManager;

        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardedAd;
        private bool _isInitialized;
        private bool _isLoadingInterstitial;
        private bool _isLoadingRewarded;
        private bool _isShowingAd;

        private Action _pendingInterstitialClosed;
        private Action _pendingRewardEarned;

        private void Start()
        {
            if (analyticsManager == null)
                analyticsManager = FindAnyObjectByType<AnalyticsManager>();
            if (soundManager == null)
                soundManager = FindAnyObjectByType<SoundManager>();

#if UNITY_EDITOR
            if (simulateAdsInEditor)
                return;
#endif
            InitializeMobileAds();
        }

        private void OnDestroy()
        {
            DestroyInterstitial();
            DestroyRewarded();
        }

        private void InitializeMobileAds()
        {
            MobileAdsEventExecutor.Initialize();
            MobileAds.SetiOSAppPauseOnBackground(true);

            MobileAds.Initialize(_ =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _isInitialized = true;
                    if (!SaveManager.AreAdsRemoved())
                        LoadInterstitial();
                    LoadRewarded();
                });
            });
        }

        public bool ShouldShowInterstitialForCompletedLevel(int completedLevel)
        {
            if (SaveManager.AreAdsRemoved())
                return false;

            return completedLevel > 0 && (completedLevel % interstitialEveryNLevels == 0);
        }

        public bool IsRewardedAdReady()
        {
#if UNITY_EDITOR
            if (simulateAdsInEditor)
                return true;
#endif
            return _rewardedAd != null && _rewardedAd.CanShowAd();
        }

        public void LoadInterstitial()
        {
            if (!_isInitialized || _isLoadingInterstitial || SaveManager.AreAdsRemoved())
                return;

            string unitId = GetInterstitialUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || !unitId.StartsWith("ca-app-pub-"))
            {
                Debug.LogWarning($"[AdsManager] Invalid AdMob Interstitial Ad Unit ID '{unitId}'. Set your AdMob ID or enable 'useGoogleTestAdUnitIds'.");
                return;
            }

            DestroyInterstitial();
            _isLoadingInterstitial = true;

            InterstitialAd.Load(unitId, new AdRequest(), (ad, error) =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _isLoadingInterstitial = false;

                    if (error != null || ad == null)
                    {
                        Debug.LogWarning($"[AdsManager] Interstitial failed to load: {error?.GetMessage()}");
                        return;
                    }

                    _interstitialAd = ad;
                    _interstitialAd.OnAdFullScreenContentClosed += HandleInterstitialClosed;
                    _interstitialAd.OnAdFullScreenContentFailed += HandleInterstitialFailed;
#if gameanalytics_admob_enabled && !UNITY_EDITOR
                    GameAnalyticsILRD.SubscribeAdMobImpressions(unitId, _interstitialAd);
#endif
                    if (analyticsManager != null)
                        analyticsManager.TrackAdEvent(GAAdAction.Loaded, GAAdType.Interstitial, InterstitialPlacement);
                });
            });
        }

        public void LoadRewarded()
        {
            if (!_isInitialized || _isLoadingRewarded)
                return;

            string unitId = GetRewardedUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || !unitId.StartsWith("ca-app-pub-"))
            {
                Debug.LogWarning($"[AdsManager] Invalid AdMob Rewarded Ad Unit ID '{unitId}'. Set your AdMob ID or enable 'useGoogleTestAdUnitIds'.");
                return;
            }

            DestroyRewarded();
            _isLoadingRewarded = true;

            RewardedAd.Load(unitId, new AdRequest(), (ad, error) =>
            {
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    _isLoadingRewarded = false;

                    if (error != null || ad == null)
                    {
                        Debug.LogWarning($"[AdsManager] Rewarded ad failed to load: {error?.GetMessage()}");
                        return;
                    }

                    _rewardedAd = ad;
                    _rewardedAd.OnAdFullScreenContentClosed += HandleRewardedClosed;
                    _rewardedAd.OnAdFullScreenContentFailed += HandleRewardedFailed;
#if gameanalytics_admob_enabled && !UNITY_EDITOR
                    GameAnalyticsILRD.SubscribeAdMobImpressions(unitId, _rewardedAd);
#endif
                    if (analyticsManager != null)
                        analyticsManager.TrackAdEvent(GAAdAction.Loaded, GAAdType.RewardedVideo, RewardedHintPlacement);
                });
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (SaveManager.AreAdsRemoved())
            {
                onClosed?.Invoke();
                return;
            }

            if (_isShowingAd)
            {
                onClosed?.Invoke();
                return;
            }

#if UNITY_EDITOR
            if (simulateAdsInEditor)
            {
                if (analyticsManager != null)
                    analyticsManager.TrackAdEvent(GAAdAction.Show, GAAdType.Interstitial, InterstitialPlacement);
                StartCoroutine(SimulateAdRoutine("Interstitial Ad", onClosed));
                return;
            }
#endif
            if (_interstitialAd != null && _interstitialAd.CanShowAd())
            {
                _isShowingAd = true;
                _pendingInterstitialClosed = onClosed;
                soundManager?.SetPausedForAd(true);
                if (analyticsManager != null)
                    analyticsManager.TrackAdEvent(GAAdAction.Show, GAAdType.Interstitial, InterstitialPlacement);
                _interstitialAd.Show();
            }
            else
            {
                Debug.Log("[AdsManager] Interstitial not ready yet; continuing gameplay and preloading.");
                if (analyticsManager != null)
                    analyticsManager.TrackAdFailed(GAAdType.Interstitial, InterstitialPlacement, GAAdError.NoFill);
                LoadInterstitial();
                onClosed?.Invoke();
            }
        }

        public void ShowRewardedHint(Action onRewardEarned)
        {
            if (_isShowingAd) return;

#if UNITY_EDITOR
            if (simulateAdsInEditor)
            {
                if (analyticsManager != null)
                    analyticsManager.TrackAdEvent(GAAdAction.Show, GAAdType.RewardedVideo, RewardedHintPlacement);
                StartCoroutine(SimulateAdRoutine("Rewarded Hint Ad", () =>
                {
                    if (analyticsManager != null)
                        analyticsManager.TrackAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, RewardedHintPlacement);
                    onRewardEarned?.Invoke();
                }));
                return;
            }
#endif
            if (_rewardedAd != null && _rewardedAd.CanShowAd())
            {
                _isShowingAd = true;
                _pendingRewardEarned = onRewardEarned;
                soundManager?.SetPausedForAd(true);
                if (analyticsManager != null)
                    analyticsManager.TrackAdEvent(GAAdAction.Show, GAAdType.RewardedVideo, RewardedHintPlacement);
                _rewardedAd.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(DeliverPendingReward));
            }
            else
            {
                Debug.Log("[AdsManager] Rewarded ad not ready yet; loading next ad.");
                if (analyticsManager != null)
                    analyticsManager.TrackAdFailed(GAAdType.RewardedVideo, RewardedHintPlacement, GAAdError.NoFill);
                LoadRewarded();
            }
        }

        private void HandleInterstitialClosed()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _isShowingAd = false;
                soundManager?.SetPausedForAd(false);
                Action callback = _pendingInterstitialClosed;
                _pendingInterstitialClosed = null;

                DestroyInterstitial();
                LoadInterstitial();
                callback?.Invoke();
            });
        }

        private void HandleInterstitialFailed(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning($"[AdsManager] Interstitial failed to show: {error?.GetMessage()}");
                if (analyticsManager != null)
                    analyticsManager.TrackAdFailed(GAAdType.Interstitial, InterstitialPlacement, GAAdError.InternalError);
                _isShowingAd = false;
                soundManager?.SetPausedForAd(false);
                Action callback = _pendingInterstitialClosed;
                _pendingInterstitialClosed = null;

                DestroyInterstitial();
                LoadInterstitial();
                callback?.Invoke();
            });
        }

        private void HandleRewardedClosed()
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _isShowingAd = false;
                soundManager?.SetPausedForAd(false);
                _pendingRewardEarned = null;
                DestroyRewarded();
                LoadRewarded();
            });
        }

        private void HandleRewardedFailed(AdError error)
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning($"[AdsManager] Rewarded ad failed to show: {error?.GetMessage()}");
                if (analyticsManager != null)
                    analyticsManager.TrackAdFailed(GAAdType.RewardedVideo, RewardedHintPlacement, GAAdError.InternalError);
                _isShowingAd = false;
                soundManager?.SetPausedForAd(false);
                _pendingRewardEarned = null;
                DestroyRewarded();
                LoadRewarded();
            });
        }

        private void DeliverPendingReward()
        {
            if (analyticsManager != null)
                analyticsManager.TrackAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, RewardedHintPlacement);
            Action rewardCallback = _pendingRewardEarned;
            _pendingRewardEarned = null;
            rewardCallback?.Invoke();
        }

        private void DestroyInterstitial()
        {
            if (_interstitialAd == null) return;
            _interstitialAd.OnAdFullScreenContentClosed -= HandleInterstitialClosed;
            _interstitialAd.OnAdFullScreenContentFailed -= HandleInterstitialFailed;
            _interstitialAd.Destroy();
            _interstitialAd = null;
        }

        private void DestroyRewarded()
        {
            if (_rewardedAd == null) return;
            _rewardedAd.OnAdFullScreenContentClosed -= HandleRewardedClosed;
            _rewardedAd.OnAdFullScreenContentFailed -= HandleRewardedFailed;
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }

        private IEnumerator SimulateAdRoutine(string adLabel, Action onComplete)
        {
            _isShowingAd = true;
            soundManager?.SetPausedForAd(true);
            Debug.Log($"[AdsManager] Showing simulated {adLabel}...");
            yield return new WaitForSecondsRealtime(simulatedAdDuration);
            _isShowingAd = false;
            soundManager?.SetPausedForAd(false);
            Debug.Log($"[AdsManager] Simulated {adLabel} finished.");
            onComplete?.Invoke();
        }

        private string GetInterstitialUnitId()
        {
            bool isIos = Application.platform == RuntimePlatform.IPhonePlayer;
            if (useGoogleTestAdUnitIds)
                return isIos ? TestIosInterstitialId : TestAndroidInterstitialId;

            return isIos ? iosInterstitialId : androidInterstitialId;
        }

        private string GetRewardedUnitId()
        {
            bool isIos = Application.platform == RuntimePlatform.IPhonePlayer;
            if (useGoogleTestAdUnitIds)
                return isIos ? TestIosRewardedId : TestAndroidRewardedId;

            return isIos ? iosRewardedId : androidRewardedId;
        }
    }
}
