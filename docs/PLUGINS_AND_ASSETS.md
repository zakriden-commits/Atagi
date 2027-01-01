# Atagi · Плагины, библиотеки и ассеты под Unity 6

Подборка под **Unity 6000.7.1f1 (Unity 6 LTS)** и стиль «зимний KRP»: реалистично-рисованный MMO, 2D-интерфейс поверх 3D, миникарта-радар.

> Все ссылки — на реальные репозитории; лицензии указаны там, где они есть в репозитории. Перед использованием в коммерческом проекте проверяйте лицензию ещё раз: она может меняться.

---

## 1. Что уже стоит в проекте (Packages/manifest.json)

| Пакет | Версия | Зачем |
|---|---|---|
| `com.unity.inputsystem` | 1.11.2 | новый ввод; код умеет и legacy Input Manager |
| `com.unity.ugui` | 2.0.0 | HUD, авторизация, миникарта (в Unity 6 включает TextMeshPro) |
| `com.unity.test-framework` | 1.4.5 | EditMode-тесты ника/пароля |
| `com.unity.modules.*` | 1.0.0 | базовые движковые модули (физика, аудио, частицы, UI, JSON и т.д.) |

Специально **не** включены, чтобы проект открывался на любой Unity 6 без ошибок резолвинга:

| Пакет | Когда добавлять |
|---|---|
| `com.unity.render-pipelines.universal` | когда захотите URP: `Window → Package Manager → Unity Registry → Universal RP → Install`, затем `Assets → Create → Rendering → URP Asset` и назначить в `Project Settings → Graphics` |
| `com.unity.cinemachine` | если замените собственную камеру на Cinemachine 3 |
| `com.unity.timeline` | для кат-сцен появления на вокзале |
| `com.unity.animation.rigging` | IK рук/взгляда для NPC |

Базовая версия проекта работает на **Built-in** пайплайне — код сам выбирает шейдеры (`Standard` / `URP Lit`), поэтому «розовых» материалов не будет ни в одном режиме.

Проверить/обновить: `Window → Package Manager`. Если у вашей сборки другая версия пакета — Unity предложит обновление, манифест править вручную не обязательно.

---

## 2. GitHub-плагины (проверенные репозитории)

### Ввод, камера, контроллер

| Репозиторий | Лицензия | Что даёт | Как встроить |
|---|---|---|---|
| [Unity-Technologies/InputSystem](https://github.com/Unity-Technologies/InputSystem) | Unity Companion | Actions, геймпад, переназначение клавиш | уже используется в `PlayerInputReader` |
| [Unity-Technologies/com.unity.cinemachine](https://github.com/Unity-Technologies/com.unity.cinemachine) | Unity Companion | готовые камеры, Third Person Follow, шейк | заменить `PlayerCameraRig` на Cinemachine 3 при переходе к продакшену |
| [Unity-Technologies/FPSSample](https://github.com/Unity-Technologies/FPSSample) | Unity Companion | референс сетевого FPS-контроллера и предсказания | читать как пример, не тащить целиком |

### Сеть (следующий этап после прототипа)

| Репозиторий | Лицензия | Что даёт |
|---|---|---|
| [FirstGearGames/FishNet](https://github.com/FirstGearGames/FishNet) | Apache-2.0 | рекомендуемый вариант: лёгкий, есть client-side prediction + CSP для контроллера, sync-компоненты, серверный авторитет |
| [MirrorNetworking/Mirror](https://github.com/MirrorNetworking/Mirror) | MIT | зрелая альтернатива, много готовых примеров, KRP-подобные проекты часто на нём |
| [Unity-Technologies/com.unity.netcode.gameobjects](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects) | Unity Companion | официальный Netcode for GameObjects: минимум кода для «двигать трансформ» |
| [RevenantX/LiteNetLib](https://github.com/RevenantX/LiteNetLib) | MIT | если нужен свой протокол (UDP) под высокочастотные апдейты |
| [Cysharp/MessagePack-CSharp](https://github.com/Cysharp/MessagePack-CSharp) | MIT | бинарная сериализация пакетов (быстрее JSON в 5–20 раз) |

### Асинхронность, DI, утилиты

| Репозиторий | Лицензия | Что даёт |
|---|---|---|
| [Cysharp/UniTask](https://github.com/Cysharp/UniTask) | MIT | async/await без аллокаций: HTTP-авторизация, стриминг ассетов, таймеры |
| [hadashiA/VContainer](https://github.com/hadashiA/VContainer) | MIT | лёгкий DI (быстрый, дружит с IL2CPP) — для разрастания сервисов |
| [modesttree/Zenject](https://github.com/modesttree/Zenject) | MIT | классический DI, если нужна строгая архитектура за счёт скорости |
| [Demigiant/dotween](https://github.com/Demigiant/dotween) | бесплатная версия | твины HUD/миникарты (у нас анимации сделаны вручную, чтобы не тянуть зависимости) |
| [microsoft/Microsoft.Unity.Analyzers](https://github.com/microsoft/Microsoft.Unity.Analyzers) | MIT | анализаторы: `Update()` без кеширования, `GetComponent` в цикле и т.п. |
| [GlitchEnzo/NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) | MIT | ставить NuGet-пакеты (например `Konscious.Security.Cryptography` для Argon2id) прямо в Unity |

### Модели, риггинг, анимации

| Репозиторий | Лицензия | Что даёт |
|---|---|---|
| [Unity-Technologies/com.unity.cloud.gltfast](https://github.com/Unity-Technologies/com.unity.cloud.gltfast) | Unity Companion | быстрый импорт glTF/GLB с кожей и анимациями (основной формат для AI-моделей) |
| [KhronosGroup/UnityGLTF](https://github.com/KhronosGroup/UnityGLTF) | MIT | альтернативный glTF-импортёр/экспортёр (нужен для пайплайна «Unity → блендер → Unity») |
| [vrm-c/UniVRM](https://github.com/vrm-c/UniVRM) | MIT | VRM-модели и жёсткая спецификация Humanoid-скелета — удобно для скинов игроков |
| [Unity-Technologies/com.unity.formats.fbx](https://github.com/Unity-Technologies/com.unity.formats.fbx) | Unity Companion | FBX Exporter: выгружать сцены/персонажей в Blender |
| [Unity-Technologies/Animation-Instancing](https://github.com/Unity-Technologies/Animation-Instancing) | Unity Companion | GPU-анимация для толпы NPC на вокзале |
| [Unity-Technologies/animation-jobs-samples](https://github.com/Unity-Technologies/animation-jobs-samples) | Unity Companion | примеры Animation Rigging / Jobs для процедурных движений |
| [Unity-Technologies/UnityLiveCapture](https://github.com/Unity-Technologies/UnityLiveCapture) | Unity Companion | мокап с веб-камеры/телефона (лицо, тело) |
| [Unity-Technologies/com.unity.demoteam.digital-human](https://github.com/Unity-Technologies/com.unity.demoteam.digital-human) | Unity Companion | 4D-пайплайн цифрового человека (если пойдёте в высокий реализм NPC) |

> Пакет **Animation Rigging** (`com.unity.animation.rigging`) ставится из Package Manager (не GitHub): IK-руки на руль, взгляд, приседания.
> Пакет **ProBuilder** ([Unity-Technologies/com.unity.probuilder](https://github.com/Unity-Technologies/com.unity.probuilder)) — быстро блокировать вокзал и кварталы.

### Графика, эффекты, погода

| Репозиторий | Лицензия | Что даёт |
|---|---|---|
| [Unity-Technologies/Graphics](https://github.com/Unity-Technologies/Graphics) | Unity Companion | исходники URP/HDRP: свои проходы, кастомные шейдеры, доработка тумана |
| [Unity-Technologies/UniversalRenderingExamples](https://github.com/Unity-Technologies/UniversalRenderingExamples) | Unity Companion | примеры Renderer Features — удобно для «рисованного» outline/пост-эффектов |
| [Unity-Technologies/VisualEffectGraph-Samples](https://github.com/Unity-Technologies/VisualEffectGraph-Samples) | Unity Companion | снег, дым из труб, пар изо рта — референсы VFX |
| [keijiro/Smrvfx](https://github.com/keijiro/Smrvfx) | MIT | сглаженные mesh-эффекты (снежные заносы, «следы» на снегу) |
| [keijiro/Klak](https://github.com/keijiro/Klak) | MIT | быстрые шейдерные/визуальные утилиты Keijiro (шум, линии, поле) |
| [Unity-Technologies/BoatAttack](https://github.com/Unity-Technologies/BoatAttack) | Unity Companion | эталонная URP-сцена: вода, туман, освещение (полезно для атмосферы) |

### UI, текст, контент

| Репозиторий | Лицензия | Что даёт |
|---|---|---|
| [YarnSpinnerTool/YarnSpinner](https://github.com/YarnSpinnerTool/YarnSpinner) | MIT | диалоги NPC (дежурный по вокзалу, торговцы) |
| [JamesNK/Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json) | MIT | JSON, когда `JsonUtility` мало (словари, вложенность) |
| [Unity-Technologies/com.unity.multiplayer.samples.coop](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop) | Unity Companion | «Boss Room»: пример кооп-игры с сессиями и лобби |

---

## 3. Ассеты: что и где брать (бесплатно/CC0)

| Категория | Источник | Комментарий |
|---|---|---|
| Humanoid-модель + анимации | [Mixamo](https://www.mixamo.com) (бесплатно с Adobe ID) | авто-риг и библиотека idle/walk/run/jump; лучшее соотношение «время/качество» для «Рыжика» |
| Модели/скины от ИИ | Meshy, Tripo, Hunyuan3D-2 (см. `docs/AI_PIPELINE.md`) | экспорт **GLB** → glTFast |
| Звуки шагов по снегу | [freesound.org](https://freesound.org) (CC0/CC-BY), [Sonniss GDC Game Audio Bundle](https://sonniss.com/gameaudiogdc) | ищите `snow footsteps crunch`, `boots snow`, `wood footsteps` |
| Амбиент зимнего города | Sonniss, freesound | ветер, редкие птицы, гул вокзала |
| Текстуры снега/камня | [ambientCG](https://ambientcg.com), [Poly Haven](https://polyhaven.com) (CC0) | 1K–2K PBR достаточно |
| HDRI неба (сумерки) | Poly Haven | для скайбокса вместо плоского цвета |
| UI-иконки | [game-icons.net](https://game-icons.net) (CC BY 3.0), [Kenney](https://kenney.nl) (CC0) | монеты, сумки, квесты, транспорт |
| Шрифты | Google Fonts: **Manrope / Inter** (UI), **Oswald / Bebas Neue** (заголовки) | OFL — можно использовать в коммерческой игре |
| Музыка для лаунчера | freesound, Pixabay Music | зимний эмбиент |

### Требования к модели игрока (важно для Unity)

* Humanoid-риг, **≤ 4 кости на вершину** (Mixamo и glTFast это соблюдают).
* Полигоны: 8–20k треугольников на игрока, 1–2 материала, текстуры 1K–2K.
* Высота модели ~1.8 м, стопы на y≈0, лицо в +Z — тогда наш `CharacterController` (`height 1.8`, `radius 0.32`, `center y 0.9`) подходит без правок.
* Анимации: idle, walk, run, jump_start/fall/land. Параметры Animator должны называться `Speed`, `MotionSpeed`, `Grounded`, `Jump` — их пишет `PlayerMotor`.

---

## 3.1 Built-in конвейер устарел: что это значит и как перейти на URP

Unity Hub показывает у проекта предупреждение **«Встроенный конвейер рендеринга устарел»**. Это не ошибка:
начиная с **Unity 6.5** Built-in объявлен устаревшим, но **поддерживается до Unity 6.7 включительно** — то есть в
вашей `6000.7.1f1` он работает полностью. Предупреждение можно просто закрыть и спокойно играть.

Переходить на URP стоит тогда, когда понадобится пост-обработка (Bloom, виньетка, цветокор) и нормальные тени —
и обязательно до перехода на Unity 7. Код проекта уже готов к обоим вариантам: шейдеры выбираются по
`GraphicsSettings.currentRenderPipeline`, цвет пишется в `_BaseColor`/`_Color` по наличию свойства.

**Миграция за 7 шагов (15 минут):**

1. `Window → Package Manager → Unity Registry → Universal RP → Install` — Unity сама подберёт версию под 6000.7
   (в `manifest.json` ничего вписывать руками не нужно, поэтому версия не «сломается»).
2. `Assets → Create → Rendering → URP Asset (with Universal Renderer)` → положить в `Assets/Atagi/Resources/Rendering/`.
3. `Edit → Project Settings → Graphics` → **Default Render Pipeline** = созданный `*_RenderPipelineAsset`.
4. `Project Settings → Quality` → для каждого уровня качества в поле **Render Pipeline Asset** поставить тот же ассет.
5. `Project Settings → Player → Rendering → Color Space` = **Linear** (URP требует Linear).
6. Меню **`Atagi → 1. Создать сцену Bootstrap`** заново — генератор пересоздаст материалы уже на
   `Universal Render Pipeline/Lit` (и снег на `Universal Render Pipeline/Particles/Unlit`).
7. В URP Asset включить **Shadows** (Distance 50, Cascades 2) и **Opaque Texture** — миникарте она не нужна, но
   прозрачности в UI рисуются корректнее.

Если после миграции миникарта станет пустой — значит шейдер `Atagi/UI/MinimapMask` не попал в `SRPDefaultUnlit`;
лечится добавлением `Tags { "LightMode" = "SRPDefaultUnlit" }` в Pass, напишите — поправлю.

---

## 4. Как подключать плагины правильно

1. **Всё из GitHub — в `Assets/ThirdParty/<PluginName>/`** со своим `asmdef` (если его нет) и файлом `LICENSE`.
2. Код проекта (`Atagi.Runtime`) не должен ссылаться на плагин напрямую: оборачивайте в интерфейс (`IAccountRepository`, `IPlayerInputSource`, …).
3. Пакеты Unity — только через `Packages/manifest.json` (не копированием в `Assets`).
4. URP: если включаете, назначьте `URP Asset` в `Project Settings → Graphics` — код сам переключит материалы на URP-шейдеры (`LitShader()` в `AtagiSceneBuilder`, `CreateMaterial()` в `SnowfallController`).
5. Плагины с нативными библиотеками (SQLite, Steamworks) — только под целевую платформу, иначе билд упадёт на другой ОС.

---

## 5. Минимальный набор «сделать красиво» на этой неделе

1. Модель «Рыжика» из Mixamo (autorig) + 5 клипов анимаций → Animator + Humanoid.
2. `FootstepLibrary.asset`: 4–6 сэмплов снега, 2 дерева, 2 камня.
3. `Post-processing` в URP: Bloom + Vignette + Color Adjustments (тёплые фонари, холодные тени).
4. HDRI сумерек + лёгкий туман (уже включён в сцене).
5. Иконки для миникарты (game-icons.net) — магазин, вокзал, заправка.
