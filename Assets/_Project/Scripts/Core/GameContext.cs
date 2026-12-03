using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đặt trong scene Game: cung cấp <see cref="GameBalance"/> cho gameplay. Ưu tiên bản của Bootstrap;
    /// khi bấm Play thẳng scene Game (không qua Boot) thì dùng bản gán ở đây.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameContext : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;

        private static GameContext instance;

        public static GameBalance Balance
        {
            get
            {
                if (Bootstrap.Balance != null) return Bootstrap.Balance;
                return instance != null ? instance.balance : null;
            }
        }

        private void Awake()
        {
            instance = this;
            if (Balance == null)
                Debug.LogError("[GameContext] Chưa gán GameBalance (menu Poinpy/Build/Game Scene sẽ gán).", this);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
