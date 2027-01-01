# «Рыжик» — модель и анимации в этой папке

| Файл | Что это | Размер |
|---|---|---|
| `Manplayer.fbx` | человек в гражданской одежде (футболка/джинсы), риг `Bip001` (3ds Max Biped) | 307 КБ |
| `Idles.fbx` | клип `Idle` | 2.9 МБ |
| `Runs.fbx` | клипы `RunLeft` / `RunP` / `RunRight` (используются как бег и как шаг) | 6.8 МБ |
| `Jump.fbx` | клип `Jump` | 1.9 МБ |

**Источник:** образец Unity `Unity-Technologies/Animation-Instancing` (те же файлы лежат в
`Assets/AniInstancing/Example/TestResource/Animations/`).
**Лицензия:** [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) —
разрешено использовать в проектах на Unity. Для коммерческого релиза прочитайте условия.

Текстуры (`body.png`, `head.png`, `armor.png`) в исходном репозитории отсутствуют, поэтому
`Atagi → 2` назначает модели единый «рыжий» материал `M_Ryzhik_Body.mat`.

## Как заменить на свою модель

1. Положи сюда свой Humanoid-FBX (Mixamo: *FBX Binary, T-pose, With Skin*).
2. Анимации — отдельными файлами (*Without Skin*, галочка *In Place*), имена должны содержать
   `idle`, `walk`, `run`, `jump`.
3. Меню **Atagi → 2. Рыжик: модель + анимации** (если префаб уже собран, он будет пересобран).
