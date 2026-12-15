using StampGame.Core;
using UnityEngine;

namespace StampGame.UI
{
    public class GridView : MonoBehaviour
    {
        public const int GridSize = 5;
        public const int CellCount = GridSize * GridSize;

        [SerializeField] private GridCellView cellPrefab;
        [SerializeField] private Transform cellsContainer;

        private readonly GridCellView[] _cells = new GridCellView[CellCount];
        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;

            Transform parent = cellsContainer != null ? cellsContainer : transform;

            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);

            for (int i = 0; i < CellCount; i++)
            {
                GridCellView cell = Instantiate(cellPrefab, parent);
                cell.name = $"Cell_{i / GridSize}_{i % GridSize}";
                _cells[i] = cell;
            }

            _initialized = true;
        }

        public void RenderGrid(int[] gridData, PaletteData palette, bool animateWave = false)
        {
            Initialize();

            for (int i = 0; i < CellCount; i++)
            {
                _cells[i].ResetScale();
                int ink = (gridData != null && i < gridData.Length) ? gridData[i] : -1;
                _cells[i].SetInk(ink, palette);

                if (animateWave)
                {
                    int r = i / GridSize;
                    int c = i % GridSize;
                    _cells[i].PlayEntrancePop((r + c) * 0.022f);
                }
            }
        }

        public void RenderGridWithStampEffect(int[] gridData, StampData appliedStamp, PaletteData palette)
        {
            Initialize();

            int order = 0;
            for (int i = 0; i < CellCount; i++)
            {
                int ink = (gridData != null && i < gridData.Length) ? gridData[i] : -1;
                _cells[i].SetInk(ink, palette);

                if (appliedStamp != null && appliedStamp.HasCell(i))
                {
                    _cells[i].PlayStampPunch(order * 0.012f);
                    order++;
                }
                else
                {
                    _cells[i].ResetScale();
                }
            }
        }

        public void PlayWinCelebration()
        {
            Initialize();

            for (int i = 0; i < CellCount; i++)
            {
                int r = i / GridSize;
                int c = i % GridSize;
                _cells[i].PlayStampPunch((r + c) * 0.03f);
            }
        }

        public void RenderStampPreview(StampData stamp, PaletteData palette)
        {
            Initialize();

            Color subtleSlot = new Color(0.75f, 0.78f, 0.84f, 0.28f);
            for (int i = 0; i < CellCount; i++)
            {
                int ink = (stamp != null && stamp.HasCell(i)) ? stamp.inkIndex : -1;
                _cells[i].SetInk(ink, palette, subtleSlot);
            }
        }

        public void ClearGrid(PaletteData palette)
        {
            Initialize();

            for (int i = 0; i < CellCount; i++)
            {
                _cells[i].ResetScale();
                _cells[i].SetInk(-1, palette);
            }
        }
    }
}
