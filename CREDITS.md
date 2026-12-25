# CREDITS / Лицензии ассетов

Проект **Atagi / «Атагинск»**. Ниже — источники ассетов, авторы и лицензии.

## 3D-модели персонажей (часть 1)

| Файл | Автор | Лицензия | Источник / как получен |
|---|---|---|---|
| `Assets/Resources/Models/Characters/citizen.fbx` | Atagi Team (сгенерировано кодом) | **CC0 1.0** (Public Domain) | `Tools/Blender/atagi_characters.py` |
| `Assets/Resources/Models/Characters/taxi_driver.fbx` | Atagi Team (сгенерировано кодом) | **CC0 1.0** | `Tools/Blender/atagi_characters.py` |
| `Assets/Resources/Models/Characters/bus_driver.fbx` | Atagi Team (сгенерировано кодом) | **CC0 1.0** | `Tools/Blender/atagi_characters.py` |
| `Assets/Resources/Models/Characters/fsb.fbx` | Atagi Team (сгенерировано кодом) | **CC0 1.0** | `Tools/Blender/atagi_characters.py` |
| `Assets/Resources/Models/character.fbx` | Atagi Team (копия citizen.fbx) | **CC0 1.0** | `Tools/Blender/atagi_characters.py` |

Модели построены процедурно из примитивов в Blender (скрипт в репозитории): своя геометрия,
свой скелет (21 кость, Humanoid-совместимый), свои анимации (Idle/Walk/Run/Punch/Arrest/Sit).
Никакие сторонние модели, текстуры или анимации не использованы — поэтому претензий по
лицензиям нет, ассеты можно использовать и распространять как CC0.

Рендеры в `Docs/Characters/` (`*_front.png`, `*_3q.png`, `*_pose_*.png`, `*_front_labeled.png`,
`*_poses_sheet.png`, `overview.png`) — тоже CC0, отрендерены в Blender Cycles (CPU).

## Инструменты

| Инструмент | Версия | Лицензия |
|---|---|---|
| Blender (через Python-модуль `bpy`) | 5.0.1 | GPL-2.0-or-later (используется только как инструмент сборки, в бинарники игры не попадает) |
| Pillow (сборка презентационных листов) | 13.0.0 | MIT-CMU |
| Шрифт DejaVu Sans (подписи на листах) | 2.37 | Свободная лицензия DejaVu (Bitstream Vera + изменения, разрешено использование и распространение) |

## Планируется (по большому ТЗ)

Если в проект попадут внешние CC0/CC-BY паки (Kenney Car Kit / City Kit, Quaternius
Ultimate Vehicles / Modular Characters, Poly Pizza, ambientCG, Mixamo), записи добавятся сюда
по форме: **файл — автор — лицензия — ссылка**. Для CC-BY в обязательном порядке будет указан
автор и ссылка на оригинал.
