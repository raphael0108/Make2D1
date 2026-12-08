using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Một dòng bảng xếp hạng (mẫu do <c>HubRankingUiBuilder</c> dựng, <see cref="RankingScreen"/> nhân bản).</summary>
    public class LeaderboardRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private TMP_Text outcomeText;
        [SerializeField] private TMP_Text latestTag;
        [SerializeField] private GameObject highlight;

        public string Score => scoreText != null ? scoreText.text : string.Empty;
        public string Info => infoText != null ? infoText.text : string.Empty;
        public bool IsHighlighted => highlight != null && highlight.activeSelf;

        public void Bind(int rank, string score, string info, string outcome, Color outcomeColor, bool latest, string latestLabel)
        {
            rankText.text = $"#{rank}";
            rankText.color = rank == 1 ? new Color(1f, 0.85f, 0.3f) : rank == 2 ? new Color(0.82f, 0.86f, 0.92f)
                : rank == 3 ? new Color(0.9f, 0.6f, 0.35f) : Color.white;
            scoreText.text = score;
            infoText.text = info;
            outcomeText.text = outcome;
            outcomeText.color = outcomeColor;
            highlight.SetActive(latest);
            latestTag.gameObject.SetActive(latest);
            latestTag.text = latestLabel;
        }
    }
}
