using NUnit.Framework;
using UnityEngine;
using VesselExplorer.EditorTools;
using VesselExplorer.Gameplay;

namespace VesselExplorer.Tests
{
    public class Phase5DataTests
    {
        [Test]
        public void QuestChain_Parses_WithFiveQuests()
        {
            var chain = QuestChainData.FromJson(MedicalDataContent.QuestChainJson);
            Assert.NotNull(chain);
            Assert.AreEqual(5, chain.quests.Count);
            Assert.AreEqual("plaque", chain.quests[0].targetId);
            CollectionAssert.AreEquivalent(
                new[] { "SELECT_ENTITY", "EXERCISE" },
                new[] { chain.quests[0].targetType, chain.quests[4].targetType });
        }

        [Test]
        public void Challenge_Parses_ThreeValidQuestions()
        {
            var data = ChallengeData.FromJson(MedicalDataContent.ChallengeJson);
            Assert.NotNull(data);
            Assert.AreEqual(3, data.questions.Count);
            foreach (var q in data.questions)
            {
                Assert.AreEqual(4, q.options.Length, $"{q.id} 应有 4 个选项");
                Assert.GreaterOrEqual(q.answerIndex, 0);
                Assert.Less(q.answerIndex, 4);
                Assert.IsNotEmpty(q.explain, $"{q.id} 缺少解释文本");
                Assert.IsNotEmpty(q.review, $"{q.id} 缺少报告回顾");
            }
        }

        [Test]
        public void TutorLines_ContainFlowKeys()
        {
            var lines = TutorLinesData.FromJson(MedicalDataContent.TutorLinesJson);
            Assert.NotNull(lines);
            CollectionAssert.Contains(lines.lines.Keys, "welcome");
            CollectionAssert.Contains(lines.lines.Keys, "challenge_intro");
            CollectionAssert.Contains(lines.lines.Keys, "report");
            CollectionAssert.Contains(lines.lines.Keys, "done_q_demo");
        }
    }

    public class Phase5LogicTests
    {
        GameObject _go;

        [SetUp]
        public void SetUp() { EventBusClear(); _go = new GameObject("QuestTest"); }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_go); EventBusClear(); }

        static void EventBusClear() => VesselExplorer.Core.EventBus.Clear();

        [Test]
        public void QuestManager_AdvancesOnEntitySelection()
        {
            var quests = _go.AddComponent<QuestManager>();
            quests.Load(MedicalDataContent.QuestChainJson);

            Assert.AreEqual("q_plaque", quests.Current.id);
            quests.Satisfy("plaque");
            Assert.AreEqual(1, quests.CompletedCount);
            Assert.AreEqual("q_ldl", quests.Current.id);
            // 无关信号不推进
            quests.Satisfy("pcsk9");
            Assert.AreEqual("q_ldl", quests.Current.id);
        }

        [Test]
        public void QuestManager_ExerciseQuestSatisfiedByTrialSignal()
        {
            var quests = _go.AddComponent<QuestManager>();
            quests.Load(MedicalDataContent.QuestChainJson);
            for (int i = 0; i < 4; i++) quests.Satisfy(QuestTargetOf(i));
            Assert.AreEqual("q_exercise", quests.Current.id);
            quests.Satisfy("__exercise__");
            Assert.IsTrue(quests.AllDone);
            Assert.AreEqual(5, quests.CompletedCount);
        }

        [Test]
        public void ChallengeManager_ScoresAnswers()
        {
            var score = _go.AddComponent<ScoreManager>();
            var challenge = _go.AddComponent<ChallengeManager>();
            challenge.score = score;
            challenge.Load(MedicalDataContent.ChallengeJson);
            challenge.Begin();

            var q0 = challenge.Questions[0];
            challenge.Answer(q0.answerIndex);          // 答对
            challenge.Next();
            var q1 = challenge.Questions[1];
            challenge.Answer((q1.answerIndex + 1) % 4); // 答错
            challenge.Next();
            var q2 = challenge.Questions[2];
            challenge.Answer(q2.answerIndex);           // 答对
            challenge.Next();

            Assert.IsTrue(challenge.Finished);
            Assert.AreEqual(2, challenge.CorrectCount);
            Assert.AreEqual(3, score.ChallengeTotal);
            Assert.AreEqual(2, score.ChallengeCorrect);
            score.AddMastered("ldl_particle");
            challenge.Begin();
            Assert.AreEqual(0, score.ChallengeTotal);
            Assert.AreEqual(0, score.ChallengeCorrect);
            Assert.IsTrue(score.MasteredIds.Contains("ldl_particle"));
            challenge.Answer(q0.answerIndex);
            Assert.AreEqual(1, score.ChallengeTotal);
            Assert.AreEqual(1, score.ChallengeCorrect);
        }

        [Test]
        public void ScoreManager_TracksQuestsAndMasteredNodes()
        {
            var score = _go.AddComponent<ScoreManager>();
            VesselExplorer.Core.EventBus.Publish(new QuestCompletedSignal { Id = "q_plaque" });
            VesselExplorer.Core.EventBus.Publish(new VesselExplorer.Medical.MedicalObjectSelected
            {
                EntityId = "ldl_particle",
            });
            Assert.AreEqual(1, score.QuestsCompleted);
            CollectionAssert.AreEquivalent(new[] { "q_plaque", "ldl_particle" }, score.MasteredIds);
        }

        static string QuestTargetOf(int index)
        {
            var chain = QuestChainData.FromJson(MedicalDataContent.QuestChainJson);
            var q = chain.quests[index];
            return q.targetType == "EXERCISE" ? "__exercise__" : q.targetId;
        }
    }
}
