using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    /// <summary>화면 요소를 코드로 만드는 패널의 공통 부품: 둥근 판, 글, 알약 버튼. 크기는 1920x1080 기준.</summary>
    public abstract class RuntimePanel : MonoBehaviour
    {
        [SerializeField] protected Font font;
        [SerializeField] protected Sprite round;

        protected static readonly Color Cream = new Color(1f, .975f, .93f), Brown = new Color(.40f, .27f, .21f), Soft = new Color(.62f, .50f, .43f),
            Coral = new Color(.96f, .58f, .50f), Mint = new Color(.45f, .77f, .67f), Butter = new Color(.97f, .76f, .38f), Grey = new Color(.72f, .64f, .58f),
            Paper = new Color(.99f, .96f, .89f), TornRed = new Color(.86f, .36f, .33f), Lavender = new Color(.60f, .53f, .82f);

        protected RectTransform root => (RectTransform)transform;

        protected RectTransform Dim(string name)
        {
            var p = Stretch(name, root);
            Img(p, new Color(.25f, .16f, .12f, .45f), true).sprite = null;
            return p;
        }
        protected static RectTransform Stretch(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
        protected static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2? anchor = null, Vector2? pos = null)
        {
            var rt = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor ?? new Vector2(.5f, .5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos ?? Vector2.zero;
            return rt;
        }
        protected static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; }
        protected static void Place(Button b, Vector2 anchor, Vector2 pos) => Anchor((RectTransform)b.transform, anchor, pos);
        protected Image Img(RectTransform rt, Color c, bool hit = false)
        {
            var i = rt.gameObject.AddComponent<Image>(); i.sprite = round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.3f; i.color = c; i.raycastTarget = hit;
            return i;
        }
        protected static Image Icon(string name, Transform parent, Sprite sprite, Color c, Vector2 size, Vector2? anchor = null, Vector2? pos = null)
        {
            var i = Rect(name, parent, size, anchor, pos).gameObject.AddComponent<Image>(); i.sprite = sprite; i.color = c; i.raycastTarget = false; i.preserveAspect = true;
            return i;
        }
        /// <summary>둥근 진행 막대. 돌려준 칸의 anchorMax.x가 채운 비율이다 (Gauge로 바꾼다).</summary>
        protected RectTransform GaugeBar(string name, Transform parent, Vector2 size, Color back, Color fill, Vector2? anchor = null, Vector2? pos = null)
        {
            var track = Rect(name, parent, size, anchor, pos); Img(track, back).pixelsPerUnitMultiplier = 84f / size.y;
            var f = Stretch("Fill", track); Img(f, fill).pixelsPerUnitMultiplier = 84f / size.y;
            return f;
        }
        protected static void Gauge(RectTransform fill, float amount)
        {
            fill.gameObject.SetActive(amount > 0);
            var w = ((RectTransform)fill.parent).sizeDelta; // 둥근 끝이 찌그러지지 않게 높이만큼은 남긴다
            fill.anchorMax = new Vector2(Mathf.Max(Mathf.Clamp01(amount), w.y / w.x), 1); fill.offsetMin = fill.offsetMax = Vector2.zero;
        }
        protected Text Label(string name, Transform parent, string text, int size, Color color, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, box);
            var t = rt.gameObject.AddComponent<Text>(); t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.15f;
            return t;
        }
        protected static void Shadowed(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .35f); s.effectDistance = new Vector2(0, -3); }
        protected Button Pill(string name, Transform parent, string title, Color color, Vector2 size)
        {
            var rt = Rect(name, parent, size);
            var bg = Img(rt, color, true);
            var t = Label("Title", rt, title, 34, color == Paper ? Brown : Color.white, size);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var cb = b.colors; cb.pressedColor = new Color(.86f, .86f, .86f); cb.disabledColor = new Color(.8f, .8f, .8f, .5f); cb.fadeDuration = .06f; b.colors = cb;
            return b;
        }
    }
}
