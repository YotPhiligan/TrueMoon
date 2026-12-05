# Aether Player — ENG7b.1–3

`TrueMoon.Aether.Player` — самостоятельная App/UI integration без зависимости от
Editor package. Low-level `UseAetherLocalRuntime(PlayerStart)` находится в
`TrueMoon.Aether.Runtime` и не требует UI. Runtime/Tooling физически разделены
в ARCH3.3; Player-only closure не содержит Tooling/Editor. Комбинированный deployment
может включать эти DLL, но Player/child не создают их графы.

## Запуск и конфигурация

`AetherLaunchOptions.ParseAsync` использует общий single-use CLI parser/schema.
Default combined host — Editor, Player-only host — Player; selectors `--editor`,
`--player`, `--runtime` взаимоисключающие. `--runtime` требует защищённый bootstrap.
Даже пустое/некорректное наличие bootstrap/parent/control identity не разрешает
fallback в Player/Editor. Полный `RuntimeBootstrap.ReadEnvironment` остаётся
обязательным self-check child до App. Формат/ownership bootstrap не изменён.

Player требует явные `--artifact` и `--scene`; world JSON — default, legacy
snapshot только с `--scene-format snapshot`. Дополнительно `--width`, `--height`,
`--title`, `--font`, `--report`, `--validation`, `--experimental-gi`. Editor принимает `--project` и
`--runtime-host`; Player их отвергает. Unknown/scalar duplicates/positionals,
неверные dimensions, форматы и role-specific options — ошибки до App.
CLI и entry examples: [Player](../../Examples/AetherPlayer/README.md),
[combined host](../../Examples/AetherHost/README.md).

Composition root выбирает источники и priorities. Прямой callback
`UseAetherPlayer(start, fonts, configure)` копирует и проверяет startup options.
`UseConfiguredAetherPlayer` использует **точный** `PlayerOptions.Schema`
(`Aether:Player`) и стандартный prepared profile/App configuration stage;
composition root явно добавляет schema и sources. Artifact/scene/protected
identity не являются обычными пользовательскими overrides. Настройки не читаются
из окружения и не разбираются на каждом кадре.

### Экспериментальное GI

Для оконного Player используйте `--experimental-gi` или
`PlayerOptions.ExperimentalGlobalIllumination = true`. В общем профиле
настройка называется `Aether:Player:ExperimentalGlobalIllumination`.
Локальный Runtime также принимает явный параметр в
`UseAetherLocalRuntime(start, experimentalGlobalIllumination: true)`.
По умолчанию GI выключено.

В игровом реестре добавьте `LightingComponents.Register(builder)`, а в
схемы нового документа — `LightingComponents.PointLightSchemaV3`. У сущности источника
есть обычный `Transform` и `PointLight` с полями `enabled`, `intensity`,
`colorR`, `colorG`, `colorB`. Цвет задаётся в линейном RGB. Источник
использует мировую позицию на завершённом тике. Выключение, смена цвета
и перемещение обрабатываются при следующем захвате сцены. Текущее
освещение на локальной Vulkan-поверхности с мешами включает прямой свет
с DDA-тенями и один диффузный отскок. Поддерживаются до восьми активных
точечных источников. В версии схемы `PointLight` 2 поле `shadowRadius`
задаёт радиус диска в мировых единицах от 0 до 4. При нуле, в том числе в
схеме v1, используется жёсткая тень. При положительном радиусе профиль
Player накапливает две выборки за кадр в окне из 16. На локальном сбросе
он добавляет вторую пару при разных результатах первой или при прежней
полутени в самом пикселе либо у соседа в радиусе четырёх пикселей.
Когда проход не поддерживает историю, используются восемь фиксированных
выборок. В ECS радиус источника задаётся через `PointLight.ShadowRadius`.
Прямые тени используют геометрию того же кадра, а пробы обновляются своим
пакетом с бюджетом лучей и видимостью до центра источника.

В схеме `PointLight` 3 поле `influenceRadius` задаёт дальность света от
центра лампы в мировых единицах. Forward проверяет её для видимой точки,
а GI — для точки попадания первичного луча пробы. Обе проверки выполняются
до луча видимости от поверхности к лампе. Ноль означает затухание без
ограничения дальности. Схемы 1 и 2 читаются с нулевым радиусом влияния.
В ECS задайте `PointLight.InfluenceRadius`. `ShadowRadius` независимо
задаёт размер диска для тени. Планировщик GI резервирует лучи в рамках
бюджета 1024 по источникам, чью область влияния может достичь луч пробы.
Рабочий предел возраста пробы — 96 кадров. Очередь резервирует лучи
для проб, чей срок обновления приближается, затем обслуживает пробы
у изменившейся геометрии и ламп. Для раскладки, которую невозможно
обойти за 96 кадров при заданном бюджете, предел повышается до
достижимого числа кадров.

Приёмка с PNG через тот же граф Player доступна в
`PlayerProbe --scenario … --experimental-gi` для оконного сценария.
`--direct-only` и `--indirect-only` показывают отдельные вклады для
измерений, сохраняя исходный цвет поверхности и обновление проб.
`--rebuild-dda` включает контрольную полную перестройку сетки при движении
геометрии. `--profile-frames` показывает кадр на каждом тике и записывает
в `frame-profile.json` время подготовки и показа, а также время и режим
обновления DDA. С `--gpu-timestamps` в этот отчёт добавляются затраты GPU
на отрисовку и обновление проб. Эти флаги относятся к оконному сценарию
`PlayerProbe`. С `--runtime-soft-shadows` диагностика использует тот же
профиль, что обычный Player. Профиль замера с `--profile-frames` без
флагов накопления служит контролем с восемью фиксированными выборками.
`--ignore-probe-light-range` включает контроль GI с неограниченной
дальностью ламп. `--direct-light-range=4` задаёт общий диагностический радиус прямого
света 4 мировые единицы для всех ламп. `--direct-light-tiles` добавляет к этой проверке
списки источников по экранным плиткам 16×16, которые строятся на CPU.
В обоих режимах проверка расстояния выполняется до DDA. Обновление проб
берёт те же источники сцены и собственный бюджет. GPU-таймстемпы
относятся к отрисовке и вычислению проб. `LightTileBuildMilliseconds`
в отчёте измеряет построение списков на CPU.
Профиль `PlayerProbe --forward-plus-profile <scenario> <artifact> <scene> <output> <Forward|GpuTiles|GpuClusters|GpuCompactTiles> <8|16|32|64|128>`
измеряет прямой свет в оконном Player. Для жёстких DDA-теней задайте лампам
`shadowRadius = 0`. Для GPU-режимов таймстемп включает compute-проход
построения списков и отрисовку.
В `forward-profile.json` поле `DrawGpuMilliseconds` показывает общий
интервал GPU, `RenderPassGpuMilliseconds` — графический проход. Режимы
со списками также записывают `LightListBuildGpuMilliseconds` для compute
и `LightListTransitionGpuMilliseconds` для перехода к графическому проходу.
В режиме `GpuCompactTiles` построение включает проекцию во временные маски
и их уплотнение в общий массив 8-битных индексов ламп.
`GpuTilesRead` и `GpuCompactTilesRead` выводят контрольную сумму индексов.
`GpuTilesNoDda` и `GpuCompactTilesNoDda` рассчитывают прямой свет без лучей
видимости. Сравнение этих пар использует графический таймстемп, а цвет
контрольного PNG сверяется внутри каждого режима диагностики.
`GpuCompactTilesWordReuse` и `GpuCompactTilesWordReuseRead` используют
одно загруженное слово для четырёх индексов в полном проходе и при выводе
контрольной суммы соответственно.
Профиль рассчитан на стресс-сцены с числом источников до 128.
[Сравнение на Tales 26](HISTORY.md#arch1f8-tales26-gpu-forward-plus-2026-12-04) ·
[Замер при 64 и 128 лампах](HISTORY.md#arch1f8-tales26-wide-gpu-light-tiles-2026-12-04) ·
[Раздельные таймстемпы](HISTORY.md#arch1f8-tales26-forward-stage-timestamps-2026-12-04) ·
[Маски и компактные списки](HISTORY.md#arch1f8-tales26-gpu-compact-light-lists-2026-12-04) ·
[Чтение списков отдельно от DDA](HISTORY.md#arch1f8-tales26-light-list-read-2026-12-04) ·
[Повторное использование слова индексов](HISTORY.md#arch1f8-tales26-light-word-reuse-2026-12-04).
Флаг `--temporal-shadows` включает две выборки на источник
с положительным радиусом и скользящее окно видимости до 16 выборок. При
движении камеры выбирается соответствующий пиксель прошлого кадра с проверкой
глубины и нормали. При движении окклюдеров история сбрасывается по источнику
в затронутой области. В `frame-profile.json` поле `ShadowHistoryFrames`
показывает возраст глобального окна, `ShadowDirtyRegions` — число изменённых
объёмов, а `ShadowReprojectsCamera` отмечает кадры с изменившейся проекцией.
`--shadow-history-view` показывает возраст первых двух источников в красном
и зелёном каналах. Синий канал кодирует результат проверки. Уровни 1–6 из 8
соответствуют общему сбросу, повторному использованию, выходу за границы,
несовпадению нормалей, несовпадению глубины и отсутствию поверхности.
С `--four-rays-on-reset` при сбросе вычисляются четыре свежие выборки для
конкретного источника. С `--extra-rays-on-mixed-reset` вторая пара вычисляется
только там, где из первых двух лучей ровно один дошёл до источника.
`--extra-rays-on-penumbra-reset` добавляет вторую пару также там, где
до локального сброса маска показывала полутень и прошла проверку глубины
и нормали. Все выборки на сбросе вычисляются по текущей геометрии.
Каждый флаг требует `--temporal-shadows`. Выбрать можно один режим сброса.
Дополнительный флаг `--four-rays-on-reprojection-reject` требует
`--temporal-shadows` и даёт четыре свежие выборки при отклонении
перепроекции. Его можно сочетать с `--extra-rays-on-penumbra-reset`, чтобы
при локальном сбросе учитывать прежнюю полутень.
`--neighbor-penumbra-on-reset` включает радиус один пиксель с восемью
соседями. `--neighbor-penumbra-radius=2` добавляет внешний ряд из
шестнадцати пикселей. `--neighbor-penumbra-radius=3` добавляет ещё
двадцать четыре пикселя по периметру 7×7. `--neighbor-penumbra-radius=4`
добавляет тридцать два пикселя по периметру 9×9, а
`--neighbor-penumbra-radius=5` — сорок пикселей по периметру 11×11.
При указании нескольких флагов действует больший радиус.
Поиск идёт вокруг перепроецированного пикселя,
и соседи должны пройти проверку глубины и нормали. Флаги требуют
`--temporal-shadows` и сочетаются с `--extra-rays-on-penumbra-reset`.
Полутень соседей влияет на число свежих выборок при локальном сбросе.
`--four-rays-on-penumbra-camera-motion` включает экспериментальный
пересчёт предыдущей пары при движении камеры, если валидная старая
маска показывает полутень или свежая пара дала разные результаты.
Пересчитанная пара заменяет соответствующие выборки в том же окне.
Для сравнения с рабочим профилем используйте этот флаг вместе с
`--runtime-soft-shadows`. Красный и зелёный каналы диагностики
показывают число пар в окне.
[Контрольные прогоны](SCENARIO_TESTING.md).

`PlayerStart.CaptureAsync` проверяет content-addressed artifact и точный host
fingerprint без загрузки game code, затем ограниченно читает/хеширует/валидирует
scene и сохраняет immutable данные. После capture scene file не читается снова.
Перед actual game load artifact повторно валидируется и pin удерживается до
успешного game cleanup. `BuildIdentity.ForPlayer(targetEntry)` позволяет publisher
получить fingerprint доставленного Player с идентичными shared binaries.
Никакого автоматического SDK/build/source/project lookup в Player нет.

## Graph и lifetime

Player использует прежние game entry/`IFactory<IGameSession,Type>`, collectible
loader, SceneSnapshot/SceneWorld и RuntimeProtocol input/tick contracts **локально**.
Не создаёт AetherHost/compiler/project watcher, runtime child/parent handler,
control pipe/server или fake NativeRuntimeLease. World остаётся у game session.
Game logic должна предоставлять primitive либо mesh render capability для окна.

`UseAetherPlayer` регистрирует typed View/data/style и DI factory, standalone
HostedUiWindow, PlayerInput и PlayerWindow. View создаётся UI owner thread,
контролы принадлежат дереву. Shared dependencies заимствуются. В loop нет
container resolution. Окно управляет 60 Hz fixed tick и bounded 30 Hz render;
render extent вписывается в существующий 1920×1080 profile. Zero/tiny extent
приостанавливает rendering и Playing до нового реального показа.

Локальный surface экспортирует Vulkan slots и импортирует их в текущий GL процесс
через настоящий SafeProcessHandle; работает прежняя external-memory/semaphore
синхронизация, ledger и Vulkan retirement fence. Skia удерживает одну независимую
GPU-копию и точный presentation ticket. Upload/production не заменяет actual UI
presentation; mesh допуск проверяет актуальные scene/content/camera revisions.
Resize закрывает старый ticket и дренирует прежнюю generation; явный Pause не
отменяется последующим показом. WASD held, bounded look и E edge очищаются при
Escape/focus loss/suspend/Stop; resize также снимает capture.

Stop сначала закрывает admission/отменяет loop, дренирует local surface и mesh
resources **при живом UI context**, затем освобождает game/World/loader и window.
Closing handler не ждёт собственную window Completion. Failed startup сам
очищает частично созданную game session; failed retirement сохраняет владельцев
и допускает retry. Factory products имеют явного владельца; DI aliases используют
не владеющие AppServiceLifecycle wrappers и не освобождают сервис повторно.

## Проверки и границы

[Воспроизводимый native proof](../../ManualTests/PlayerProbe/README.md),
[история](HISTORY.md#eng7b12-2026-11-12), [manifest/SHA](ENG7B12_BASELINE.json).
ENG7b.3 завершён2026-11-16: [матрица/миграция](LAUNCH_ACCEPTANCE.md),
[полная запись](HISTORY.md#eng7b3-2026-11-16), [manifest/SHA](ENG7B3_BASELINE.json).
Source/published/fresh и SDK-free Player проверены с точными package/shared/native
payloads. Нет live переключения Editor↔Player, subsystem native-state migration,
logical content checkpoint, SDK publishing UI, production textures/import, device-loss
или общей release/performance acceptance. Kul — отдельный optional scene bridge;
он не включён в эту launch fixture.

20.11.2026 в отдельном [срезе ARCH1f.5](HISTORY.md#arch1f5-player-imported-png-2026-11-20)
Player показал импортированную PNG из двух frozen builds на Vulkan. В A → B → A
подтверждены точные ревизии и пиксели после выноса исходников и Nom. Профили
source Debug, published Release и закрытый feed прошли с Cobalt и Microsoft DI.
