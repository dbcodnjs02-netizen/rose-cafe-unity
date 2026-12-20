using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace RoseCafe
{
    /// <summary>마우스와 터치를 같은 동작(누르기, 끌기, 톡 치기, 확대)으로 바꿔 알려 준다. UI 위에서 시작한 입력은 무시한다.</summary>
    [DefaultExecutionOrder(-50)]
    public class PointerInput : MonoBehaviour
    {
        [SerializeField, Tooltip("이 거리보다 적게 움직이면 톡 친 것으로 본다 (화면 높이 비율)")] float dragThreshold = .012f;
        [SerializeField] float wheelStep = .12f;

        public event Action<Vector2> Pressed;
        public event Action<Vector2, Vector2> Dragged;
        public event Action<Vector2> Released;
        public event Action<Vector2> Tapped;
        /// <summary>(배율, 기준점). 배율이 1보다 크면 확대.</summary>
        public event Action<float, Vector2> Zoomed;

        /// <summary>가구를 끄는 중이라 카메라가 움직이면 안 될 때 true.</summary>
        public bool GestureClaimed { get; private set; }
        public void ClaimGesture() => GestureClaimed = true;

        enum Mode { None, Single, Pinch, Ignored }
        Mode mode;
        bool moved;
        Vector2 start, last;
        float pinchDistance;
        readonly List<Vector2> points = new List<Vector2>(4);
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        void Update()
        {
            ReadPoints();
            if (points.Count >= 2) Pinch();
            else if (points.Count == 1) Single(points[0]);
            else End();
            Wheel();
        }

        void OnDisable() { mode = Mode.None; GestureClaimed = false; }

        void ReadPoints()
        {
            points.Clear();
            var touch = Touchscreen.current;
            if (touch != null)
                foreach (var t in touch.touches)
                {
                    var p = t.phase.ReadValue();
                    if (p == TouchPhase.Began || p == TouchPhase.Moved || p == TouchPhase.Stationary) points.Add(t.position.ReadValue());
                }
            var mouse = Mouse.current;
            if (points.Count == 0 && mouse != null && mouse.leftButton.isPressed) points.Add(mouse.position.ReadValue());
        }

        void Single(Vector2 p)
        {
            switch (mode)
            {
                case Mode.None:
                    if (IsOverUI(p)) { mode = Mode.Ignored; return; }
                    mode = Mode.Single; moved = false; GestureClaimed = false;
                    start = last = p;
                    Pressed?.Invoke(p);
                    break;
                case Mode.Single:
                    if (!moved && (p - start).magnitude < dragThreshold * Screen.height) return;
                    moved = true;
                    if (p != last) { var from = last; last = p; Dragged?.Invoke(from, p); }
                    break;
                // 두 손가락에서 한 손가락으로 줄면 모두 뗄 때까지 기다린다 (화면이 튀지 않게)
                case Mode.Pinch: mode = Mode.Ignored; break;
            }
        }

        void Pinch()
        {
            var a = points[0]; var b = points[1];
            float distance = Mathf.Max(1f, Vector2.Distance(a, b));
            if (mode == Mode.None && (IsOverUI(a) || IsOverUI(b))) mode = Mode.Ignored;
            if (mode == Mode.Ignored) return;
            var center = (a + b) * .5f;
            if (mode != Mode.Pinch)
            {
                if (mode == Mode.Single) Released?.Invoke(last);
                mode = Mode.Pinch; GestureClaimed = false;
            }
            else
            {
                if (!Mathf.Approximately(distance, pinchDistance)) Zoomed?.Invoke(distance / pinchDistance, center);
                if (center != last) Dragged?.Invoke(last, center);
            }
            pinchDistance = distance;
            last = center;
        }

        void End()
        {
            if (mode == Mode.Single)
            {
                if (!moved) Tapped?.Invoke(start);
                Released?.Invoke(last);
            }
            mode = Mode.None;
            GestureClaimed = false;
        }

        void Wheel()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            float y = mouse.scroll.ReadValue().y;
            if (y == 0) return;
            var p = mouse.position.ReadValue();
            if (p.x < 0 || p.y < 0 || p.x > Screen.width || p.y > Screen.height || IsOverUI(p)) return;
            Zoomed?.Invoke(Mathf.Pow(1f + wheelStep, Mathf.Clamp(y, -1f, 1f)), p);
        }

        bool IsOverUI(Vector2 p)
        {
            var es = EventSystem.current;
            if (!es) return false;
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = p }, hits);
            return hits.Count > 0;
        }
    }
}
