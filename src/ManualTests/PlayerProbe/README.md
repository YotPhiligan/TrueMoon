# ENG7b.1–2 native proof

[Перевод ссылок DDA блоками и паузы между показами](../../docs/engine/SCENARIO_TESTING.md#dda-packed-26)
в профиле `mask-sun-packed` с `--frame-path`.

[Адресация вершин в ссылках ячеек DDA](../../docs/engine/SCENARIO_TESTING.md#dda-address-26)
в профилях `mask-sun-unified`, `mask-sun-resident` и `mask-sun-address`.

[Раздельные буферы статических и динамических вершин DDA](../../docs/engine/SCENARIO_TESTING.md#dda-resident-26)
в профиле `mask-sun-resident`.

[Повторное использование геометрии и частичная запись в Vulkan](../../docs/engine/SCENARIO_TESTING.md#dda-stream-26)
в профилях `mask-sun-cull` и `mask-sun-stream`.

[Кеш меток и интервалы показа](../../docs/engine/SCENARIO_TESTING.md#dda-cache-26)
в профиле `mask-sun-cull`.

[Отсечение до чтения вершин и счётчики соседних ячеек](../../docs/engine/SCENARIO_TESTING.md#dda-cull-26)
в профилях `mask-sun-cull` и `mask-sun-cull-count`.

[Проверки групп DDA, чтение вершин и пересечения лучей солнечного диска](../../docs/engine/SCENARIO_TESTING.md#dda-packet-26)
в отдельных режимах без атомарных счётчиков.

[Выборка 4→8 по просвечиванию и прямой лучевой контроль](../../docs/engine/SCENARIO_TESTING.md#sun-thin)
без счётчиков.

[Плавный возврат от четырёх лучей к восьми](../../docs/engine/SCENARIO_TESTING.md#sun-blend)
у границы отсечения солнечного диска.

[Плавные веса и минимум четыре направления](../../docs/engine/SCENARIO_TESTING.md#sun-weights)
для сравнения мерцания и времени GPU без счётчиков.

[Адаптивная выборка солнечного диска](../../docs/engine/SCENARIO_TESTING.md#sun-adaptive)
сопоставляется с полным диском при одинаковом центре каскадов.

[Солнечные каскады и причины переходов к DDA](../../docs/engine/SCENARIO_TESTING.md#sun-focus)
включают раздельные запуски для времени, счётчиков и лучевого эталона.

[Профили освещения MaskDepthFast](../../docs/engine/SCENARIO_TESTING.md#mask-fast-light)
для сравнения видимости неба, лучей DDA, теней, GTAO, рассеяния и просвечивания.

[Сжатие области DDA](../../docs/engine/SCENARIO_TESTING.md#dda-domain)
в прямом Forward включено по умолчанию. Для сравнения с прежними границами
добавьте `--dda-retain-domain` при `--render-profile=<path> --profile-frames --gpu-timestamps`.
Для проверки обновления списков на новой области повторите обычный запуск
только с `--dda-full-rebuild`. Профиль сообщает AdaptiveDomain, а каждый
кадр — GridColumns и DomainCompacted.

[Полная пересборка DDA](../../docs/engine/SCENARIO_TESTING.md#dda-stream)
для сравнения с обычным Direct Forward включается ключом `--dda-full-rebuild`
при `--render-profile=<path> --profile-frames --gpu-timestamps`.
В обычном запуске оставьте все ключи `--dda-*` выключенными.
Явный `--dda-split` выбирает прежний эксперимент без обеих оптимизаций.

[Обход групп и списки ячеек DDA](../../docs/engine/SCENARIO_TESTING.md#dda-cells)
проверяйте с `--dda-split --dda-stages`, затем добавьте `--dda-skip-short`,
затем `--dda-incremental-cells`. Во всех трёх запусках оставьте кеш
границ выключенным. Сравнивайте одинаковые тики до и после смены LOD.

[Кеш границ в PackRayBoxes](../../docs/engine/SCENARIO_TESTING.md#dda-boxes)
включается через `--dda-box-cache` вместе с `--dda-split --dda-stages`.
Для контроля уберите только `--dda-box-cache`. Сверяйте BoxesTicks, BoxHits,
BoxCandidates и полное время подготовки освещения.

[Сравнение WriteSkyline](../../docs/engine/SCENARIO_TESTING.md#dda-skyline)
использует `--dda-split --dda-stages`. Для контрольного запуска добавьте
`--dda-skyline-reproject`. Сверяйте SkylineReusedTriangles и SkylineTicks.

[Таймеры DDA](../../docs/engine/SCENARIO_TESTING.md#dda-stages)
включаются через `--dda-stages` вместе с `--dda-split`. Сверяйте с тем
же профилем без детальных таймеров. Время дано в тиках Stopwatch.

[Причина обновления DDA](../../docs/engine/SCENARIO_TESTING.md#dda-split)
появляется в Lighting как GridReason и GridFirstRange. Для парной проверки
Forward добавьте `--dda-split` к профилю с `--profile-frames --gpu-timestamps`
во втором запуске. Объединение диапазонов помечено GridUpdate 3.

[Путь кадра в сценарии](../../docs/engine/SCENARIO_TESTING.md#frame-path)
записывается с `--render-profile=<path> --profile-frames --gpu-timestamps --frame-path`.
Для последовательных интервалов задайте `--profile-stride=1`. Кадры с
EncodedPng и следующие за ними интервалы считать отдельно.

[Отрисовка масок в Forward](../../docs/engine/SCENARIO_TESTING.md#mask-depth)
проверяется на одной сборке с `--profile-frames --gpu-timestamps`.
Сопоставьте обычный режим с `--profile-light=mask-front`, `mask-depth`
и `mask-both`. Для [буфера видимости и аппаратных счётчиков](../../docs/engine/SCENARIO_TESTING.md#mask-visibility)
используйте `mask-visibility`. Диагностику `mask-count`, `mask-depth-count` и
`mask-visibility-count` запускайте отдельно от измерения времени.
[Интервалы GPU для глубины, ID и цвета](../../docs/engine/SCENARIO_TESTING.md#mask-stages)
проверяйте через `mask-depth`, `mask-depth-front`, `mask-depth-fast`,
`mask-id-off`, `mask-id-on`, `mask-visibility` и `mask-depth-dark`.

[Разложение стоимости солнечных теней](../../docs/engine/SCENARIO_TESTING.md#sun-stages)
проверяется через `--profile-light=sun-skip`, `sun-lit`, `sun-hard`,
`sun-filter`, `sun-dda` и обычный режим с GPU timestamps.

[Раздельные замеры GPU в Forward](../../docs/engine/SCENARIO_TESTING.md#gpu-forward)
включают интервал построения каскадов, проход графики и контрольные варианты
освещения. Для заданного диапазона используйте `--profile-from` и `--profile-stride`.
Для [проверки переполнений списков неба](../../docs/engine/SCENARIO_TESTING.md#sky-counters)
добавьте `--profile-frames --gpu-timestamps --profile-light=sky-counters`.
Для сравнения времени повторите сценарий без `--profile-light`.
[Резервные списки](../../docs/engine/SCENARIO_TESTING.md#sky-pool) проверяются
с `--profile-light=sky-fixed` и `--profile-light=sky-pool-stress`.
Для [сравнения 4×4 и 2×2](../../docs/engine/SCENARIO_TESTING.md#sky-split)
используйте `--profile-light=sky-unsplit` и `--profile-light=sky-split-stress`.
[Центр карт и угол камеры](../../docs/engine/SCENARIO_TESTING.md#sky-focus)
выводятся в Lighting[].SkyProjection.
[Отсев по высоте](../../docs/engine/SCENARIO_TESTING.md#sky-height)
проверяйте через `--profile-light=sky-counters` по HeightRejected и VertexLoads.
[Чтение списков](../../docs/engine/SCENARIO_TESTING.md#sky-reads) проверяется
через `--profile-light=sky-headers`, `sky-entries`, `sky-vertices` и
`sky-scan`. Первые три режима меняют изображение в диагностических целях.
Для точного варианта без ветви деления используйте `sky-sparse`, для
счётчиков без деления — `sky-unsplit-counters`.

[Профиль записи команд Vulkan](../../docs/engine/SCENARIO_TESTING.md#vulkan-recording)
проверяется через `--live-profile` и `--task-trace`. Для смены размера
и остановки во время повторной загрузки используйте отдельный запуск
`--live-profile <build> <scene> <output> <profile> --validation --resize-stop`.

[Параллельный расчёт ECS и отложенные команды](../../docs/engine/SCENARIO_TESTING.md#ecs-snapshots)
отражаются в trace.snapshots при подключении счётчиков планировщика.

[Сравнение Inline, Dedicated и ThreadPool](../../docs/engine/SCENARIO_TESTING.md#worker-profile)
использует одну сцену и секцию Aether:Workers в профиле.

[Граф задач и замеры по тикам](../../docs/engine/SCENARIO_TESTING.md#task-trace)
доступны через `--task-trace` в ручном сценарии с профилем и в живом окне.

[Проверка интерполяции и реакции на ввод](../../docs/engine/SCENARIO_TESTING.md#motion-profile)
использует `--live-profile` с `--motion`, `--smooth` и `--late`.

[Профиль частоты, времени стадий и живого захвата](../../docs/engine/SCENARIO_TESTING.md#live-frame-rate)
доступен через `--live-profile` в отдельном каталоге для каждого запуска.


```powershell
pwsh -NoProfile -File ManualTests/PlayerProbe/Verify.ps1 -ValidationDirectory <existing-khronos-layer-directory> -EvidenceDirectory <fresh-evidence-directory>
```

Использует установленный SDK из global.json и общий `ManualTests/BuildProfile.ps1`.
Собирает выбранный game fixture отдельно. RuntimeArtifactTool в отдельном процессе публикует
artifact для exact Player identity; нормальный Player/PlayerProbe читает готовый artifact
и не зависит от workflow/compiler. Runtime-only граф проверяется отдельно.
Три профиля (source Debug, published Release, fresh package-only Release) выполняются
на Cobalt и Microsoft DI. Fresh consumers расположены вне checkout, имеют offline
feed, отдельный пустой cache, CPM isolation и ни одного ProjectReference.

Для поставки consumer из чистого дерева добавьте `-RepositoryVersion`. Пакеты
получат точный `Version` из профиля сборки. После завершения проверки
`verification.json` фиксирует их пути и SHA-256. Feed находится в
`RunDirectory/feed`. Указанный `-PackageVerification` использует версию и
пакеты уже существующей проверенной поставки.

Каждый профиль фиксирует неизменяемые artifact/scene inputs до App; изменяет scene
file после capture; показывает два cube, независимый tint по W, уменьшение geometry
по единственному E action; resize/minimize/restore; actual presentation/Playing fence;
закрытие и zero remaining surface/slot/handle owners. PNG readback используется
только в пяти диагностических capture, обычные кадры копируются GPU→GPU.
Проверяется game в текущем CLR, отсутствие Editor и process-host services.

Это bounded Windows x64/GPU acceptance минимального Player. Combined role/crash/reap,
выделение остальных Tooling workflows и общий release/device-loss/performance gate — отдельные этапы.

Расширенная ENG7b.3 matrix завершена в [LaunchProfiles](../LaunchProfiles/README.md):
combined/separate hosts, повторные Play/Stop/crash, документы/history, CLI и SDK-free
Player. Этот runner сохраняет отдельный минимальный Player scope.

Для фиксированных тиков, PNG и отчёта используйте `PlayerProbe --scenario`.
Для сверки с headless-профилем используйте `VerifyScenarioProfiles.ps1`.
[Формат сценария и пакетный пример](../../docs/engine/SCENARIO_TESTING.md#headless-player-scenario).

<a id="orthographic-route"></a>
## Ортографический маршрут TrueMoon.Tales

Сначала выполните `Verify.ps1 -RepositoryVersion` с точной версией,
выбранной в игре. Затем используйте полученный `verification.json`.

```powershell
pwsh -NoProfile -File ManualTests/PlayerProbe/VerifyOrthographicRoute.ps1 `
    -PlayerVerification <player-verification.json> `
    -GameSourceDirectory ../../TrueMoon.Tales.Game/src `
    -ValidationDirectory <Vulkan-layer-directory> `
    -EvidenceDirectory TestResults/OrthographicRoute/<fresh-run>
```

Build использует закрытый feed и отдельный пакетный кэш. Player открывает
артефакт с ортографической сценой и сохраняет кадры до и после resize.
Проверка сверяет физический размер, актуальную surface generation,
четыре ориентира, точные ID Build/сцены и счётчики Vulkan после Stop.
Аргумент `-ProbeAssembly` позволяет повторить проверку новым пробником
с теми же пакетными DLL.
