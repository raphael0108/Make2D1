using System;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Prefab đối tượng dùng chung mọi biome khi dựng ải (quả, coin, checkpoint, Portal). Quái/bẫy lấy từ <see cref="BiomeConfig"/>.</summary>
    [Serializable]
    public class StagePrefabs
    {
        [Tooltip("Theo thứ tự enum FruitType: Strawberry, Grape, Orange, Watermelon.")]
        public GameObject[] fruits;
        public GameObject fruitCoin;
        public GameObject checkpoint;
        [Tooltip("Để trống (Phiên 2b thêm prefab Portal): StageBuilder dựng placeholder từ BiomeConfig.portalIdle.")]
        public GameObject portal;

        public GameObject FruitOf(Core.FruitType type)
        {
            var index = (int)type;
            return fruits != null && index >= 0 && index < fruits.Length ? fruits[index] : null;
        }
    }
}
