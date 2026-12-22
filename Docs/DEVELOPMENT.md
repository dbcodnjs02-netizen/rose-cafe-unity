# Rose Cafe 개발 메모

제출용 설명은 저장소 첫 화면의 README.md에 있다. 이 문서는 폴더 구조와 고치는 법을 적은 개발 메모다.

강변 카페 경영 게임. Unity 6000.6.9f1, URP 17.6, 새 Input System.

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

## 처음 실행: 가입, 내 캐릭터, 튜토리얼
- 처음 켜면 닉네임(1~10자)을 정하고, 직접 모델링한 Pip(`~/workspaces/business-agent_lab/plush_doll/Pip_Master`)의 옷·머리·눈·입을 그림을 보고 고른다. 가입은 기기 안에만 저장된다(서버 계정 없음).
- 이어서 11단계 튜토리얼(화면 옮기기·확대, 꾸미기, 서가와 책). 중간에 꺼도 그 단계부터 다시 시작하고, 건너뛸 수 있다. 세이브 v3.
- 고른 Pip은 매장 바닥을 걸어 다니고, 책 속 장면에서는 주인공 자리에 선다.
- 모델: `Tools/export_pip.py`(Blender) → `Models/Characters/Pip.fbx`, 아틀라스, `Pip.json`. 이어서 `Tools/pip_look.py`가 Blender의 화면 색(AgX)을 아틀라스와 색에 구워 `Pip_Atlas_Look.png`, `Pip_Look.json`을 만든다. Unity는 톤매핑을 쓰지 않으므로 이 색을 써야 Blender와 같은 색으로 보인다.
- 책 속 그림: `Tools/export_story_art.sh`가 북카페 타이쿤 그림을 PNG로 뽑는다(`UI/Story`).

## 손님과 단골
- 새 게임의 가구는 의자 2, 커피머신 1, 카운터 1 (`ProjectBuilder.BuildFurniture`의 startingStock). 이미 있는 세이브의 가구 수는 바뀌지 않는다.
- 카운터, 커피머신, 의자가 있어야 손님이 온다. 테이블은 없어도 되고, 있으면 테이블 옆자리부터 앉는다. 손님은 들어올 때 의자를 하나 맡고, 빈 의자가 없으면 더 오지 않는다. 단골도 같다.
- 점장(내 캐릭터)이 직접 움직인다. [주문 받기]를 누르면 손님에게 가서 주문을 받고, 커피머신 앞에서 만들어, 들고 가서 건넨다. 다 마신 손님의 [계산하기]를 누르면 자리로 가서 돈을 받는다. 돈을 낸 손님만 나간다. 여러 손님을 누르면 누른 순서대로 한다 (`CustomerManager`의 jobs).
- 점장이 일할 때 걷는 속도는 Main 씬 `Player Avatar`의 `Work Speed`, 만드는 시간과 손님 앞에 머무는 시간은 `Customers`의 `Prepare Seconds`, `Talk Seconds`.
- 다음 손님은 비율로 정한다: 토끼(일반 손님) 80%, 동물 단골 다섯이 4%씩. 단골에게만 책과 음료를 추천한다. 고민은 책 데이터의 `ask`, `emotionAsks` 중 직접 겪은 장면과 감정에서 나오고, 맞는 책이 서가에 없으면 "아직 맞는 책이 없어요"가 정답이다.
- 음료 메뉴는 `Scripts/Cafe/CafeMenu.cs`, 고민과 판정 규칙은 `RegularTalk.cs`, 움직임은 `CustomerManager.cs`.
- 꾸미는 동안과 책을 읽는 동안에는 손님이 멈춘다.
- 일반 손님은 토끼 셋(Chestnut, Pebble, Vanilla)이다. 토끼끼리의 비율은 Main 씬 `Customers`의 `Guests` 목록에서 `Weight`로 바꾼다(처음 값은 모두 1). "처음부터 다시 만들기"를 하면 1로 돌아간다.
- 토끼 모델: `Tools/rabbit_rig.py`(Blender)가 `rabbit-retopology/V2`의 원본을 읽어 뼈대와 동작 8개를 붙인 `Models/Characters/Rabbit/Rabbit.fbx` 하나를 만든다. `Editor/AnimalBuilder.cs`가 `Rabbit_Base` 프리팹과 털 재질만 다른 변형 셋을 만든다. 손님의 몸을 새로 만들 때는 `CustomerBody`를 이어받는다.
- 손님과 내 캐릭터는 다음 칸을 먼저 맡고 들어선다. 누가 있으면 돌아가고, 길이 없으면 최대 5초 기다린다.

- 일반 손님은 주문할 때 대사와 음료 그림을 함께 보여 준다. 단골은 추천하기 전까지 음료 그림을 보이지 않는다(답이 되기 때문).

### 레벨이 올라야 열리는 것
| 레벨 | 음료 | 가구 (살 수 있는 수) | 단골 |
|---|---|---|---|
| 1 | 아메리카노, 카페라떼 | 의자 2 | 치즈 |
| 2 | 보리차 | 테이블 1, 의자 3 | 보리 |
| 3 | 유자차 | 테이블 2, 의자 4 | 루비 |
| 4 | 핫초코 | 테이블 3, 의자 5 | 모카 |
| 5 | 캐모마일차 | 테이블 4, 의자 6 | 루카 |
| 6 | | 의자 7 | |

- 가구는 [상점]에서 코인으로 사고, 보관함에 들어온다. 규칙은 `Scripts/Core/Unlocks.cs`, 화면은 `StoreView`(상점)와 `LevelUpView`(레벨업 알림).
- 고치는 곳: 음료는 `Data/GameCatalog.asset`의 Drinks > Unlock Level("처음부터 다시 만들기"를 해도 유지), 단골은 `Data/Regulars/*.asset`의 Unlock Condition(유지), 가구는 `ProjectBuilder.BuildFurniture`의 표(에셋에서 고친 값은 다시 만들면 표의 값으로 돌아간다).
- 경험치: 책 완독, 단골 추천, 일반 손님 계산(한 명에 10, Main 씬 `Customers`의 `Guest Experience`).
- 이미 만난 단골과 이미 가진 가구는 레벨이 모자라도 그대로 남는다.
- 음료 모형과 그림은 `Editor/DrinkBuilder.cs`가 만든다.

### 동물 단골 다섯
| 이름 | 프리팹 | 좋아하는 메뉴 | 고유 동작과 성격 |
|---|---|---|---|
| 모카 (곰) | `Customer_Bear` | 핫초코 | 몸을 천천히 흔든다. 걸음이 느리고 가장 오래 기다린다 |
| 치즈 (고양이) | `Customer_Cat` | 카페라떼 | 꼬리를 살랑인다. 선호 메뉴를 찾을 때가 많고 덜 기다린다 |
| 루비 (여우) | `Customer_Fox` | 유자차 | 귀를 번갈아 움직인다. 안 마셔 본 메뉴부터 찾는다 |
| 루카 (늑대) | `Customer_Wolf` | 캐모마일차 | 주변을 살핀다. 친해질수록 자주 온다(최대 두 배) |
| 보리 (강아지) | `Customer_Puppy` | 보리차 | 꼬리를 빠르게 흔든다. 친밀도가 1.5배로 오른다 |

- 단골마다 `Data/Regulars/*.asset`(이름, 대사, 이야기, 비율, 쿨타임, 해금 조건, 배수), 모두에게 적용되는 값은 `Data/Regulars/RegularSettings.asset`(일반 손님 비율, 기다리는 시간, 친밀도 변화, 단계와 선물). "처음부터 다시 만들기"를 해도 이 값들은 덮어쓰지 않고 프리팹과 그림만 다시 잇는다.
- 등장: 이미 와 있거나 쿨타임 중이거나 해금 전인 단골이 뽑히면 토끼가 대신 온다. 규칙은 `RegularBook.cs`(씬을 모르는 순수 코드).
- 친밀도(0~100): 응대 +2, 선호 메뉴 +3, 책과 음료를 모두 맞히면 +2, 둘 다 틀리면 -2, 오래 기다리다 나가면 -3. 방문 한 번에 한 번만 센다. 단계는 0/20/40/60/80/100. 선물은 단계마다 한 번만 준다.
- 기록(첫 방문, 방문 수, 친밀도, 마지막 방문, 주문 수, 해금한 대사와 이야기, 받은 선물)은 세이브 v4의 `regulars`. 예전 세이브도 읽힌다.
- 화면: `CustomerBubbles`(별, 대사, 하트, 단계 알림), `RecommendView`(친밀도), `RegularAlbumView`(왼쪽 아래 [단골] 도감).
- 모델: `Tools/regular_rig.py`가 `business-agent_lab/regular-customers/models`의 원본을 읽어 원래 뼈대에 동작 9개를 붙인다(원본은 고치지 않는다). 동작 공식은 토끼와 함께 쓰는 `Tools/animal_motion.py`. Animator는 토끼의 것 하나에 클립만 바꿔 끼운다(`AnimatorOverrideController`).
- 단골을 더하려면: FBX와 텍스처를 `Models/Characters/Regulars`에 넣고 `AnimalBuilder.Regulars`에 이름을 더한 뒤 다시 만들고, 생긴 에셋의 글을 채운다.

## 단골 후보와 Bestseller 에이전트 (북카페 타이쿤에서 옮김)
- `Scripts/Quiz`: `QuizData.cs`(책 49권·단서·후보 50명, `node Tools/export_quiz.cjs <북카페 타이쿤 index.html>`가 만든다), `BookAgent.cs`(에이전트), `QuizSim.cs`(가상 플레이어 시뮬레이터), `QuizDesk.cs`(기록과 보상). 모두 UnityEngine을 쓰지 않는다.
- 웹 agent.js·simulate.cjs와 난수 쓰는 순서까지 같다. 메뉴 "Rose Cafe/에이전트 시뮬레이션 결과 쓰기"가 `Docs/sim-results.md`를 다시 만든다.
- Lv.2부터(튜토리얼 뒤) 저절로 오는 손님의 30%가 단골 후보(`Customers`의 `Quiz Level`, `Candidate Chance`). 화면은 `QuizView`(문제), `AgentNoteView`(노트), `StaffView`(직원). 세이브 v5의 `agent`, `courtship`, `quizRegulars`, `staff`.

## 웹 버전 (Cloudflare Workers, 무료)
1. Unity 메뉴 "Rose Cafe/웹(WebGL) 빌드" 또는 `Unity.exe -batchmode -quit -projectPath C:\Users\dbcod\RoseCafe -buildTarget WebGL -executeMethod RoseCafe.Editor.WebBuilder.Build` → `Builds/WebGL`
2. `bash Tools/deploy_web.sh` → 빌드를 저장소 `Builds/WebGL`(깃 제외)로 가져와 `Tools/web/wrangler.jsonc`의 Worker `rose-cafe`로 올린다. 처음 한 번 `npx wrangler login`.
- 서버 코드 없이 정적 파일만 올린다. 압축은 Brotli+브라우저 해제라 서버 헤더 설정이 필요 없다. 세이브는 브라우저 저장소(IndexedDB)에 남는다.

## 실행용 사본
Unity는 WSL 경로(`\\wsl.localhost`)의 프로젝트를 안정적으로 열지 못한다. 그래서 `C:\Users\dbcod\RoseCafe`를 열고 `Tools/sync.sh push|pull`로 맞춘다.

## 늘리는 법
- 가구: Create > Rose Cafe > Furniture 에셋을 만들어 `GameCatalog`에 추가
- 상점 교체: `Lot_n`의 `BuildingLot.SetShop(정의)`. 모든 상점은 정면 -Z, 원점이 바닥 가운데로 같다
- 맵: `MapBlock` 프리팹과 `MapBlockDefinition`을 만들고 `WorldMap.Unlock` 호출
- 매장 확장: 새 `CafeLayoutDefinition`을 만들고 `CafeRoom.ApplyLayout` 호출. 칸 (0,0)이 고정이라 기존 가구 자리가 유지된다
- 직원: `Scripts/Cafe/Staff.cs`(자리·사람), 고용과 일은 `CustomerManager`(Worker). 직원은 점장 캐릭터를 본떠 만든다.
