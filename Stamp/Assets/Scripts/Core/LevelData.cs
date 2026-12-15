using System;

namespace StampGame.Core
{
    [Serializable]
    public class LevelData
    {
        public int levelNumber;
        public StampData[] trayStamps;
        public int[] targetGrid;
        public int[] solutionTrayOrder;

        public int LastStampTrayIndex =>
            (solutionTrayOrder != null && solutionTrayOrder.Length > 0)
                ? solutionTrayOrder[solutionTrayOrder.Length - 1]
                : -1;
    }
}
