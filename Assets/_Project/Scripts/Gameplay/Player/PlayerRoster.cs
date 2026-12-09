using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Danh sách người chơi của scene (seam đa người chơi). Solo = roster đúng 1 phần tử (<see cref="Solo"/>), hành vi y như khi
    /// component giữ thẳng một <see cref="PlayerLife"/>. Dựng trong <c>Awake</c> của component dùng nó (không phụ thuộc thứ tự Awake).
    /// Runtime không biết gì về Co-op: scene co-op chỉ việc nạp roster 2 người vào các component.
    /// </summary>
    public sealed class PlayerRoster
    {
        private readonly List<PlayerHandle> players = new List<PlayerHandle>();

        public IReadOnlyList<PlayerHandle> Players => players;
        public int Count => players.Count;
        /// <summary>Người chơi chính (chỉ số thấp nhất); Solo = người duy nhất. Null khi roster rỗng.</summary>
        public PlayerHandle Primary => players.Count > 0 ? players[0] : null;

        public PlayerRoster(IEnumerable<PlayerHandle> handles)
        {
            if (handles != null) players.AddRange(handles.Where(h => h != null && h.Life != null).OrderBy(h => h.Index));
        }

        /// <summary>Roster 1 người quanh <paramref name="life"/>; launcher lấy trên cùng GameObject. <paramref name="life"/> null → roster rỗng.</summary>
        public static PlayerRoster Solo(PlayerLife life, PlayerLauncher launcher = null)
        {
            if (life == null) return new PlayerRoster(null);
            if (launcher == null) launcher = life.GetComponent<PlayerLauncher>();
            return new PlayerRoster(new[] { new PlayerHandle(launcher != null ? launcher.PlayerIndex : 0, life, launcher) });
        }

        /// <summary>Gom mọi <see cref="PlayerLauncher"/> đang có trong scene (gọi một lần lúc khởi tạo, không gọi trong Update).</summary>
        public static PlayerRoster FromScene()
        {
            var handles = new List<PlayerHandle>();
            foreach (var launcher in Object.FindObjectsOfType<PlayerLauncher>())
            {
                var life = launcher.GetComponent<PlayerLife>();
                if (life != null) handles.Add(new PlayerHandle(launcher.PlayerIndex, life, launcher));
            }
            return new PlayerRoster(handles);
        }

        public bool AnyDead
        {
            get
            {
                for (var i = 0; i < players.Count; i++) if (players[i].Life.IsDead) return true;
                return false;
            }
        }

        public bool AllDead
        {
            get
            {
                if (players.Count == 0) return false;
                for (var i = 0; i < players.Count; i++) if (!players[i].Life.IsDead) return false;
                return true;
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            for (var i = 0; i < players.Count; i++)
                if (players[i].Launcher != null) players[i].Launcher.InputEnabled = enabled;
        }
    }
}
