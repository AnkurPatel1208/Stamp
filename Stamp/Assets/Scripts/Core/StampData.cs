using System;

namespace StampGame.Core
{
    [Serializable]
    public class StampData
    {
        public const int GridSize = 5;
        public const int CellCount = GridSize * GridSize;

        public int id;
        public int inkIndex;
        public bool[] mask;

        public StampData(int id, int inkIndex, bool[] mask)
        {
            this.id = id;
            this.inkIndex = inkIndex;
            this.mask = new bool[CellCount];
            if (mask != null)
            {
                int len = Math.Min(mask.Length, CellCount);
                Array.Copy(mask, this.mask, len);
            }
        }

        public bool HasCell(int index)
        {
            return index >= 0 && index < CellCount && mask[index];
        }

        public void ApplyTo(int[] grid)
        {
            if (grid == null || grid.Length < CellCount)
                return;

            for (int i = 0; i < CellCount; i++)
            {
                if (mask[i])
                    grid[i] = inkIndex;
            }
        }

        public int CellCountActive()
        {
            int count = 0;
            for (int i = 0; i < CellCount; i++)
            {
                if (mask[i]) count++;
            }
            return count;
        }
    }
}
