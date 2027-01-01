# Atagi · AI-пайплайн (модели, риг, анимации, звук, арт)

Цель — быстро получить скин «Рыжик», зимние ассеты и звуки шагов по снегу, не нанимая 3D-художника на старте.
Ниже — конкретный маршрут «идея → ассет в Unity 6» и подводные камни.

---

## 1. Карта инструментов

| Задача | Инструмент | Что отдаёт | Цена/лицензия |
|---|---|---|---|
| Концепт-арт персонажа/UI | Scenario, Leonardo, Midjourney, SDXL/Flux через ComfyUI | PNG | платно/подписка; для UI хватает 2–3 итераций |
| 3D-модель по тексту/картинке | **Meshy**, **Tripo**, **Rodin (Hyper3D)**, локально — [Tencent-Hunyuan/Hunyuan3D-2](https://github.com/Tencent-Hunyuan/Hunyuan3D-2), [Stability-AI/stable-fast-3d](https://github.com/Stability-AI/stable-fast-3d) | GLB/FBX + текстуры | у сервисов free-tier; локальные модели требуют GPU 12 ГБ+ |
| Авто-риг + анимации | **Mixamo** (бесплатно), **AccuRIG** (ActorCore), **DeepMotion**, **Plask**, **Rokoko Vision** | FBX со скелетом и клипами | Mixamo — бесплатно с Adobe ID |
| Правка/дожим анимаций | **Cascadeur** (free tier) | FBX | бесплатная версия для физправдоподобных поз |
| Мокап с телефона | Rokoko Vision / DeepMotion / [Unity Live Capture](https://github.com/Unity-Technologies/UnityLiveCapture) | FBX | условно-бесплатно |
| Звуки шагов, амбиент | **AudioGen** ([facebookresearch/audiocraft](https://github.com/facebookresearch/audiocraft)), **ElevenLabs SFX**, Stable Audio | WAV | локально/подписка |
| Озвучка NPC (диспетчер вокзала) | ElevenLabs / Silero TTS | WAV/MP3 | подписка/бесплатно (Silero) |
| UI-арт, рамки, иконки | SDXL/Flux + ControlNet (круглые рамки, рисованные панели) | PNG с альфой | локально/сервис |
| Текстуры снега/льда | Materialize, Poly (Adobe), ambientCG (не ИИ) | PNG/PBR | смешанно |

> Практика: **концепт от ИИ → 3D от Meshy/Tripo → риг+анимации в Mixamo**. Это самый короткий рабочий маршрут: у Meshy/Tripo уже есть встроенный авто-риг, но Mixamo даёт лучшие анимации ходьбы.

---

## 2. «Рыжик»: пошагово

### Шаг 1. Концепт

Промпт (проверенный стиль, см. `docs/art/ryzhik_concept.png`):

```
Full body character concept, stylized semi-realistic MMO rookie, young man, bright ginger short hair,
beige-tan winter jacket over brown hoodie, dark brown cargo pants, worn leather boots,
relaxed pose, painterly hand-painted game art, neutral gray background, turnaround, no text
```

Требования к концепту, чтобы 3D получился с первого раза:

* одна поза A-pose/T-pose на нейтральном фоне;
* никаких мелких деталей на старте (шнурки, молнии — потом текстурой);
* однотонные крупные формы (куртка, штаны, ботинки) — ИИ-моделлеры «плывут» на мелком.

### Шаг 2. 3D-модель

* **Meshy / Tripo**: «Image to 3D» → качество `high` → экспорт **GLB**.
* Локально: Hunyuan3D-2 (`gradio`) → GLB.
* Обязательно проверьте в Blender: стопы на `y=0`, рост ~1.8 м, лицо в +Z, вес ≤ 20k трис.

### Шаг 3. Риг и анимации (Mixamo)

1. Загрузите GLB/FBX в Mixamo → **Auto-Rigger** (маркеры: подбородок, запястья, локти, колени, пах).
2. Скачайте клипы (Format: **FBX for Unity**, 30 fps, без keyframe reduction):
   `Idle`, `Walking`, `Running`, `Jump`, `Falling Idle`, `Falling To Landing`.
3. Опция «In Place» обязательна — иначе персонаж будет «уезжать» относительно CharacterController.

### Шаг 4. Импорт в Unity 6

1. Положите FBX в `Assets/Atagi/Art/Characters/Ryzhik/`.
2. На модели: `Rig → Animation Type: Humanoid` → `Avatar Definition: Create From This Model` → `Configure` (проверить T-pose, зелёные галочки).
3. `Materials → Extract Materials` (иначе материалы будут внутри FBX).
4. Все клипы: `Loop Time` для idle/walk/run, `Root Transform Rotation → Bake Into Pose` + `Based Upon: Original` — чтобы анимация не вращала капсулу.
5. Создайте `RyzhikAnimator.controller`:
   * параметры: `Speed` (float), `MotionSpeed` (float), `Grounded` (bool), `Jump` (trigger);
   * `Blend Tree` 1D по `Speed`: idle → walk → run;
   * переход `Jump` (trigger) → `Falling`;
   * `Any State → Jump` с условием `Jump`.
6. В префабе `Player_Ryzhik`: удалите `Visual` (болванку), вставьте модель, поставьте `Animator` с контроллером. `PlayerMotor` сам найдёт Animator в детях и начнёт писать параметры.

### Шаг 5. Скин как данные

`Account.skinId = "rookie_ryzhik"` — дефолтный скин. Когда скинов станет несколько:

```csharp
[CreateAssetMenu(menuName = "Atagi/Skin")]
public class SkinDefinition : ScriptableObject
{
    public string id;              // "rookie_ryzhik"
    public string displayName;     // "Рыжик"
    public GameObject prefab;      // модель с Humanoid-ригом
    public Sprite icon;
}
```

Дальше `SessionContext.SkinId` выбирает префаб в `PlayerSpawner`, а `PlayerIdentity.SetSkin(id, "Рыжик")` обновляет нейм-плейт.

---

## 3. Звук шагов по снегу

### Вариант A (быстро, офлайн): AudioGen

```python
# audiocraft (AudioGen)
prompt = "footsteps in fresh snow, single boot step, crunch, close mic, no reverb"
# сгенерировать 8–12 вариантов по 0.4–0.8 c, обрезать атаку, нормализовать -14 LUFS
```

Требования к сэмплам: mono 44.1 kHz, 0.3–0.6 с, без хвоста реверба, 6–10 вариантов на поверхность (движок рандомизирует pitch ±7 %).

### Вариант B (сервис): ElevenLabs SFX

Промпты: `snow crunch boot step`, `wooden platform footstep`, `ice crack step`, `stone pavement step`.

### Вариант C (без ассетов вообще)

`ProceduralFootsteps` уже синтезирует приличный «хруст» кодом (шум + зернистая модуляция + огибающая). Это дефолт в проекте — можно выпускать прототип без единого wav.

### Как подключить реальные записи

1. Кинуть wav в `Assets/Atagi/Art/Audio/Footsteps/`.
2. Открыть `Assets/Atagi/Resources/FootstepLibrary.asset`.
3. Для каждой поверхности задать `clips[]`, `volume`, `pitchRange`.
4. Для кастомных поверхностей (деревянный перрон, лёд) — повесить `FootstepSurfaceTag` на объект.

---

## 4. Арт лаунчера и HUD

* Лаунчер: 16:9 ключевой арт 1920×1080 (или 2560×1440), тёмный левый край под текст. Уже сгенерирован: `Launcher/Assets/launcher_bg.png`.
* HUD: ИИ хорошо рисует **рамки и иконки**, плохо — точные размеры. Поэтому рамка миникарты сделана шейдером (`MinimapMask.shader`), а не картинкой: не мылится, не требует 9-slice.
* Промпты для рамок: `ornate circular map frame, hand painted, winter theme, gold and dark blue, transparent background, game UI, flat 2D`.

---

## 5. Чек-лист «ассет готов к игре»

- [ ] Модель: Humanoid, ≤4 кости/вершина, стопы на 0, рост 1.8 м, ≤20k трис.
- [ ] Анимации: In-Place, Loop Time, имена параметров совпадают с `PlayerMotor`.
- [ ] Материалы вынесены из FBX, текстуры сжаты (ASTC/DXT), нет «розового» шейдера.
- [ ] Звуки: mono, нормализованы, без реверба, 6–10 вариантов на поверхность.
- [ ] Лицензия каждого ассета записана в `docs/ASSET_CREDITS.md` (создайте, когда появятся покупные ассеты).
- [ ] Проверено на целевом железе: FPS ≥ 60 в 1080p на вокзале.
