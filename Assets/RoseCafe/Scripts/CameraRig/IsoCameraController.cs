using UnityEngine;

namespace RoseCafe
{
    /// <summary>방향이 고정된 직교 카메라. 화면 이동과 확대·축소, 범위 제한만 맡는다.</summary>
    public class IsoCameraController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] PointerInput pointer;
        [Header("방향 (Blender 기준 카메라에서 가져온 값)")]
        [SerializeField] float elevation = 35.0477f;
        [SerializeField] float azimuth = -45f;
        [SerializeField] float distance = 45f;
        [Header("처음 화면")]
        [SerializeField] Vector3 startFocus = new Vector3(3.45f, 0f, -3.1f);
        [SerializeField] float startSize = 8f;
        [Header("제한")]
        [SerializeField] float minSize = 3.5f;
        [SerializeField] float maxSize = 14f;
        [SerializeField, Tooltip("화면 가운데가 갈 수 있는 땅 위의 범위 (x, z)")] Rect bounds = new Rect(-5f, -9f, 18f, 15f);
        [SerializeField, Tooltip("많이 축소하면 화면 가운데가 이 자리로 모여 동네 전체가 보인다")] Vector3 overviewFocus = new Vector3(-6.0f, 0f, 7.6f);
        [SerializeField, Tooltip("이 배율부터 overviewFocus 쪽으로 모이기 시작한다")] float overviewFrom = 9.5f;
        [SerializeField, Tooltip("가장 멀리 축소했을 때 overviewFocus에서 벗어날 수 있는 거리")] float overviewSlack = 1.5f;
        [SerializeField, Tooltip("이보다 좁은 화면(태블릿)에서는 가로로 보이는 폭을 유지한다")] float referenceAspect = 16f / 9f;

        float size;

        public Camera Camera => cam;
        public Vector3 Focus { get; private set; }
        public float Size => size;
        public float MinSize => minSize;
        public float MaxSize => maxSize;
        public Rect Bounds => bounds;

        void Awake() => ResetView();

        void OnEnable() { pointer.Dragged += OnDragged; pointer.Zoomed += ZoomAt; }
        void OnDisable() { pointer.Dragged -= OnDragged; pointer.Zoomed -= ZoomAt; }

        /// <summary>화면 비율이 바뀌어도(회전, 폴더블) 매 프레임 맞춘다.</summary>
        void LateUpdate() => Apply();

        public void ResetView()
        {
            Focus = startFocus;
            size = startSize;
            Apply();
        }

        /// <summary>맵 블록이 열리면 이동 범위를 넓힌다.</summary>
        public void SetBounds(Rect value) { bounds = value; MoveFocus(Focus); }

        public void MoveFocus(Vector3 target)
        {
            var b = EffectiveBounds;
            Focus = new Vector3(Mathf.Clamp(target.x, b.xMin, b.xMax), 0, Mathf.Clamp(target.z, b.yMin, b.yMax));
            Apply();
        }

        /// <summary>지금 배율에서 화면 가운데가 갈 수 있는 범위. 축소할수록 overviewFocus 둘레로 좁아진다.</summary>
        public Rect EffectiveBounds
        {
            get
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(overviewFrom, maxSize, size));
                var o = new Vector2(Mathf.Clamp(overviewFocus.x, bounds.xMin, bounds.xMax), Mathf.Clamp(overviewFocus.z, bounds.yMin, bounds.yMax));
                var tight = Rect.MinMaxRect(o.x - overviewSlack, o.y - overviewSlack, o.x + overviewSlack, o.y + overviewSlack);
                return Rect.MinMaxRect(Mathf.Lerp(bounds.xMin, Mathf.Max(bounds.xMin, tight.xMin), t), Mathf.Lerp(bounds.yMin, Mathf.Max(bounds.yMin, tight.yMin), t),
                    Mathf.Lerp(bounds.xMax, Mathf.Min(bounds.xMax, tight.xMax), t), Mathf.Lerp(bounds.yMax, Mathf.Min(bounds.yMax, tight.yMax), t));
            }
        }

        public void ZoomAt(float factor, Vector2 screen)
        {
            var before = ScreenToGround(screen);
            size = Mathf.Clamp(size / Mathf.Max(.01f, factor), minSize, maxSize);
            Apply();
            MoveFocus(Focus + before - ScreenToGround(screen)); // 가리킨 곳이 제자리에 있게
        }

        public Vector3 ScreenToGround(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            return ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
        }

        void OnDragged(Vector2 from, Vector2 to)
        {
            if (!pointer.GestureClaimed) MoveFocus(Focus + ScreenToGround(from) - ScreenToGround(to));
        }

        void Apply()
        {
            cam.orthographic = true;
            cam.orthographicSize = size * Mathf.Max(1f, referenceAspect / Mathf.Max(.1f, cam.aspect));
            var rotation = Quaternion.Euler(elevation, azimuth, 0);
            cam.transform.SetPositionAndRotation(Focus - rotation * Vector3.forward * distance, rotation);
        }

#if UNITY_EDITOR
        void OnValidate() { if (cam && !Application.isPlaying) { Focus = startFocus; size = startSize; Apply(); } }
#endif
    }
}
