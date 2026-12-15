using RichHaptic;
using RichHaptic.Data;
using StampGame.Core;

namespace StampGame.Audio
{
    public static class StampHaptics
    {
        public static bool IsEnabled => Haptics.HapticsEnabled;

        public static void SyncFromSave()
        {
            Haptics.HapticsEnabled = SaveManager.AreHapticsEnabled();
        }

        public static void SetEnabled(bool enabled)
        {
            SaveManager.SetHapticsEnabled(enabled);
            Haptics.HapticsEnabled = enabled;
        }

        public static void PlayStamp()
        {
            Haptics.PlayPreset(PresetType.MediumImpact);
        }

        public static void PlayUndo()
        {
            Haptics.PlayPreset(PresetType.LightImpact);
        }

        public static void PlaySelection()
        {
            Haptics.PlayPreset(PresetType.Selection);
        }

        public static void PlayWin()
        {
            Haptics.PlayPreset(PresetType.Success);
        }
    }
}
