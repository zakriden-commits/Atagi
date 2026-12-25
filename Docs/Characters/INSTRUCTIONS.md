# Atagi / «Атагинск» — персонажи (часть 1)

Источник: Google Drive, папка **«Atagi — Персонажи (часть 1)»** → «FBX для Unity»,
документ «Atagi — персонажи — инструкции» (25.12.2026). Файлы ниже скачаны
в репозиторий как есть (CC0, см. исходный `/CREDITS.md` в Drive-архиве).

## Что лежит где

| Файл | Что это |
|---|---|
| `Assets/Resources/Models/Characters/citizen.fbx` | Гражданин: худи, джинсы, кроссовки |
| `Assets/Resources/Models/Characters/taxi_driver.fbx` | Водитель такси: жилет со светоотражателями, кепка |
| `Assets/Resources/Models/Characters/bus_driver.fbx` | Водитель автобуса: китель, галстук, фуражка |
| `Assets/Resources/Models/Characters/fsb.fbx` | Боец ФСБ: балаклава, белая маска, бронежилет |
| `Docs/Characters/*.png` | Фотки/рендеры: спереди, три четверти, позы, обзор всех четырёх |

## Технические характеристики

- Габариты: рост 1.78–1.82 м, ноги на Y = 0, центр по X = 0, лицо смотрит в +Z.
- Масштаб: 1.0 — модель уже в метрах, Scale Factor в Unity не трогать.
- Полигонаж: 9.2k–11k треугольников (один меш, один сабмеш на материал).
- Скелет: 21 кость, имена под авто-маппинг Unity Humanoid (Hips, Spine, Chest,
  Neck, Head, Shoulder.L/R, UpperArm.L/R, LowerArm.L/R, Hand.L/R,
  UpperLeg.L/R, LowerLeg.L/R, Foot.L/R, Toes.L/R).
- Анимации (24 fps, клипы в FBX): Idle, Walk, Run, Punch, Arrest, Sit.
- Материалы: только базовый цвет + roughness/metallic, без текстур —
  Unity создаст Standard-материалы при импорте.

## Настройки импорта в Unity

Выполняются автоматически: меню **FSB → Setup FBX Import (Humanoid)**
(`Assets/Editor/FBXImportSettings.cs`). Вручную это: Scale Factor 1,
Convert Units вкл, Import BlendShapes/Cameras/Lights выкл, Mesh Compression Off,
Material Creation Mode Standard, Rig → Humanoid / Create From This Model,
Animation → Import Animation вкл.

## Как подхватить в коде

`Assets/Scripts/CharacterLibrary.cs` — ключи `citizen`, `taxi_driver`,
`bus_driver`, `fsb`; методы `Has`, `Spawn`, `FindAvatar`, `FindClip`
(клипы ищутся по окончанию имени, т.к. Blender пишет префикс `Armature|`).

## Формы ФСБ в этом проекте

`Assets/Editor/FSBCharacterBuilder.cs` строит 3 формы на базе **реалистичной**
MakeHuman-модели `Assets/Resources/Models/character_fsb.fbx` (CC0, текстуры в
`Assets/Resources/Models/Textures/character/`; рядом лежат `character.fbx`,
`character_civilian.fbx`, `character_bus.fbx`, `character_taxi.fbx`):
1. Балаклава + кепка ФСБ, надпись ФСБ на кепке и груди.
2. Зелёная форма (зелёная нагрудная панель + погоны) + каска, надпись ФСБ.
3. Элегантный вид (белая рубашка + лацканы) + очки + галстук с надписью ФСБ.

Тело нормируется билдером под рост 1.80 м, ноги на Y = 0, лицо в +Z.
Если реалистичной модели нет, используется лоу-поли `fsb.fbx` из таблицы выше,
а если и его нет — формы строятся процедурно из примитивов.
