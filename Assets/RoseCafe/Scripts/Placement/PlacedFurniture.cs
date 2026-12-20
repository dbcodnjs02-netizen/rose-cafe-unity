using UnityEngine;

namespace RoseCafe
{
    /// <summary>가구 프리팹의 맨 위 컴포넌트. 놓이면 CafeRoom이 정보를 채운다.</summary>
    public class PlacedFurniture : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        Renderer[] renderers;
        MaterialPropertyBlock block;

        public FurnitureDefinition Definition { get; private set; }
        public GridPose Pose { get; private set; }
        public int InstanceId { get; private set; }
        public RectInt Area => CafeGrid.Area(Definition.size, Pose);

        Renderer[] Renderers => renderers ??= GetComponentsInChildren<Renderer>(true);

        public void Setup(FurnitureDefinition definition, int instanceId) { Definition = definition; InstanceId = instanceId; }

        public void SetPose(CafeGrid grid, GridPose pose)
        {
            Pose = pose;
            transform.localPosition = grid.AreaCenter(Area);
            transform.localRotation = Quaternion.Euler(0, pose.rotation * 90f, 0);
        }

        public void SetTint(Color? tint)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var r in Renderers)
            {
                if (tint == null) { r.SetPropertyBlock(null); continue; }
                block.SetColor(BaseColor, tint.Value);
                r.SetPropertyBlock(block);
            }
        }

        public Bounds WorldBounds
        {
            get
            {
                var b = Renderers[0].bounds;
                for (int i = 1; i < Renderers.Length; i++) b.Encapsulate(Renderers[i].bounds);
                return b;
            }
        }
    }
}
