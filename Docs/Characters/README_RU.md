# Atagi / «Атагинск» — персонажи (часть 1)

Готовые 3D-модели жителей и бойцов ФСБ: Blender → FBX → Unity 2022.3.62f2 (Built-in RP).
Всё сгенерировано кодом в Blender, лицензия — CC0 (см. `/CREDITS.md`).

## Что лежит где

| Файл | Что это |
|---|---|
| `Assets/Resources/Models/Characters/citizen.fbx` | Гражданин: худи, джинсы, кроссовки |
| `Assets/Resources/Models/Characters/taxi_driver.fbx` | Водитель такси: жилет со светоотражателями, кепка |
| `Assets/Resources/Models/Characters/bus_driver.fbx` | Водитель автобуса: китель, галстук, фуражка |
| `Assets/Resources/Models/Characters/fsb.fbx` | Боец ФСБ: балаклава, белая маска, бронежилет |
| `Assets/Resources/Models/character.fbx` | Копия `citizen.fbx` — на случай ключа `character` по ТЗ |
| `Tools/Blender/atagi_characters.py` | Генератор моделей (риг + анимации + экспорт + рендер) |
| `Tools/Blender/make_sheets.py` | Сборка подписанных листов из рендеров |
| `Docs/Characters/renders/*.png` | Рендеры: спереди, три четверти, позы |
| `Docs/Characters/*_front_labeled.png` | Подписанные листы «спереди» (их же кладём в Google Drive) |
| `Docs/Characters/*_poses_sheet.png` | Листы анимаций Idle / Walk / Punch / Sit |
| `Docs/Characters/overview.png` | Все четыре персонажа в один ряд |

## Технические характеристики

* **Габариты**: рост 1.78–1.82 м, ноги на Y = 0, центр по X = 0, лицо смотрит в **+Z** (в Blender персонаж
  смотрит в −Y, экспорт `axis_forward='-Z', axis_up='Y'` — стандартное преобразование осей Unity).
* **Масштаб**: 1.0 — модель уже в метрах, поле Scale Factor в Unity не трогать.
* **Полигонаж**: 9.2k–11k треугольников на персонажа (один меш, один сабмеш на материал).
* **Скелет**: 21 кость, имена под авто-маппинг Unity Humanoid —
  `Hips, Spine, Chest, Neck, Head, Shoulder.L/R, UpperArm.L/R, LowerArm.L/R, Hand.L/R,
  UpperLeg.L/R, LowerLeg.L/R, Foot.L/R, Toes.L/R`.
  (Суффиксы `.Left`/`.Right` — их понимает и авто-маппинг, и наш код.)
* **Скиннинг**: жёсткая привязка «часть тела → кость» (weight = 1.0). Не «плывёт» на изгибах,
  не тянет геометрию, идеально для лоу-поли.
* **Анимации** (24 fps, клипы в FBX): `Idle` (96 к), `Walk` (32 к), `Run` (20 к),
  `Punch` (16 к), `Arrest` (44 к), `Sit` (96 к). Первые три и `Sit` — зациклены (первый кадр = последний).
* **Материалы**: Principled BSDF, только базовый цвет + roughness/metallic, без текстур — Unity создаст
  Standard-материалы при импорте (Material Creation Mode = Standard / Use External Materials).

## Настройки импорта в Unity (для каждого .fbx)

На вкладке **Model**:
* Scale Factor **1**
* Convert Units — **вкл**
* Bake Axis Conversion — **вкл**
* Import BlendShapes — выкл
* Import Cameras / Lights — **выкл**
* Normals — **Import**, Tangents — **Calculate MikkTSpace**
* Material Creation Mode — **Standard**, Material Location — **Use External Materials (Legacy)**
* Mesh Compression — **Off** (иначе «схлопываются» мелкие детали), Optimize Mesh — вкл
* Read/Write — **выкл**, Generate Colliders — **выкл** (коллайдеры в игре процедурные)

На вкладке **Rig**:
* Animation Type — **Humanoid**
* Avatar Definition — **Create From This Model**
* (для уже созданного аватара одного из персонажей можно переиспользовать его для остальных)

На вкладке **Animation**:
* Import Animation — вкл, Import Messages — вкл
* В списке Clips появятся `Armature|Idle`, `Armature|Walk`, … (Blender пишет префикс имени арматуры).
  В коде клипы ищем по окончанию имени — см. пример ниже.

## Как это подхватить в коде (ключи для `ModelLibrary`/нового `CharacterLibrary`)

Слаг = имя файла. Предлагаемые ключи:

```
citizen      -> Assets/Resources/Models/Characters/citizen.fbx      (RU: Гражданин)
taxi_driver  -> Assets/Resources/Models/Characters/taxi_driver.fbx  (RU: Водитель такси)
bus_driver   -> Assets/Resources/Models/Characters/bus_driver.fbx   (RU: Водитель автобуса)
fsb          -> Assets/Resources/Models/Characters/fsb.fbx          (RU: Боец ФСБ)
```

Загрузка без внешних пакетов (Resources + Instantiate):

```csharp
public static class CharacterLibrary
{
    public static bool Has(string key) =>
        Resources.Load<GameObject>("Models/Characters/" + key) != null;

    // Возвращает экземпляр с Animator (Humanoid), масштабированный под нужный рост.
    // Возвращает null, если ассета нет — вызывающий код строит процедурную заглушку.
    public static GameObject Spawn(string key, Transform parent, Vector3 localPos,
                                   float targetHeight = 1.80f, float yaw = 0f)
    {
        var prefab = Resources.Load<GameObject>("Models/Characters/" + key);
        if (prefab == null) return null;

        var go = Object.Instantiate(prefab, parent);
        go.name = "Humanoid_" + key;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // рост: у моделей он уже ~1.80 м, подгоняем только если просят другой
        float h = MeasureHeight(go);
        if (h > 0.01f) go.transform.localScale = Vector3.one * (targetHeight / h);

        var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        var avatar = FindAvatar(key);
        if (avatar != null) anim.avatar = avatar;
        anim.applyRootMotion = false;
        return go;
    }

    static float MeasureHeight(GameObject go)
    {
        var r = go.GetComponentInChildren<Renderer>();
        return r == null ? 0f : r.bounds.size.y;
    }

    static Avatar FindAvatar(string key)
    {
        // Unity не даёт Resources.Load<Avatar> — аватар достаём из того же FBX:
        var prefab = Resources.Load<GameObject>("Models/Characters/" + key);
        return prefab != null ? prefab.GetComponent<Animator>()?.avatar : null;
    }

    // Клипы Blender приходят с префиксом "Armature|", поэтому ищем по окончанию.
    public static AnimationClip FindClip(Animator anim, string clipName)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return null;
        foreach (var c in anim.runtimeAnimatorController.animationClips)
            if (c.name == clipName || c.name.EndsWith("|" + clipName) || c.name.EndsWith(clipName))
                return c;
        return null;
    }
}
```

Дальше — в `Humanoid.cs` (или `Pedestrian.cs`) завести поле `GameObject externalBody` и, если
`CharacterLibrary.Spawn(...)` вернул объект, скрывать процедурные части тела, оставляя логику
(`Speed`, `Running`, `PunchTime`, `Masked`, `SetVisible`, `Punch`) без изменений:

* `Speed` → параметр Animator `Speed` (Blend Tree Idle/Walk/Run) или прямое переключение клипов;
* `Running` → «Run»;
* `Punch()` → `Animator.Play("Punch")` + `PunchTime` = длина клипа;
* `Masked` (ФСБ) → у нас маска — часть меша, поэтому для «гражданского вида» ФСБ-модели
  либо второй вариант модели без маски (скажи — сгенерирую `fsb_nomask`), либо скрываем
  объект «маска» через `SetVisible`.

## Как перегенерировать / поправить модели

```bash
# 1) в Blender (headless) — модели + рендеры:
blender --background --python Tools/Blender/atagi_characters.py -- --mode all

# 2) листы с подписями:
python3 Tools/Blender/make_sheets.py
```

Полезные режимы: `--mode models` (только FBX), `--mode render`, `--mode qa` (быстрые
черновые рендеры в /tmp), `--only citizen,fsb`.

Все пропорции, цвета и позы — в таблицах вверху файла (`BONES`, `PALETTE`, `P`/`anim_*`).
Меняется одна цифра → перегенерация занимает секунды (FBX) или пару минут (рендеры).

## Что дальше (по большому ТЗ)

1. Машины 8 типов (`sedan … cyber`) + `police` — тот же пайплайн, только кузов, без колёс.
2. Здания-модули 3–5 этажей (окна/вывески/крыша).
3. Если хочется «как в Mixamo/Quaternius» — можно заменить эти модели на скачанные CC0-паки:
   имена файлов и структура папок уже совпадают, код подстановки от этого не меняется.
