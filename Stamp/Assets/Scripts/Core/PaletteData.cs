using System;
using UnityEngine;

namespace StampGame.Core
{
    public enum SymbolType
    {
        Circle = 0,
        Triangle = 1,
        Square = 2,
        Diamond = 3,
        Star = 4,
        Cross = 5
    }

    [Serializable]
    public struct InkStyle
    {
        public string name;
        public Color color;
        public SymbolType symbolType;
        [Tooltip("Optional custom sprite. Leave empty to use the built-in procedural symbol.")]
        public Sprite customSprite;
    }

    [CreateAssetMenu(fileName = "DefaultPalette", menuName = "Stamp/Palette Data")]
    public class PaletteData : ScriptableObject
    {
        [SerializeField] private Color emptyCellColor = new Color(0.92f, 0.93f, 0.95f, 1f);
        [SerializeField] private Color symbolTint = new Color(1f, 1f, 1f, 0.88f);

        [SerializeField] private InkStyle[] inks = new InkStyle[]
        {
            new InkStyle { name = "Coral Red",    color = new Color(0.93f, 0.29f, 0.31f, 1f), symbolType = SymbolType.Circle },
            new InkStyle { name = "Cobalt Blue",  color = new Color(0.20f, 0.49f, 0.93f, 1f), symbolType = SymbolType.Triangle },
            new InkStyle { name = "Amber Yellow", color = new Color(0.96f, 0.74f, 0.16f, 1f), symbolType = SymbolType.Square },
            new InkStyle { name = "Mint Green",   color = new Color(0.18f, 0.75f, 0.49f, 1f), symbolType = SymbolType.Diamond },
            new InkStyle { name = "Plum Purple",  color = new Color(0.58f, 0.33f, 0.87f, 1f), symbolType = SymbolType.Star },
            new InkStyle { name = "Tangerine",    color = new Color(0.97f, 0.49f, 0.16f, 1f), symbolType = SymbolType.Cross }
        };

        private Sprite[] _cachedProceduralSprites;

        public Color EmptyCellColor => emptyCellColor;
        public Color SymbolTint => symbolTint;
        public int InkCount => inks.Length;

        public InkStyle GetInk(int index)
        {
            if (index < 0 || index >= inks.Length)
                return default;
            return inks[index];
        }

        public Sprite GetSymbolSprite(int index)
        {
            if (index < 0 || index >= inks.Length)
                return null;

            if (inks[index].customSprite != null)
                return inks[index].customSprite;

            EnsureProceduralSprites();
            int typeIdx = Mathf.Clamp((int)inks[index].symbolType, 0, _cachedProceduralSprites.Length - 1);
            return _cachedProceduralSprites[typeIdx];
        }

        private void EnsureProceduralSprites()
        {
            if (_cachedProceduralSprites != null && _cachedProceduralSprites.Length == 6)
                return;

            _cachedProceduralSprites = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                _cachedProceduralSprites[i] = GenerateSymbolSprite((SymbolType)i);
            }
        }

        private static Sprite GenerateSymbolSprite(SymbolType type)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];

            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float coverage = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float nx = ((px + (sx + 0.5f) * 0.5f) / size) * 2f - 1f;
                            float ny = ((py + (sy + 0.5f) * 0.5f) / size) * 2f - 1f;
                            if (IsInsideSymbol(type, nx, ny))
                                coverage += 0.25f;
                        }
                    }

                    pixels[py * size + px] = new Color(1f, 1f, 1f, coverage);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool IsInsideSymbol(SymbolType type, float x, float y)
        {
            switch (type)
            {
                case SymbolType.Circle:
                    return (x * x + y * y) <= (0.54f * 0.54f);

                case SymbolType.Square:
                    return Mathf.Abs(x) <= 0.46f && Mathf.Abs(y) <= 0.46f;

                case SymbolType.Diamond:
                    return Mathf.Abs(x) + Mathf.Abs(y) <= 0.66f;

                case SymbolType.Cross:
                    return (Mathf.Abs(x) <= 0.18f && Mathf.Abs(y) <= 0.56f) ||
                           (Mathf.Abs(y) <= 0.18f && Mathf.Abs(x) <= 0.56f);

                case SymbolType.Triangle:
                    if (y < -0.46f || y > 0.54f) return false;
                    float t = (0.54f - y) / 1.0f;
                    return Mathf.Abs(x) <= t * 0.58f;

                case SymbolType.Star:
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.64f) return false;
                    if (r <= 0.24f) return true;

                    float a = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
                    float sector = Mathf.PI * 2f / 5f;
                    float halfSector = sector * 0.5f;
                    float mod = ((a % sector) + sector) % sector;
                    float dAngle = Mathf.Abs(mod - halfSector);

                    Vector2 p1 = new Vector2(0.26f, 0f);
                    Vector2 p2 = new Vector2(0.64f * Mathf.Cos(halfSector), 0.64f * Mathf.Sin(halfSector));
                    Vector2 p = new Vector2(r * Mathf.Cos(dAngle), r * Mathf.Sin(dAngle));

                    return ((p2.x - p1.x) * (p.y - p1.y) - (p2.y - p1.y) * (p.x - p1.x)) >= 0f;

                default:
                    return false;
            }
        }
    }
}
