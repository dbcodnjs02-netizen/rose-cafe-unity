# Rose Cafe (Unity)

강변 카페 경영 게임의 초기 프로젝트. Unity 6000.6.9f1, URP 17.6, 새 Input System.

## 폴더
- `Assets/RoseCafe/Scripts` 게임 코드: `Data`(ScriptableObject) `Grid` `Placement` `Save` `CameraRig` `Controls` `World` `Characters` `UI` `Core`
- `Assets/RoseCafe/Models`, `Textures/Palette.png`, `Data/SceneLayout.json`: `Tools/export_game.py`가 Blender 원본에서 만든다. 원본은 읽기만 한다.
- `Assets/RoseCafe/Editor/ProjectBuilder.cs`: 위 모델로 재질, 프리팹, 데이터, `Scenes/Main.unity`를 만든다. 손으로 고친 프리팹과 씬을 덮어쓴다.
- `Assets/RoseCafe/Tests`: EditMode(규칙·저장), PlayMode(실제 씬 조작)

## 실행용 사본
Unity는 WSL 경로(`\\wsl.localhost`)의 프로젝트를 안정적으로 열지 못한다. 그래서 `C:\Users\dbcod\RoseCafe`를 열고 `Tools/sync.sh push|pull`로 맞춘다.

## 늘리는 법
- 가구: Create > Rose Cafe > Furniture 에셋을 만들어 `GameCatalog`에 추가
- 상점 교체: `Lot_n`의 `BuildingLot.SetShop(정의)`. 모든 상점은 정면 -Z, 원점이 바닥 가운데로 같다
- 맵: `MapBlock` 프리팹과 `MapBlockDefinition`을 만들고 `WorldMap.Unlock` 호출
- 매장 확장: 새 `CafeLayoutDefinition`을 만들고 `CafeRoom.ApplyLayout` 호출. 칸 (0,0)이 고정이라 기존 가구 자리가 유지된다
- 손님·직원: `ICharacterBrain` 구현, 길은 `CafeGrid.FindPath`. 이번 단계에는 구현이 없다
