using System;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Poinpy đang mặc ở giữa Hub, chạy Idle: chọn Animator override theo <see cref="SaveData.equippedSkin"/>.</summary>
    public class HubSkinPreview : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string skinId;
            public RuntimeAnimatorController controller;
            public Sprite idleSprite;
            [Tooltip("Khoảng từ pivot (Bottom Center) tới đáy pixel đặc của sprite Idle, units chưa nhân scale.")]
            public float footOffset;
        }

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Entry[] skins;
        [Tooltip("Cao độ mặt trên của bệ (world Y): chân nhân vật đặt đúng ở đây.")]
        [SerializeField] private float standY;

        private void OnEnable()
        {
            Apply();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Apply;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Apply;
        }

        private void Apply()
        {
            var equipped = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : SaveData.DefaultSkinId;
            var entry = Find(equipped) ?? Find(SaveData.DefaultSkinId);
            if (entry == null) return;

            spriteRenderer.sprite = entry.idleSprite;
            var position = transform.position;
            position.y = standY - entry.footOffset * transform.lossyScale.y;
            transform.position = position;
            if (animator.runtimeAnimatorController != entry.controller) animator.runtimeAnimatorController = entry.controller;
        }

        private Entry Find(string skinId)
        {
            if (skins == null) return null;
            foreach (var entry in skins)
            {
                if (entry != null && entry.skinId == skinId) return entry;
            }
            return null;
        }
    }
}
