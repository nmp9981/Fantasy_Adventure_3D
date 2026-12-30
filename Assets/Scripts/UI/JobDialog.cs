using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.UI
{
    /// <summary>
    /// 전직관과의 대화창(퀘스트 대화창과 같은 틀). 직업 목록에서 하나를 고른 뒤 "수락하기"를 눌러야 전직한다.
    /// </summary>
    public class JobDialog : QuestDialog
    {
        /// <summary>고를 수 있는 직업 하나.</summary>
        public readonly struct Choice
        {
            public readonly string Id, Name;
            public Choice(string id, string name) { Id = id; Name = name; }
        }

        readonly PlayerStats _player;
        readonly List<Choice> _choices = new List<Choice>();
        GUIStyle _link;

        /// <summary>지금 고를 수 있는 직업. 전직할 수 없으면 비어 있다.</summary>
        public IReadOnlyList<Choice> Choices => _choices;
        /// <summary>목록에서 골라 확인을 기다리는 직업. 고르기 전이면 null.</summary>
        public Choice? Picked { get; private set; }

        public JobDialog(QuestNpc npc, PlayerStats player) : base(npc)
        {
            _player = player;
            if (!player.CanAdvance) return;
            if (player.Tier == 0)
                _choices.AddRange(player.Db.classes
                    .FindAll(c => c.id != player.Db.startClass && player.Level >= player.Db.FirstJobLevel(c))
                    .ConvertAll(c => new Choice(c.id, c.name)));
            else
                _choices.AddRange(player.Class.jobs.ConvertAll(j => new Choice(j.id, j.name)));
        }

        /// <summary>지금 하는 말.</summary>
        public string Words
        {
            get
            {
                if (Picked != null) return $"'{Picked.Value.Name}'의 길을 걷겠느냐?";
                if (_choices.Count > 0) return _player.Tier == 0 ? "어떤 길을 걷고 싶으냐?" : "이제 더 깊은 길을 골라라.";
                if (_player.Tier == 0) return $"Lv.{_player.Db.firstJobLevel}(매지션은 Lv.{_player.Db.LowestFirstJobLevel})에 다시 오너라.";
                if (_player.Tier == 1) return $"Lv.{_player.Db.secondJobLevel} 이 되면 다시 찾아오너라.";
                return "지금은 더 가르칠 것이 없다.";
            }
        }

        public void Pick(int index)
        {
            if (index >= 0 && index < _choices.Count) Picked = _choices[index];
        }

        public void Back() => Picked = null;

        /// <summary>고른 직업으로 전직한다.</summary>
        public bool Confirm()
        {
            if (Picked == null) return false;
            return _player.Tier == 0 ? _player.AdvanceFirst(Picked.Value.Id) : _player.AdvanceSecond(Picked.Value.Id);
        }

        public override bool Draw(QuestLog log, float screenWidth)
        {
            var panel = DrawFrame(screenWidth, Picked != null ? "quest_talk" : "quest_wait");
            if (_link == null)
            {
                _link = new GUIStyle(TextStyle) { fontSize = 19 };
                _link.normal.textColor = new Color(0.1f, 0.3f, 0.75f);
                _link.hover.textColor = new Color(0.85f, 0.35f, 0.05f);
            }
            GUI.Label(At(panel, 130, 35, 290, 18), Words, TextStyle);

            if (Picked == null)
            {
                for (int i = 0; i < _choices.Count; i++)
                    if (GUI.Button(At(panel, 136, 60 + i * 17, 200, 16), "▶ " + _choices[i].Name, _link)) Pick(i);
            }
            else
            {
                if (GUI.Button(At(panel, 136, 111, 90, 17), "◀ 다시 고르기", _link)) Back();
                else if (GUI.Button(At(panel, 360, 111, 53, 17), GUIContent.none, GUIStyle.none)) return !Confirm();
            }
            return !StopClicked(panel);
        }
    }
}
