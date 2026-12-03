# RollingBall

Налуу тавцангууд дээгүүр бөмбөг өнхөрч, хана болон шалнаас ойж буй энгийн физик симуляци.

- **Хичээл:** Game Programming — Simple Example (Kyungsung University)
- **Unity хувилбар:** 6000.6.11f1 (хичээлийн материал 2021.3.7f1 дээр бэлтгэгдсэн)
- **Render Pipeline:** URP

## Ажиллуулах

1. Unity Hub → **Add** → энэ project фолдерыг сонгоно.
2. `Assets/Scenes/SampleScene` scene-ийг нээнэ.
3. **Play** дарна — бөмбөг дээрээс унаж, налуу тавцангуудаар өнхөрч доошилно.

## Scene бүтэц

| Объект | Төрөл | Position | Rotation | Scale |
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

## Физик тохиргоо

- **Ball → Rigidbody** — `Use Gravity` идэвхтэй, таталцлаар унана.
- **Bounce** (Physics Material) — `Bounciness 0.6`, Ball-ийн Sphere Collider-т холбосон.
- **Ball** (Material) — бөмбөгийн өнгө (URP: Surface Inputs → Base Map).

## Unity 6 дээрх ялгаа

- `Albedo` → **Base Map** (URP Lit shader)
- `Create → Physic Material` → **Create → Physics Material**

## Эх сурвалж

- https://unity.com/
- 아라카와 다쿠야, 아사노 유이치, 《(초보자를 위한) 유니티 5 입문》, 윤준 옮김, 한빛미디어
