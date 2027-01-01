# Импорт настоящих ассетов: персонаж, вокзал, HUD

> **Обновление:** модель «Рыжика» уже скачана в репозиторий — `Assets/Atagi/Art/Characters/Ryzhik/`
> (`Manplayer.fbx` + клипы `Idle`, `Run*`, `Jump`, лицензия Unity Companion License).
> Ничего скачивать для персонажа не нужно: открой проект и нажми **Atagi → 1** —
> генератор сам соберёт Humanoid/Generic-риг, Animator и префаб.
> Ниже — про то, как заменить модель на свою и как добавить модули вокзала.

Этот документ — проходной чек-лист: после него в сцене стоит **настоящая Humanoid-модель**
и **модульный вокзал из FBX**, а не примитивы.

> Почему файлы не лежат в репозитории: Mixamo отдаёт модели только после входа в аккаунт Adobe,
> у Kenney/Quaternius разные лицензии на разные паки, а бинарные FBX весят десятки мегабайт.
> Поэтому код проекта сделан **asset-driven**: он сам подхватывает файлы из известных папок.
> Твоя часть — скачать и положить; всё остальное делает меню `Atagi`.

---

## 1. Что уже переделано в коде

| Было | Стало |
|---|---|
| «Человек» из 11 кубов и сфер | `PlayerView` подставляет **Humanoid-модель** из `Resources/Atagi/Characters/Ryzhik`; пока модели нет — одна капсула-заглушка (не «кубический человек») |
| Вокзал из кубов, цилиндров и квадов | `StationKit` собирает вокзал из **модулей** `Resources/Atagi/Station/*` и сам вешает коллайдеры; «зданий из кубов» больше нет |
| Плашки на пол-экрана сверху | Минималистичный HUD: круглая миникарта слева-снизу + компактный чип «ник/сервер» справа-сверху |
| Нейм-плейт = world-space Canvas на каждого игрока | Нейм-плейт = 3D-меши (`TextMesh`, опционально TMP), билборд к камере, авто-выключение дальше 45 м |
| Скольжение ног | Локомоция на BlendTree `Speed`, скорости мотора подогнаны под клипы (`walk 2.0`, `run 4.6` м/с) |

Скрипты: `Runtime/Character/PlayerView.cs`, `Runtime/World/StationKit.cs`,
`Runtime/Character/PlayerIdentity.cs`, `Runtime/UI/AtagiHud.cs`,
`Editor/AtagiArtSetup.cs`.

---

## 2. Персонаж «Рыжик» — уже в проекте (замена — 10 минут)

1. **Модель.** Любой из вариантов:
   * **Mixamo** → https://www.mixamo.com → `Characters` → выбери персонажа в гражданской одежде
     (например, «Remy», «Vincent», «Swat» → одеть проще в Blender) → **Download → FBX Binary, T-pose, With Skin**.
   * **Quaternius** → https://quaternius.com → CC0-паки, у многих моделей уже есть Humanoid-риг.
   * **MakeHuman + MPFB2** → http://www.makehumancommunity.org (бесплатно, полный контроль одежды),
     затем авто-риг в Mixamo («Auto-Rigger»).
2. Положи файл в **`Assets/Atagi/Art/Characters/Ryzhik/`** (папку создай сам, если её нет).
3. **Анимации** (Mixamo → `Animations`, для каждой **скачивать «Without Skin» и галочку «In Place»**):
   `Idle`, `Walking`, `Running`, `Jump` (или `Falling Idle`).
   Клади в ту же папку. Имена файлов должны содержать `idle`, `walk`, `run`, `jump` — по ним идёт авто-подбор.
4. Меню **`Atagi → 2. Рыжик: модель + анимации`**.
   Скрипт сам: выставит `Animation Type = Humanoid`, `Avatar = Create From This Model`,
   соберёт `RyzhikController.controller` (BlendTree Idle→Walk→Run + Jump) и префаб
   `Resources/Atagi/Characters/Ryzhik.prefab`.
5. Меню **`Atagi → 1. Создать сцену Bootstrap`** → **Play**.

### Настройки импорта модели (если правишь руками)

| Параметр | Значение |
|---|---|
| Rig → Animation Type | **Humanoid** |
| Avatar Definition | **Create From This Model** |
| Scale Factor | 1 |
| Import Animation | ✔ |
| Optimize Game Objects | можно ✔ (меньше иерархии) |

Для **клипов** (FBX анимаций, без скина):
`Loop Time` ✔, `Root Transform Rotation → Bake Into Pose` ✔,
`Root Transform Position (Y) → Bake Into Pose` ✔ (Based Upon = Feet),
`Root Transform Position (XZ) → Bake Into Pose` ✘ (иначе персонаж «уезжает»).

---

## 3. Вокзал «Амбулаторная» — 10 минут

Модули кладутся в **`Assets/Atagi/Resources/Atagi/Station/`**, имена файлов строго такие:

| Файл | Что это | Ориентир по размеру |
|---|---|---|
| `platform.fbx` / `.prefab` | перрон (плита/настил) | 90 × 18 м, верх на y ≈ 0.25 |
| `canopy.fbx` | навес над перроном | 60 × 8 м, высота 4.5 м |
| `rail.fbx` | участок ж/д пути (рельсы + шпалы) | длина 90 м, ширина 1.5 м |
| `station_building.fbx` | здание вокзала | 26 × 12 м, высота 9–12 м |
| `sign.fbx` | вывеска «АМБУЛАТОРНАЯ» | ширина 6 м |
| `bench.fbx` | скамейка | 2 м |
| `lamp.fbx` | фонарь | высота 4–5 м |
| `bin.fbx` | урна | 0.7 м |

Где брать (все бесплатные):

* **Quaternius** — https://quaternius.com (CC0, есть «Ultimate Modular …» паки, стилизованные под рисованный лук).
* **Kenney** — https://kenney.nl/assets (CC0, каталог 3D → ищи категории City/Train/Rail).
* **Poly Pizza** — https://poly.pizza (фильтр лицензии **CC0**, есть вокзалы, скамейки, фонари, рельсы).
* **Sketchfab** — https://sketchfab.com (фильтр `Downloadable` + `CC0/CC-BY`).
* **Unity Asset Store** → бесплатные паки вроде «Free Modular Train Station» (проверь лицензию: для коммерческого проекта нужен соответствующий tier).
* Текстуры снега/бетона/дерева — **Poly Haven** https://polyhaven.com (CC0).

Проверка: меню **`Atagi → 3. Кит вокзала: проверить`** — покажет, какие модули найдены,
каких не хватает, и включит `Read/Write` у моделей (это нужно для `MeshCollider`).

### Как собирается раскладка

`StationKit.BuildLayout()` кладёт 92 м перрона, два пути, здание (z = +18 м), навес,
8 скамеек, 10 фонарей, 6 урн, вывеску — с запасом под одновременный спавн 10–20 игроков.
Хочешь другой масштаб — правь `platformLength`, `platformWidth`, `benchCount` и т.п.
в компоненте `StationKit` на объекте `Station_Ambulatornaya`.

### Физика

`StationKit.EnsureColliders()` вешается на **каждый** модуль:
`MeshFilter` без коллайдера получает `MeshCollider` (non-convex, статика),
`SkinnedMeshRenderer` — `CapsuleCollider` по границам.
Персонаж ходит на `CharacterController` (height 1.8, radius 0.32, step 0.38) — провалиться не может,
потому что у всех модулей есть физика и общий пол `Ground_Plane_1200m`.

---

## 4. HUD и нейм-плейты

* **Миникарта** — круглая (спрайт-маска), рамка-кольцо, стрелка игрока в центре, подпись локации снизу,
  масштаб в правом нижнем углу круга. Генерируется `UiKit.RingSprite/CircleSprite`, рендер — `MinimapController`.
* **Чип игрока** — 228 × 50 справа-сверху: зелёная точка статуса, ник (16 px), сервер (11 px), прозрачность 42 %.
* **Нейм-плейт 3D** — `TextMesh` (или TMP), билборд, гасится дальше 45 м.
  Размер/дистанция настраиваются в `PlayerIdentity` (`characterSize`, `visibleDistance`).

### Включить TMP-вариант

1. **`Atagi → 4. TMP: Essentials + нейм-плейты`** — импортирует TMP Essentials (если находит в пакете)
   и добавляет scripting define **`ATAGI_TMP`**.
2. Unity пересоберёт скрипты — нейм-плейты станут SDF-текстом (чётче на дистанции, один меш).
3. Если появятся красные ошибки — запусти это же меню ещё раз: define снимется, вернутся `TextMesh`.

---

## 5. Анти-скольжение ног

Скольжение = несовпадение скорости клипа и скорости персонажа. Порядок настройки:

1. `PlayerMotor`: `walkSpeed = 2.0`, `runSpeed = 4.6` (Mixamo walk ≈ 1.8–2.2 м/с, run ≈ 4.0–4.8 м/с).
2. В контроллере BlendTree порог `Speed` для walk = `walkSpeed / runSpeed` ≈ **0.43**, run = **1.0** —
   это выставляет `AtagiArtSetup.BuildController` автоматически.
3. Если на глаз всё ещё «едет»: либо подгони `walkSpeed/runSpeed` под клип, либо в Animator State
   включи `Speed` multiplier и корми его параметром `MotionSpeed` (мотор уже пишет 0.35…1.0).
4. Шаги синхронизированы по пройденной дистанции (`FootstepPlayer`), поэтому «цоканье» не разъезжается с ногами.

---

## 6. Если что-то не так

| Симптом | Причина / лечение |
|---|---|
| В консоли «Модель не найдена… используется капсула-заглушка» | нет `Resources/Atagi/Characters/Ryzhik.prefab` → выполни п.2 |
| Персонаж стоит в T-позе | Animator без контроллера: перезапусти `Atagi → 2` |
| Модель «утюжит» землю / висит в воздухе | ноги модели не на y=0: поправь `modelOffset` в `PlayerView` |
| Персонаж стоит боком | `modelYaw` в `PlayerView` (по умолчанию 180°) |
| Вокзал пустой, только плита | `Atagi → 3` покажет, каких модулей нет; проверь имена файлов |
| Персонаж проваливается на перроне | у модуля нет меша/коллайдера: `Atagi → 3` включает Read/Write, затем пересобери сцену (`Atagi → 1`) |
| Всё белое/розовое | материалы чужих пайплайнов: `Atagi → 1` пересоздаёт сцену под текущий RP |
