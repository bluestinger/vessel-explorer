using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VesselExplorer.Gameplay
{
    /// <summary>知识挑战面板: 题目 + 四选项 + 反馈。</summary>
    public class ChallengePanelUI : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI questionText;
        public TextMeshProUGUI feedbackText;
        public Button[] optionButtons;
        public Button nextButton;
        public ChallengeManager challenge;
        public TutorController tutor;
        public ScoreManager score;

        ChallengeQuestion _current;
        int _picked = -1;

        bool _wired;
        Image[] _optionImages;
        Color[] _optionNormal;

        // E-41: 作答后选项保留, 用颜色标记对错(用户反馈"选择后没有显示"驳回了 E-39 的收起方案)。
        static readonly Color CorrectColor = new(0.30f, 0.70f, 0.40f);
        static readonly Color WrongColor = new(0.82f, 0.36f, 0.32f);
        static readonly Color DimColor = new(0.24f, 0.27f, 0.32f);

        void OnEnable()
        {
            // 面板初始隐藏(构建器 SetActive(false)),Awake 延迟到首次激活才执行 —
            // 接线放在 OnEnable 且只做一次。
            if (_wired) return;
            _wired = true;
            if (challenge != null)
            {
                challenge.QuestionShown += OnQuestionShown;
                challenge.Answered += OnAnswered;
                challenge.ChallengeFinished += OnFinished;
            }
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(() => challenge?.Next());
                nextButton.gameObject.SetActive(false);
            }
            _optionImages = new Image[optionButtons.Length];
            _optionNormal = new Color[optionButtons.Length];
            for (int i = 0; i < optionButtons.Length; i++)
            {
                var index = i;
                optionButtons[i].onClick.AddListener(() =>
                {
                    _picked = index;
                    challenge?.Answer(index);
                });
                _optionImages[i] = optionButtons[i].GetComponent<Image>();
                if (_optionImages[i] != null) _optionNormal[i] = _optionImages[i].color;
            }
        }

        public void Begin()
        {
            if (root != null) root.SetActive(true);
            challenge?.Begin();
        }

        void OnQuestionShown(ChallengeQuestion q)
        {
            _current = q;
            _picked = -1;
            if (questionText != null) questionText.text = q.question;
            if (feedbackText != null) feedbackText.text = "";
            if (nextButton != null)
            {
                var label = nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                    label.text = challenge.CurrentIndex + 1 == challenge.Questions.Count ? "查看学习报告" : "下一题 →";
                nextButton.gameObject.SetActive(false);
            }
            for (int i = 0; i < optionButtons.Length; i++)
            {
                optionButtons[i].gameObject.SetActive(i < q.options.Length);
                if (_optionImages != null && _optionImages[i] != null) _optionImages[i].color = _optionNormal[i];
                var label = optionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.text = $"{(char)('A' + i)}. {q.options[i]}";
            }
        }

        void OnAnswered(bool correct, ChallengeQuestion q)
        {
            if (feedbackText != null)
                feedbackText.text = correct ? "回答正确！" : $"正确答案是 {(char)('A' + q.answerIndex)}。{q.explain}";
            if (!correct) tutor?.SayChallengeWrong();
            // E-41: 选项保留 + 颜色标记(绿=正确项, 红=错选项, 其余置灰);重复点击无害(AwaitingAnswer=false 时 Answer 直接返回)。
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (_optionImages == null || _optionImages[i] == null || !optionButtons[i].gameObject.activeSelf) continue;
                if (i == q.answerIndex) _optionImages[i].color = CorrectColor;
                else if (i == _picked) _optionImages[i].color = WrongColor;
                else _optionImages[i].color = DimColor;
            }
            if (nextButton != null) nextButton.gameObject.SetActive(true);
        }

        void OnFinished(IReadOnlyList<ChallengeQuestion> questions)
        {
            if (root != null) root.SetActive(false);
        }
    }
}
