using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.UI
{
    /// <summary>
    /// 교관과의 대화창. 목표를 채운 퀘스트가 있으면 보상을, 없으면 새로 맡길 퀘스트를 말한다.
    /// 둘 다 없으면 남은 일을 알려 준다.
    /// </summary>
    public class QuestDialog
    {
        /// <summary>틀 그림(438 × 170)을 몇 배로 그리는가(1024 높이 기준).</summary>
        const float Scale = 1.7f;
        const float FrameW = 438f, FrameH = 170f;

        public enum Kind { Offer, Reward, Wait }

        public QuestNpc Npc { get; private set; }
        public Kind Mode { get; private set; }
        /// <summary>지금 이야기하는 퀘스트. 할 말만 있으면 null.</summary>
        public QuestData Quest { get; private set; }
        public string Line { get; private set; }

        GameObject _studio;
        RenderTexture _face;
        GUIStyle _text;

        public QuestDialog(QuestNpc npc, QuestLog log) : this(npc) => Choose(log);

        /// <summary>초상화만 준비한 창. 할 말은 물려받은 쪽이 정한다.</summary>
        protected QuestDialog(QuestNpc npc)
        {
            Npc = npc;
            _studio = new GameObject("QuestPortrait");
            var who = new GameObject("PortraitTrainer");
            who.transform.SetParent(_studio.transform, false);
            who.transform.position = new Vector3(40f, -500f, 0f);
            QuestNpc.Dress(who, npc.jobMaster);
            _face = Portrait.Shoot(_studio.transform, who.transform);
        }

        void Choose(QuestLog log)
        {
            var quests = log.Db.quests;
            if ((Quest = quests.Find(q => log.StateOf(q) == QuestState.Ready)) != null) { Mode = Kind.Reward; Line = Quest.done; return; }
            if ((Quest = quests.Find(q => log.StateOf(q) == QuestState.Available)) != null) { Mode = Kind.Offer; Line = Quest.offer; return; }
            Mode = Kind.Wait;
            Quest = quests.Find(q => log.StateOf(q) == QuestState.Active);
            Line = Quest != null ? $"'{Quest.name}' 는 아직이구나. 마저 잡고 와." : "지금은 맡길 일이 없다. 더 강해져서 다시 와라.";
        }

        /// <summary>수락하기. 퀘스트를 받거나 보상을 받는다. 창을 닫아야 하면 true.</summary>
        public bool Accept(QuestLog log)
        {
            if (Mode == Kind.Offer) return log.Accept(Quest);
            return Mode == Kind.Reward && log.Complete(Quest);
        }

        public void Close()
        {
            if (_studio != null) Object.Destroy(_studio);
            _studio = null;
            if (_face != null) { _face.Release(); Object.Destroy(_face); }
            _face = null;
        }

        public static Rect PanelRect(float screenWidth) =>
            new Rect(Mathf.Round((screenWidth - FrameW * Scale) / 2f), 330f, FrameW * Scale, FrameH * Scale);

        protected static Rect At(Rect panel, float x, float y, float w, float h) =>
            new Rect(panel.x + x * Scale, panel.y + y * Scale, w * Scale, h * Scale);

        /// <summary>창을 그린다. 수락하거나 그만하기를 누르면 false.</summary>
        public virtual bool Draw(QuestLog log, float screenWidth)
        {
            var panel = DrawFrame(screenWidth, Mode == Kind.Reward ? "quest_reward" : Mode == Kind.Offer ? "quest_talk" : "quest_wait");
            GUI.Label(At(panel, 130, 35, 290, 18), Line, _text);
            if (Mode == Kind.Reward)
            {
                GUI.Label(At(panel, 196, 76, 150, 16), $"{Quest.exp} exp", _text);
                GUI.Label(At(panel, 196, 92, 150, 16), $"{Quest.meso} 메소", _text);
            }

            // 단추 그림은 틀에 있으므로 누르는 자리만 둔다.
            if (Mode != Kind.Wait && GUI.Button(At(panel, 360, 111, 53, 17), GUIContent.none, GUIStyle.none))
                return !Accept(log);
            return !StopClicked(panel);
        }

        /// <summary>틀과 초상화를 그리고 창의 자리를 돌려준다.</summary>
        protected Rect DrawFrame(float screenWidth, string picture)
        {
            if (_text == null)
            {
                _text = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
                _text.normal.textColor = _text.hover.textColor = new Color(0.16f, 0.16f, 0.16f);
            }
            var panel = PanelRect(screenWidth);
            var frame = ItemUi.Icon(picture);
            if (frame != null) GUI.DrawTexture(panel, frame);
            if (_face != null) GUI.DrawTexture(At(panel, 30, 36, 76, 86), _face);
            return panel;
        }

        protected GUIStyle TextStyle => _text;

        /// <summary>"대화 그만하기"를 눌렀는가.</summary>
        protected static bool StopClicked(Rect panel) => GUI.Button(At(panel, 361, 152, 70, 15), GUIContent.none, GUIStyle.none);
    }
}
