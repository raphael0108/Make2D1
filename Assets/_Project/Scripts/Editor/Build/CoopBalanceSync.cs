using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Apply Coop Balance</c>: ghi các trường <c>coop*</c> của <see cref="GameBalance"/> VÀO
    /// <c>GameBalance.asset</c> (quy tắc 5). Chỉ ghi trường CHƯA có trong asset – chạy lại không đè giá trị đã chỉnh tay.
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Build.CoopBalanceSync.ApplyBatch</c>.
    /// </summary>
    public static class CoopBalanceSync
    {
        public static readonly string[] FieldPrefixes = { "coop" };

        [MenuItem("Poinpy/Build/Apply Coop Balance", priority = 26)]
        private static void Menu()
        {
            var written = Apply();
            Debug.Log(written == 0
                ? "[Poinpy] GameBalance.asset đã có đủ các trường coop*."
                : $"[Poinpy] Đã ghi {written} trường coop* vào {GameBalance.AssetPath}.");
        }

        public static void ApplyBatch() => Apply();

        /// <summary>Số trường đã ghi mới vào asset.</summary>
        public static int Apply() => TutorialBalanceSync.Apply(FieldPrefixes);
    }
}
