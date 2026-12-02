using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Thông số import cuối cùng cho 1 texture (rule + manifest đã gộp).</summary>
    public class ArtImportSettings
    {
        public float PixelsPerUnit;
        public SpriteAlignment Alignment;
        public bool Multiple;
        /// <summary>Khác null khi là dải animation.</summary>
        public StripEntry Strip;
        public string RuleFolder;
    }
}
