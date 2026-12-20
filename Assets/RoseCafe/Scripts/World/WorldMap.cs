using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>블록 단위 맵. 블록을 열면 프리팹을 놓고 카메라 이동 범위를 넓힌다.</summary>
    public class WorldMap : MonoBehaviour
    {
        [SerializeField, Tooltip("블록 사이 간격 (x, z)")] Vector2 blockSize = new Vector2(36f, 24f);
        [SerializeField, Tooltip("씬에 미리 놓아 둔 시작 블록")] MapBlockDefinition homeDefinition;
        [SerializeField] MapBlock homeBlock;

        readonly Dictionary<Vector2Int, MapBlock> loaded = new Dictionary<Vector2Int, MapBlock>();
        IsoCameraController cameraRig;
        Rect bounds;

        public IReadOnlyDictionary<Vector2Int, MapBlock> Loaded => loaded;
        public MapBlock HomeBlock => homeBlock;

        public void Initialize(IsoCameraController rig)
        {
            cameraRig = rig;
            loaded[homeDefinition.coordinate] = homeBlock;
            bounds = WorldBounds(homeDefinition);
            cameraRig.SetBounds(bounds);
        }

        public MapBlock Unlock(MapBlockDefinition definition)
        {
            if (loaded.TryGetValue(definition.coordinate, out var existing)) return existing;
            var offset = definition.coordinate - homeDefinition.coordinate;
            var go = Instantiate(definition.prefab, transform, false);
            go.transform.localPosition = new Vector3(offset.x * blockSize.x, 0, offset.y * blockSize.y);
            var block = go.GetComponent<MapBlock>();
            loaded[definition.coordinate] = block;
            var add = WorldBounds(definition);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, add.xMin), Mathf.Min(bounds.yMin, add.yMin),
                Mathf.Max(bounds.xMax, add.xMax), Mathf.Max(bounds.yMax, add.yMax));
            cameraRig.SetBounds(bounds);
            return block;
        }

        Rect WorldBounds(MapBlockDefinition d)
        {
            var offset = d.coordinate - homeDefinition.coordinate;
            var r = d.cameraBounds;
            r.position += new Vector2(offset.x * blockSize.x, offset.y * blockSize.y);
            return r;
        }
    }
}
