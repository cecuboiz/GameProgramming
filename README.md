# CoinDodge

Unity 6 (6000.6.11f1, URP) 3D 게임 — 코인을 모으고 따라오는 적을 피한다.

AI로 만든 **허접한 원본 게임**(`v1.0-original` 태그)에서 시작해서, 업그레이드를 하나씩 커밋으로 추가하는 기말 프로젝트입니다.

## 원본 게임 (v1.0-original)

- 조작: WASD / 방향키
- 회색 큐브(플레이어)로 바닥의 코인 10개를 먹는다
- 적 큐브가 계속 따라온다. 닿으면 플레이어가 가운데로 돌아간다
- 점수와 "Game Over"는 Console(`Debug.Log`)에만 나온다

원본의 한계: UI·사운드·메뉴·게임오버 화면 없음, 모든 물체가 같은 회색, 고정 카메라, 프레임마다 고정 거리 이동(`Time.deltaTime` 없음), 맵 밖으로 나갈 수 있음, 구 Input Manager 사용.

원본으로 돌아가기: `git checkout v1.0-original`

## 외부 에셋

Asset Store 라이선스 때문에 저장소에는 포함하지 않았습니다. 프로젝트를 열기 전에 직접 임포트하세요.

- [RPG Monster DUO PBR Polyart](https://assetstore.unity.com/packages/3d/characters/creatures/rpg-monster-duo-pbr-polyart-157762) (Dungeon Mason) — 플레이어(TurtleShell), 적(Slime) 모델
  - 임포트 후: Window → Rendering → Render Pipeline Converter → Built-in to URP → Material Upgrade

## 업그레이드 목록

커밋 이름은 `#01 ...` ~ `#30 ...` 형식입니다.

| # | 분류 | 업그레이드 |
|---|---|---|
| 01 | 기능 | 점수 시스템: `ScoreManager`로 분리, 코인마다 점수(10점), 모은 코인 수 / 전체 코인 수, 모두 모으면 클리어 메시지, 적에게 닿으면 점수 초기화, 점수 변경 이벤트 |
| 02 | 기능 | 달리기: Shift를 누르면 2배 속도, 스태미나 3초 (다 쓰면 30% 회복될 때까지 달리기 불가) |
| 03 | 기능 | 공 발사: 마우스로 조준, 왼쪽 클릭(누르고 있으면 연사, 0.25초 간격)으로 공을 쏨. 공에 맞은 적은 뒤로 밀려남 |
| 04 | 기능 | 경기장 벽 + 공 튕기기: 사방 벽(플레이 시작 시 자동 생성), 플레이어·적이 밖으로 못 나감, 공이 벽과 적에 맞으면 튕김 (최대 5번) |
| 05 | 그래픽 | 3D 몬스터 모델: 큐브 대신 플레이어 = TurtleShell, 적 = Slime. 이동 방향으로 회전, 걷기/대기/피격 애니메이션 (`CharacterModel`) |
| 06 | UI/UX | 시작 메뉴 (`MainMenu` 씬): 큰 거북이 캐릭터 + 게임 제목 + NEW GAME / UNLOCK FULL GAME / SETTINGS / CREDITS. 설정 = 마스터 볼륨, 전체화면 (PlayerPrefs 저장). NEW GAME을 누르면 거북이가 Victory 모션 후 게임 시작 |

사용한 프롬프트는 [PROMPTS.md](PROMPTS.md) 참고.
