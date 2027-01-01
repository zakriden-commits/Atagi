# Сюда — модель и анимации «Рыжика» (Mixamo)

Скачивать вручную **не нужно**: меню **`Atagi → 0. Скачать персонажа и анимации`** само
тянет файлы из папки Drive и кладёт их в эту папку.

## Что уже подключено к автоскачиванию

| Файл | Роль в игре | Как качать в Mixamo |
|---|---|---|
| `Ch42_nonPBR.fbx` | **тело персонажа** (одетый, с текстурой) | Characters → Download FBX Binary, **T-pose**, **With Skin** |
| `Breathing Idle.fbx` | Idle (дыхание) | Animations, **Without Skin**, In Place |
| `Walking.fbx` | Walk | Animations, **Without Skin**, In Place |
| `Running (1).fbx` | Run | Animations, **Without Skin**, In Place |
| `Unarmed Jump.fbx` | Jump | Animations, **Without Skin**, In Place |
| `Injured Run Jump.fbx` | Fall (падение) | Animations, **Without Skin**, In Place |
| `Hook Punch.fbx` | удар по ЛКМ | Animations, **Without Skin**, In Place |
| `Dying.fbx` | резерв (смерть) | Animations, **Without Skin** |

## Как код выбирает, что откуда брать

- **Тело** — FBX, у которого есть skinned-mesh и **ноль анимаций** (это `Ch42_nonPBR.fbx`).
  Если такого нет — берётся файл со словом `body`/`character`/`nonpbr` в имени, иначе самый крупный.
- **Клипы** — из самых **лёгких** файлов (чистые анимации без скина). «zombie»-анимации
  в конце очереди, чтобы удар не превратился в зомби-замах.
- Роль определяется по слову в имени файла: `idle`/`breath`, `walk`, `run`, `jump`, `injured`/`fall`, `punch`/`hook`/`attack`, `dying`.

## Порядок в Unity

1. `Atagi → 0` — скачать (повторно ничего не качается, есть кэш в `%LOCALAPPDATA%\Atagi\AssetCache`).
2. `Atagi → 2` — импорт Humanoid + Animator (Idle→Walk→Run, Jump, Fall, Attack), сборка префаба.
3. `Atagi → 3` — проверка кита вокзала.
4. `Atagi → 1` — пересборка сцены.
5. Play.

В Console после шага 2 будет строка `[Atagi] Файлы персонажа (N): …` — по ней видно
роль каждого файла и число клипов. Если что-то не так, пришли её целиком.
