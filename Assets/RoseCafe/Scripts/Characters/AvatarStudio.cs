using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RoseCafe
{
    /// <summary>
    /// 화면 밖의 작은 촬영장. 내 캐릭터를 RenderTexture로 찍는다.
    /// - 캐릭터 만들기 화면의 미리보기 (Live, 돌려 볼 수 있다)
    /// - 책 속 무대에 세울 그림 (Snapshot, 생김새와 표정마다 한 번 찍어 둔다)
    /// 해는 매장과 같은 것을 쓰므로, 캐릭터가 늘 해를 바라보게 촬영장을 돌려 둔다.
    /// </summary>
    public class AvatarStudio : MonoBehaviour
    {
        [SerializeField] PipAppearance model;
        [SerializeField] Camera cam;
        [SerializeField] Vector2Int liveSize = new Vector2Int(640, 800);
        [SerializeField] Vector2Int snapSize = new Vector2Int(528, 672);

        readonly Dictionary<string, Sprite> snaps = new Dictionary<string, Sprite>();
        RenderTexture live;
        CharacterLook look = new CharacterLook();
        float yaw;

        public RenderTexture Live => live;
        public PipAppearance Model => model;
        public CharacterLook Look => look;

        void Awake()
        {
            cam.enabled = false;
            live = new RenderTexture(liveSize.x, liveSize.y, 24, RenderTextureFormat.ARGB32) { name = "Avatar Live", antiAliasing = 4 };
            var sun = RenderSettings.sun;
            if (sun) { var f = -sun.transform.forward; f.y = 0; if (f.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(f); } // 캐릭터가 해를 바라본다
            model.Apply(look);
        }

        public void SetLook(CharacterLook value) { look = value.Clamped(); model.Apply(look); }

        /// <summary>미리보기를 켜고 끈다. 켜져 있는 동안 매 프레임 찍는다.</summary>
        public void SetLive(bool on)
        {
            cam.targetTexture = on ? live : null;
            cam.enabled = on;
            if (!on) { yaw = 0; model.transform.localRotation = Quaternion.identity; }
        }

        public void Spin(float degrees) { yaw += degrees; model.transform.localRotation = Quaternion.Euler(0, yaw, 0); }

        /// <summary>지금 생김새에 표정만 바꿔 한 장 찍는다. 같은 조합은 다시 찍지 않는다.</summary>
        public Sprite Snapshot(string face = "") => Shot(look.WithFace(face), Framing.Body, snapSize);

        /// <summary>아무 생김새나 정해진 구도로 찍는다 (캐릭터 만들기의 선택지 그림, 손님 얼굴). 같은 조합은 다시 찍지 않는다.</summary>
        public Sprite Thumbnail(CharacterLook shot, Framing framing, int size = 256) => Shot(shot.Clamped(), framing, framing == Framing.Body ? new Vector2Int(size * 5 / 8, size) : new Vector2Int(size, size));

        /// <summary>전신, 머리(머리 모양이 다 보이게), 얼굴(눈과 입이 크게)</summary>
        public enum Framing { Body, Head, Face }

        Sprite Shot(CharacterLook shot, Framing framing, Vector2Int size)
        {
            var key = $"{shot.Key}/{framing}/{size.x}x{size.y}";
            if (snaps.TryGetValue(key, out var s) && s) return s;
            if (baseSize <= 0) { baseSize = cam.orthographicSize; basePos = cam.transform.localPosition; }
            var rt = RenderTexture.GetTemporary(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            var keepTarget = cam.targetTexture; var keepRot = model.transform.localRotation; bool keepOn = cam.enabled;
            model.transform.localRotation = Quaternion.identity;
            model.Apply(shot);
            // 구도: 키 H = baseSize / .55 (빌더가 전신이 들어가게 맞춘 값)
            float h = baseSize / .55f;
            var (center, half) = framing == Framing.Head ? (.74f, .29f) : framing == Framing.Face ? (.69f, .19f) : (basePos.y / h, .55f);
            cam.orthographicSize = h * half;
            cam.transform.localPosition = new Vector3(basePos.x, h * center, basePos.z);
            cam.aspect = size.x / (float)size.y;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else { cam.targetTexture = rt; cam.Render(); }
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false) { name = "Avatar " + key, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            cam.orthographicSize = baseSize; cam.transform.localPosition = basePos; cam.ResetAspect();
            cam.targetTexture = keepTarget; cam.enabled = keepOn;
            model.transform.localRotation = keepRot;
            model.Apply(look);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 0), 100);
            snaps[key] = s;
            return s;
        }
        float baseSize; Vector3 basePos;

        void OnDestroy() { if (live) live.Release(); }
    }
}
