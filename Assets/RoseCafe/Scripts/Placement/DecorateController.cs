using System;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>꾸미기 모드. 가구를 들고, 칸에 맞춰 옮기고, 돌리고, 놓거나 보관한다.</summary>
    public class DecorateController : MonoBehaviour
    {
        [SerializeField] CafeRoom room;
        [SerializeField] GridView view;
        [SerializeField] IsoCameraController cameraRig;
        [SerializeField] PointerInput pointer;
        [SerializeField] Color validTint = new Color(.62f, 1f, .66f);
        [SerializeField] Color invalidTint = new Color(1f, .50f, .48f);

        PlacedFurniture ghost;     // 손에 든 가구 (미리보기)
        PlacedFurniture moving;    // 옮기는 중인 원래 가구. 새로 놓을 때는 null
        bool dragging;
        Vector3 grabOffset;

        public bool IsEditing { get; private set; }
        public bool IsHolding => ghost;
        public bool IsMovingExisting => moving;
        public FurnitureDefinition HeldDefinition => ghost ? ghost.Definition : null;
        public GridPose HeldPose => ghost ? ghost.Pose : default;
        public PlacementResult HeldResult { get; private set; }

        public event Action StateChanged;

        void OnEnable()
        {
            pointer.Pressed += OnPressed;
            pointer.Dragged += OnDragged;
            pointer.Released += OnReleased;
            pointer.Tapped += OnTapped;
            room.LayoutChanged += RebuildGrid;
        }

        void OnDisable()
        {
            pointer.Pressed -= OnPressed;
            pointer.Dragged -= OnDragged;
            pointer.Released -= OnReleased;
            pointer.Tapped -= OnTapped;
            room.LayoutChanged -= RebuildGrid;
        }

        void RebuildGrid()
        {
            Drop();
            view.Build(room.Grid);
            view.Show(IsEditing);
        }

        public void SetEditing(bool on)
        {
            if (!on) Drop();
            IsEditing = on;
            view.Show(on);
            StateChanged?.Invoke();
        }

        // ---- 들기 ----
        public void BeginNew(FurnitureDefinition def)
        {
            if (!IsEditing || room.StoredCount(def) <= 0) return;
            Drop();
            ghost = room.Spawn(def);
            Show(FindStartPose(def));
        }

        public void BeginMove(PlacedFurniture item)
        {
            if (!IsEditing || !item) return;
            Drop();
            moving = item;
            ghost = room.Spawn(item.Definition);
            moving.gameObject.SetActive(false);
            Show(item.Pose);
        }

        /// <summary>화면 가운데에서 가까운 놓을 수 있는 자리. 없으면 바닥 가운데(빨간색)에서 시작한다.</summary>
        GridPose FindStartPose(FurnitureDefinition def)
        {
            var grid = room.Grid;
            var b = grid.FloorBounds;
            var local = room.transform.InverseTransformPoint(cameraRig.Focus);
            var wanted = grid.LocalToCell(local);
            if (!b.Contains(wanted)) wanted = new Vector2Int(b.x + b.width / 2, b.y + b.height / 2);
            var best = new GridPose(wanted, 0);
            int bestDistance = int.MaxValue;
            foreach (var c in b.allPositionsWithin)
            {
                int distance = (c - wanted).sqrMagnitude;
                if (distance >= bestDistance) continue;
                if (room.Evaluate(def, new GridPose(c, 0)) != PlacementResult.Ok) continue;
                bestDistance = distance;
                best = new GridPose(c, 0);
            }
            return best;
        }

        // ---- 들고 있는 동안 ----
        public void MoveHeldTo(Vector2Int cell)
        {
            if (ghost) Show(new GridPose(cell, ghost.Pose.rotation));
        }

        public void RotateHeld()
        {
            if (!ghost) return;
            // 가운데를 유지하며 돌린다
            var center = room.Grid.AreaCenter(ghost.Area);
            int r = (ghost.Pose.rotation + 1) % 4;
            Show(new GridPose(room.Grid.SnapCell(center, ghost.Definition.size, r), r));
        }

        void Show(GridPose pose)
        {
            ghost.SetPose(room.Grid, pose);
            HeldResult = room.Evaluate(ghost.Definition, pose, moving);
            bool ok = HeldResult == PlacementResult.Ok;
            ghost.SetTint(ok ? validTint : invalidTint);
            view.ShowFootprint(room.Grid, ghost.Area, ok);
            StateChanged?.Invoke();
        }

        // ---- 끝내기 ----
        /// <summary>지금 자리에 놓는다. 놓을 수 없는 자리면 아무 일도 하지 않고 false.</summary>
        public bool Confirm()
        {
            if (!ghost || HeldResult != PlacementResult.Ok) return false;
            var def = ghost.Definition;
            var pose = ghost.Pose;
            var target = moving;
            Drop();
            return target ? room.Move(target, pose) : room.Place(def, pose);
        }

        /// <summary>옮기던 가구를 보관함에 넣는다.</summary>
        public void StoreHeld()
        {
            var target = moving;
            Drop();
            if (target) room.Store(target);
        }

        public void Cancel() => Drop();

        void Drop()
        {
            if (moving) moving.gameObject.SetActive(true);
            if (ghost) Destroy(ghost.gameObject);
            moving = null;
            ghost = null;
            dragging = false;
            view.HideFootprint();
            StateChanged?.Invoke();
        }

        // ---- 손가락/마우스 ----
        void OnPressed(Vector2 screen)
        {
            if (!IsEditing) return;
            var ray = cameraRig.Camera.ScreenPointToRay(screen);
            if (!ghost)
            {
                var hit = Pick(ray);
                if (!hit) return;
                pointer.ClaimGesture(); // 가구를 누르고 끌면 화면 대신 가구가 움직인다
                return;
            }
            if (!IsOnGhost(ray, screen)) return;
            pointer.ClaimGesture();
            StartDrag(screen);
        }

        bool IsOnGhost(Ray ray, Vector2 screen) =>
            ghost.WorldBounds.IntersectRay(ray) || ghost.Area.Contains(room.Grid.LocalToCell(LocalPoint(screen)));

        void StartDrag(Vector2 screen)
        {
            dragging = true;
            grabOffset = room.Grid.AreaCenter(ghost.Area) - LocalPoint(screen);
        }

        void OnDragged(Vector2 from, Vector2 to)
        {
            if (!IsEditing) return;
            if (!ghost && pointer.GestureClaimed)
            {
                var hit = Pick(cameraRig.Camera.ScreenPointToRay(from));
                if (!hit) return;
                BeginMove(hit);
                StartDrag(from);
            }
            if (dragging && ghost) SnapTo(LocalPoint(to) + grabOffset);
        }

        void OnReleased(Vector2 screen) => dragging = false;

        void OnTapped(Vector2 screen)
        {
            if (!IsEditing) return;
            if (ghost) { if (!IsOnGhost(cameraRig.Camera.ScreenPointToRay(screen), screen)) SnapTo(LocalPoint(screen)); }
            else
            {
                var hit = Pick(cameraRig.Camera.ScreenPointToRay(screen));
                if (hit) BeginMove(hit);
            }
        }

        void SnapTo(Vector3 local)
        {
            var cell = room.Grid.SnapCell(local, ghost.Definition.size, ghost.Pose.rotation);
            // 바닥에서 너무 멀리 나가 안 보이게 되지 않도록 한 칸 바깥까지만 따라간다
            var b = room.Grid.FloorBounds;
            var s = GridPose.Rotated(ghost.Definition.size, ghost.Pose.rotation);
            cell.x = Mathf.Clamp(cell.x, b.xMin - 1, b.xMax - s.x + 1);
            cell.y = Mathf.Clamp(cell.y, b.yMin - 1, b.yMax - s.y + 1);
            if (cell != ghost.Pose.cell) MoveHeldTo(cell);
        }

        Vector3 LocalPoint(Vector2 screen) => room.transform.InverseTransformPoint(cameraRig.ScreenToGround(screen));

        PlacedFurniture Pick(Ray ray)
        {
            PlacedFurniture best = null;
            float nearest = float.MaxValue;
            foreach (var p in room.Placed)
                if (p.WorldBounds.IntersectRay(ray, out var d) && d < nearest) { nearest = d; best = p; }
            return best;
        }
    }
}
