using System;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Marker trong chunk. <see cref="cell"/> là ô trống chứa đối tượng (đứng trên mặt platform thì là ô ngay trên mặt).
    /// <see cref="travel"/> chỉ dùng cho MovingHazard: biên độ di chuyển (ô, mỗi phía).
    /// </summary>
    [Serializable]
    public struct ChunkMarker
    {
        public MarkerKind kind;
        public Vector2Int cell;
        public MarkerAnchor anchor;
        public Vector2Int travel;

        public ChunkMarker(MarkerKind kind, Vector2Int cell, MarkerAnchor anchor = MarkerAnchor.Surface, Vector2Int travel = default)
        {
            this.kind = kind;
            this.cell = cell;
            this.anchor = anchor;
            this.travel = travel;
        }
    }
}
