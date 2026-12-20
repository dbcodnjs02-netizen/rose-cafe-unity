# Rose Cafe (Unity)

강변 카페 경영 게임의 초기 프로젝트. Unity 6000.6.9f1, URP 17.6, 새 Input System.

## 폴더
- `Assets/RoseCafe/Scripts` 게임 코드: `Data`(ScriptableObject) `Grid` `Placement` `Save` `CameraRig` `Controls` `World` `Characters` `Books` `UI` `Core`
- `Assets/RoseCafe/Models`, `Textures/Palette.png`, `Data/SceneLayout.json`: `Tools/export_game.py`가 Blender 원본에서 만든다. 원본은 읽기만 한다.
- `Assets/RoseCafe/Editor/ProjectBuilder.cs`: 위 모델로 재질, 프리팹, 데이터, `Scenes/Main.unity`를 만든다. 손으로 고친 프리팹과 씬을 덮어쓴다.
- `Assets/RoseCafe/Data/Books/*.json`: `Tools/export_books.cjs`가 북카페 타이쿤(`~/workspaces/bookcafe-tycoon`)의 `books.js`에서 옮긴 책 데이터. ProjectBuilder가 `BookDefinition` 에셋으로 만든다.
- `Assets/RoseCafe/Tests`: EditMode(규칙·저장), PlayMode(실제 씬 조작)

## 책 모으기 (북카페 타이쿤에서 옮김)
- 아래 왼쪽 [서가]에서 책에 들어간다. 「운수 좋은 날」(1924)과 「오즈의 마법사」(1900 소설) 두 권.
- 규칙은 북카페 타이쿤 `story.js`와 같다 (`Scripts/Books/StoryRun.cs`의 `StoryEngine`). 선택 세 종류: 과정은 장면만 바뀌고, 감정은 조각을 얻고, 원작 이탈은 페이지가 찢어진 뒤 같은 장면으로 돌아온다. 퍼즐의 틀린 답은 힌트만 준다. 페이지 3장이 다 찢어지면 책을 얻지 못하지만 본 장면과 조각은 남는다.
- 끝까지 겪으면 ★1과 경험치(다음 레벨까지의 1.5배, 새로 찾은 숨은 장면·감정 조각마다 0.25배). ★2·★3, 낮/밤 흐름, 밤 손님 추천은 아직 옮기지 않았다.
- 읽던 줄과 서가 기록은 세이브 v2에 들어간다. v1 세이브는 그대로 읽힌다.
- 책 데이터를 바꿨으면 `node Tools/export_books.cjs` 뒤에 "Rose Cafe/처음부터 다시 만들기".

## 실행용 사본
Unity는 WSL 경로(`\\wsl.localhost`)의 프로젝트를 안정적으로 열지 못한다. 그래서 `C:\Users\dbcod\RoseCafe`를 열고 `Tools/sync.sh push|pull`로 맞춘다.

## 늘리는 법
- 가구: Create > Rose Cafe > Furniture 에셋을 만들어 `GameCatalog`에 추가
- 상점 교체: `Lot_n`의 `BuildingLot.SetShop(정의)`. 모든 상점은 정면 -Z, 원점이 바닥 가운데로 같다
- 맵: `MapBlock` 프리팹과 `MapBlockDefinition`을 만들고 `WorldMap.Unlock` 호출
- 매장 확장: 새 `CafeLayoutDefinition`을 만들고 `CafeRoom.ApplyLayout` 호출. 칸 (0,0)이 고정이라 기존 가구 자리가 유지된다
- 손님·직원: `ICharacterBrain` 구현, 길은 `CafeGrid.FindPath`. 이번 단계에는 구현이 없다
