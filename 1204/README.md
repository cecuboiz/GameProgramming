# GameObject & Script (게임프로그래밍 05 — C# Script 입문 01)
 
기울어진 스테이지 위에서 공을 굴려 코인을 모으고, 장애물과 날아오는 돌을 피하는 게임입니다.
 
- **과목:** Game Programming — GameObject & Script (경성대학교)
- **Unity 버전:** 6000.6.11f1 (강의 자료는 2021.3.6f1 기준)
 
## 실행 방법
 
1. Unity Hub → **Add** → 이 프로젝트 폴더를 선택합니다.
2. `Assets/Scenes/Lesson05` 씬을 엽니다.
3. **Play**를 누릅니다.
 
| 입력 | 동작 |
|---|---|
| ← → / 마우스 클릭(화면 좌·우) | 스테이지 기울이기 |
| Space | 공 점프 |
 
## 게임 규칙
 
- 노란 코인을 먹으면 화면 왼쪽 위의 코인 개수가 올라갑니다.
- 빨간 코인(RedCoin)을 먹으면 모든 장애물이 사라집니다.
- 공이 스테이지 밖으로 떨어지거나 돌에 맞으면 게임이 다시 시작됩니다.
 
## 씬 구성
 
| 오브젝트 | 설명 |
|---|---|
| Stage | Ground, Obstacle, Shooter, Coin을 묶은 빈 오브젝트 (Rotation 10, 0, 0) — `GroundMove` |
| Ground | 바닥 (Scale 20, 1, 70), GroundBounce (Bounciness 0.6) |
| Ball | 공 (0, 15, -30), Rigidbody, BallBounce (Bounciness 0.9) — `BallJump`, `PrtPosition` |
| Obstacle ×3 | 좌우로 움직이는 장애물, Tag: Obstacle — `ObstacleMove` |
| Shooter | 3초마다 Stone 프리팹을 발사 — `Shooter` |
| Coin ×6 | 노란 코인, Tag: Coin, Is Trigger — `CoinTrigger` |
| RedCoin | 먹으면 장애물 제거 — `RedCoinItem` |
| FailZone | 스테이지 아래 보이지 않는 Trigger — `FailZone` |
| GameManager | 게임 재시작, 코인 개수, 장애물 제거 관리 — `GameManager` |
| Canvas / CoinText | 코인 개수 표시 (TextMeshPro) |
| Main Camera | 공을 따라가는 카메라 — `CameraFollow` |
 
## 스크립트
 
| 스크립트 | 내용 | 배운 개념 |
|---|---|---|
| PrtPosition | 이동 거리가 20, 40을 넘으면 한 번만 출력 | 변수, if문, bool |
| RadiusChange | Collider 반지름 증가 (실습용, 최종 씬에는 미사용) | GetComponent |
| CameraFollow | 공 위치를 따라 카메라 이동, Coin 태그 목록 출력 | GameObject.Find, Tag, for문 |
| GroundMove | 키보드·마우스로 스테이지 기울이기 | Input, localEulerAngles |
| BallJump | Space 키로 공에 위쪽 힘 주기 | AddForce |
| ObstacleMove | 좌우 이동, 충돌한 물체 밀어내기 | localPosition, OnCollisionEnter |
| Shooter | ObstacleMove를 상속하고 3초마다 돌 생성 | 상속, base.Update(), Instantiate, Prefab |
| Stone | 공 방향으로 이동하며 회전, 공에 닿으면 재시작 | MoveTowards, OnTriggerEnter |
| FailZone | 공이 떨어지면 GameManager.RestartGame() 호출 | 다른 클래스의 public 메소드 사용 |
| CoinTrigger | 코인 획득 시 GameManager에 메시지 전달 | SendMessage, Destroy |
| RedCoinItem | 빨간 코인 획득 시 장애물 제거 요청 | SendMessage |
| GameManager | 재시작, 코인 개수 세기·표시, 장애물 제거 | SceneManager, FindGameObjectsWithTag, TextMeshPro |
 
## Unity 6에서 달라진 점
 
| 강의 자료 (2021.3) | Unity 6 |
|---|---|
| Create → C# Script | Create → **MonoBehaviour Script** |
| Create → Physic Material | Create → **Physics Material** |
| Material의 Albedo | URP Lit 셰이더의 **Base Map** |
| 기존 Input Manager가 기본값 | **Edit → Project Settings → Player → Active Input Handling → Both**로 변경해야 `Input` 클래스 사용 가능 |
| File → Build Settings | File → **Build Profiles** (Scene List에 씬 등록) |
 
## 참고 자료
 
- https://unity.com/
- https://docs.unity3d.com/kr/2022.1/Manual/UnityManual.html
- https://school.programmers.co.kr/learn/courses/1, 정두식
 
