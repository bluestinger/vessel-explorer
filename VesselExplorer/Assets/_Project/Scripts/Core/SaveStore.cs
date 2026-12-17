using System.Collections.Generic;
using UnityEngine;

namespace VesselExplorer.Core
{
    /// <summary>
    /// 学习进度存档 (P1-3): PlayerPrefs 持久化任务/挑战/掌握节点/音量。
    /// 完成任务与挑战结束时由 QuestFlowController 写入; 场景进入时恢复;
    /// 报告页「重新探索」清档重来。
    /// </summary>
    public static class SaveStore
    {
        const string k_Quests = "ve.completedQuests";
        const string k_Mastered = "ve.masteredNodes";
        const string k_Challenge = "ve.challenge"; // total*10 + correct
        const string k_Volume = "ve.volume";

        public static void SaveProgress(IReadOnlyList<string> completedQuestIds,
            IEnumerable<string> masteredIds, int challengeTotal, int challengeCorrect)
        {
            PlayerPrefs.SetString(k_Quests, string.Join(",", completedQuestIds));
            PlayerPrefs.SetString(k_Mastered, string.Join(",", masteredIds));
            PlayerPrefs.SetInt(k_Challenge, challengeTotal * 10 + challengeCorrect);
            PlayerPrefs.Save();
        }

        public static string[] CompletedQuests() => Split(PlayerPrefs.GetString(k_Quests));
        public static string[] MasteredNodes() => Split(PlayerPrefs.GetString(k_Mastered));
        public static int ChallengeTotal() => PlayerPrefs.GetInt(k_Challenge) / 10;
        public static int ChallengeCorrect() => PlayerPrefs.GetInt(k_Challenge) % 10;
        public static bool HasSave() => CompletedQuests().Length > 0;

        public static void ClearProgress()
        {
            PlayerPrefs.DeleteKey(k_Quests);
            PlayerPrefs.DeleteKey(k_Mastered);
            PlayerPrefs.DeleteKey(k_Challenge);
            PlayerPrefs.Save();
        }

        public static float Volume => PlayerPrefs.GetFloat(k_Volume, 1f);

        public static void SaveVolume(float value)
        {
            PlayerPrefs.SetFloat(k_Volume, value);
            PlayerPrefs.Save();
        }

        static string[] Split(string csv)
        {
            if (string.IsNullOrEmpty(csv)) return System.Array.Empty<string>();
            return csv.Split(',');
        }
    }
}
