# CoinDodge

Unity 6 (6000.6.11f1, URP) 3D 액션 게임 — 영웅을 골라 앞으로 나아가며, 멀리서 몰려오는 파랑·빨강 슬라임을 공으로 쓰러뜨리고 코인을 모은다.

만든 사람: **DAVAASUREN TSERENTOGTOKH** · GitHub [ZogsooHairhan](https://github.com/ZogsooHairhan)

AI로 만든 **허접한 원본 게임**(`v1.0-original` 태그)에서 시작해서, 업그레이드를 하나씩 커밋으로 추가하는 기말 프로젝트입니다.

## 현재 게임

- 시작 메뉴에서 영웅 선택 (`<` `>` 또는 ← →): MAX(남) / LUNA(여)
- 화면이 계속 앞으로 스크롤되고 영웅도 함께 전진
- 조작: WASD 이동, Shift 달리기, 마우스 조준 + 왼쪽 클릭(누르고 있으면 연사)으로 공 발사
- 파랑 슬라임: 체력 1, 코인 1개 / 빨강 슬라임: 체력 2, 코인 2개, 플레이어 쪽으로 다가옴
- 몬스터에게 닿으면 GAME OVER → 2.5초 후 재시작

## 원본 게임 (v1.0-original)

- 조작: WASD / 방향키
- 회색 큐브(플레이어)로 바닥의 코인 10개를 먹는다
- 적 큐브가 계속 따라온다. 닿으면 플레이어가 가운데로 돌아간다
- 점수와 "Game Over"는 Console(`Debug.Log`)에만 나온다

원본의 한계: UI·사운드·메뉴·게임오버 화면 없음, 모든 물체가 같은 회색, 고정 카메라, 프레임마다 고정 거리 이동(`Time.deltaTime` 없음), 맵 밖으로 나갈 수 있음, 구 Input Manager 사용.

원본으로 돌아가기: `git checkout v1.0-original`

## 프로젝트 열기

1. 아래 외부 에셋 2개를 Asset Store에서 임포트 (라이선스 때문에 저장소에는 포함하지 않음)
2. Window → Rendering → Render Pipeline Converter → Built-in → URP, Material 관련 항목만 체크 → Scan → Convert Assets
3. **Tools → CoinDodge → Build Everything** (머티리얼, 프리팹, 영웅 목록, MainMenu·Game 씬을 생성)
4. `MainMenu` 씬에서 Play

## 외부 에셋

- [RPG Monster DUO PBR Polyart](https://assetstore.unity.com/packages/3d/characters/creatures/rpg-monster-duo-pbr-polyart-157762) (Dungeon Mason) — 슬라임 몬스터 (빨강 슬라임은 텍스처 색상 변환으로 직접 제작)
- [Battle Royale Duo Polyart PBR](https://assetstore.unity.com/packages/3d/characters/humanoids/battle-royale-duo-polyart-pbr-185080) (Dungeon Mason) — 남/여 영웅

## 업그레이드 목록

커밋 이름은 `#01 ...` ~ `#30 ...` 형식입니다.

| # | 분류 | 업그레이드 |
|---|---|---|
| 01 | 기능 | 점수 시스템: `ScoreManager`로 분리, 코인마다 점수, 모은 코인 수, 점수 변경 이벤트 |
| 02 | 기능 | 달리기: Shift를 누르면 2배 속도, 스태미나 3초 (다 쓰면 30% 회복될 때까지 달리기 불가) |
| 03 | 기능 | 공 발사: 마우스로 조준, 왼쪽 클릭(누르고 있으면 연사, 0.25초 간격)으로 공을 쏨 |
| 04 | 기능 | 벽 + 공 튕기기: 플레이어·적이 밖으로 못 나감, 공이 벽과 적에 맞으면 튕김 (최대 5번) |
| 05 | 그래픽 | 3D 몬스터 모델: 큐브 대신 3D 모델, 이동 방향으로 회전, 걷기/대기/피격/사망 애니메이션 (`CharacterModel`) |
| 06 | UI/UX | 시작 메뉴 (`MainMenu` 씬): 큰 캐릭터 + 게임 제목 + NEW GAME / UNLOCK FULL GAME / SETTINGS / CREDITS. 설정 = 마스터 볼륨, 전체화면 (PlayerPrefs 저장) |
| 07 | 기능 | 영웅 선택: 남/여 영웅(`HeroRoster` ScriptableObject), 메뉴에서 `<` `>`로 선택, 선택은 PlayerPrefs에 저장, 게임에서 선택한 영웅으로 플레이 (달리기/피격/사망/승리 애니메이션) |
| 08 | 기능 | 전진 스크롤 스테이지 (`Stage`): 끝없이 이어지는 트랙(타일 재활용), 카메라가 앞으로 이동, 영웅이 화면 안에서 함께 전진, 마우스 방향으로 영웅이 회전 |
| 09 | 기능 | 몬스터 웨이브 (`Monster`, `MonsterSpawner`, 프리팹): 멀리서 줄지어 등장, 파랑 = 체력 1 / 빨강 = 체력 2 + 플레이어 추적, 거리에 따라 웨이브 간격↓ 몬스터 수↑ 빨강 비율↑ |
| 10 | 기능 | 코인 보상: 파랑 1개, 빨강 2개 코인을 떨어뜨림, 코인이 튀어올랐다가 자석처럼 영웅에게 날아옴 |
| 11 | UI/UX | HUD: 코인 수(왼쪽 위), 이동 거리(오른쪽 위), GAME OVER 표시 + 자동 재시작 |
| 12 | UI/UX | 글자 가독성: 모든 UI 글자 굵게 + 검은 외곽선 + 그림자, 글자 크기↑, 패널 배경 더 진하게, 크레딧에 제작자 이름·GitHub |
| 13 | 그래픽 | 타격 이펙트 (`Effects`): 맞은 몬스터가 하얗게 번쩍 + 순간 커짐, 공이 맞은 자리에 불꽃, 죽을 때 몬스터 색(파랑/빨강) 조각이 터짐, 코인 획득 시 노란 반짝임 (파티클 프리팹) |
| 14 | 사운드 | 효과음 (`SoundFX`): 발사, 타격, 코인, 파랑/빨강 몬스터 사망, 영웅 사망, 메뉴 클릭. 오디오 파일 없이 코드로 합성(파형 + 피치 슬라이드 + 노이즈 + 엔벨로프), 같은 소리 연속 재생 제한, 음높이 랜덤 변화, 설정의 볼륨 적용. Inspector에서 실제 AudioClip으로 교체 가능 |
| 15 | 사운드 | BGM (`MusicPlayer`): 코드로 작곡·합성한 반복 음악. 메뉴 = 92 BPM 잔잔한 패드 + 아르페지오 (C–Am–F–G), 게임 = 128 BPM 베이스 + 아르페지오 + 킥/스네어/하이햇 (Am–F–C–G), 16마디, 후반부는 한 옥타브 위. 페이드 인, 게임 오버 시 작아짐, 게임 시작 시 메뉴 음악 페이드 아웃 |
| 16 | 그래픽 | 포스트 프로세싱 (URP Volume): Bloom, Vignette, 채도·대비 보정, Neutral 톤매핑 (게임/메뉴 프로필 따로). 코인·공이 빛남(Emission → Bloom). 게임 트랙에 안개 — 멀리서 몬스터가 안개 속에서 나타남 |
| 17 | 그래픽 | 카메라 흔들림 + 데미지 숫자: 트라우마 방식(Perlin 노이즈) 흔들림 — 파랑 사망 약하게, 빨강 사망 강하게, 영웅 사망 크게. 맞으면 흰색 "-1", 죽으면 금색 "+코인 수"가 떠오르며 사라짐 (`DamageNumbers`, 오브젝트 풀) |
| 18 | 기능 | 하트 3개 (HP): 몬스터에 닿으면 하트 -1 (한 번에 죽지 않음), 피격 애니메이션 + 효과음 + 흔들림 + "-1 ♥", 부딪힌 몬스터는 뒤로 밀려남, 1.5초 무적 + 깜빡임, 하트 0이면 GAME OVER. HUD에 ♥♥♥ 표시 (잃은 하트는 회색) |
| 19 | 기능 | 경험치 + 레벨업 카드 (`LevelSystem`, `Upgrades`): 코인 1개 = XP 1, 화면 아래 XP 바 + "LV n". 레벨업하면 게임이 멈추고 카드 3장 중 1장 선택 (클릭 또는 1/2/3 키). 카드 8종: 빠른 연사, 멀티샷(부채꼴 발사), 공 데미지+1, 큰 공, 튕김 +2, 이동 속도, 공 속도, 최대 하트+1. 카드마다 최대 레벨, 레벨업 효과음 |

사용한 프롬프트는 [PROMPTS.md](PROMPTS.md) 참고.
