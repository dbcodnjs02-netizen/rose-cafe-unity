using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>플레이어 매장. 어떤 가구가 어디에 있는지를 책임진다. 편집 조작은 DecorateController가 맡는다.</summary>
    public class CafeRoom : MonoBehaviour
    {
        [SerializeField] Transform furnitureRoot;
        [SerializeField] Transform shellRoot;

        readonly List<PlacedFurniture> placed = new List<PlacedFurniture>();
        readonly Dictionary<string, int> owned = new Dictionary<string, int>();
        int nextId = 1;

        public CafeLayoutDefinition Layout { get; private set; }
        public CafeGrid Grid { get; private set; }
        public IReadOnlyList<PlacedFurniture> Placed => placed;

        /// <summary>가구가 놓이거나, 옮겨지거나, 보관되었을 때.</summary>
        public event Action Changed;
        /// <summary>매장 모양이 바뀌었을 때 (확장).</summary>
        public event Action LayoutChanged;

        // ---- 매장 모양 ----
        /// <summary>매장 단계를 바꾼다. 새 모양에 맞지 않는 가구는 보관함으로 돌아간다.</summary>
        public void ApplyLayout(CafeLayoutDefinition layout)
        {
            var before = Export();
            ClearInstances();
            if (Layout != null && layout.shellPrefab && layout != Layout)
            {
                for (int i = shellRoot.childCount - 1; i >= 0; i--) Destroy(shellRoot.GetChild(i).gameObject);
                Instantiate(layout.shellPrefab, shellRoot, false);
            }
            Layout = layout;
            Grid = new CafeGrid(layout);
            foreach (var (def, pose) in before) TryPlace(def, pose, false);
            LayoutChanged?.Invoke();
        }

        // ---- 보유 개수 ----
        public void SetOwned(string id, int count) => owned[id] = Mathf.Max(0, count);
        public int OwnedCount(FurnitureDefinition def) => owned.TryGetValue(def.id, out var n) ? n : 0;
        public int StoredCount(FurnitureDefinition def)
        {
            int used = 0;
            foreach (var p in placed) if (p.Definition == def) used++;
            return Mathf.Max(0, OwnedCount(def) - used);
        }

        // ---- 배치 ----
        public PlacementResult Evaluate(FurnitureDefinition def, GridPose pose, PlacedFurniture moving = null) =>
            Grid.Evaluate(def.size, pose, def.needsAccess, moving ? moving.InstanceId : 0);

        public PlacedFurniture Place(FurnitureDefinition def, GridPose pose) =>
            StoredCount(def) > 0 ? TryPlace(def, pose, true) : null;

        PlacedFurniture TryPlace(FurnitureDefinition def, GridPose pose, bool notify)
        {
            if (Evaluate(def, pose) != PlacementResult.Ok) return null;
            var item = Spawn(def);
            item.Setup(def, nextId++);
            item.SetPose(Grid, pose);
            Grid.Add(item.InstanceId, def.size, pose, def.needsAccess);
            placed.Add(item);
            if (notify) Changed?.Invoke();
            return item;
        }

        public bool Move(PlacedFurniture item, GridPose pose)
        {
            if (Evaluate(item.Definition, pose, item) != PlacementResult.Ok) return false;
            item.SetPose(Grid, pose);
            Grid.Add(item.InstanceId, item.Definition.size, pose, item.Definition.needsAccess);
            Changed?.Invoke();
            return true;
        }

        /// <summary>가구를 보관함으로 되돌린다.</summary>
        public void Store(PlacedFurniture item)
        {
            if (!placed.Remove(item)) return;
            Grid.Remove(item.InstanceId);
            Destroy(item.gameObject);
            Changed?.Invoke();
        }

        /// <summary>배치 미리보기처럼 아직 놓이지 않은 가구를 만든다.</summary>
        public PlacedFurniture Spawn(FurnitureDefinition def)
        {
            var go = Instantiate(def.prefab, furnitureRoot, false);
            go.name = def.id;
            var item = go.GetComponent<PlacedFurniture>();
            if (!item) item = go.AddComponent<PlacedFurniture>();
            item.Setup(def, 0);
            return item;
        }

        // ---- 저장 ----
        public List<(FurnitureDefinition def, GridPose pose)> Export()
        {
            var list = new List<(FurnitureDefinition, GridPose)>();
            foreach (var p in placed) list.Add((p.Definition, p.Pose));
            return list;
        }

        /// <summary>저장된 배치를 되살린다. 놓을 수 없게 된 가구 수를 돌려주며, 그 가구는 보관함에 남는다.</summary>
        public int Import(IEnumerable<(FurnitureDefinition def, GridPose pose)> items)
        {
            ClearInstances();
            int skipped = 0;
            foreach (var (def, pose) in items)
                if (StoredCount(def) <= 0 || !TryPlace(def, pose, false)) skipped++;
            return skipped;
        }

        void ClearInstances()
        {
            foreach (var p in placed)
            {
                Grid?.Remove(p.InstanceId);
                if (p) Destroy(p.gameObject);
            }
            placed.Clear();
        }
    }
}
