using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>레벨이 오르면 아래 가운데에 새로 열린 것을 그림과 함께 알린다. 게임은 멈추지 않는다.</summary>
    public class LevelUpView : RuntimePanel
    {
        [SerializeField, Tooltip("알림을 보여 주는 시간 (초)")] float seconds = 6;
        GameRoot game;
        RectTransform card, row;
        Text title, body;
        float until;
        readonly Queue<int> levels = new Queue<int>();

        public bool Visible => card && card.gameObject.activeSelf;
        public string Text => title.text + "\n" + body.text + "\n" + string.Join(", ", row.GetComponentsInChildren<Text>().Select(t => t.text));

        public void Initialize(GameRoot root)
        {
            game = root;
            card = Rect("Card", this.root, new Vector2(860, 250), new Vector2(.5f, 0), new Vector2(0, 40)); Img(card, Cream);
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(.3f, .18f, .1f, .3f); sh.effectDistance = new Vector2(0, -6);
            title = Label("Title", card, "", 42, Coral, new Vector2(800, 56)); Anchor(title.rectTransform, new Vector2(.5f, 1), new Vector2(0, -12));
            body = Label("Body", card, "", 26, Soft, new Vector2(800, 36)); Anchor(body.rectTransform, new Vector2(.5f, 1), new Vector2(0, -66));
            row = Rect("Row", card, new Vector2(820, 136), new Vector2(.5f, 0), new Vector2(0, 10));
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 14; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = false; h.childAlignment = TextAnchor.MiddleCenter;
            card.gameObject.SetActive(false);
            game.Profile.LeveledUp += levels.Enqueue;
        }

        void Update()
        {
            if (game == null) return;
            if (Visible && Time.unscaledTime >= until) card.gameObject.SetActive(false);
            if (Visible || levels.Count == 0 || game.Hud.Busy || game.Hud.Tutorial.Running || game.Hud.Bubbles.ToastVisible) return;
            int level = levels.Dequeue();
            var items = Unlocks.At(game.Catalog, level);
            title.text = $"레벨 {level} 달성!";
            body.text = items.Count > 0 ? "새로 열렸어요" : "점장님, 점점 멋져지고 있어요";
            for (int i = row.childCount - 1; i >= 0; i--) { var t = row.GetChild(i); t.SetParent(null); Destroy(t.gameObject); }
            foreach (var item in items)
            {
                var cell = Rect("Item", row, new Vector2(180, 136));
                Icon("Pic", cell, item.icon, Color.white, new Vector2(96, 96), new Vector2(.5f, 1), Vector2.zero);
                Anchor(Label("Name", cell, item.name, 26, Brown, new Vector2(180, 36)).rectTransform, new Vector2(.5f, 0), Vector2.zero);
            }
            card.gameObject.SetActive(true); until = Time.unscaledTime + seconds;
        }
    }
}
