# Atagi — 3 формы персонажей ФСБ (Unity 2022.3.62f2)

## Реалистичные модели (основные)

Настоящие люди, а не кубики: набор **MakeHuman / MPFB2 (CC0 1.0)** из архива
`Ataginsk_Unity_96ffcc3.zip` — тело человека с кожей, причёской и одеждой,
текстуры прилагаются. Анимации в архиве — Quaternius CC0. Лицензия:
`Assets/Resources/Models/Licenses/Gurugram-Life-LICENSE-MakeHuman-CC0.txt`.

```
Assets/Resources/Models/
  character.fbx                 мужчина (casual)
  character_civilian.fbx        гражданин
  character_bus.fbx             водитель автобуса
  character_taxi.fbx            водитель такси
  character_fsb.fbx             боец ФСБ (элегантный костюм)  <- база для форм 1–3
  Textures/character/           текстуры кожи и одежды (Image_0 … Image_23)
  Characters/                   лоу-поли набор из Google Drive (fallback/справка):
                                  citizen.fbx, taxi_driver.fbx, bus_driver.fbx, fsb.fbx
Docs/Characters/*.png           фотки/рендеры лоу-поли набора (15 шт.)
Docs/Characters/INSTRUCTIONS.md инструкция из Drive
```

Рост каждой модели ~1.77 м; билдер сам нормирует тело ровно под **1.80 м**,
ноги на Y = 0, центр по XZ, лицо в +Z.

Фотографии-превью реалистичных моделей (спереди, в три четверти, сбоку +
обзорный лист) лежат в [`Docs/Characters/Realistic/`](Docs/Characters/Realistic/)
и в Google Drive: https://drive.google.com/drive/folders/1Qhh5SHaJZGj0kYTHoaNvTYh2dq4ov_yu
Там же файл **КАК_СОБРАНА_МОДЕЛЬ.txt** — пошагово, откуда взята модель,
как проверена и как собираются формы ФСБ. Учти: `character.fbx` и
`character_civilian.fbx` в исходном архиве — один и тот же файл.

## 3 формы ФСБ (на базе реалистичной character_fsb.fbx)

| # | Префаб | Что внутри |
|---|--------|------------|
| 1 | `FSB_Form1_BalaclavaCap` | Чёрная балаклава на голове + кепка с **ФСБ**, надпись **ФСБ** на груди |
| 2 | `FSB_Form2_UniformHelmet` | Зелёная нагрудная панель + жёлтые погоны + каска, **ФСБ** на груди и каске |
| 3 | `FSB_Form3_ElegantGlassesTie` | Костюм модели + белая рубашка/лацканы, **очки**, галстук с **ФСБ** на лопатке |

Если реалистичная модель пропадёт, формы строятся на лоу-поли `fsb.fbx`,
а если и его нет — процедурно из примитивов. Проект не ломается.

## Как собрать (в Unity)

1. Открыть проект в **Unity 2022.3.62f2**, дождаться компиляции (0 ошибок).
2. **FSB → Setup FBX Import (Humanoid)** — один раз: Humanoid-риг, Scale 1,
   Standard-материалы для всех 9 FBX (5 реалистичных + 4 лоу-поли).
3. **FSB → Build All 3 Characters** — префабы форм + материалы + сцена-витрина.
   Опционально: **FSB → Build Base Character Prefabs (FBX)** — префабы
   `Assets/Prefabs/Characters/Character_{character,character_civilian,character_bus,character_taxi,character_fsb,citizen,taxi_driver,bus_driver,fsb}.prefab`.
4. Открыть `Assets/Scenes/FSB_Characters.unity`, нажать Play.

## Персонажи в коде

`CharacterLibrary.Spawn(key, parent, pos)` (`Assets/Scripts/CharacterLibrary.cs`).
Ключи: реалистичные — `character`, `character_civilian`, `character_bus`,
`character_taxi`, `character_fsb`; лоу-поли — `citizen`, `taxi_driver`,
`bus_driver`, `fsb`. Сначала ищется реалистичная папка `Models/`, потом
`Models/Characters/`. Клипы ищутся по окончанию имени (Blender пишет
префикс `Armature|`).

## Структура

```
Assets/
  Resources/Models/                 реалистичные FBX + текстуры + лицензия CC0
  Resources/Models/Characters/      лоу-поли FBX из Google Drive
  Scripts/
    CharacterLibrary.cs     — загрузка FBX через Resources + Animator (Humanoid)
    FSBCharacterForm.cs     — enum трёх форм
    FSBCharacter.cs         — компонент корня префаба формы
  Editor/
    FSBCharacterBuilder.cs  — генератор 3 форм (реалистичная FBX + fallback)
    FBXImportSettings.cs    — настройки импорта всех FBX (Humanoid)
  Prefabs/  Materials/  Scenes/   — создаются билдером
Docs/Characters/           — фотки/рендеры + инструкции
Packages/manifest.json     — только встроенные модули Unity
ProjectSettings/ProjectVersion.txt — 2022.3.62f2
```
