using System;
using System.Collections.Generic;
using UnityEngine;

namespace StampGame.Core
{
    public static class LevelGenerator
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        public static LevelData Generate(int levelNumber, int paletteInkCount)
        {
            int seed = unchecked(levelNumber * 73856093 ^ 19349663);
            System.Random rng = new System.Random(seed);

            GetDifficultyParams(levelNumber, out int stampCount, out int minOverlapPairs, out int minSize, out int maxSize);
            stampCount = Mathf.Clamp(stampCount, 3, Mathf.Min(6, paletteInkCount));

            for (int attempt = 0; attempt < 250; attempt++)
            {
                int requiredOverlaps = attempt < 180 ? minOverlapPairs : Mathf.Max(1, minOverlapPairs - 1);
                if (TryBuildLevel(levelNumber, stampCount, requiredOverlaps, minSize, maxSize, paletteInkCount, rng, out LevelData data))
                    return data;
            }

            // Guaranteed fallback with minimal overlap requirement
            TryBuildLevel(levelNumber, stampCount, 1, minSize, maxSize, paletteInkCount, rng, out LevelData fallback);
            return fallback;
        }

        private static void GetDifficultyParams(int level, out int stampCount, out int minOverlapPairs, out int minSize, out int maxSize)
        {
            if (level <= 2)
            {
                stampCount = 3;
                minOverlapPairs = 2;
                minSize = 4;
                maxSize = 7;
            }
            else if (level <= 5)
            {
                stampCount = 4;
                minOverlapPairs = 3;
                minSize = 5;
                maxSize = 8;
            }
            else if (level <= 9)
            {
                stampCount = 5;
                minOverlapPairs = 5;
                minSize = 5;
                maxSize = 9;
            }
            else
            {
                stampCount = 6;
                minOverlapPairs = 7;
                minSize = 5;
                maxSize = 9;
            }
        }

        private static bool TryBuildLevel(
            int levelNumber,
            int stampCount,
            int minOverlapPairs,
            int minSize,
            int maxSize,
            int paletteInkCount,
            System.Random rng,
            out LevelData levelData)
        {
            levelData = null;

            // Pick unique ink colors for this level
            List<int> inks = new List<int>(paletteInkCount);
            for (int i = 0; i < paletteInkCount; i++) inks.Add(i);
            Shuffle(inks, rng);

            // Generate N stamps in solution order [0 .. stampCount-1]
            StampData[] orderedStamps = new StampData[stampCount];
            for (int i = 0; i < stampCount; i++)
            {
                int targetCellCount = rng.Next(minSize, maxSize + 1);
                bool[] mask = GenerateConnectedMask(targetCellCount, rng);
                orderedStamps[i] = new StampData(i, inks[i], mask);
            }

            // Ensure no two stamps have identical masks
            for (int i = 0; i < stampCount; i++)
            {
                for (int j = i + 1; j < stampCount; j++)
                {
                    if (MasksEqual(orderedStamps[i].mask, orderedStamps[j].mask))
                        return false;
                }
            }

            // Count overlapping pairs
            int overlapPairs = 0;
            for (int i = 0; i < stampCount; i++)
            {
                for (int j = i + 1; j < stampCount; j++)
                {
                    if (MasksOverlap(orderedStamps[i].mask, orderedStamps[j].mask))
                        overlapPairs++;
                }
            }

            if (overlapPairs < minOverlapPairs)
                return false;

            // Apply stamps in solution order to build target grid
            int[] targetGrid = new int[StampData.CellCount];
            Array.Fill(targetGrid, -1);
            for (int i = 0; i < stampCount; i++)
                orderedStamps[i].ApplyTo(targetGrid);

            // Guarantee every stamp has at least 1 visible cell in the final target
            int minVisible = stampCount <= 4 ? 2 : 1;
            for (int i = 0; i < stampCount; i++)
            {
                int visible = CountInkInGrid(targetGrid, orderedStamps[i].inkIndex);
                if (visible < minVisible)
                    return false;
            }

            // Guarantee order strictly matters: reversed order must yield a different grid
            int[] reversedGrid = new int[StampData.CellCount];
            Array.Fill(reversedGrid, -1);
            for (int i = stampCount - 1; i >= 0; i--)
                orderedStamps[i].ApplyTo(reversedGrid);

            if (GridsEqual(targetGrid, reversedGrid))
                return false;

            // Shuffle tray display order (avoid matching solution order left-to-right)
            List<int> perm = new List<int>(stampCount);
            for (int i = 0; i < stampCount; i++) perm.Add(i);

            for (int s = 0; s < 10; s++)
            {
                Shuffle(perm, rng);
                bool identicalOrder = true;
                for (int i = 0; i < stampCount; i++)
                {
                    if (perm[i] != i)
                    {
                        identicalOrder = false;
                        break;
                    }
                }
                if (!identicalOrder) break;
            }

            StampData[] trayStamps = new StampData[stampCount];
            int[] solutionTrayOrder = new int[stampCount];
            for (int trayIdx = 0; trayIdx < stampCount; trayIdx++)
            {
                int solIdx = perm[trayIdx];
                trayStamps[trayIdx] = orderedStamps[solIdx];
                solutionTrayOrder[solIdx] = trayIdx;
            }

            levelData = new LevelData
            {
                levelNumber = levelNumber,
                trayStamps = trayStamps,
                targetGrid = targetGrid,
                solutionTrayOrder = solutionTrayOrder
            };
            return true;
        }

        private static bool[] GenerateConnectedMask(int targetCells, System.Random rng)
        {
            bool[] mask = new bool[StampData.CellCount];
            int size = StampData.GridSize;

            // 50% chance to start from a clean rectangular block (2x2, 2x3, 3x2, 1x4, 4x1) then optionally grow/trim
            if (rng.NextDouble() < 0.45)
            {
                int w = rng.Next(1, 4);
                int h = rng.Next(2, 4);
                if (w == 1 && h < 3) h = 3;
                int startR = rng.Next(0, size - h + 1);
                int startC = rng.Next(0, size - w + 1);
                for (int r = startR; r < startR + h; r++)
                    for (int c = startC; c < startC + w; c++)
                        mask[r * size + c] = true;

                return mask;
            }

            // Contiguous polyomino growth from a seed cell
            int seedR = rng.Next(0, size);
            int seedC = rng.Next(0, size);
            List<Vector2Int> active = new List<Vector2Int> { new Vector2Int(seedC, seedR) };
            mask[seedR * size + seedC] = true;

            int guard = 0;
            while (active.Count < targetCells && guard < 60)
            {
                guard++;
                Vector2Int pivot = active[rng.Next(0, active.Count)];
                Vector2Int dir = CardinalDirs[rng.Next(0, CardinalDirs.Length)];
                Vector2Int next = pivot + dir;

                if (next.x < 0 || next.x >= size || next.y < 0 || next.y >= size)
                    continue;

                int idx = next.y * size + next.x;
                if (!mask[idx])
                {
                    mask[idx] = true;
                    active.Add(next);
                }
            }

            return mask;
        }

        private static bool MasksOverlap(bool[] a, bool[] b)
        {
            for (int i = 0; i < StampData.CellCount; i++)
            {
                if (a[i] && b[i]) return true;
            }
            return false;
        }

        private static bool MasksEqual(bool[] a, bool[] b)
        {
            for (int i = 0; i < StampData.CellCount; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        private static int CountInkInGrid(int[] grid, int inkIndex)
        {
            int count = 0;
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] == inkIndex) count++;
            }
            return count;
        }

        private static bool GridsEqual(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
