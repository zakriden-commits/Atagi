# Atagi — персонажи ФСБ и жители Атагинска (Unity 2022.3.62f2)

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
  character_fsb.fbx             боец ФСБ (элегантный костюм)  <- база формы 3
  character_fsb_balaclava.fbx   ФСБ №1: балаклава + зелёная форма
  character_fsb_helmet.fbx      ФСБ №2: каска + зелёная форма
  character_fsb_cap.fbx         ФСБ №4: кепка + зелёная форма
  character_woman_casual.fbx    девушка (повседневная одежда)
  character_woman_elegant.fbx   девушка в костюме
  character_woman_dress.fbx     девушка в платье
  character_woman_sport.fbx     спортивная девушка
  character_guy_polo.fbx        парень в поло
  character_guy_jacket.fbx      парень в куртке
  character_muscular.fbx        качок (накачанный мужчина)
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

## Новый каст: жители, качок и ещё ФСБ (25.12.2026)

Собрано из бесплатных CC0-источников (MakeHuman/MPFB2 через Gurugram Life
`people-f.glb`/`people-m.glb`, анимации Quaternius UAL CC0): 4 девушки
с приятными лицами (повседневная одежда, костюм, платье, спортивная),
2 парня (поло / куртка), **качок** (морфинг тела) и 3 новых тела ФСБ —
балаклава с прорезями для глаз и рта, каска и кепка, все в **зелёной форме**;
балаклава/каска/кепка пришиты к кости Head и едут за анимацией головы.
Надпись **ФСБ** билдер ставит на грудь и спину каждой формы (+ на каску/кепку
и на галстук у формы 3).

Внутри каждого нового FBX — **17 анимаций**: ходьба, бег/трусца, **прыжок**,
**падение** (`Death01`), 2 удара + реакция на удар, разговор, сидение,
вождение, танец, плавание и 3 авторские позы задержания: офицер `Grab`
(хватает), житель `Arrest` (руки вверх) и `Kneel` (на коленях, руки за
головой — «протокол»). Подробная таблица «клип → кому» и сценарий
задержания: [`Docs/Characters/CAST_AND_ANIMATIONS.md`](Docs/Characters/CAST_AND_ANIMATIONS.md).

Превью нового каста: [`Docs/Characters/Cast/`](Docs/Characters/Cast/)
и Google Drive: https://drive.google.com/drive/folders/1t42ItRu_F5a1Ab4TVcfBn7tWXewSgCey

## 4 формы ФСБ

| # | Префаб | Что внутри |
|---|--------|------------|
| 1 | `FSB_Form1_BalaclavaCap` | Тело `character_fsb_balaclava.fbx`: балаклава + зелёная форма, **ФСБ** на груди и спине |
| 2 | `FSB_Form2_UniformHelmet` | Тело `character_fsb_helmet.fbx`: каска + зелёная форма, **ФСБ** на груди, спине и каске |
| 3 | `FSB_Form3_ElegantGlassesTie` | Костюм модели + белая рубашка/лацканы, **очки**, галстук с **ФСБ** на лопатке |
| 4 | `FSB_Form4_UniformCap` | Тело `character_fsb_cap.fbx`: кепка + зелёная форма, **ФСБ** на груди, спине и кепке |

Если реалистичная модель пропадёт, формы строятся на лоу-поли `fsb.fbx`,
а если и его нет — процедурно из примитивов. Проект не ломается.

## Как собрать (в Unity)

1. Открыть проект в **Unity 2022.3.62f2**, дождаться компиляции (0 ошибок).
2. **FSB → Setup FBX Import (Humanoid)** — один раз: Humanoid-риг, Scale 1,
   Standard-материалы для всех 19 FBX (15 реалистичных + 4 лоу-поли).
3. **FSB → Build All 4 Characters** — префабы четырёх форм + материалы + сцена-витрина.
   Опционально: **FSB → Build Base Character Prefabs (FBX)** — префабы всех тел
   `Assets/Prefabs/Characters/Character_<key>.prefab` (девушки остаются ~1.60 м,
   мужчины нормируются к 1.80 м).
4. Открыть `Assets/Scenes/FSB_Characters.unity`, нажать Play.

## Персонажи в коде

`CharacterLibrary.Spawn(key, parent, pos)` (`Assets/Scripts/CharacterLibrary.cs`).
Ключи: реалистичные старые — `character`, `character_civilian`, `character_bus`,
`character_taxi`, `character_fsb`; новый каст — `character_woman_casual`,
`character_woman_elegant`, `character_woman_dress`, `character_woman_sport`,
`character_guy_polo`, `character_guy_jacket`, `character_muscular`,
`character_fsb_balaclava`, `character_fsb_helmet`, `character_fsb_cap`;
лоу-поли — `citizen`, `taxi_driver`, `bus_driver`, `fsb`. Сначала ищется реалистичная папка `Models/`, потом
`Models/Characters/`. Клипы ищутся по окончанию имени (Blender пишет
префикс `Armature|`).

## Структура

```
Assets/
  Resources/Models/                 реалистичные FBX + текстуры + лицензия CC0
  Resources/Models/Characters/      лоу-поли FBX из Google Drive
  Scripts/
    CharacterLibrary.cs     — загрузка FBX через Resources + Animator (Humanoid)
    FSBCharacterForm.cs     — enum четырёх форм
    FSBCharacter.cs         — компонент корня префаба формы
  Editor/
    FSBCharacterBuilder.cs  — генератор 4 форм (реалистичные FBX + fallback)
    FBXImportSettings.cs    — настройки импорта всех FBX (Humanoid)
  Prefabs/  Materials/  Scenes/   — создаются билдером
Docs/Characters/           — фотки/рендеры + инструкции
Packages/manifest.json     — только встроенные модули Unity
ProjectSettings/ProjectVersion.txt — 2022.3.62f2
```
