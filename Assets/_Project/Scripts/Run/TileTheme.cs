using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Run
{
    /// <summary>
    /// Bộ tile của một biome. Biome mới ban đầu dùng tile Khu Vườn + <see cref="tint"/> (đổi màu trước);
    /// khi có tile riêng chỉ cần gán vào đây.
    /// </summary>
    [Serializable]
    public class TileTheme
    {
        public TileBase groundTop;
        public TileBase groundFill;
        public TileBase platformTop;
        public TileBase wall;
        [Tooltip("Màu nhân vào Tilemap.color (trắng = giữ nguyên).")]
        public Color tint = Color.white;
        [Tooltip("Palette swap: chuyển tile + nền sang thang xám rồi ánh xạ shadow→light (nhân màu không đổi được xanh lá thành băng).")]
        public bool gradientMap;
        public Color gradientShadow = new Color(0.3f, 0.5f, 0.78f);
        public Color gradientLight = new Color(0.95f, 0.99f, 1f);
    }
}
