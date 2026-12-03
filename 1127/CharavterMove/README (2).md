# CharacterMove

Terrain으로 만든 스테이지 위에서 캐릭터(Query-Chan)를 방향키로 이동하고 스페이스바로 점프하는 예제입니다.

- **과목:** Game Programming — Character Move (경성대학교)
- **Unity 버전:** 6000.6.11f1 (강의 자료는 2021.3.7f1 기준)
- **Render Pipeline:** URP

## 실행 방법

1. Unity Hub → **Add** → 이 프로젝트 폴더를 선택합니다.
2. `Assets/Scenes/SampleScene` 씬을 엽니다.
3. **Play**를 누릅니다.

| 키 | 동작 |
|---|---|
| ↑ ↓ ← → | 이동 |
| Space | 점프 |

## 작업 내용

1. **리소스 가져오기** — `Chapter4 Terrain.unitypackage` 임포트 (Query-Chan 캐릭터, 텍스처)
2. **스크립트 작성** — `Assets/Scripts/QueryChanController.cs` 작성 후 PQchan 프리팹에 적용
3. **스테이지 만들기** — Terrain 추가 (Width 100, Length 100), Grass·Sand 레이어 페인트, Raise or Lower Terrain으로 산 만들기
4. **캐릭터 배치** — PQchan을 씬에 배치하고 카메라 위치 조정

## 씬 구성

| 오브젝트 | Position | Rotation |
|---|---|---|
| Terrain | 0, 0, 0 | 0, 0, 0 |
| PQchan | 50, 6.6, 50 | 0, -179.24, 0 |
| Main Camera | 50, 12.3, 42 | 20, 0, 0 |

※ Terrain 높이를 올렸기 때문에 강의 자료의 값(PQchan Y 0.2, Camera Y 2.5)으로는 캐릭터와 카메라가 지면 아래에 묻힙니다. 그래서 지면 높이에 맞게 Y 값을 조정했습니다.

## 스크립트 — QueryChanController

- `Input.GetAxis("Horizontal" / "Vertical")`로 입력을 받아 이동 방향을 계산합니다.
- `transform.LookAt()`으로 이동 방향을 바라보고, `CharacterController.Move()`로 이동합니다.
- `Animator`의 `Speed` 값과 `Jump` 트리거로 걷기·점프 애니메이션을 재생합니다.
- 변수: `speed = 3.0`, `jumpPower = 6.0`

## Unity 6에서 달라진 점

| 강의 자료 (2021.3) | Unity 6 |
|---|---|
| Assets → Import Package → Custom Package | Assets → **Import Asset Package...** |
| Create → C# Script | Create → **MonoBehaviour Script** |
| 기존 Input Manager가 기본값 | 새 Input System이 기본값 → **Edit → Project Settings → Player → Active Input Handling → Both**로 변경해야 `Input.GetAxis` 사용 가능 |
| Built-in Render Pipeline | URP 기본 → Query-Chan 전용 셰이더가 호환되지 않아 일부 재질이 분홍색으로 표시됨 |

## 참고 자료

- https://unity.com/
- https://docs.unity3d.com/kr/2022.1/Manual/UnityManual.html
- 아라카와 다쿠야, 아사노 유이치, 《(초보자를 위한) 유니티 5 입문》, 윤준 옮김, 한빛미디어
