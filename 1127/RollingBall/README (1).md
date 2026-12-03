# RollingBall

경사면 위를 공이 굴러 내려가며 벽과 바닥에 튕기는 간단한 물리 시뮬레이션입니다.

- **과목:** Game Programming — Simple Example (경성대학교)
- **Unity 버전:** 6000.6.11f1 (강의 자료는 2021.3.7f1 기준)
- **Render Pipeline:** URP

## 실행 방법

1. Unity Hub → **Add** → 이 프로젝트 폴더를 선택합니다.
2. `Assets/Scenes/SampleScene` 씬을 엽니다.
3. **Play**를 누르면 공이 위에서 떨어져 경사면을 따라 굴러 내려갑니다.

## 씬 구성

| 오브젝트 | 종류 | Position | Rotation | Scale |
|---|---|---|---|---|
| Main Camera | Camera | 0, 8, -11.9 | 18, 0, 0 | — |
| Directional Light | Light | 0, 0, -11.9 | 10, 0, 0 | — |
| Floor | Cube | 0, 0, 0 | — | 10, 0.5, 5 |
| Wall01 | Cube | -5.3, 4.6, 0 | — | 1, 10, 5 |
| Wall02 | Cube | 5.3, 4.6, 0 | — | 1, 10, 5 |
| Wall03 | Cube | 0, 4.6, 2 | — | 10, 10, 1 |
| Slope01 | Cube | -1, 8.57, 1 | 0, 0, -10 | 8, 0.3, 2 |
| Slope02 | Cube | -1.5, 3.9, 1 | 0, 0, -10 | 8, 0.3, 2 |
| Slope03 | Cube | -3, 0.35, 1 | 0, 0, -10 | 5, 0.3, 2 |
| Slope04 | Cube | 0.9, 6.2, 1 | 0, 0, 8 | 8, 0.3, 2.2 |
| Slope05 | Cube | 0.9, 2.2, 1 | 0, 0, 8 | 8, 0.3, 2.2 |
| Ball | Sphere | -4.4, 9.58, 0.7 | — | 0.4, 0.4, 0.4 |

## 물리 설정

- **Ball → Rigidbody** — `Use Gravity` 체크, 중력에 의해 떨어집니다.
- **Bounce** (Physics Material) — `Bounciness 0.6`, Ball의 Sphere Collider에 적용했습니다.
- **Ball** (Material) — 공의 색상 (URP: Surface Inputs → Base Map).

## Unity 6에서 달라진 점

- `Albedo` → **Base Map** (URP Lit 셰이더)
- `Create → Physic Material` → **Create → Physics Material**

## 참고 자료

- https://unity.com/
- 아라카와 다쿠야, 아사노 유이치, 《(초보자를 위한) 유니티 5 입문》, 윤준 옮김, 한빛미디어
