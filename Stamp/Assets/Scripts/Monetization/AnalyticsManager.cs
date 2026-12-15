using GameAnalyticsSDK;
using UnityEngine;

namespace StampGame.Monetization
{
    public class AnalyticsManager : MonoBehaviour
    {
        private const string AdSdkName = "admob";
        private const string IapItemType = "NonConsumable";
        private const string IapCartType = "Shop";

        [Header("Settings")]
        [SerializeField] private bool initializeInEditor = false;
        [SerializeField] private bool debugLogInEditor = false;

        private void Awake()
        {
            EnsureGameAnalyticsObject();
            InitializeAnalytics();
        }

        private static void EnsureGameAnalyticsObject()
        {
            if (FindAnyObjectByType<GameAnalytics>() != null)
                return;

            var go = new GameObject("GameAnalytics");
            go.AddComponent<GameAnalytics>();
        }

        private void InitializeAnalytics()
        {
            if (GameAnalytics.Initialized)
                return;

#if UNITY_EDITOR
            if (!initializeInEditor)
                return;
#endif
            GameAnalytics.Initialize();
        }

        public void TrackLevelStart(int levelNumber)
        {
            string levelId = FormatLevelId(levelNumber);
            LogEditor($"Progression Start: {levelId}");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, levelId);
        }

        public void TrackLevelComplete(int levelNumber, int movesUsed)
        {
            string levelId = FormatLevelId(levelNumber);
            LogEditor($"Progression Complete: {levelId}, moves={movesUsed}");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, levelId, Mathf.Max(0, movesUsed));
        }

        public void TrackUndoUsed(int levelNumber)
        {
            LogEditor($"Design Event: Gameplay:Undo (level={levelNumber})");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewDesignEvent("Gameplay:Undo", levelNumber);
        }

        public void TrackRestartUsed(int levelNumber)
        {
            LogEditor($"Design Event: Gameplay:Restart (level={levelNumber})");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewDesignEvent("Gameplay:Restart", levelNumber);
        }

        public void TrackHintUsed(int levelNumber)
        {
            LogEditor($"Design Event: Gameplay:Hint (level={levelNumber})");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewDesignEvent("Gameplay:Hint", levelNumber);
        }

        public void TrackAdEvent(GAAdAction action, GAAdType adType, string placement)
        {
            LogEditor($"Ad Event: {action} | {adType} | {AdSdkName} | {placement}");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewAdEvent(action, adType, AdSdkName, placement);
        }

        public void TrackAdFailed(GAAdType adType, string placement, GAAdError reason = GAAdError.Unknown)
        {
            LogEditor($"Ad Failed: {adType} | {AdSdkName} | {placement} | {reason}");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, adType, AdSdkName, placement, reason);
        }

        public void TrackRemoveAdsPurchased(string currency, int amountInCents, string productId)
        {
            string safeCurrency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
            int safeAmount = Mathf.Max(0, amountInCents);
            string safeItemId = string.IsNullOrWhiteSpace(productId) ? "com.stamp.removeads" : productId.Trim();

            LogEditor($"Business Event: {safeCurrency} {safeAmount}c | {IapItemType} | {safeItemId}");

            if (!GameAnalytics.Initialized)
                return;

            GameAnalytics.NewBusinessEvent(safeCurrency, safeAmount, IapItemType, safeItemId, IapCartType);
        }

        private static string FormatLevelId(int levelNumber)
        {
            return $"Level_{Mathf.Max(1, levelNumber):D3}";
        }

        private void LogEditor(string message)
        {
#if UNITY_EDITOR
            if (debugLogInEditor)
                Debug.Log($"[AnalyticsManager] {message}");
#endif
        }
    }
}
