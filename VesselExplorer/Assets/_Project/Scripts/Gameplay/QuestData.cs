using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace VesselExplorer.Gameplay
{
    public class QuestDefinition
    {
        public string id;
        public string title;
        public string hint;
        public string targetType; // SELECT_ENTITY | EXERCISE
        public string targetId;
    }

    public class QuestChainData
    {
        public List<QuestDefinition> quests;
        public static QuestChainData FromJson(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<QuestChainData>(json);
    }

    public class ChallengeQuestion
    {
        public string id;
        public string question;
        public string[] options;
        public int answerIndex;
        public string explain;
        public string review;
    }

    public class ChallengeData
    {
        public List<ChallengeQuestion> questions;
        public static ChallengeData FromJson(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<ChallengeData>(json);
    }

    public class TutorLinesData
    {
        public Dictionary<string, string> lines;
        public static TutorLinesData FromJson(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<TutorLinesData>(json);
    }

    /// <summary>实验B 达成信号(运动刺激滑杆过半), 由 PhysioExperimentController 发布。</summary>
    public struct ExerciseTrialCompleted { }
}
