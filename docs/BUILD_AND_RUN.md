# Atagi · Сборка и запуск

## 0. Что нужно

| Инструмент | Версия | Зачем |
|---|---|---|
| Unity Hub + Unity Editor | **6000.7.1f1 (Unity 6 LTS)** | клиент игры |
| Модуль сборки **Windows Build Support (IL2CPP)** | для Unity 6000.7.1f1 | собрать `Atagi.exe` |
| .NET SDK | **8.0** | собрать лаунчер (WPF) |
| Git | любая | версии |

Проверка .NET: `dotnet --version` → `8.x.x`.

---

## 1. Открыть Unity-проект

1. Unity Hub → **Add → Add project from disk** → выберите папку `UnityProject` (в ней лежат `Assets/` и `ProjectSettings/ProjectVersion.txt`).
2. Hub предложит версию **6000.7.1f1** — согласитесь (если такой нет, поставьте ближайшую Unity 6 LTS; проект не использует версионно-специфичных API).
3. Первый импорт займёт 1–3 минуты (ставятся пакеты из `Packages/manifest.json`).
4. Если Unity спросит про **Input System** и перезапуск — согласитесь (Restart).
5. Если появилось окно **Unity Package Manager Error** («cannot be found») — нажмите **Quit**, удалите папку `Library` и файл `Packages/packages-lock.json`, откройте проект снова. Манифест в репозитории уже содержит только те пакеты, которые есть в любой Unity 6.

> Проект по умолчанию работает и на **Built-in**, и на **URP**: генератор сцены сам выбирает шейдеры под активный пайплайн. Хотите URP — `Assets → Create → Rendering → URP Asset`, затем `Project Settings → Graphics → Scriptable Render Pipeline Settings` = этот ассет.

---

## 2. Сгенерировать сцену

1. Меню **Atagi → 1. Создать сцену Bootstrap** → «Создать».
2. Скрипт создаст:
   * `Assets/Atagi/Scenes/Bootstrap.unity` (и добавит в Build Settings),
   * `Assets/Atagi/Prefabs/Player_Ryzhik.prefab`,
   * материалы в `Assets/Atagi/Materials/`,
   * `Assets/Atagi/Resources/FootstepLibrary.asset` (пустая — звуки пока процедурные),
   * слои `Player` и `IgnoreMinimap`, свет, туман, землю 1200×1200 м, вокзал, камеру, HUD, снег.
3. Меню **Atagi → 2. Проверить настройки проекта** — покажет ошибки/предупреждения (Company Name, Color Space, Input Handling, сцена в Build Settings).

---

## 3. Запуск в редакторе

Нажмите **Play**. Ожидаемый сценарий:

1. Появляется экран **«ПЕРВЫЙ ЗАХОД · СОЗДАНИЕ ПАРОЛЯ»** (ник берётся из `editorFallbackNickname` = `Дени_Закри`).
2. Введите пароль (6–64 символа) дважды → **«Создать пароль и играть»**.
3. Курсор захватывается, «Рыжик» стоит на перроне «Амбулаторной», внизу слева — миникарта.
4. При следующем Play откроется уже **«ВХОД В АККАУНТ»** — введите тот же пароль.

Сбросить аккаунт: **Atagi → 5. Сбросить локальные аккаунты**.

### Управление

| Клавиша | Действие |
|---|---|
| `W A S D` | движение относительно камеры |
| `Shift` | бег |
| `CapsLock` | медленный шаг |
| `Space` | прыжок |
| Мышь | камера, колесо — зум |
| `M` (или кнопка «С» на карте) | режим «север сверху / по игроку» |
| `+ / −` на карте | зум миникарты (18–120 м) |
| `Esc` | освободить/захватить курсор |

---

## 4. Собрать клиент

**Atagi → 3. Собрать Windows x64** → результат в `UnityProject/Builds/Windows/Atagi.exe`.

Вручную: `File → Build Settings` → платформа `Windows x86_64` → сцена `Bootstrap` в списке → **Build**.

Перед билдом проверьте `Player Settings`:

| Параметр | Значение |
|---|---|
| Company Name | `Atagi` (влияет на путь сохранений) |
| Product Name | `Atagi` |
| Run In Background | ✅ |
| Fullscreen Mode | Fullscreen Window (или Windowed для отладки) |
| Scripting Backend | IL2CPP (релиз), Mono (быстрая итерация) |
| Api Compatibility | .NET Standard 2.1 |
| Managed Stripping | Low (пока не настроены link.xml) |

---

## 5. Собрать лаунчер

```powershell
cd Launcher
dotnet build -c Release
# или готовый однофайловый exe:
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ../Builds/Launcher
```

Требуется **.NET 8 Desktop Runtime** на машине игрока (`--self-contained true` избавит от этой зависимости, но exe будет ~150 МБ).

Что попадает в `Builds/Launcher`:

```
Atagi.Launcher.exe      ← лаунчер
Atagi.Launcher.dll      ← (если не single-file)
servers.json            ← список серверов (правится без пересборки)
Assets/launcher_bg.png  ← уже внутри exe (Resource)
```

---

## 6. Итоговая раскладка «как у игрока»

```
Atagi/
├── Atagi Launcher.exe        ← запускается первым
├── servers.json
└── Game/
    ├── Atagi.exe             ← клиент Unity
    ├── Atagi_Data/
    ├── UnityPlayer.dll
    └── ...
```

Лаунчер ищет клиент так (`GameProcessLauncher.ResolveGamePath`):

1. путь из `%LOCALAPPDATA%\Atagi\launcher.json` (если задан кнопкой «Найти игру»);
2. `Atagi.exe` рядом с лаунчером;
3. `Game/Atagi.exe`, `../Atagi.exe`;
4. `Builds/Windows/Atagi.exe` (dev-раскладка репозитория, поиск вверх до папки с `UnityProject/Assets`).

Если ничего не найдено — лаунчер покажет «Найти игру» и запомнит выбранный путь.

---

## 7. Аргументы клиента

```
Atagi.exe -nick "Дени_Закри" -server "Chechnya" -launcherPid 12345
```

| Аргумент | Значения | Смысл |
|---|---|---|
| `-nick`, `--nick`, `-nickname` | ник в формате `Имя_Фамилия` | кто вошёл; повторно валидируется в игре |
| `-server` | `Chechnya` (по умолчанию) | имя сервера, показывается в HUD |
| `-launcherPid` | число | для будущего «свернуть/развернуть» и авто-закрытия |
| `-dev` | флаг | отладочные функции (зарезервировано) |

Поддерживаются обе формы: `-nick значение` и `--nick=значение`.

---

## 8. Где лежат данные

| Что | Windows-путь |
|---|---|
| Аккаунты игры | `%USERPROFILE%\AppData\LocalLow\<Company>\Atagi\accounts.json` |
| Логи игры | `...\LocalLow\<Company>\Atagi\logs\session_*.log` |
| Настройки лаунчера | `%LOCALAPPDATA%\Atagi\launcher.json` |
| Лог лаунчера | `%LOCALAPPDATA%\Atagi\launcher.log` |

Быстрый доступ: **Atagi → 4. Открыть папку данных игрока**.

---

## 9. Частые проблемы

| Симптом | Причина | Решение |
|---|---|---|
| «Ник не передан лаунчером» | клиент запущен напрямую без `-nick` и не в редакторе | запускайте через лаунчер либо Play в редакторе |
| При открытии проекта: `com.unity.modules.vr ... cannot be found` | в вашей сборке Unity 6 больше нет модуля VR, а он был в старом манифесте | манифест уже исправлен; удалите папку `Library` и файл `Packages/packages-lock.json`, затем откройте проект заново |
| Ошибка «Ник должен быть на кириллице» | введён латинский ник | `Дени_Закри`, а не `Deni_Zakri` |
| Кнопки/поля не реагируют | нет `EventSystem` | пересоздайте сцену через `Atagi → 1` (скрипт создаёт EventSystem сам) |
| Материалы розовые | включён URP, но сцена собрана под Built-in | перегенерируйте сцену или назначьте URP Asset в Graphics |
| Не слышно шагов | пустая `FootstepLibrary` и выключенные процедурные звуки | `FootstepPlayer → Generate Placeholders = ✅` |
| Миникарта прямоугольная | не найден шейдер `Atagi/UI/MinimapMask` | проверьте, что `Assets/Atagi/Shaders/MinimapMask.shader` импортирован |
| Персонаж «плывёт» без анимаций | у Animator нет контроллера (так и задумано в прототипе) | подключите Mixamo-контроллер, см. `docs/AI_PIPELINE.md` |
| Лаунчер не стартует | нет .NET 8 Desktop Runtime | поставьте runtime или соберите self-contained |
| `dotnet build` не находит WPF | сборка на Linux/macOS | лаунчер только под Windows (`net8.0-windows`) |

---

## 10. Что дальше

`docs/ROADMAP.md` — мультиплеер (FishNet), серверная авторизация, кварталы города, экономика, сезонный пропуск.
