using UnityEngine;

namespace StampGame.Core
{
    public static class SaveManager
    {
        private const string CurrentLevelKey = "Stamp_CurrentLevel";
        private const string AdsRemovedKey = "Stamp_AdsRemoved";
        private const string SoundMutedKey = "Stamp_SoundMuted";
        private const string HapticsEnabledKey = "Stamp_HapticsEnabled";

        public static int GetCurrentLevel()
        {
            return Mathf.Max(1, PlayerPrefs.GetInt(CurrentLevelKey, 1));
        }

        public static void SetCurrentLevel(int level)
        {
            PlayerPrefs.SetInt(CurrentLevelKey, Mathf.Max(1, level));
            PlayerPrefs.Save();
        }

        public static bool AreAdsRemoved()
        {
            return PlayerPrefs.GetInt(AdsRemovedKey, 0) == 1;
        }

        public static void SetAdsRemoved(bool removed)
        {
            PlayerPrefs.SetInt(AdsRemovedKey, removed ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool IsSoundMuted()
        {
            return PlayerPrefs.GetInt(SoundMutedKey, 0) == 1;
        }

        public static void SetSoundMuted(bool muted)
        {
            PlayerPrefs.SetInt(SoundMutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool AreHapticsEnabled()
        {
            return PlayerPrefs.GetInt(HapticsEnabledKey, 1) == 1;
        }

        public static void SetHapticsEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(HapticsEnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            PlayerPrefs.DeleteKey(CurrentLevelKey);
            PlayerPrefs.Save();
        }
    }
}
