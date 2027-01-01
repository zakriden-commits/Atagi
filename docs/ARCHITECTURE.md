# Atagi · Архитектура

> KRP/CRMP-подобная основа: **лаунчер → авторизация по постоянному паролю → спавн «Рыжика» на станции «Амбулаторная» → HUD с рисованной миникартой.**

Документ описывает, из чего состоит проект, как данные текут между модулями, где точки расширения под мультиплеер и что именно считается «прототипом», а что — продакшн-кодом.

---

## 1. Общая схема

```
┌───────────────────────────┐        аргументы CLI        ┌────────────────────────────────────┐
│  Atagi.Launcher (WPF)     │  ───────────────────────►   │  Atagi.exe (Unity 6, клиент)       │
│  · фон-арт + сервер-лист  │  -nick "Дени_Закри"         │  GameBootstrap                     │
│  · валидация ника         │  -server "Chechnya"         │   ├─ LaunchArguments               │
│  · кнопка «Играть»        │  -launcherPid 4242          │   ├─ NicknameRule.Validate         │
└───────────────────────────┘                             │   ├─ AuthFlowController (uGUI)     │
                                                          │   │    ├─ создание пароля          │
        %LOCALAPPDATA%\Atagi\launcher.json                │   │    └─ вход по паролю           │
                                                          │   ├─ AuthService + IAccountRepo    │
                                                          │   ├─ PlayerSpawner → Player_Ryzhik │
                                                          │   └─ AtagiHud + MinimapController  │
                                                          └────────────────────────────────────┘
                                                                     │
                                          %AppData%\..\LocalLow\Atagi\Atagi\
                                            accounts.json · logs\session_*.log
```

Два независимых исполняемых файла — так же, как в классических KRP-клиентах: лаунчер обновляется отдельно от игры и умеет запускать её с нужными параметрами.

---

## 2. Сборки (asmdef) и слои

| Сборка | Путь | Зависимости | Ответственность |
|---|---|---|---|
| `Atagi.Runtime` | `UnityProject/Assets/Atagi/Scripts/Runtime` | `Unity.InputSystem` | весь геймплей: загрузка, авторизация, персонаж, HUD, мир |
| `Atagi.Editor` | `UnityProject/Assets/Atagi/Scripts/Editor` | `Atagi.Runtime` | генератор сцены, проверка настроек, сборка билда |
| `Atagi.Tests.EditMode` | `UnityProject/Assets/Atagi/Tests/EditMode` | `Atagi.Runtime`, NUnit | тесты ника, пароля, авторизации, аргументов |
| `Atagi.Launcher` | `Launcher/` (WPF, .NET 8) | — (только BCL + WPF) | лаунчер: сервер-лист, ник, запуск клиента |

Внутри `Atagi.Runtime` код разложен по папкам-слоям:

```
Runtime/
├── Core/         NicknameRule (общий с лаунчером) · LaunchArguments · SessionContext · AtagiPaths · AtagiLog
├── Auth/         Account · AccountDatabase · PasswordHasher · PasswordPolicy · IAccountRepository · JsonAccountRepository · AuthService
├── Character/    PlayerInputReader · PlayerMotor · PlayerCameraRig · FootstepPlayer · FootstepLibrary · ProceduralFootsteps · PlayerIdentity · PlayerSpawner
├── World/        SpawnPointMarker · SnowfallController
├── UI/           UiKit · AuthFlowController · AtagiHud · MinimapController · MinimapBlip  (+ Shaders/MinimapMask.shader)
└── Boot/         GameBootstrap
```

Правило зависимостей: `Boot → (Auth, Character, UI, World) → Core`. Обратных зависимостей нет; `Core` не знает про Unity-сцену (кроме путей/лога).

---

## 3. Один источник правды для ника

Правило «Имя_Фамилия» реализовано **в одном файле**:

```
UnityProject/Assets/Atagi/Scripts/Runtime/Core/NicknameRule.cs
        │                                                   │
        │ (Unity компилирует как обычный ассет)              │ (лаунчер подключает линком)
        ▼                                                   ▼
   Atagi.Runtime                                     Launcher/Atagi.Launcher.csproj
                                                     <Compile Include="..\..\NicknameRule.cs" Link="Shared\NicknameRule.cs" />
```

Лаунчер валидирует ник «на лету» и не пускает с мусором, клиент **повторно** валидирует аргумент `-nick` и нормализует его. Даже если кто-то запустит `Atagi.exe` напрямую с поддельным аргументом, в мир попадёт только валидный ник.

Что делает нормализация (`NicknameRule.Normalize`):

| Ввод | Результат |
|---|---|
| `дени_закри` | `Дени_Закри` |
| `Дени Закри` / `Дени-Закри` / `Дени.Закри` | `Дени_Закри` |
| `Дени__Закри` | `Дени_Закри` |
| `  Дени_ЗАКРИ  ` | `Дени_Закри` |
| `Deni_Zakri` | нормализуется в кириллицу частично → отклоняется как `LatinLetters` |

Ограничения: 2–16 символов на слово, 5–33 всего, `Ё/ё` поддержаны, зарезервированные фрагменты (`admin`, `модератор`, `support`, `atagi`, …) запрещены.

---

## 4. Поток авторизации

```
GameBootstrap.Awake
  ├─ AtagiLog.Init()
  ├─ LaunchArguments.FromEnvironment()        → nick, server, launcherPid
  ├─ NicknameRule.Validate(nick)              → нормализованный ник / ошибка
  ├─ SessionContext.Begin(nick, server)
  ├─ hud.Hide(), курсор разблокирован
  ├─ new AuthService(IAccountRepository)
  └─ AuthFlowController.Create(service, nick, OnAuthenticated)

AuthFlowController
  ├─ AuthService.GetMode(nick):  аккаунт есть? → Login : CreateAccount
  ├─ [CreateAccount] поля «пароль» + «повторите» → AuthService.CreateAccount()
  ├─ [Login]        одно поле «пароль»          → AuthService.Login()
  └─ успех → AuthService вернул Account → OnAuthenticated(account) → Destroy(authScreen)

OnAuthenticated
  ├─ SessionContext.Begin(...) + MarkAuthenticated(skinId)
  ├─ PlayerSpawner.Spawn(nick)      → префаб Player_Ryzhik, ник в PlayerIdentity
  ├─ PlayerCameraRig.Bind(player)   → камера, захват курсора
  ├─ PlayerMotor.CameraTransform    → движение относительно камеры
  ├─ hud.Show() + hud.BindPlayer()  → миникарта получает цель
  └─ hud.Toast("Добро пожаловать …")
```

### Состояния

| Ситуация | Экран | Что дальше |
|---|---|---|
| Первый заход ника на сервере | «ПЕРВЫЙ ЗАХОД · СОЗДАНИЕ ПАРОЛЯ» | создаётся аккаунт, сразу в мир |
| Заход существующего аккаунта | «ВХОД В АККАУНТ» | проверка пароля |
| Неверный пароль | красная ошибка + счётчик попыток | 5 попыток → блокировка |
| Блокировка | «Повторите через N c.» | 60s → 120s → 240s → … ≤ 15 мин |
| Ник не передан | ошибка «Ник не передан лаунчером» | нужно запустить через лаунчер |

---

## 5. Хранилище аккаунтов (прототип сервера)

Файл: `AtagiPaths.AccountsFile` → `<persistentDataPath>/Atagi/accounts.json`
Windows: `%USERPROFILE%\AppData\LocalLow\<Company>\Atagi\accounts.json`

```jsonc
{
  "version": 1,
  "accounts": [
    {
      "nickname": "Дени_Закри",          // нормализованный ник = логин
      "passwordHash": "pbkdf2-sha256$210000$<salt-b64>$<hash-b64>",
      "createdAtUnix": 1767225600,
      "lastLoginUnix": 1767225660,
      "failedAttempts": 0,
      "lockoutCount": 0,
      "lockoutUntilUnix": 0,
      "skinId": "rookie_ryzhik",
      "level": 1,
      "money": 5000,
      "lastServer": "Chechnya"
    }
  ]
}
```

* Запись атомарная: `accounts.json.tmp` → `File.Replace` (+`.bak`).
* Повреждённый файл уходит в `accounts.json.corrupt-<timestamp>`, игра стартует с пустой базой.
* Пароль: **PBKDF2-HMAC-SHA256**, 210 000 итераций, соль 16 Б, ключ 32 Б, сравнение с постоянным временем. Открытый пароль не пишется никуда.
* При входе с устаревшими параметрами хеш молча пересчитывается (`PasswordHasher.NeedsRehash`).

### Как заменить на настоящий сервер

1. Реализовать `IAccountRepository` поверх HTTP (`POST /auth/register`, `POST /auth/login`, `GET /auth/session`).
2. В `GameBootstrap` заменить одну строку:
   ```csharp
   IAccountRepository repository = new HttpAccountRepository(apiBaseUrl);
   ```
3. `AuthService`, `AuthFlowController`, HUD — не меняются.
4. На сервере: Argon2id вместо PBKDF2, TLS, rate-limit по IP и нику, JWT/сессионный токен, привязка персонажа к аккаунту.

---

## 6. Персонаж «Рыжик»

```
Player_Ryzhik (prefab)
├─ CharacterController        height 1.8 · radius 0.32 · slope 48° · step 0.38
├─ PlayerInputReader          новый Input System или старый Input Manager (через #if)
├─ PlayerMotor                ходьба/бег/прыжок, поворот по движению, параметры Animator
├─ FootstepPlayer             шаги по пройденной дистанции + поверхность
├─ PlayerIdentity             ник «Имя_Фамилия» + «Рыжик» над головой
├─ Animator                   пустой (Humanoid-контроллер подключается ассетом)
├─ Visual/                    временная «болванка» из примитивов (заменяется моделью)
└─ FeetAnchor                 точка для рейкаста поверхности и звука шагов
```

### Движение

| Параметр | Значение | Где |
|---|---|---|
| Ходьба | 2.4 м/с | `PlayerMotor.walkSpeed` |
| Бег (Shift) | 5.6 м/с | `runSpeed` |
| Шаг (CapsLock) | 1.1 м/с | `slowWalkSpeed` |
| Ускорение / торможение | 22 / 26 м/с² | `acceleration` / `deceleration` |
| Прыжок | 1.05 м | `jumpHeight` |
| Гравитация | −24 м/с² | `gravity` |
| Coyote-time / jump-buffer | 0.12 / 0.12 с | `coyoteTime`, `jumpBufferTime` |

`CharacterController` (а не Rigidbody) выбран осознанно: предсказуемое управление на ровной плоскости пустыни, никакой физической «жевательности», дешевле для сетевой синхронизации позиции.

### Анимации

`PlayerMotor` пишет в Animator:

| Параметр | Тип | Значение |
|---|---|---|
| `Speed` | Float | 0..1 нормированная скорость |
| `MotionSpeed` | Float | то же, но с минимумом 0.35 (для blend tree «идёт медленно») |
| `Grounded` | Bool | на земле |
| `Jump` | Trigger | момент отрыва |

Пока контроллер не назначен, `PlayerMotor` работает без Animator (`_animatorReady`), поэтому спавн и управление тестируются сразу.

### Звук шагов

Шаг **не привязан к таймеру**: `FootstepPlayer` накапливает реально пройденную дистанцию и играет клип, когда накоплено `stride` (ходьба ≈ 1.9 м, бег ≈ 2.7 м, интерполяция по скорости). Поэтому звук попадает в фазу любого клипа ходьбы/бега, в том числе при ускорении и на лестницах.

* Поверхность определяется рейкастом вниз: `FootstepSurfaceTag` на коллайдере → `PhysicMaterial` по имени → по умолчанию `Snow`.
* Пул из 4 `AudioSource` (spatial blend = 1, logarithmic rolloff, без doppler).
* Если `FootstepLibrary` пуста — клипы **синтезируются** (`ProceduralFootsteps`): зернистый хруст снега, «тук» по дереву, клик по камню, треск льда, мягкая трава + отдельные звуки прыжка и приземления.

---

## 7. HUD и миникарта

HUD собирается кодом (`AtagiHud` + `UiKit`), без префабов и TMP-ассетов:

* скруглённые плашки и «рисованные» спрайты генерируются в рантайме (`UiKit.RoundedSprite`, `CircleSprite`, `ArrowSprite`);
* шрифт — встроенный `LegacyRuntime.ttf` (fallback — системный), поэтому HUD работает в чистом проекте;
* элементы: плашка станции/сервера, ник + скин, подсказки управления, тосты, миникарта.

### Как устроена миникарта

1. `MinimapController` создаёт **отдельную ортографическую камеру** на высоте 60 м, `cullingMask` без слоёв `Player`/`IgnoreMinimap`, `depth = -20`.
2. Камера рендерит в `RenderTexture` 320×320 (bilinear, clamp), `RawImage` выводит её на HUD.
3. Материал `Atagi/UI/MinimapMask` (UI-шейдер) рисует круг, двойное кольцо, внутреннее затемнение и лёгкий «тёплый» грейдинг — рамка не зависит от разрешения и не требует картинок.
4. Метки (`MinimapBlip`) проецируются вручную:

```csharp
// мир → координаты карты (u,v ∈ [-1..1], 1 = край круга), с учётом поворота карты
float yaw = mapYaw * Mathf.Deg2Rad;
float u = delta.x * cos(yaw) - delta.z * sin(yaw);
float v = delta.x * sin(yaw) + delta.z * cos(yaw);
Vector2 normalized = new Vector2(u, v) / viewRadius;
```

5. Режимы: **север сверху** (`M`/кнопка «С») и **по направлению игрока**; зум `+ / −` (18…120 м радиуса), стрелка игрока в центре, компасная «С» скользит по кольцу.

---

## 8. Точки расширения

| Что | Куда смотреть |
|---|---|
| Мультиплеер (позиции, чат, спавн) | `docs/ROADMAP.md` → раздел FishNet |
| Серверная авторизация | `IAccountRepository` |
| Новые скины (в т.ч. «Рыжик» как дефолт) | `Account.skinId` + `PlayerIdentity.SetSkin` |
| Список серверов, пинг, каналы | `Launcher/Services/ServerListProvider.cs` (сейчас `servers.json`) |
| Новые локации/кварталы | `docs/ROADMAP.md`, генератор сцены `AtagiSceneBuilder` |
| Свои звуки шагов | `Assets/Atagi/Resources/FootstepLibrary.asset` |
| Свой HUD (TMP/UI Toolkit) | `AtagiHud.Build()` — единственная точка сборки UI |

---

## 9. Что пока НЕ продакшн

| Прототип | Риск | Что нужно |
|---|---|---|
| Аккаунты в локальном файле | любой может править свой `accounts.json` | серверная авторизация + TLS |
| Ник из CLI | клиент верит лаунчеру в выборе ника | выдача игровой сессии сервером |
| Нет сети | нет других игроков | FishNet + серверный авторитет |
| Модель — примитивы | нет анимаций | Humanoid-модель из Mixamo/Meshy + контроллер |
| Нет анти-чита | скорость можно менять в памяти | серверные проверки скорости/прыжков |
| Пароль без «забыли пароль» | потеря = потеря аккаунта | e-mail/код восстановления на сервере |

---

## 10. Тесты

`UnityProject/Assets/Atagi/Tests/EditMode` — 4 набора: `NicknameRuleTests`, `PasswordHasherTests`, `PasswordPolicyTests`, `AuthServiceTests`, `LaunchArgumentsTests`.

Запуск: `Window → General → Test Runner → EditMode → Run All`.
Логика ника и пароля не зависит от сцены, поэтому тесты идут без загрузки сцены и за секунды.
