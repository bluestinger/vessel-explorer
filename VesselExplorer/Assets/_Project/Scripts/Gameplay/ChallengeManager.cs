using System;
using System.Collections.Generic;
using UnityEngine;
using VesselExplorer.Core;
using VesselExplorer.Data;

namespace VesselExplorer.Gameplay
{
    /// <summary>
    /// 知识挑战状态机 (demo.md 场景4): data-driven questions from
    /// Data/Quests/challenge.json. UI subscribes to QuestionShown / Answered /
    /// ChallengeFinished and drives Answer()/Next().
    /// </summary>
    public class ChallengeManager : MonoBehaviour
    {
        public TextAsset challengeSource;
        public ScoreManager score;

        public event Action<ChallengeQuestion> QuestionShown;
        public event Action<bool, ChallengeQuestion> Answered;
        public event Action<IReadOnlyList<ChallengeQuestion>> ChallengeFinished;

        public IReadOnlyList<ChallengeQuestion> Questions { get; private set; } = Array.Empty<ChallengeQuestion>();
        public int CurrentIndex { get; private set; }
        public int CorrectCount { get; private set; }
        public bool AwaitingAnswer { get; private set; }
        public bool Finished { get; private set; }

        void Start()
        {
            Load(challengeSource != null ? challengeSource.text : null);
        }

        public void Load(string json)
        {
            var data = ChallengeData.FromJson(json);
            Questions = data?.questions ?? new List<ChallengeQuestion>();
            CurrentIndex = 0;
            CorrectCount = 0;
            Finished = false;
        }

        public void Begin()
        {
            CurrentIndex = 0;
            CorrectCount = 0;
            score?.BeginChallenge();
            Finished = false;
            CoreSystems.Ensure().SetState(AppState.ChallengeRoom);
            ShowCurrent();
        }

        void ShowCurrent()
        {
            AwaitingAnswer = true;
            QuestionShown?.Invoke(Questions[CurrentIndex]);
        }

        public void Answer(int optionIndex)
        {
            if (!AwaitingAnswer || Finished || CurrentIndex >= Questions.Count) return;
            AwaitingAnswer = false;
            var q = Questions[CurrentIndex];
            var correct = optionIndex == q.answerIndex;
            if (correct) CorrectCount++;
            score?.RecordChallenge(correct);
            Answered?.Invoke(correct, q);
        }

        public void Next()
        {
            if (Finished) return;
            CurrentIndex++;
            if (CurrentIndex >= Questions.Count)
            {
                Finished = true;
                CoreSystems.Ensure().SetState(AppState.Report);
                EventBus.Publish(new ChallengeFinishedSignal());
                ChallengeFinished?.Invoke(Questions);
            }
            else
            {
                ShowCurrent();
            }
        }
    }
}
