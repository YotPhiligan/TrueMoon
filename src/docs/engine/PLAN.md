# TrueMoon.Aether: план игрового движка и редактора

Конфигурация2026-11-10: [CORE7.5](../core/PLAN.md#core7-unified-configuration)
подключил Aether/Editor/ECS/render/authoring к общим schema/profile/DI и frozen
runtime bootstrap. [Ключи и границы](../core/CONFIGURATION_MODULES.md).
Детальная задача ведётся в Core; очередь f.4/g/h ниже сохраняется.

<a id="current-engine-queue"></a>
<a id="текущая-очередь--ревизия-2026-11-05"></a>
<a id="текущая-очередь--актуализация-2026-11-19"></a>
<a id="текущая-очередь--актуализация-2026-11-20"></a>
<a id="текущая-очередь--актуализация-2026-11-21"></a>
## Текущая очередь — актуализация 2026-11-26

22.12.2026 UTC. [Видимость и гибридное освещение](#hybrid-visibility-gi)
задают порядок следующих исследований графики. [Проверены счётчики и буфер
видимости для масок](HISTORY.md#gpu-visibility-26).
[Разделены стадии отрисовки](HISTORY.md#mask-stages-26).
[Измерены составляющие освещения](HISTORY.md#fast-light-26).
[Проверены причины переходов к DDA и центрирование](HISTORY.md#sun-focus-26).
[Измерен адаптивный выбор направлений DDA](HISTORY.md#sun-adaptive-26).
[Подтверждено мерцание при смене выборки](HISTORY.md#sun-motion-26).
[Сравнили плавные веса и минимум четыре без счётчиков](HISTORY.md#sun-weights-26).
[Проверили 4→8 и разобрали два выброса около 200°](HISTORY.md#sun-blend-26).
[Проверили адаптацию по материалу на полном обороте](HISTORY.md#sun-thin-26).
[Локализовали засветку на 20° и пики GPU на 105–153°](HISTORY.md#sun-angles-26).
[Профилирование и оптимизация пересечений солнечных лучей DDA](HISTORY.md#dda-packet-26).
[Проверка блика на 21° и обхода DDA по строкам](HISTORY.md#solar-reflection-26).
[Проверили полутень и яркие блики](HISTORY.md#penumbra-26).
[Проверили новый центр карт неба, полный оборот и стык](HISTORY.md#sky-center-26). [Первый контроль](HISTORY.md#return-masks-26).

19.12.2026 UTC. [ARCH4.6, сравнение профилей](HISTORY.md#arch46-rates)
на сиде 26 выполнено на одном экране 120 Гц. [Остаток приёмки](#arch4-threading)
требует двух дисплеев с разными частотами.
[Полный маршрут с плотной геометрией](HISTORY.md#arch46-dense)
проверен в `1.2612.19.10-alpha`.

Графика, сверка 18.12.2026 UTC. [Состояние Forward и порядок проверок](#arch1f9-lighting)
связывают [эксперименты с тенями и GI](#arch1f8-software-gi) с освещением
улицы и интерьера. В Forward проверены [карты материалов](#arch1f10-material-maps)
на процедурных мешах, [отсечение и маска видимости](RENDERING_CONTRACTS.md#mesh-visibility).
Дальше нужны стыки, интерьер и замеры в движении.
[Объёмный свет](#arch1f9-volumetric-light) остаётся исследованием после проверки контактов.

[Aether UI](UI_PLAN.md) ведёт отдельную работу над архитектурой и композицией
экранов Editor и Player. Обсуждение вариантов идёт перед визуальной
переработкой. Общие контракты и миграция приложений связаны с
[UIA5](../alloy/PLAN.md#uia5-view-composition).

Автономный Player, [в том числе headless](SCENARIO_TESTING.md#headless-player-scenario),
запускает готовый Build. [Захват графа библиотек](TOOLING.md#captured-graph-standalone-player)
остаётся в Tooling. Смена сцены или Build на ходу остаётся отдельной задачей ENG7b.4.

Захваченный компилятор сохраняет файловые `EmbeddedResource`, а хосты
запускают Player JSON v1 через общий `PlayerScenarioRunner`. В `1.2611.27.2-alpha`
Tales прошла Debug Editor Play → Replace → Stop на том же графе Gameplay → Sim:
TMCK3 переносит состояние игры, а новый RuntimeChild продолжает с точного тика.
[Результаты](HISTORY.md#tales-checkpoint-replace-2026-11-27).

В `1.2611.27.3-alpha` автономный Player восстанавливает точный тик до
первого кадра и продолжает тот же сценарий. [Контракт](SCENARIO_TESTING.md#player-scenario-resume) ·
[приёмка Tales М6](HISTORY.md#player-scenario-disk-resume-2026-11-27).

Чистая сборка проверена на дереве [NOM6.1](../nom/PLAN.md#nom6-1-clean-checkout),
которое поставлено в `main` коммитом `27129fe`.
[Видимость и слои ED4i](EDITOR_PLAN.md#ed4i-mesh-visibility) проверены
в `1.2611.21.9-alpha`. [Открытые задачи инспектора](EDITOR_PLAN.md#ed4i-next)
ведутся в плане Editor.

На `a1764fb` (`1.2611.20.2-alpha`) в `main` завершены следующие
сквозные сценарии.

- [ARCH1g.1 и g.2a–p](#arch1g-model-assets) — захват исходников, постоянные ID,
  точные ревизии в Nom и Build, каталог, размещение и восстановление сцены.
  [Первичный импорт из Editor](#arch1g2p-initial-model-import).
- [ED4i](EDITOR_PLAN.md#ed4i-render-components) — выбор меша и материала,
  Undo/Redo, диагностика ссылок, один override слота и восстановление после
  перезапуска. [Приёмка слота](HISTORY.md#ed4i-material-slot-restart-2026-11-19).
- [ARCH1f.5](#arch1f5-editor-playing-texture-workflow) — внешняя PNG с UV0 и
  `NearestClamp`, переимпорт, Build и горячий Replace из интерфейса в Playing.
  [Приёмка](HISTORY.md#arch1f5-editor-playing-texture-workflow-2026-11-20).

**[Внешняя PNG в отдельном Player](#arch1f5-player-imported-png) проверена
20.11.2026.** Три процесса Player воспроизводят A → B → A с точными
ревизиями текстуры из артефактов. Заявка TrueMoon.Tales на пакетный игровой
surface принята. Первый оконный сценарий проверен в самой игре.
[ENG7b.4](#eng7b4-tales-consumer).

Заявки игры от 21.11 ведутся отдельными срезами [HUD заставы](#eng5c4-tales-outpost-hud)
и [Debug Editor для одного проекта](#eng7b-tales-debug-editor).
[ENG9b.1](#eng9b1-player-scenario-capture) вводит пакетный сценарный запуск и
захват кадров. Это первый профиль общего инструментария проверок для Player,
Editor и агентов.

[Миграция всех View Aether](#aether-view-authoring-migration) закрыта в
проверенном объёме: стандартный и встраиваемый Editor и независимый Player
прошли приёмку на свежих NuGet.

[Два независимых переопределения ED4i](EDITOR_PLAN.md#ed4i-independent-slot-overrides)
проверены в версии `1.2611.20.3-alpha` с Undo и перезапуском Editor.
[Перенос переопределений](EDITOR_PLAN.md#ed4i-material-transfer) проверен
на `1.2611.20.4-alpha` со сменой геометрии и Undo на Vulkan.
[Проекция камеры](EDITOR_PLAN.md#ed4i-camera-projection) переключается между
перспективой и ортографией в одном черновике инспектора.
[Открытые задачи инспектора](EDITOR_PLAN.md#ed4i-next) ведутся в плане Editor.
Kton, Kul и Nom ведут свои контракты и приёмку в планах владельцев.
ARCH3.1–9, ARCH1j и ENG7b.3 остаются завершёнными в своих датированных
профилях. [Поставки архитектуры](ARCHITECTURE_GUIDE.md),
[запуск Editor/Player](LAUNCH_ACCEPTANCE.md), [прежняя очередь](HISTORY.md#engine-roadmap-before-2026-11-20).

<a id="aether-view-authoring-migration"></a>
### Миграция всех прикладных View Aether — проверена 26.11.2026

По решению владельца перевести **все** рабочие `View` и производные `Window`
в составе Aether Player, Runtime Editor и полного Editor, включая вложенные
панели, заголовки и всплывающие представления. Основа —
[актуальный контракт Alloy/Argentis](../alloy/PLAN.md#uia1-view-registration).
Ядро движка остаётся без зависимости от UI. Специализированные `Element`
(`PlayerCanvas`, `EditorViewport`) остаются контролами со своими презентерами.

- [x] **Инвентаризация Editor.** Runtime и встраиваемый Editor создают `EditorView`
  через фабрику по runtime-контексту. `Canvas` и `Overlays` доступны до attach.
  Полный Editor добавляет `EditorMainWindow` и панели:
  - `EditorDocumentView` получает модель, стиль и режим компактного заголовка;
    `EditorTransformView` — модель, стиль и флаг предпросмотра.
  - `EditorHeaderView`, `EditorStatusBarView` и `EditorStatusPopupView` используют
    контекст окна/`OverlayHost`; popup создаётся при открытии.
  - `EditorHierarchyView`, `EditorInspectorView` и `EditorDiagnosticsView`
    уже использовали `Content(...)`. Остаток миграции указан ниже.
- [x] **Player — код и исходниковая приёмка.** `PlayerView` объявляет один
  `ui.Create<PlayerCanvas>()`; штатная регистрация `.View<PlayerView, PlayerViewStyle>()`
  сохраняет явные переопределения фабрики и стиля. Кадры до/после совпали,
  оконный и headless сценарии дали одинаковые наблюдения.
  [Проверки и архитектурные выводы](HISTORY.md#player-view-migration-2026-11-26).
  Фабрика Canvas подключается через Hosting, `PlayerWindow` получает
  типизированный порт после attach, не читая `UiSession.Root`.
  [Проверка границы и показа](HISTORY.md#player-viewport-hosting-2026-11-26).
- [x] **Пакетная приёмка Player.** Независимый Release из закрытого фида на
  Cobalt и Microsoft DI; нативный resize, сворачивание/восстановление и
  освобождение ресурсов. Оконный и headless сценарии совпали по тикам и
  игровым наблюдениям. [Отчёты](HISTORY.md#player-package-view-acceptance-2026-11-26).
- [x] **Документы Editor.** Оба режима `EditorDocumentView` используют одно
  дерево `Content(...)`. Фабрика с runtime-режимом и стиль сохранены.
  [Граница подготовки и проверки](HISTORY.md#editor-document-view-migration-2026-11-26).
  Компактный режим использует команды меню без скрытого дубликата кнопок.
  Части генерируются из `Named(...)`, элементы только для оформления используют
  роли; выбор цели фокуса остаётся во View.
  [Оконная приёмка команд и фокуса](HISTORY.md#editor-document-view-polish-2026-11-26).
- [x] **Форма Transform.** `EditorTransformView` строится через `Content(...)`
  в обоих режимах Preview. Вариант со статус-баром не создаёт лишних контролов;
  девять полей, редактирование и история сохранены.
  [Исходниковые и растровые проверки](HISTORY.md#editor-transform-form-migration-2026-11-26).
- [x] **Status popup.** `EditorStatusPopupView` готовит дерево и начальный
  каталог при attach. Перестановка строк сохраняет фокус; при ошибке
  открытия неприсоединённый popup освобождается без потери исходного исключения.
  [Проверки](HISTORY.md#editor-status-popup-migration-2026-11-26) ·
  [Кандидаты для UI](../alloy/PLAN.md#editor-chrome-ui-findings).
- [x] **Status bar.** `EditorStatusBarView` строится через `Content(...)`.
  Сегменты и layout используют локальные фабрики; именованные части
  появляются при attach, popup открывается с контекстом текущего ввода.
  [Проверки](HISTORY.md#editor-status-bar-migration-2026-11-26).
  Текст, оформление и действия используют одну модель из DI; при
  переполнении отложенное закрытие не затрагивает другой popup.
  [Регрессии](HISTORY.md#editor-status-bar-coherence-2026-11-26).
- [x] **Заголовок Editor.** `EditorHeaderView` объявляет меню, подпись и действия
  через `Content(...)`; локальные фабрики не требуют регистрации деталей
  в сессии. Команды, аргументы окна и `OverlayHost` сохраняют владельцев.
  [Миграция и проверки](HISTORY.md#editor-header-fluent-2026-11-26).
- [x] **Корневой `EditorView`.** Runtime, полный и встраиваемый Editor используют
  одно отложенное дерево. Хост до attach получает `Canvas`, `Overlays` и модель;
  остальные части готовятся при подключении. Пройдены оконный и встраиваемый
  сценарии из исходников. [Миграция и проверки](HISTORY.md#editor-root-fluent-2026-11-26).
  Компактный режим не создаёт `Toolbar`; команды проверяются через заголовок
  и меню. [Улучшения жизненного цикла](HISTORY.md#editor-view-contracts-2026-11-26).
- [x] **Оконная обёртка.** `EditorMainWindow` объявляет содержимое через
  `Content(...)`, принимает тот же ранний `EditorView` через `ui.Adopt` и
  наблюдает подпись на срок attach. Типизированная фабрика проверяет
  аргументы до создания дочернего View. Заголовок сохраняет ранний
  `OverlayHost` и существующий callback закрытия.
  [Проверки](HISTORY.md#editor-main-window-fluent-2026-11-26).
- [x] **Консоль диагностики.** `EditorDiagnosticsView` создаёт закрытый layout
  через локальную фабрику Fluent без промежуточного `ContentControl`.
  Явная фабрика View заимствует единственную App-owned модель и стиль.
  [Проверки](HISTORY.md#editor-diagnostics-fluent-2026-11-26).
  Снимок viewport обновляется независимо от автопрокрутки. Хвост журнала
  прокручивается в текущем layout, экспорт доступен при узкой ширине.
  [Проверки](HISTORY.md#editor-diagnostics-interaction-2026-11-26).
- [x] **Оставшиеся Fluent-панели.** Фабрики `EditorHierarchyView` и
  `EditorInspectorView` проверены на Cobalt и Microsoft DI: стиль применяется
  при attach, конфликтующие регистрации отклоняются, независимые деревья
  заимствуют одну App-owned модель на панель. Явные фабрики и разметка
  сохранены. [Проверки](HISTORY.md#editor-panel-factories-2026-11-26).
- [x] **Итоговая пакетная приёмка Editor.** Свежие NuGet, `PackageRelease /
  WindowRoot`: стандартный Cobalt и встраиваемый Microsoft DI. Подтверждены
  сохранение и повторное открытие сцены, консоль, нативный resize, routed-ввод
  и освобождение ресурсов. [Отчёты](HISTORY.md#editor-package-view-acceptance-2026-11-26).

**Критерий завершения.** Все View из инвентаря используют актуальный контракт:
дерево объявляется через Fluent `Content(...)`, а `SetContent` предназначен для
принятия или замены уже готового поддерева. Модель, стиль и зависимые компоненты
приходят из DI, обычные View регистрируются через `.View<…>()`, постоянные дети
внедряются конкретным типом. Явные фабрики остаются для отложенного, повторного и
параметризованного создания, а также когда generated-регистрация потребовала бы
второго владельца модели. Именованные части и роли генерируются там, где
это применимо; интерфейсы модели и сервисов разрешаются обычным DI.
Миграция заменяет старые пути создания, не оставляя их параллельно.

Адресная приёмка по срезам: создание на UI-потоке, владение деревом и освобождение
при сбое запуска и закрытии, сохранение фокуса, черновиков и идентификаторов целей,
ввод и фактический показ кадров. Проверить исходники и свежий пакетный профиль
для поддержанных путей DI, нативное окно и встраиваемый Editor. Эта миграция
не меняет критерии alpha и не заменяет [приёмку генератора Alloy](../alloy/PLAN.md#uia1-view-package-acceptance).

<a id="arch1j-session-subsystems"></a>
### ARCH1j — общий слой подсистем игровой сессии, 2026-11-15

По запросу пользователя выбран порядок: **общий session слой → Kton PHYS5 →
Kul ECS/captured-assets adapter**. ENG7b.3 сохраняется отдельным acceptance этапом,
не функциональной предпосылкой интеграции. [Контракт/API](SESSION_SUBSYSTEMS.md).

Реализованы opt-in `UseAetherSceneSubsystems`, frozen selection существующих
DI `IFactory<T, SceneSubsystemArguments>`, private preparation и World lease,
общий scheduler с дополнительными registrations, ExternalMotion marker и actual
Play/Pause notifications без изменения IPC. Scheduler освобождается до dependencies;
failed cleanup сохраняет owners/World для retry. Native providers не подключаются
автоматически; concrete [Kton PHYS5](../physics/ECS_BRIDGE.md) и [Kul ARCH1h.2a](../audio/ECS_BRIDGE.md) реализованы отдельными optional adapters.

Приёмка общего слоя: lazy creation/independent sessions на Cobalt/MS DI,
same-tick movement/transform/frame, Play/Pause/Step/Stop/presentation fences,
cancel/factory/system/tick/playback failures, reverse cleanup/alias rejection и
retained World lease. Independent Runtime consumer дополнен8checks/profile в
source Debug/published Release/fresh NuGet/SDK-free, каждый с обоими DI.
Завершён2026-11-15: [полные результаты/команды](HISTORY.md#arch1j-2026-11-15), [manifest/SHA](ARCH1J_BASELINE.json). PHYS5 и Kul ARCH1h.2a также завершены2026-11-15 в своих ограниченных профилях.

Общий слой не реализует subsystem checkpoint capture/restore, native-state
migration/mod reload, spatial audio/device loss или Kton controller. Эти критерии,
functional ED/import/Player очереди и physical/release gates не отменяются.

Abstractions/ECS binding, Runtime, headless Tooling и Editor UI/optional bridge выделены. Mod SDK/loader и stable-component system replacement добавлены в ARCH3.6–7; component migration реализована в ARCH3.8; новый Player UI package добавлен в ENG7b.1–2. Import/audio/Nom и ED сохраняют
свои номера и критерии; завершение всех graphics/audio возможностей не prerequisite
разделения. CORE8.5 — [последняя фактическая поставка 11 ноября](../core/HISTORY.md#core85-delivery-2026-11-11),
её passing counts не подтверждают будущую архитектуру. Ниже — датированная карта
предыдущих этапов; её тогдашние «следующие шаги» не заменяют эту очередь.

CORE8.3 завершил .NET11 frozen game build: full Aether3243/Editor1496 D/R и
actual source/published game load/Step/checkpoint/Stop/reap на SDK11-only root.
[Scope и команды](../core/HISTORY.md#core83-frozen-2026-11-11), детальный план — [Core](../core/PLAN.md#core8-dotnet11).
Renderer f.4/import/audio очередь ниже сохранена; это не surface/release acceptance.

Уточнение2026-11-06 по запросу пользователя: **ECS и системные компоненты отображения
включены в план** — [ARCH1e](#arch1e-ecs) и [ARCH1f](#arch1f-rendering).
[Проект ECS](ECS_DESIGN.md) дополнен [renderer/material/resource design](RENDERING_DESIGN.md).
Первый storage срез ARCH1e.1 реализован по [World v1 decisions](ECS_DESIGN.md#world-v1):
typed sparse/dense pools, singleton values без managed references, generational
handles, bounded growth и App factory с caller ownership. ARCH1e.2 добавляет
[execution contract](ECS_EXECUTION.md): scoped typed queries, preflight phase buffer,
declared read/write/order, последовательный scheduler и owned system lifecycle.
Проверки фиксируются в STATUS. E.3a добавляет [registry/scene loading](ECS_LOADING.md):
полный versioned document envelope, private materialization и owned resource cleanup.
E.3b добавляет [initial Runtime activation/transport](ECS_RUNTIME_LOADING.md),
capability/registry generation и bounded chunks. E.4 реализует
[Transform/movement/primitive profile](ECS_PRIMITIVES.md); проверки отдельно в STATUS.
ARCH1f.0 зафиксировал [opaque-unlit/1 contracts](RENDERING_CONTRACTS.md):
exact mesh/material versions/slots, color pipeline, strict CPU/GPU fences и budgets.
F.1 CPU definitions/schemas/canonical codec и validation реализованы2026-11-07.
F.2 добавляет [App-owned catalog/device resources, counted leases и preparation](RENDER_RESOURCES.md),
атомарный World rebind и standalone Vulkan upload/readback. Проверки отдельно в STATUS.
F.3 [owned snapshots](RENDER_SNAPSHOTS.md) реализован09ноября: explicit camera/extraction,
bounded mailbox/submission owners и leases; [проверки/limits](HISTORY.md#render-snapshots-2026-11-09).
F.4 surface renderer/Playing fence реализован 12 ноября; минимальный Player ENG7b.1–2 также завершён; далее ARCH3.1–5.
Дополнение2026-11-07: запланированы исследования [импорта моделей ARCH1g.0](#arch1g-model-assets)
и [аудиомодуля ARCH1h.0](#arch1h-audio). Они могут идти независимо от f.3;
Уточнение2026-11-12: [TrueMoon.Kul AUD1](../audio/PLAN.md#current-audio-queue) реализован
как самостоятельный Windows x64 App/DI модуль на исправленном MiniAudioEx fork.
ECS bridge и расширенная RT/device-loss/OS матрица открыты; renderer/Player очередь выше прежняя.
Дополнение2026-11-12: **Kton/BEPU** выбран для самостоятельного физического модуля.
[ARCH1i](#arch1i-physics) ссылается на [единственный PHYS-план](../physics/PLAN.md#current-physics-queue);
headless probe независим, production ECS bridge согласуется с ARCH3.1–3.
G.0 получил [оценку и сравнительный import spike](MODEL_IMPORT_RESEARCH.md#decision-2026-11-07):
выбран AssimpNetter6.0.5 low-level для g.1,8D/R profiles прошли.
[Captured import v1](MODEL_IMPORT_CAPTURE.md#capture-v1) зафиксировал immutable dependency
I/O, numeric budgets, persistent ID ledger и kill/reap native worker; отдельный research
proof прошёл source Debug/published Release. Production App/IFactory adapter, automatic
dependency/identity discovery и полный selected-format/unsupported policy ещё нужны.
ED4g.3 group reset и ED4g.4 rad/deg завершены2026-11-08. Следующий прикладной
этап — [ED5a camera/picking](EDITOR_PLAN.md#ed5a-camera-picking), отдельная ветка.
Engine уже предоставляет immutable authoring/history, document-aware runtime и
bounded preview; group reset/angle display не требуют нового World/ECS/protocol.
[Camera/selection contract ED5a.0](EDITOR_CAMERA_SELECTION.md#ed5a-view-contract-v1)
зафиксирован2026-11-08; ED5a.1 immutable camera/pick values и projection/ray math
реализованы и проверены в [указанном scope](HISTORY.md#ed5a1-values-2026-11-08).
ED5a.2 versioned camera/frame metadata и actual receipt реализованы; [scope](HISTORY.md#ed5a2-view-2026-11-08).
ED5a.4 завершён в bounded Windows x64 scope (source/published/fresh-package GPU и supported Windows input); physical held-button/multi-monitor gates отдельно. Далее ED5b translation contract. [Scope](HISTORY.md#ed5a4-acceptance-2026-11-08). Детальные задачи только в EDITOR_PLAN;
новый primitive preview view не заменяет renderer f.3/f.4 или live World contracts.

Независимые варианты: [Observer cost ED6b.2e.4f](EDITOR_PLAN.md#ed6b2e4f-observer-cost)
и reliability ARCH2e.4b ниже. ARCH2 source/package/native transition, Window consumer,
source descriptor/probes и directory/file/open optimizations не назначаются заново.
ENG5c.3 collisions→HUD/ENG7b Player и ARCH1d/ENG9/ED4h/ED7a agents остаются будущими
ветками; они не prerequisites нового поля инспектора. Все их contracts сохранены.

<a id="arch2e4b-drain-diagnostics"></a>
### ARCH2e.4b. Диагностика повторного post-reap drain timeout — ревизия 2026-11-05

**2026-11-12: короткий диагностический срез завершён.** [Progress/EOF/queue,
cleanup phases и failure snapshot](DRAIN_DIAGNOSTICS.md); [baseline manifest](ARCH2E4B_BASELINE.json)
и [точные команды/границы](HISTORY.md#arch2e4b-2026-11-12). Solution D/R0errors;
все11suites по8568passed/0failed/0skipped. Source/published по6actual children,
fresh Core package Debug/published; прежние 2s/5s и ownership сохранены.
Intermittent timeout не повторился, causal production fix **не закрыт**.
ARCH1f.4 завершён 12 ноября; минимальный Player ENG7b.1–2 завершён; следующий feature этап — ARCH3.1. Causal diagnostics follow-up открыт.

Открытый факт из31октября: после reap readers оставались WaitingForActivation,
24bytes сохранены,9workers/pending0; два exact-binary replays прошли. Предыдущий
file-worker fix снял доказанную ThreadPool dependency, но не доказывает причину
этого повторения. Не расширять прежний вывод до «drain больше не может зависнуть».

- [x] Воспроизвести на сохранённом supported profile либо обеспечить полезный
  failure snapshot следующего повторения: owner/PID/generation, reader/file/EOF
  completions, queue/worker state, timestamps и actual cleanup outcome.
- [ ] Отличать failure ожидания harness от потерянного pipe/reader/file completion;
  сохранить исходную ошибку и нужные trace/stack/dump данные без ретрая вместо failure.
- [ ] Выбрать production fix только после причинного evidence у фактического owner
  Aether/Core/Mithril; отдельно RED→GREEN и независимые source/package consumers.
  Увеличение timeout, изменение ThreadPool или успешный replay не считаются исправлением.
- [x] Подтвердить current full-solution baseline отдельно от targeted regression;
  не обещать abort arbitrary filesystem/user-code hang или другой OS/RID без proof.

Уточнение очереди 2026-11-12: до f.4 выполнить короткий диагностический срез —
bounded failure snapshot/связь owner-completions и отдельный current baseline.
Если timeout не повторился, сохранить инструменты и ограничение вывода; не ждать
бессрочно воспроизведения и не закрывать causal fix успешным replay. Остальная
failure/fix acceptance этого task остаётся открыта до соответствующего evidence.

Эта задача — отдельный reliability трек, не подтверждённый новый дефект Mithril
и не автоматическая блокировка каждой Editor feature. Подробный исходный факт —
[история ED4c.2](HISTORY.md#ed4c2-имена-и-порядок-сущностей--2026-10-31).

Продолжение UI2026-11-05 — [ED4g.2](EDITOR_PLAN.md#ed4g2-numeric-gestures):
numeric gestures и proportional Scale в existing draft/history contract.
Runtime mutation/viewport tools/schema/wire/DI scope не расширяется.

UI-срез 2026-11-05: компактный инспектор Transform, retained поля и цветовые состояния
имеют одного прикладного владельца — [ED4g](EDITOR_PLAN.md#ed4g-compact-transform).
Общие controls/palette находятся в [UIA3 и дизайн-коде](../alloy/DESIGN.md);
изменений engine schema, authoring/history или runtime wire contract нет.
Продолжение [ED4g.1](EDITOR_PLAN.md#ed4g1-generic-editors) оформляет остальные scalar/
nullable editors и их состояния; новые property kinds и engine APIs не вводятся.


Зафиксировано **2026-10-13** по обсуждению будущего кастомного движка для одной
не очень сложной 3D-игры. Исторический срез2026-10-23: **ENG0 определён;
ENG1 headless supervisor и ENG2 CPU viewport реализованы в bounded probe scope;
ENG3a compiler/artifacts, ENG3b checkpoint/restore, ENG3c Replace/rollback
и ENG3d Editor commands/20Replace proof реализованы2026-10-20; ENG4a/b/c, ENG4d bridge/ENG4d2 ordinary GPU Editor проверены в bounded scope;
ENG4e measured CPU/GPU baseline получен2026-10-21; ENG5a первый Vulkan3D renderer
и ENG5b gameplay input/camera реализованы/проверены2026-10-21;
ARCH1a.1/2 immutable authoring model, scene aggregate/resolver и compatibility adapter реализованы2026-10-22;
ENG5c.1/2 runtime scene consumer/комната и reach/interaction реализованы2026-10-22;
ARCH1b.1 локальный Transform/query/history API и первый независимый GPU Edit preview проверены2026-10-23;
остальной ARCH1, ENG5 и ENG6–ENG8 запланированы**.
[Текущий приоритет: ED6b document-aware Build/Play/Stop](EDITOR_PLAN.md#ed6b-buildplaystop-из-редактора--2026-10-29).
ARCH2e.4 и ED6a structured/raw/health срезы проверены в указанном STATUS scope.
Compiler navigation ED6a.3 проверен2026-10-30 в unit/raster scope; window/published
acceptance отдельно. ED8a.1 archive/text-policy/cancel/scalar config/backend report
проверен2026-10-30 в unit и published CPU-preview/native raster scope.
ED8a.2 child health/device и scoped window/game/package acceptance проверен31октября.
ED4c.2 persistent Name/SiblingOrder, JSON v1/v2 и atomic hierarchy edits реализованы
31октября; подробный контракт и UI consumer ведутся только в Editor плане.
ED4c.3 create/delete/duplicate, search/context commands и New→Save/reopen реализованы
31октября через общий authoring API/history; detailed policy — только в Editor плане.
ED1b.1/2 добавляют project/document Switch/Close, retained project path UI и context
rebinding; profile требует stopped game/idle compiler и drains active preview.
ED6b.1 подключает fresh Build/Play текущей in-memory сцены с parent history/dirty
preservation. ED6b.2a добавляет process-local content witness и проверку SDK inputs
до/после Build и перед Start; single-project HintPath profile не обещает hermetic capture.
ED6b.2b.1 компилирует C# из captured source/reference/config/compiler bytes после trusted
SDK preparation. Далее ED6b.2b.2 closure до evaluation/preparation до reuse/Replace;
wider native/provider/backend и physical/release gates отдельно. Детали — в Editor плане.
Повторный headless output-drain timeout31октября требует отдельного ARCH2e.4 follow-up
по новому снимку; successful replays не считаются установлением/исправлением причины.
ED1a/ED2a/b и Transform/history/preview consumer реализованы; exact проверки и
точка продолжения ведутся в STATUS. Датированные «следующие шаги» ниже сохраняют
контекст своего этапа и не заменяют актуальный статус.
[Статус направления](STATUS.md), [общий план](../PLAN.md),
[правила ведения](../PLANNING.md).

Обновление2026-11-04 после UIA2: standard Editor использует отдельный typed Window
root по [ED4f.3](EDITOR_PLAN.md#ed4f3-window-root); reusable EditorView и existing
close/Ready owners сохранены, source/fresh NuGet consumer проверен в bounded scope.
[Границы Window для engine/Player/HUD](#window-integration-2026-11-03)
не добавляют UI в headless Aether. Source Observer cost измерена в
[ED6b.2e.4](EDITOR_PLAN.md#ed6b2e4-observer-performance); профилирование
[ED6b.2e.4a](EDITOR_PLAN.md#ed6b2e4a-observer-profile) подтвердило repeated ancestor
Attributes в ValidatePath. [ED6b.2e.4b](EDITOR_PLAN.md#ed6b2e4b-observer-directory-cache)
реализует bounded per-attempt reuse с native pins/fallback/final revalidation;
[ED6b.2e.4c](EDITOR_PLAN.md#ed6b2e4c-observer-file-io) добавляет owned synchronous
file reader и fresh file/probe metadata без timestamp shortcuts или cross-pass reuse;
[ED6b.2e.4d](EDITOR_PLAN.md#ed6b2e4d-observer-native-open) сокращает подготовку имени
и запрашивает только необходимые opened metadata с unsupported-provider fallback;
[ED6b.2e.4e](EDITOR_PLAN.md#ed6b2e4e-observer-open-batches) добавляет bounded native
open batch для больших graphs с явным latency/CPU/allocation tradeoff;
текущие повторные замеры и оставшийся hot path ведутся в STATUS/HISTORY.
Датированные очереди ниже сохраняют контекст; текущая точка — STATUS.

Прикладной план **TrueMoon.Aether.Editor** согласован2026-10-22;
решение2026-10-27 меняет целевую роль Editor на библиотеку/NuGet-пакет:
[EDITOR_PLAN.md](EDITOR_PLAN.md) — единственный подробный checklist ED1–ED8 для
перехода от стенда к рабочему инструменту. Первый срез: открыть сцену → изменить
Transform → увидеть Edit preview → Undo/Redo → сохранить → повторно открыть.
Уточнение2026-10-23: сначала общие contracts и минимальный ARCH1b с headless
проверками, затем Edit preview и подключение редактируемого UI; первые engine API/preview
реализованы. ED1a project description/ProjectSession и ED2a document/persistence
API реализованы в первых profiles. ED2b document UI commands/close policy и
ED3a Transform/Undo/preview integration также реализованы; следующий доступный
шаг — ED6a/ED8a bounded console/export; ARCH2 package/native переход проверен2026-10-29 в Windows x64/net10 profile. Полный движок не является предварительным условием.
IPC Editor↔Runtime — Enerit; frame transport отдельный.

Наблюдение2026-10-23 из ED4a integration: старый CPU `FrameReceiver` test
`Receiver_TwoBuffersKeepLatestWhileUiLeaseStaysUnchangedAndDrain` получил null из
`TakeLatest` после `Received >= 5`. Evidence:
`TestResults/MenuHeader-20261023/solution-181603083/Debug/` и `test-Debug.log`.
Отдельная ENG2 quality задача: deterministic reproduction worker/pending/UI race,
затем исправление с сохранением two-buffer ownership, неизменности выданной lease,
latest frame и drain. Возможная причина по исходникам — claim pending buffer до
проверки нового frame; это source inference, не доказанный диагноз. ED4a не меняет
CPU transport; повторный passing сам по себе не означает исправление этого race.
Повторное наблюдение2026-10-26 в ENE6d.1 full Release: тот же test/null на строке177,
Aether1217/1218, solution4020/4021. Debug4021/4021 и новые100cases не закрывают этот
ENG2 follow-up; CPU production/test не менялись. [Текущая запись](HISTORY.md#ipc-trace-context-в-control-factories--2026-10-26).
Исправление2026-10-27: ранний claim pending buffer подтверждён deterministic
RED regression; lazy reservation после выбора newer shared frame устраняет потерю
на empty/stale poll и EOF. Два private buffers, UI lease и drain сохранены.
ENG2 follow-up закрыт в narrow scope:94/94 CPU/session/Frames tests Debug/Release,
solution nonincremental Debug build0errors/1541warnings; полный solution test run
не повторён. [Контракт исправления и evidence](HISTORY.md#eng2-сохранение-pending-cpu-frame-при-пустом-poll--2026-10-27).
Engine/ARCH1 contracts ведутся здесь, общие UI capabilities — в UI плане.
ED1a и ED2 document profile реализованы, остальной ED1–ED8 scope открыт;
ENG7a/UIA1 и прежние passing результаты не означают их готовности.

После UI INF7, выделения TrueMoon.Aether, ENG3/ENG4a–e, renderer ENG5a и input ENG5b
ENG5c.1 подключает scene consumers и несколько примитивов;
ENG5c.2 добавляет reach/raycast и per-object interaction;
при возврате к gameplay следующий шаг — [ENG5c.3, collisions камеры](#eng5c3-следующий-шаг-collisions-камеры), затем HUD. Прикладной маршрут редактора указан выше. ENG4e сохраняет
CPU Debug budget breaches и allocation debt reference GPU staging path;
измерения не подтверждают performance будущего3D. Прежняя
[декомпозиция ENG3](#eng3-уточнение-плана-перед-реализацией--2026-10-19) сохраняет
исходный checklist; фактические результаты ведутся в HISTORY/STATUS.

2026-10-22 согласовано развитие модели мира, наследования сущностей, API и
редактирования Play через snapshot; локальные ИИ-агенты подключаются через MCP
adapter. [Решения и декомпозиция ARCH1](#arch1-entity-components-и-api--2026-10-22)
выполняются по подэтапам: ARCH1a.1/2 реализованы; runtime world/tooling пока запланированы.

Дополнение2026-10-30 по запросу пользователя: проработан план агентов внутри
Editor и через локальный MCP, доступа к Runtime и создания/отладки ИИ мобов.
[ARCH1d.1–4](#локальные-агенты-и-mcp-adapter) задают общий API и agent workflow;
[ENG9](#eng9-ии-мобов-и-агентные-проверки--2026-10-30) — поведение, наблюдение,
воспроизводимые сценарии и отдельный optional LLM-профиль персонажа.
Это запланированные этапы; текущая очередь ED6a/ED8a → ED4c.2/3 → project/workflow
сохраняется. Прикладные панели ведутся только в EDITOR_PLAN.md.

<a id="arch4-threading"></a>
## ARCH4. Архитектура исполнения движка и многопоточность · 19.12.2026 UTC

EcsScheduler исполняет [системы со снимками](SCENARIO_TESTING.md#ecs-snapshots)
параллельно. World и воспроизведение команд остаются у владельца. В Player уже есть
[разделение тиков и кадров](RENDERING_CONTRACTS.md#frame-pacing),
[перекрытие с Vulkan](HISTORY.md#overlap-2026-12-19) и
[интерполяция](HISTORY.md#motion-2026-12-19). В ARCH4.6 остаётся проверка двух дисплеев.

```mermaid
flowchart LR
  Input[Окно и ввод] --> Tick[Владелец тика]
  Tick --> Jobs[Граф задач симуляции]
  Jobs --> Merge[Упорядоченная фиксация команд]
  Merge --> World[Завершённое состояние мира]
  World --> Tick
  World --> Pose[Два снимка поз]
  Pose --> View[Камера и видимость]
  View --> Passes[Подготовка проходов и теней]
  IO[Асинхронный ввод и вывод] --> Resources[Геометрия и ресурсы]
  Resources --> Passes
  Passes --> Records[Параллельная запись команд]
  Records --> Queue[Владелец очереди Vulkan]
  Queue --> GPU[GPU]
  GPU --> UI[Поток окна и показ]
```

**Закрытые пункты плана**

[22.12.2026 UTC, проекция треугольников и затраты DDA на 12–23°](HISTORY.md#dda-packet-26).
[22.12.2026 UTC, уточнение блика на 21° и проверка DDA на полном обороте](HISTORY.md#solar-reflection-26).
[21.12.2026 UTC, адаптивное сжатие области DDA](HISTORY.md#dda-domain).
[21.12.2026 UTC, режим DDA по умолчанию и подгрузка](HISTORY.md#dda-stream).
[21.12.2026 UTC, обновление списков DDA и поиск групп](HISTORY.md#dda-cells).
[21.12.2026 UTC, кеш границ групп в PackRayBoxes](HISTORY.md#dda-boxes).
[21.12.2026 UTC, готовые интервалы DDA в WriteSkyline](HISTORY.md#dda-skyline).
[21.12.2026 UTC, этапы подготовки DDA на CPU](HISTORY.md#dda-stages).
[21.12.2026 UTC, причины перестроения и кеш диапазонов DDA](HISTORY.md#dda-split).
[21.12.2026 UTC, путь кадра сценария PlayerProbe](HISTORY.md#frame-path).
[21.12.2026 UTC, четыре профиля глубины и порядка масок Forward](HISTORY.md#mask-depth).
[21.12.2026 UTC, пространственный край и группы вершин в Forward](HISTORY.md#crown-groups).
[21.12.2026 UTC, фильтрация масок и просвечивание, Vulkan и PlayerProbe](HISTORY.md#leaf-sun).
[21.12.2026 UTC, Alpha Cutout, UV и глубина, пакет Player и тесты mip](HISTORY.md#alpha-cutout).
[21.12.2026 UTC, ARCH1f.9, пропускание света листвой](HISTORY.md#canopy-sky-26).

[21.12.2026 UTC, ARCH1f.9, воксельная видимость неба](HISTORY.md#voxel-sky-26).

1. [ARCH4.1, 19.12.2026 UTC](HISTORY.md#arch41-serial) — граф и измерения
   одного исполнителя. Проверены ECS и PlayerProbe, три повтора по 13 550 тиков.
2. [ARCH4.2, 19.12.2026 UTC](HISTORY.md#arch42-workers) — общий бюджет,
   приоритеты, остановка и сравнение Dedicated с ThreadPool на сиде 26.
3. [ARCH4.3, 19.12.2026 UTC](HISTORY.md#arch43-snapshots) — независимые
   системы, диапазоны и упорядоченная запись команд. Проверены 20 000 сущностей
   и PlayerProbe, Inline и 1/2/4 исполнителя.
4. [ARCH4.4, 19.12.2026 UTC](HISTORY.md#arch44-frame) — декодирование,
   видимость, геометрия, освещение и тени. [Профиль и измерения](SCENARIO_TESTING.md#frame-preparation).
5. [ARCH4.5, 19.12.2026 UTC](HISTORY.md#arch45-vulkan) — вторичные буферы
   и один поток отправки на локальную поверхность. [Профиль](SCENARIO_TESTING.md#vulkan-recording).
   Потеря устройства проверена через подстановку ошибки.
6. [ARCH4.6, часть приёмки 19.12.2026 UTC](HISTORY.md#arch46-rates) —
   симуляция без окна и PlayerProbe с лимитом 60, Monitor 120 и Unlimited
   на обычной сцене и в роще. Проверка дисплеев остаётся ниже.
   [19.12.2026 UTC, ARCH4.6, плотная геометрия](HISTORY.md#arch46-dense) —
   устранён предел 65 536 треугольников, пройден маршрут 13 550 тиков.
   [19.12.2026 UTC, профиль GPU](HISTORY.md#gpu-grove-26) —
   разделены построение карт и графика, проверены вклады освещения.
   [19.12.2026 UTC, отсечение групп треугольников](HISTORY.md#ray-bounds-26) —
   проверены контактные тени, движение и p95 GPU в роще.
   [19.12.2026 UTC, карты видимости неба](HISTORY.md#sky-bounds-26) —
   проверены пять направлений и точный обход на границах.
   [19.12.2026 UTC, мягкие солнечные тени](HISTORY.md#sun-packet-26) —
   проверены общий обход восьми направлений и два каскада в роще.
   [20.12.2026 UTC, точные лучи неба](HISTORY.md#sky-tiles-26) —
   проверены карты со списками треугольников и масками покрытия.
   [20.12.2026 UTC, счётчики GPU](HISTORY.md#sky-counters-26) —
   измерены переполнения и точные проверки с мелким декором и без него.
   [20.12.2026 UTC, резервные списки](HISTORY.md#sky-pool-26) —
   проверены страницы до 96 записей и точный обход при нехватке памяти.
   [20.12.2026 UTC, локальное деление 4×4 на 2×2](HISTORY.md#sky-split-26) —
   проверены плотная и разреженная сцены, включая нехватку блоков.
   [20.12.2026 UTC, центр проекций неба](HISTORY.md#sky-focus-26) —
   проверены 24 ракурса в роще с мелким декором и без него.
   [20.12.2026 UTC, чтение списков](HISTORY.md#sky-reads-26) —
   сравнены три варианта поиска и четыре этапа полного обхода.
   [20.12.2026 UTC, отсев по высоте](HISTORY.md#sky-height-26) —
   проверены 24 ракурса, обе сцены и резервный обход.
   [20.12.2026 UTC, стык рельефа](HISTORY.md#grove-line-26) —
   устранена внутренняя грань в геометрии потребителя.
   [20.12.2026 UTC, осадки](HISTORY.md#precipitation-26) —
   отдельный проход Vulkan, проверка капель и снежинок на 24 ракурсах.
   [20.12.2026 UTC, ветер](HISTORY.md#wind-26) —
   снос в мировых координатах, размер и исключение частиц из расчёта теней.
   [21.12.2026 UTC, данные вершин экземпляра](HISTORY.md#vertex-overrides) —
   смещение по локальной Y и цвет, общий меш, видимость и освещение.
   [21.12.2026 UTC, ForwardVolume](HISTORY.md#forward-volume-26) —
   одна область, один источник рассеяния и геометрический эталон AO.
   [Основной проход](HISTORY.md#main-pass-26) · [Карты неба при поворотах](HISTORY.md#sky-orbit-26) ·
   [Низкое солнце](HISTORY.md#low-sun-26) ·
   [Объёмный свет в роще](HISTORY.md#shafts-26) · [связанные исследования](#render-and-module-studies) ·
   [Сравнение GTAO](HISTORY.md#gtao-26) · [порядок дальнейших работ](#grove-light-roadmap).

**Следующие этапы**

<a id="surface-interface"></a>
**Граница материала и движка.** Отделить выбор художественных параметров
от реализации GPU. Описать версионируемый материал с раскладкой атласа,
полями повторения, деформации UV и переходов, параметрами фильтрации и
выбором уровня детализации. Потребитель задаёт значения, геометрию,
реакцию на погоду и профиль освещения через App и конфигурацию.
В Aether остаются проверка ресурсов и диапазонов, общий путь проекции,
освещение, глубина, тени и время жизни буферов. Проверить старые сцены
без компонента, два независимых профиля, переходы LOD и соответствие
геометрии во всех проходах. Сейчас версия атласа и коэффициенты переходов
зашиты в `terrain.glsl`. Включить контроль отсечения на краях экрана,
поведения вне Forward и цены выделений при смене снимков.

Отдельная оптимизация ECS — подобрать порог передачи по стоимости работы,
сравнить массовые снимки с прямым обходом и автоматическое деление
ForEachWrite. Сейчас делятся только явно выделенные снимки.

6. **ARCH4.6 — оставшиеся проверки дисплея.** На двух активных мониторах
   проверить реальный режим 60 Гц и перенос окна между 60 и 120 Гц.
   Сверить MonitorHertz, EffectiveFramesPerSecond, пересоздание поверхности,
   непрерывность ввода, p95 и p99 интервала показа. Сохранить Inline
   как контроль, проверить переключение режимов при работающей симуляции.
   [Результаты на одном экране](HISTORY.md#arch46-rates).
   К настройке параллельного рендера и симуляции вернуться на сценах
   с большим числом видимых объектов и активных NPC. Раздельно менять
   стоимость симуляции и число команд, найти порог выигрыша у Inline.
   Порог автоматического переключения шейдера остаётся открытым.
   Нужны промежуточные плотности и воспроизводимый выигрыш по кадру.

Общая граница между процессами — снимки и намерения с номером тика.
При отдельном процессе симуляции распределять общий бюджет CPU между
процессами. Внутренние ссылки World, устройства и нативные дескрипторы
остаются у владельцев. Подсистемы игры и сценарии нагрузки определяет
[план массовой симуляции](../../../../TrueMoon.Tales.Game/docs/PLAN.md#mass-entity-simulation).

<a id="arch3-layers-mods"></a>
## ARCH3: слои Aether, ECS API и горячая замена модов — план 2026-11-12

**Статус 2026-11-12: ARCH3.0–2 завершены в своих scope; ARCH3.3–9 запланированы.**
Abstractions SDK выделен в новый ABI; остальные слои ещё не разделены. Полный Mod API и замена модов в живом Runtime
не реализованы. [Карта и compatibility решения](ARCH3_MAP.md) задают входные
границы; единственный подробный roadmap — здесь. Очередь перед переносом указана
[в начале плана](#current-engine-queue); EDITOR_PLAN и общие документы ссылаются сюда.

### Решение и границы ответственности

Приняты четыре основных слоя. ARCH3.0 зафиксировал PackageId = AssemblyName =
RootNamespace: TrueMoon.Aether.Abstractions, TrueMoon.Aether.Runtime,
TrueMoon.Aether.Tooling, TrueMoon.Aether.Editor.UI; optional integration —
TrueMoon.Aether.Editor.Tooling. [Полная карта](ARCH3_MAP.md) выбирает явную breaking
migration в будущей общей линии 0.4.0-alpha с пересборкой games/artifacts;
version props и существующие packages сейчас не меняются.

| Слой | Ответственность | Допустимые зависимости и границы |
| --- | --- | --- |
| Abstractions | Публичные контракты игры/расширений и ECS, идентификаторы, общие value types и модели обмена; основа внешнего Mod SDK | BCL и необходимые нейтральные App/DI/configuration contracts из TrueMoon.Contracts. Без Runtime/Tooling/UI, Cobalt implementation, IPC implementation, SDK/MSBuild, native handles и GPU/audio backend |
| Runtime | Исполнение сессий и ECS, стандартные компоненты/системы, загрузка подготовленных сцен и ресурсов, rendering/material/audio возможности по мере готовности их собственных этапов, владельцы backend resources | Зависит от Abstractions. Backend providers подключаются явно; headless режим не активирует окно/GPU/audio. Не требует Tooling, исходного проекта или Editor UI |
| Tooling | Работа с проектом и authoring documents, команды/Undo/Redo, load/save, SDK preflight и сборка C#, подготовка/импорт ассетов, наблюдение исходников | Может использовать Runtime и Abstractions для preview/validation. Не зависит от Editor UI/Alloy/Argentis и не требует окна. Импорт/аудио, ещё отсутствующие в коде, не объявляются реализованными переносом слоя |
| Editor UI | View/Data/ViewModel/styles, панели, viewport, runtime inspection и подключение пользовательских действий | Может использовать Runtime/Abstractions и UI modules; не имеет обязательной или транзитивной зависимости от Tooling. Проектные операции предоставляет адаптер приложения-host |

Приложение полного редактора связывает Tooling и UI в composition root;
адаптеры, зависящие от обоих модулей, располагаются в host/integration assembly,
не создавая обратной зависимости Tooling → UI. Дополнительная маленькая integration
сборка выбрана в ARCH3.0 и не является пятым функциональным слоем.
Отдельный ECS Core сейчас не требуется: Abstractions содержит scoped contracts,
Runtime — concrete World/pools/scheduler; полная сигнатурная граница проверяется в ARCH3.1–2.

Runtime UI работает без проекта и Tooling: viewport, диагностика, наблюдение
сущностей/компонентов и управление сессией доступны через объявленные capabilities.
Full Editor добавляет project/document/build/import возможности. UI получает
immutable observations и посылает команды с identity/revision/generation checks;
mutable World и его borrowed refs не передаются в UI thread. Недоступные действия
не запускают скрытое создание Tooling и не инициируют файловые/SDK операции.

Новые/переносимые functional modules имеют публичные App entry points; там
фиксируются options из общего configuration слоя и выбираются реализации/lifetime.
Cobalt — штатный DI, Microsoft DI adapter сохраняется. Системы, сервисы и результаты
фабрик создаются через внедрённые IFactory; контейнер не ищется на tick/render path.
Явно сохраняются ownership, stop/drain/dispose и failed-cleanup retry, без новых
DI scopes, service locator или async factory APIs ради самого разделения.

### ECS-контракты и SDK расширений

- В Abstractions выносятся контракт системы (ISystem либо совместимое развитие
  IEcsSystem), metadata phase/read/write/order и контракт scoped system context.
  Контекст предоставляет контрактный доступ к данным/queries/commands; он не
  возвращает concrete World из Runtime. Финальные сигнатуры фиксируются в ARCH3.1.
- IComponent — marker для типизированных value components. Пулы остаются typed;
  компоненты не хранятся как IComponent/object и не проходят per-entity interface
  dispatch. Ограничение на отсутствие managed references сохраняется. Совместимость
  существующих struct components без marker и generic constraints проверяется явно.
- Основная runtime identity — value EntityHandle с WorldId/index/generation;
  invalid/stale handles не оживают. IEntity допускается как внешний facade по
  потребности, но не требует отдельного reference object на каждую entity.
  Persistent authoring EntityId отделён от transient handle и переживает migration.
- Queries/writers имеют ограниченный invocation lifetime; structural commands
  применяются на безопасных границах фаз. Read/write declarations, serialized
  access, cancellation и terminal fault semantics не ослабляются переносом API.
- Для сериализации используется стабильный ComponentTypeId + schema version,
  а не CLR Type, assembly-qualified name либо layout старой структуры. Новые
  bindings/schema migrations регистрируются явно; неизвестные данные не удаляются
  молча. Поддержанный preserve/reject/reset policy фиксируется до переноса состояния.
- Engine Mod SDK отделён от API конкретной игры. Игровые сущности, квесты и правила
  принадлежат игре; её ModApi может зависеть от engine Abstractions. Маркеры ECS
  сами по себе не определяют protocol загрузки, совместимость и lifecycle мода.

### DLL, collectible AssemblyLoadContext и состояние

Целевой механизм — отдельный collectible ALC для версии модуля либо совместно
перезагружаемой группы зависимых модов. Shared Abstractions/game ModApi и общие
contracts используют экземпляры сборок хоста; private dependencies разрешаются
по проверенному manifest в отдельном immutable каталоге artifact. Загруженные DLL
не перезаписываются. Mod ID/version, supported engine/game API, dependencies,
content hashes и limits проверяются до публикации candidate.

Это модель trusted managed C# модов первого профиля. ALC не добавляет security
sandbox, native plugin support или forced abort произвольного кода. Существующее
разделение Editor/Runtime по процессам и child replacement сохраняются; добавление
in-process модов не переносит пользовательский код в Editor.

ALC.Unload — запрос кооперативной выгрузки. World pools (Dictionary<Type,...>),
system instances, registries, DI factories, delegates/events, reflection caches,
timers/tasks, snapshots и native resource owners могут удерживать старую сборку.
Даже пустой пул старого component type нельзя считать освобождённым автоматически.
Владелец модуля обязан прекратить новые callbacks, согласовать фоновые работы,
снять подписки, освободить CPU/GPU/audio leases после completion и удалить ссылки.
Failed cleanup сохраняет owner/diagnostics; результат UnloadPending/Failed не
выдаётся за успешную выгрузку. Deadlines и безопасный fallback определяются явно.

Приняты два отдельных supported режима замены:

1. **Системы при стабильных общих component types:** по согласованному lifecycle
   заменить system graph на границе тика, сохранив совместимый World. Состояние
   самих систем также требует явного capture/restore либо declared reset policy.
2. **Mod-owned component types или изменение схем:** первый профиль использует
   private candidate World/session и явную migration из нейтрального снимка.
   CLR type новой версии отличается от старого даже при совпадении имён.
   Persistent IDs/отношения сохраняются, handles нового World строятся заново.
   Произвольное преобразование живых пулов на месте не входит в первый профиль.

Замена проходит как подготовка candidate → безопасная пауза/quiesce → capture →
validate/migrate/restore private candidate → проверка готовности → commit новой
generation → retire старой версии → unload verification. При отмене/ошибке до
commit старая версия остаётся владельцем состояния; возможность возобновления
требует resumable quiesce contract. Terminal Stop/Dispose старого scheduler не
считается обратимой паузой. После commit ошибка cleanup не скрывается rollback-
заявлением: фиксируется отдельное состояние и доступный recovery/fallback.
Снимки переноса не содержат объектов, Type, delegates или exceptions из старого ALC.

### Этапы и критерии

ARCH3.0 завершён как статическое проектирование, ARCH3.1 — независимый SDK, ARCH3.2 — real ECS binding; этапы ARCH3.3–9 **запланированы**.
Финальные сигнатуры split APIs уточняются при соответствующем этапе, не меняя
зафиксированных owners и allowed graph. Исторические CORE8/ARCH1/ARCH2 passes
не являются проверками новых assemblies или Mod SDK.

<a id="arch3-0"></a>
#### ARCH3.0 — карта типов, зависимостей и совместимости

**Завершено 2026-11-12 в статическом scope.** [Карта](ARCH3_MAP.md),
[old → target для 488 публичных типов](ARCH3_TYPE_MAP.csv),
[61 project XML graph](ARCH3_PROJECT_MAP.csv), [58 forbidden signature pairs](ARCH3_COUPLINGS.csv),
[счётчики и SHA входов](ARCH3_INVENTORY.json). Просмотрены 385 source files/646 types;
выбраны имена сборок, optional integration без отдельного ECS Core, breaking
API/artifact migration, consumers, ownership и budgets. C#/project/package changes,
build/tests/native не выполнялись. Ограничения semantic analysis и следующий
порядок — в карте; короткий ARCH2e.4b срез и ARCH1f.4 завершены отдельно 12 ноября; минимальный Player ENG7b.1–2 также завершён; далее ARCH3.1–5.

- Зафиксировать текущий graph, список public types/consumers и распределение по
  четырём слоям; отдельно runtime scene data / authoring documents / UI state,
  compiler / prepared-artifact loader, input / editor gestures, assets / import.
- Выбрать PackageId/AssemblyName/RootNamespace, порядок переноса, facade/type-
  forwarding либо явную breaking migration. Не переносить namespaces механически
  по виду типа; соблюдать соответствие реальным semantic folders.
- Проверить связанность World/query/context API, GameBuildLoader shared assemblies,
  HostContractId/runtime pair identity, frozen compiler references и artifact/cache
  policy. Решить compatibility version и обращение со старыми artifacts до изменений.
- **Готовность:** утверждены карта old → target, acyclic allowed-dependency graph,
  матрица consumers/сохранённых API, ownership matrix, budgets и последовательность
  безопасной миграции. Нужда в отдельном ECS Core/optional adapter package решена
  здесь, не подменяет четыре согласованных слоя.

<a id="arch3-1"></a>
#### ARCH3.1 — Abstractions и нейтральные ECS-контракты — завершён 2026-11-12

**Результат:** [SDK/API и staged migration](ABSTRACTIONS.md), [actual baseline/SHA](ARCH31_BASELINE.json).
116public types,105neutral counterparts, только BCL+Contracts;26tests D/R,
solution non-incremental D/R0errors;6source/publish/fresh-package host profiles на
Cobalt/MS DI. New ABI не подключён к прежним World/loader: старые определения
временно остаются до ARCH3.2–3. Это не type-forwarding и не готовый mod manager.
Pure canonical render/preview codecs находятся в SDK, потому что определения
вычисляют/проверяют portable hashes; Runtime dependency в их bodies устранена.
[Обновлённая карта после diagnostics/f.4/Player](ARCH31_TYPE_MAP.csv) не заменяет
исторические CSV ARCH3.0. Namespace/cast incompatibility и schema/version rules описаны явно.

- Выделить минимальный пакет: system/component contracts, scoped access/commands,
  handles/IDs и общие runtime values. Устранить concrete World/Runtime типы из
  полного публичного dependency closure; не переносить native/editor/SDK детали.
- Зафиксировать lifecycle и cancellation, shared contract identity и component
  schema/version rules. Сохранить поведение IEcsSystem; source adaptation и breaking
  namespaces/API описать явно по ARCH3.0.
- **Готовность:** отдельная C# библиотека расширения компилируется с Abstractions
  и разрешёнными neutral contracts, без Runtime/Tooling/UI/backend packages;
  API/metadata graph это подтверждает, типы разделяются с host без duplicate identity.

<a id="arch3-2"></a>
#### ARCH3.2 — подключение существующего ECS к новым контрактам

- Перевести scheduler/context/pools/registry и builtin systems на контрактную
  границу, сохранив generational handles, typed storage, query leases, phase
  playback, read/write/order и bounds; фабрики не вызываются на каждой entity.
- **Готовность:** внешняя система с пользовательским struct component работает
  в реальном World через DI/factory; data mutation/order, stale/wrong-World handles,
  retained access, cancellation/fault и stop/dispose проверены. Marker не приводит
  к boxed component storage; изменение allocation/performance не объявляется
  выигрышем без измерений. Выгрузочные roots registries/pools перечислены явно.

**Выполнено 2026-11-12:** [контракт/DI/registry/compatibility](ECS_BINDING.md),
[полный Aether3330 D/R, independent host и delivery proofs](ARCH32_BASELINE.json),
[история и ограничения](HISTORY.md#arch32-2026-11-12). Builtin value/scene/game API
остаются legacy до ARCH3.3; текущий schema1 closure явно расширен Abstractions,
старые artifacts пересобираются. Performance и production ALC collection не заявлены.

<a id="arch3-3"></a>
#### ARCH3.3 — самостоятельный Runtime

- Выделить исполнение сессий/ECS, scene activation, rendering/material/resource
  systems и готовые backend paths; отделить source build/project/authoring workflow.
- Разделить App registrations и options; сохранить headless режим, bounded
  child/transport identity, frame ownership и cleanup. Будущие audio/render
  реализации подключаются в Runtime по собственным ARCH1f/h tasks.
- **Готовность:** independent Runtime consumer загружает подготовленную сцену/
  game artifact и выполняет ticks без Tooling, Editor UI и установленного build
  SDK на машине исполнения, используя заранее собранные FDD assets. Source build
  самого фреймворка по-прежнему использует согласованный SDK. Окно/GPU опциональны;
  фактически затронутые CPU/native paths проверены отдельно.

**Выполнено 2026-11-13:** [Runtime/App/configuration/ownership и schema2 migration](RUNTIME.md),
[237строк фактической migration map](ARCH33_MIGRATION.csv),
[финальные D/R и package/native/SDK-free proofs](ARCH33_BASELINE.json),
[команды и границы](HISTORY.md#arch33-2026-11-13). Runtime исполняет prepared scene/game
без source compiler/authoring/UI; Player и child используют Runtime. Canonical models
в Abstractions, schema2 shared ABI требует rebuild прежних hosts/artifacts/captures.
UseAetherRuntime и runtime options/schemas отделены от оставшегося workflow Aether.
SDK-free proof — isolated runtime root без sdk; production mod unload/release отдельно.
Следующий этап ARCH3.4 переносит оставшийся workflow и Editor project/document coordination.

<a id="arch3-4"></a>
#### ARCH3.4 — headless Tooling

- Выделить project/document coordination, history/load/save, compiler/preflight,
  source observer и существующую asset preparation. Разделить authoring file I/O
  и runtime loading готовых данных; сохранить IDs, unknown data и explicit formats.
- **Готовность:** независимый CLI/headless consumer открывает проект, правит сцену,
  делает Undo/Redo, save/reopen и Build без UI/native activation; cancellation,
  failed build/save/cleanup сохраняют документ, last-good artifact и владельцев.
  Будущие production importers/audio tools не входят автоматически в этот перенос.

**Выполнено 2026-11-14:** [headless Tooling/API/ownership/configuration и миграция](TOOLING.md),
[91перенос/split mapping](ARCH34_MIGRATION.csv), [fresh proofs и полные D/R](ARCH34_BASELINE.json),
[команды/границы](HISTORY.md#arch34-2026-11-14). Самостоятельный UseAetherTooling:
real project/document/authoring/history/save/reopen/frozen Build без UI/native activation;
оба DI, failure/cancel сохраняют last-good/document, cleanup retry удерживает owner.
Old Aether проект выведен из current wiring, Editor зависит от Tooling. Existing formats
и schema2 exact ABI сохранены; imports/artifacts/captures требуют coherent rebuild.
Editor UI/optional adapters выделены в ARCH3.5 ниже; Mod SDK/loader и stable-component system replacement реализованы в ARCH3.6–7; component migration — ARCH3.8.

<a id="arch3-5"></a>
#### ARCH3.5 — Editor UI без обязательного Tooling

- Выделить View/Data/styles и возможности viewport/inspection/session control.
  Project/document/build panels работают через UI ports и optional host adapters;
  selection/camera/draft/history ownership и stale-generation checks сохранены.
- **Готовность:** два independent приложения: Runtime + UI без Tooling и полный
  Editor с Tooling. Проверяется и package/runtime graph без транзитивного Tooling
  в первом режиме; отсутствующие capabilities не вызывают скрытый I/O/SDK startup.
  Второй режим сохраняет существующие open/edit/save/build/play/stop workflows,
  standalone/embedded UI lifetime и native paths в их прежнем bounded scope.

**Выполнено 2026-11-14:** [Editor.UI/optional Editor.Tooling API/ports/ownership/миграция](EDITOR_LAYERS.md),
[85переносов/split mapping](ARCH35_MIGRATION.csv), [canonical fresh/native/D/R proofs](ARCH35_BASELINE.json),
[команды/границы](HISTORY.md#arch35-2026-11-14). Runtime+UI graph без Tooling, готовая
сборка/сцена и read-only captured inspection/session controls; full Editor сохраняет
open/edit/save/build/play/replace/stop и standalone/embedded ownership. Source,
published/fresh-package/SDK-free, оба DI, actual GPU/presentation/cleanup проверены
в указанном scope. Old Editor project/package убран, formats/schema2 сохранены.
Mod SDK/manifest/collectible loader — ARCH3.6 ниже; system reload/migration остаются ARCH3.7–8.

<a id="arch3-6"></a>
#### ARCH3.6 — Mod SDK, manifest и collectible loader

- Зафиксировать module entry/registration contract, API/dependency version checks,
  group reload policy, artifact/hash limits, immutable directory и shared/private
  resolution. Создавать module-owned systems/services через внедрённые фабрики;
  не регистрировать mod Types в долгоживущем App так, чтобы блокировать unload.
- **Готовность:** внешний мод из package-only SDK создаёт систему/компонент;
  load/stop/dispose/unload подтверждены weak-reference unload proof после удаления
  roots. Unsupported API, missing/conflicting dependency, bad hash, failed startup
  и cleanup дают явный outcome. Existing GameBuildLoader не выдаётся за готовый
  mod manager; v1 не обещает native DLL mods или forced thread abort.

**Завершён 2026-11-14 в managed Windows x64 scope.** [Mod SDK/manifest/App/DI/ownership](MODS.md),
[versioned baseline/SHA](ARCH36_BASELINE.json), [точные проверки](HISTORY.md#arch36-2026-11-14).
Новые типы в Abstractions.Mods / Runtime.Mods / Tooling.Mods, без переноса прежних
CLR types и без новой Runtime→Tooling зависимости. Source/publish D/R, fresh SDK
и SDK-free hosts дали 12 профилей на Cobalt/MS DI с actual component/system ticks
и weak-reference collection. 53 новых Mod cases каждый D/R; полные четыре suites
по 4956 passed/configuration, solution D/R0errors. Startup/cleanup failures,
pending admission cancellation, tick drain и retained cleanup owners проверены.
Это load/unload foundation; commit hot replacement и migration остаются ниже.

<a id="arch3-7"></a>
#### ARCH3.7 — горячая замена систем со стабильными компонентами

- Подготовить новую generation в отдельном ALC, resumable quiesce, нейтральное
  system-state capture, private activation и один commit на tick boundary.
  После commit retire/clear subscriptions, factories, caches/tasks старого модуля.
- **Готовность:** World и данные стабильных component types сохраняются; старые
  callbacks/commands не исполняются в новой generation. Candidate failure/cancel
  до commit оставляет last-good version; cleanup/unload failure после commit
  виден отдельно. Нет per-frame Resolve и скрытого restart/потери system state.

**Завершён 2026-11-14 в scoped managed Windows x64 profile.**
[Contracts/API/atomic boundary/callbacks/ownership](MOD_RELOAD.md),
[versioned baseline/SHA](ARCH37_BASELINE.json), [команды](HISTORY.md#arch37-2026-11-14).
ModSystemSession заимствует существующий stable World; App владеет generations.
Prepare отдельного ALC, resumable quiesce, bounded copied system state и detached
activation приводят к одному scheduler commit между ticks. World/handles/data и
tick/state counters сохранены. Failed candidate/cancel resumes old; failed resume
и post-commit retirement cleanup различаются и имеют explicit retry. Guarded
subscriptions clear module targets; stale contexts/commands не переиспользуются.
49новыхtests D/R; полные4suites по5005/configuration, solution D/R0errors.
12independent reload profiles +12legacy profiles, оба DI/source/publish/fresh/SDK-free;
fresh SDK компилирует2разныеDLL, old ALC collect проверен при live current.
Не расширяет readiness native/GPU/other OS/AOT/release; mod component storage/
binding changes остаются ARCH3.8, полная20cycle/profile приёмка — ARCH3.9.

<a id="arch3-8"></a>
#### ARCH3.8 — модовые компоненты и migration нового World

- Capture по persistent entity IDs / component schema IDs/versions; проверить
  явные migrators, relations, unsupported/unknown data и reset admission. Построить
  private candidate World/session с новыми CLR types, затем commit и retire старого.
- **Готовность:** неизменённая схема, добавленные/удалённые/изменённые поля,
  отсутствующий migrator, corrupt snapshot, stale handles и dependent mod group
  проверены без тихой потери данных. Old Type/pools/bindings освобождаются после
  scheduler/World/resource cleanup. Reject до commit сохраняет прежнее состояние;
  отказ от rollback из-за необратимых side effects явно отражён в supported policy.

**Завершён 2026-11-15 в managed Windows x64 profile.** [Контракт и supported policy](MOD_MIGRATION.md),
[versioned baseline/SHA](ARCH38_BASELINE.json), [фактические команды](HISTORY.md#arch38-2026-11-15).
Owned-World session, neutral effective snapshots, bidirectional private bindings,
exact migrators, entity remap, explicit field-removal/reset admission и one-publication
commit реализованы. Reject/cancel сохраняет last-good, resume/cleanup retry явные;
scheduler/World/pools/bindings/ALC освобождаются.49новыхtests D/R; полные4suites
по5054/configuration; solution D/R0errors.12migration+12reload+12legacy independent
profiles на обоих DI; old ALC collect при live current World. Wider architecture/
20cycles — ARCH3.9; native/GPU/asset/OS/AOT/release readiness не расширена.

<a id="arch3-9"></a>
#### ARCH3.9 — сквозная регрессия, поставка и руководство

- Проверить Source Debug / published Release / fresh independent packages одной
  версии: Abstractions-only mod SDK, Runtime-only, headless Tooling, Runtime + UI
  без Tooling, full Editor и module reload. Сохранить namespace/API migration map,
  runtime/analyzer/native assets и .NET 11 / TF/TestsTF / Features profile.
- **Готовность:** relevant full suites D/R с discovery/TRX; оба DI adapters на
  затронутом App/factory/lifetime пути; отрицательные dependency graphs. Не менее
  20 последовательных supported reload cycles с подтверждённым освобождением всех
  retired ALC, subscriptions/tasks/owners и CPU/GPU leases после completion.
  GC/weak-reference loop — диагностическая приёмка, не обязательный игровой tick.
  Проверены cancellation/startup/migration/commit/cleanup failures и fallback;
  рост process memory сам по себе не заменяет конкретный root/leak evidence.
  Новые native/GPU readiness и wider OS/RID/AOT/security/performance обещания
  требуют отдельных proofs; документация различает planned и implemented API.

**Завершён 2026-11-15 в Windows x64/SDK11.0.100/net11.0/runtime-async=on profile.**
[Руководство](ARCHITECTURE_GUIDE.md), [итоговая карта](ARCH39_MIGRATION.csv),
[baseline/SHA](ARCH39_BASELINE.json), [история](HISTORY.md#arch39-2026-11-15).
Solution D/R0errors/1570warnings;14full suites по8906passed/configuration.20точных
nupkg одной версии для потребителей всех слоёв; Source/published/fresh/SDK-free и
оба DI по профильной матрице. Stable и private migration — по12profiles ×20замен,
480retired contexts collect при live current,24final contexts после cleanup; owners0,
stale callbacks/commands fenced, IDs/relations/state/tick сохранены. Native layer
profiles validation0/0/resources0/handles0/reap отдельно;7negative manifests rejected.
518соответствий/417existing sources и graph6projects сверены. Managed migration
не включает native/asset/GPU state; physical/device-loss/OS/AOT/release gates и
causal drain остаются отдельными. Следующий кандидат — ENG7b.3, не выполнен здесь.

### Порядок и связь с существующей очередью

ARCH3.0 завершён статической картой. Согласованный маршрут перед переносом —
[в начале плана](#current-engine-queue): короткий diagnostics → f.4 → минимальный
Player, затем ARCH3.1–5 и ARCH3.6–9. До ARCH3.1 сверить дельту карты после новых
renderer/Player типов. Loader и горячая замена требуют принятого module ownership
и проверенных runtime boundaries; это не назначение параллельных исполнителей.

Новое решение заменяет прежний выбор двух крупных Aether/Editor assemblies для
нового развития; ARCH2 остаётся историей фактического перехода и проверок. ENG6
теперь ссылается на ARCH3.6–8 для ALC hot replacement; compiler/runtime delta Hot
Reload остаётся отдельным исследованием, существующий child replacement сохраняется.
ARCH1f.4 mesh surface/Playing fence, g.1 import, h.0 audio, ED1–ED8 и reliability
имеют прежние task IDs и критерии. ARCH3.0 зафиксировал их целевые owners/точки
пересечения; завершение всех будущих renderer/audio/import features не является
условием объявления чистого разделения assemblies. Старые source/package/native
passes не переносятся на новые границы автоматически.

Оконная приёмка потребителя описана в [ENG7b.4](#eng7b4-tales-consumer).
Она требует проверки фактической поверхности и рендера.

Основание .NET: [shared type identity и ALC dependencies](https://learn.microsoft.com/en-us/dotnet/core/dependency-loading/understanding-assemblyloadcontext),
[cooperative unload и причины удержания контекста](https://learn.microsoft.com/en-us/dotnet/standard/assembly/unloadability).

<a id="arch2-aether-и-editor-как-пакеты--2026-10-27"></a>
## ARCH2: Aether и Editor как пакеты — 2026-10-27

Согласовано с пользователем: TrueMoon развивается как инфраструктурный framework
и набор пакетов для подключения к пользовательским решениям. TrueMoon.Aether
содержит основной функционал движка; TrueMoon.Aether.Editor становится библиотекой
и NuGet-пакетом редактора. Executable — отдельный composition host пользователя
или тонкий поставляемый пример. Этот раздел — единственное место подробной
декомпозиции перехода; ED1–ED8 продолжаются в EDITOR_PLAN.md после него.

**Статус2026-10-29:** ARCH2e.3 проверен в bounded Windows x64/net10.0/OpenGL↔Vulkan
profile; ARCH2e.4 file-worker contract проверен. Native24/24 и fresh package/headless8/8, source Debug/published Release
и independent NuGet Debug/published Release проверены; standard/Cobalt и
embedded/MS DI consumers сохраняют document/history при startup/close failure
и runtime crash. [Evidence и точные ограничения](HISTORY.md#arch2e3-native-editor-consumers-и-startup-cancellation--2026-10-29).
K3/K7/K8/physical/VRAM/general release остаются отдельными gates.

**Срез2026-10-28:** ARCH2a–c реализованы: shared scene persistence, Editor
library/App integration и explicit runtime executable/bootstrap/identity.
[Инвентаризация типов, API и ownership](PACKAGE_BOUNDARIES.md).
Минимальные Main/CLI/App composition находятся в Examples/AetherEditor и
Examples/AetherRuntimeHost; directed smokes — в ManualTests/AetherEditorHost.
Runtime host зависит только от bootstrap/Aether. NativeRuntimeLaunch задаёт command/arguments/working directory;
EngineChild больше не выбирает current executable и не добавляет --runtime.
Same-exe — явный совместимый профиль CurrentProcess("--runtime").
Source Debug/published Release headless independent runtime проверен DLL/apphost.
Build/Replace fixtures мигрированы2026-10-27 на IGameSessionEntry/Contracts:
RED2→GREEN2, прежний headless21/21source Debug и21/21published Release.
Compiler MSB3030 исправлен2026-10-27 через job-isolated artifacts layout;
Full Aether1541/1541 Debug/Release проверен в исходном TEMP при LongPathsEnabled0,
новый compiler/checkpoint/Replace/App-stop headless8/8. Forwarding test follow-up
закрыт2026-10-28 controlled late-ACK proof и разделением codec/transport checks;
конкретный источник задержки исторического run неизвестен.
[Точный scope и failures](STATUS.md), [история migration](HISTORY.md#eng3-buildreplace-fixture-migration--2026-10-27).
ARCH2d реализован в source/build/published ресурсном и headless scope: тонкие
Examples hosts, собственные font/OFL, managed themes/styles, embedded shaders и
native payloads проверяет VerifyExampleHosts. На дату среза GUI/GPU acceptance
была на паузе после BSOD.29октября e.1/2 и bounded e.3 consumers проверены
отдельными runs выше; прежний functional GPU proof был без validation layer.

### Fixture quality follow-ups — 2026-10-27

Наблюдения full run после Build/Replace migration ведутся здесь; это отдельные
test/build quality задачи, не новые runtime contracts или закрытая acceptance.

- **Повторная компиляция и TEMP profile — исправлено2026-10-27.** DLL существовала,
  MSBuild native Copy file-state check не распознавал длинный path при Windows
  LongPathsEnabled0. Каждый single-project job использует SDK artifacts layout
  без лишнего project-name segment, сохраняя собственный GUID-root/work/output.
  Inner binlogs, fresh/repeat reproduction и RED→GREEN deep-job regression сохранены;
  full1541/1541 Debug/Release и headless8/8 прошли в исходном TEMP. Arbitrary long
  paths/new graph support не обещаются. [Контракт/evidence](HISTORY.md#eng3-compiler-staging-paths--2026-10-27).
- **Diagnostic forwarding serialization test — исправлено2026-10-28.** Прежний
  test ждал только Accepted, хотя bounded exchange может закончиться Unconfirmed
  без replay. Controlled late ACK воспроизвёл прежний10s timeout. Serialization
  проверяется отдельно через codec; реальные pipes проверяют bounded payload,
  Unconfirmed/Lost и drain с ACK до/после Stop. Runtime/budgets не менялись.
  Исходный TRX не содержит final sender health: конкретная причина задержки в
  историческом Debug run неизвестна. [Причина test defect и evidence](HISTORY.md#diagnostic-forwarding-bounded-outcomes--2026-10-28).

### Принятые границы ARCH2

| Часть | Целевая ответственность |
| --- | --- |
| TrueMoon.Aether | Entities/components, authoring model и общие scene formats/validation/resolution, mutations/revisions/history, runtime/simulation/rendering, preview, builds/checkpoints/Replace, sessions/IPC/process coordination |
| TrueMoon.Aether.Editor | View/Data/ViewModel/IViewStyle, панели/inspector/hierarchy/viewport adapters, UI-команды, selection/workspace/layout, прикладные project/document sessions и координация пользовательских действий |
| Исполняемый host | Main/CLI/environment, App composition/start/run, выбор поддержанного backend/window/fonts/paths и настройки runtime launch; smoke/probe code остаётся в исполняемых проверочных consumers |
| Пользовательская игра | Собственные компоненты/системы/контент и game entry; игровой код не включается в пакеты движка или редактора и не загружается в Editor CLR |

Editor зависит от Aether и нужных Alloy/Argentis/Hosting contracts; Aether не
получает зависимость на Editor/UI. Runtime/game host может использовать Aether
без Editor package. Существующий Vulkan профиль не становится автоматически
универсальным по OS/backend. Новые engine Contracts/Runtime/Editor.Core сборки
ради самого переноса не вводятся; Aether сохраняет одну engine assembly.

Общие форматы/операции документа доступны headless и принадлежат Aether; открытые
документы, draft/selection/dirty presentation, Save/Discard/Cancel UX и workspace
принадлежат Editor. Единственный committed state/revision/history owner сохраняется.
Размещение каждого existing типа определяется назначением, не массовым переносом
всех non-View классов в Aether. Публичные namespace/API изменения сопровождаются
обновлением consumers и migration notes; compatibility scene/project files не
меняется без отдельного versioned решения.

### Подключение и ownership ARCH2

Реализованная в ARCH2b публичная точка — UseAetherEditor(...) на IAppConfigurationContext.
Она копирует/валидирует options, регистрирует Cobalt services, models/styles и
IFactory products и согласует их с App lifecycle. Существующие UseAether,
UseAetherAuthoring и runtime registration paths сохраняют свои назначения.
Новые общие App contracts вводятся только при доказанной необходимости; concrete
App.Build/Run и CLI не переносятся в Aether с новой bootstrap dependency.

Стандартный window adapter UseAetherEditorWindow и factory создания Editor View
для пользовательского host реализованы в ARCH2b; independent package acceptance
остаётся в ARCH2e. Window/backend выбирает host в поддержанном профиле;
редактор не создаёт собственный вложенный App. Registration не открывает окно,
не запускает игру/SDK/compiler и не создаёт GPU resources. UI products создаются
на owner thread; окно/родитель владеет View, App/project — сервисами/tasks, borrowed
dependencies не освобождаются aliases. Failed creation/startup/stop/drain/dispose
сохраняют существующий один owner и observable cleanup/retry contract.

Runtime launch задаётся явно executable/arguments/options через injected factory;
работа Editor не требует скрытой поддержки --runtime в произвольном consuming exe.
Отдельный runtime host подключает Aether без Editor. Same-executable runtime branch
допускается как явно настроенный совместимый вариант. Общие bootstrap parsing/
validation/registration находятся в Aether, process Main/App composition — в host.
Exact host/runtime/game identities и capabilities сохраняются: entry-assembly
fingerprint и проверка counterpart artifacts пересматриваются согласованно,
без удаления same-build/version/session/nonce/generation fences. Mixed-version
negotiation этим переносом не вводится.

Решение ARCH2c2026-10-27: HostContractId связывает role-labelled host/runtime entry
bytes и точные shared Aether/Contracts/Enerit/Mithril binaries. Обе deployment
директории и собственный actual entry проверяются без загрузки counterpart/game
в parent CLR; unchanged same-exe сохраняет прежний HostId. RuntimeLaunchIdentity
Version1 передаёт absolute counterpart paths в bounded bootstrap (16384characters,
depth32), не добавляя поля в control/frame wire. Control3/Frame1/Snapshot2,
PID/Hello/nonce/session/generation fences прежние. Это trusted-local compatibility,
не authentication и не complete native/private dependency fingerprint; in-place
mutation deployment во время сессии не поддерживается. Новый pair требует rebuild
игровых artifacts; прежние checkpoints несовместимы. Scene/project format не меняется. Без descriptor
общие/headless services работают, default native Start даёт configuration error.
RuntimeBootstrap выполняет общую validation до App; Main/App.Build принадлежат host.

<a id="window-integration-2026-11-03"></a>

### Window и границы Aether — обновлено 2026-11-04

[UIA2](../alloy/PLAN.md#uia2-window) предоставляет provider-neutral Window component,
а HostedUiWindow сохраняет native/device ownership. Адресная интеграция standard
Editor реализована2026-11-04; core/headless/offscreen contracts прежние.

| Контур | Вывод и владелец работы |
| --- | --- |
| TrueMoon.Aether core/headless | Window не нужен. В csproj нет Argentis/Alloy/Hosting; public authoring/runtime/control contracts не получают UI dependency |
| Standard Aether.Editor window | EditorMainWindow : Window<EditorViewModel> содержит один reusable EditorView; factory/header/close/override contract и acceptance — только [ED4f.3](EDITOR_PLAN.md#ed4f3-window-root) |
| Custom/embedded Editor | Сохранить IFactory<EditorView> и EditorSession.Present/RequestCloseAsync. Контент остаётся View, не обязательным standalone Window |
| Runtime child / Edit preview | Offscreen frame producer не получает native Window или второй App; существующие bootstrap/session/transport owners прежние |
| Runtime HUD | View<TData> в external UiSession/compositor по ENG5c.4. Игровое окно/устройство принадлежат host; Window не является корнем HUD по умолчанию |
| Standalone Player | Рассмотреть Window только в UI-host composition ENG7b.2 после выбора role/native/render owner. Новый HostedUiWindow нельзя добавлять поверх уже owned game window/device; при external host понадобится его controller/connection, а не второй owner |

Наличие Window не меняет pause/input/checkpoint/Replace и не завершает Player/HUD.
Это UI root, а не ECS/scene component; его presentation state не сериализуется
как World state или game checkpoint.
Для Editor сохранены UIA2 early root construction и component property precedence;
immutable creation arguments фиксируют effective configure overrides до allocation.
Typed root access/header callback, viewport identity и одна Save/Discard/Cancel
policy проверены вместе с failure/cancel cleanup. Current full Editor1126 Debug/
Release и6source/package native workflows относятся к новому consumer;
[команды/evidence](HISTORY.md#ed4f3-window-root-2026-11-04). Прежний1062 regression
остаётся исторической проверкой old root. Window не меняет full engine readiness.

### Этапы ARCH2

| ID | Задача | Проверяемый результат |
| --- | --- | --- |
| ARCH2a | Реализовано2026-10-27: общие scene files/публичная headless persistence и карта границ Editor | SceneFileCodec/store/results/conflict в Aether.Scenes; UseAetherScenePersistence через App, Editor делегирует persistence. [Inventory/ownership/migration](PACKAGE_BOUNDARIES.md); датированные module/full results и последующий Mithril fix — в STATUS/HISTORY |
| ARCH2b | Реализовано2026-10-27: Editor library/packable module | Main/CLI/runtime branch/smokes в AetherEditorHost; metadata/PACKAGE.md, UseAetherEditor/options/factories/lifecycle и стандартная window integration. 20новых cases, Editor763/Aether1347 Debug/Release; source/published functional native proof. Vulkan validation profile требует отсутствующий layer; полный package proof остаётся ARCH2e |
| ARCH2c | Реализовано2026-10-27: explicit runtime bootstrap и launch identity | NativeRuntimeLaunch/RuntimeBootstrap/paired fingerprint, отдельный AetherRuntimeHost без Editor/UI; source Debug/published Release DLL/apphost4/4. Последующие ENG2/Build/Replace fixes и текущие module results — в STATUS; исходные failures сохранены в HISTORY |
| ARCH2d | Реализовано; ресурсный/headless scope2026-10-28, native module composition проверена в e.3 consumers2026-10-29 | Examples hosts владеют Main/CLI/fonts/OFL, без ManualTests lookup; прежние16CLI/resource/independent runtime checks сохраняют дату28октября. Новый standard-window/embedded-View source/published GUI proof, actual font/native loading и cleanup — в ARCH2e.3; source и NuGet results разделены |
| ARCH2e | Проверено2026-10-29 в Windows x64/net10.0 profile | Fresh15packages, isolated feed/cache: headless8/8/24children, native24/24 с standard/Cobalt и embedded/MS DI в4profiles. Open/Transform/preview/Undo/Redo/save/reopen, startup/close failure, runtime crash/recovery, actual resources/validation/drain/reap; K/physical/VRAM/general release отдельно |

Порядок: ARCH2a → ARCH2b/c → ARCH2d → ARCH2e. Этот переход предшествует новым
ED6a/ED8a console/export и ED4c.2/3 features; существующее поведение сохраняется
регрессиями. Полный World/ECS/ARCH1c, генератор событий, новые DI scopes, MMF и
общий UI beta не становятся prerequisites переноса.

### ARCH2e: независимый NuGet consumer — декомпозиция 2026-10-28

Уточнение по сверке рабочего дерева: ARCH2d resource/headless proof позволяет
начать package checks без запуска окна/GPU. Состав acceptance не сокращается;
На дату декомпозиции GUI/native proof ARCH2d/e.3 оставался на паузе после BSOD;
bounded profile проверен29октября после process-local подготовки validation.
ProjectReference examples — исходник
composition для consumer, их успешный publish не является NuGet proof.

| Подэтап | Следующая работа | Критерий результата |
| --- | --- | --- |
| ARCH2e.1 | Проверено2026-10-29: fresh packages и отдельное решение вне checkout | Isolated feed/cache и PackageReference; без repo ProjectReference, linked source и ManualTests lookup. Cobalt/Enerit analyzers, dependency closure, metadata, host-owned fonts/OFL, managed styles/themes, embedded shaders и native files доставлены в Debug build/Release publish. Повтор после Hosting fix:15packages,624source fingerprints,22resource file checks; actual native/font loading — e.3 |
| ARCH2e.2 | Проверено2026-10-29: package headless/App/DI proof | Shared scene persistence/create conflict и Editor registration/parent-owned View/borrowed model на Cobalt/MS DI; independent runtime DLL/apphost, bootstrap/identity rejection, selected game, Build/Replace/checkpoint/Stop/restart, CPU pixels и diagnostic delivery/raw capture.8/8cases/24children с MaxLive1, stop/drain/reap и role isolation; окно/GPU не запускались |
| ARCH2e.3 | Проверено2026-10-29: bounded GUI/native acceptance |24/24:4source/package build/publish profiles × standard/Cobalt и embedded/MS DI × workflow/failure/cancel.56children с8owned crashes;48graceful validation0/0, actual font/extended native loading, GPU pixels/Undo/Redo/save/reopen, dirty close/save failure/crash preservation, View detach/recreate, UI/GPU/producer cleanup. K3/K7/K8/physical/VRAM отдельно |

Результаты2026-10-29: [consumer/команды](../../ManualTests/AetherPackageConsumer/README.md),
fresh headless verification (`TestResults/ARCH2e3-Packages-20261029-3/verification.json`, исторический raw artifact сейчас недоступен),
[runtime fix, RED/GREEN и module regressions](HISTORY.md#arch2e-independent-packages-и-cpu-runtime-startup--2026-10-29).
Consumer проверяет headless composition и CPU frame transport, без project/document
GUI workflow. Child использует Cobalt; оба DI проверены в parent Apps.

ARCH2e.3 выполнен отдельной native matrix (`TestResults/ARCH2e3-20261029-9/verification.json`, исторический raw artifact сейчас недоступен)
и audit (`TestResults/ARCH2e3-20261029-9/audit.json`, исторический raw artifact сейчас недоступен): source и package не смешаны,
1259hash checks и160loaded-package DLL checks,40PNG,24case reports,4current TRX.
Матрица использует публичный модульный composition API, не заявляет отдельный
GUI run каждого CLI branch минимальных Examples. Native ARCH2e.3 выполнен в указанном supported profile; output-drain follow-up
ARCH2e.4 scoped contract проверен перед ED6a/ED8a. Новых World/ECS/
DI scope contracts для этого не требуется. Physical/general release gates прежние.

### ARCH2e.4: устойчивость output drain — follow-up 2026-10-29

**Результат2026-10-29:** scoped contract выполнен: runtime/compiler закрывают
accessed stdio, file-enabled capture после EOF не требует свободного shared pool
worker. Controlled starvation RED→GREEN, Core374/Aether1550 Debug/Release,
fresh packages/headless8/8 и native24/24 подтверждены отдельно.
Current audit (`TestResults/ARCH2e4-FileDrain-Native-20261029-1/audit.json`, исторический raw artifact сейчас недоступен).

**Уточнение архитектуры/acceptance2026-10-29:** shared-worker availability не
должна быть условием file-drain после EOF. Core использует один dedicated worker
на file-enabled capture, sync wake-up и file IO; no-file mode без worker. Queue8,
UTF8/tail/file budgets, borrowing, IO loss/error visibility и2s/5s caller deadlines
прежние. Completion ждёт reader/file и освобождает внутренний wake-up resource.
Прямой worker с async channel-to-Task bridge был недостаточен: он тоже требовал
pool callback. Детали/цена/границы — в [Core плане](../core/PLAN.md) и
[RED/GREEN history](../core/HISTORY.md#file-drain-без-shared-threadpool--2026-10-29).

Критерий подтверждён отдельным Core-only процессом:24bytes записаны, reader EOF
завершён, единственный shared worker удерживается callback, оба completion tasks
и файл завершаются за прежние2s, borrowed reader не освобождён. Test host pool не
меняется. Ещё4000file captures и real App/IPC/package/native consumers прошли.

Исторический intermittent timeout сохранён как observation с неизвестной точной
причинной цепочкой: у него нет failure heap/точной file phase. Controlled proof
подтверждает устранённый класс liveness defects, не приписывает прошлому эпизоду
недоказанную причину. Passing повтор сам по себе не закрывает historical cause;
при повторе сохраняются atomic marker/read/file stages/counters для анализа.
Arbitrary filesystem stalls и global real-time guarantees не обещаются. Это не
отмена hardware/K3/K7/K8/physical/VRAM/general-release gates.

ARCH2 package/native prerequisite завершён в указанном Windows x64/net10 profile;
следующий feature step — ED6a/ED8a bounded console/export. Launch roles/Player/HUD
остаются отдельными будущими этапами.

### Критерии завершения ARCH2

- Aether и Editor — independently consumable assemblies/packages; executable
  consumers не становятся dependencies пакетов. Aether headless/runtime не
  требует Editor/UI; выбранные platform/backend ограничения указаны явно.
- Пользовательский App подключает модули через публичные extensions/factories,
  настраивает View/host/runtime launch без правки исходников framework.
- Standard hosted window и Editor View внутри пользовательского UI проверены
  отдельными consuming scenarios: owner thread, parent/window ownership,
  detach/close и повторное создание без удержания View общими services.
- Fresh independent NuGet consumer build/publish/run вне checkout подтверждает
  references/analyzers/native/font/resource payloads; assets не берутся из ManualTests.
- Сохраняется рабочий Open → Transform → preview → Undo/Redo → Save/reopen;
  Build/Play/Replace/Stop и log delivery/raw capture проходят затронутые regression
  scenarios. Failed/cancelled startup/close и crashed runtime не теряют документ.
- Проверены sole ownership, UI thread affinity, borrowed aliases, late-result
  fencing, actual stop/drain/reap и retry после cleanup failure. Source/package/
  native результаты фиксируются отдельно, historical passing не переносится.
- README/quickstart, package metadata, migration notes, supported OS/RID/backend
  и точные команды соответствуют новым artifacts. NuGet publication — отдельный
  шаг; ARCH2 не закрывает K3/K7/K8/VRAM, long trends или весь ED8/R1–R6.

## Цель и заданные требования

- Использовать TrueMoon как основу приложения, lifecycle, DI, диагностики и UI.
- Развивать компактный движок под одну игру; состав подсистем определяется её
  сценами и взаимодействиями. Жанр и точный масштаб пока не выбраны.
- В режиме редактирования редактор и выполнение игры находятся в разных
  процессах. Редактор сохраняет открытые документы, панели и несохранённые данные
  при остановке, обновлении или обычном crash игрового runtime.
- Game runtime выводит кадры в viewport редактора через отдельный transport.
- Обновление игровой логики не требует полной пересборки и перезапуска редактора.
  Первая надёжная реализация предполагает замену child runtime; возможность
  сохранить работающим и сам game process исследуется отдельно.
- Тот же игровой runtime должен иметь путь самостоятельного запуска игры.

Документ сохраняет исследования, принятые contracts и маршрут. Реализация и
фактические проверки отражаются отдельно в STATUS/HISTORY; сроков этот план
не задаёт. Порядок развития framework остаётся в общем плане; bounded MIT4/ENE4 results могут стать
основой игрового прототипа. Детальные engine contracts ведутся здесь; задачи
приложения Editor — в [единственном прикладном подплане](EDITOR_PLAN.md).

## TrueMoon.Aether: одна engine assembly — 2026-10-19

По запросу пользователя engine implementation перенесён из ManualTests в
`TrueMoon.Aether/TrueMoon.Aether.csproj`, assembly `TrueMoon.Aether.dll`, net10.0.
Это экспериментальный модуль; выделение сборки не означает реализацию ENG3 или
готовность NuGet/3D/Hot Reload. [README](../../TrueMoon.Aether/README.md),
[проверки переноса](HISTORY.md#truemoonaether--2026-10-19).

| Часть | Текущее размещение |
| --- | --- |
| Engine contracts и implementation | Одна TrueMoon.Aether assembly: Sessions/Scenes/Transport/Frames/Checkpoints, supervisor/protocol, bounded control adapters, native child bridge, CPU ring/receiver/FrameSession |
| Engine tests | TrueMoon.Aether.Tests, direct ProjectReference на Aether; не executable reference/linked production copies |
| Editor/Game.Runtime composition | ManualTests/EngineSessionProbe: entry roles, concrete game factory, App lifetime, Alloy viewport и native fault scenarios |
| Игровая логика | ManualTests/Game.Logic: отдельная DLL с IGameSession implementation; не часть engine library |

Contracts не содержат transport/UI/native types; отдельная Contracts assembly
больше не требуется. Aether использует TrueMoon.Contracts/Enerit/Mithril и generator,
не зависит от Alloy/Argentis/Skia/Silk или Game.Logic. Пример подключает UI явно.
Файлы перемещены, не Compile-linked. Старый Engine.Probe.Contracts project и
EngineSessionProbe.Tests project заменены Aether/Aether.Tests в TrueMoon.slnx.

Уточнение2026-10-21: общая папка/namespace Aether.Contracts устранена. Engine
contracts размещены по назначению рядом с реализацией в Sessions, Scenes,
Transport, Frames и Checkpoints; они остаются в одной Aether assembly. Это
изменяет public namespace относительно прежней alpha, consumers обновлены вместе
с модулем. Общий TrueMoon.Contracts не получает engine-specific types.
Ранние записи ENG0–ENG2 ниже описывают размещение на дату реализации.

Game.Logic остаётся отдельной: независимая замена игровой DLL при стабильном
engine/host contract является требованием ENG3. Один модуль не объединяет CLR
процессы Editor и runtime, tests и исполняемый пример. ENG3a реализуется в Aether;
application-specific composition и проверочные сценарии остаются consumers.
Assembly API экспериментальный; в текущем рабочем csproj IsPackable наследуется
true из общих props. Историческое ограничение false при выделении снято;
публичная публикация остаётся отдельным шагом; independent package consumers
проверены при App integration, без объявления production readiness.

После [аудита](HISTORY.md#проверка-app-integration--2026-10-19) по запросу пользователя
реализован UseAether extension на IAppConfigurationContext. AetherOptions валидируются
и фиксируются при registration; identity/report directory/deadlines/observer/factory
не перечитываются из mutable options. RuntimeFactory callback создаёт свежий
App-owned instance, может использовать resolver для dependencies; отдельная
регистрация IRuntimeFactory и повторный UseAether отвергаются.

AetherHost — единственный App-owned disposable владелец Supervisor/Frames;
эти borrowed свойства не регистрируются отдельными disposable aliases. Runtime
factory имеет собственную единственную provider registration. Non-disposable
lifecycle adapter реализует IStartable/IStoppable: startup готовит модуль без
автоматического child launch, Stop permanently fences new starts, drains frames
и завершает supervisor/child. Concurrent shutdown join, failed cleanup наблюдаем
и допускает явный host Dispose retry. Sync/async provider disposal и startup
rollback также освобождают host; ошибки одного cleanup не отменяют попытку другого.

Headless/viewport examples используют UseAether; manual SupervisorShutdown удалён.
Игровая сессия запускается явно, UI/native child-role bootstrap выбирает consumer.
Новая dependency Aether на concrete App/bootstrap не нужна: contracts уже находятся
в TrueMoon.Contracts. Подробные [tests/native/package evidence](HISTORY.md#app-integration-реализация--2026-10-19)
отдельны от прежнего audit. На дату App integration следующим был ENG3a;
его [контракт2026-10-20](#eng3a-принятые-контракты--2026-10-20) реализован следующим шагом.

## Переименование редактора и аудит DI — 2026-10-22

Следующее изменение2026-10-22: UI authoring Aether.Editor использует
EditorViewModel/EditorViewStyle и Fluent View<EditorViewModel> через DI.
Детальный контракт/этапы принадлежат [UIA1 в UI плане](../alloy/PLAN.md#uia1-view-dataviewmodel-и-scoped-styles--2026-10-22),
[проверки](../alloy/HISTORY.md#uia1-view-viewmodel-и-typed-styles--2026-10-22).
Это реорганизация UI state/appearance, без реализации inspector editing/runtime
World или изменения engine protocol; DI1–DI4 ownership сохраняется.
Уточнение2026-10-31: Editor models переиспользуют Argentis Bindable → ViewModel;
общий контракт и проверки — [UIA1e](../alloy/PLAN.md#uia1e-bindable-и-viewmodel--2026-10-31).

По запросу пользователя редактор относится к Aether: application и tests
переименованы в `TrueMoon.Aether.Editor` и `TrueMoon.Aether.Editor.Tests`, включая
каталоги/csproj/default assembly names/namespaces/ProjectReference/CLI. В точном
`TrueMoon.slnx` оба находятся в `/Aether/`; отдельная группа `/Editor/` устранена.
Это отдельные application/test assemblies модуля, не перенос UI в engine library.
Исторические названия ниже и в HISTORY описывают предыдущие runs; текущие ссылки
и инструкции запуска используют новые имена.

Проверка по [правилу Cobalt/IFactory](../../AGENTS.md#di-и-создание-систем-и-сервисов)
охватывает production Aether и обе process branches редактора. Результат:
**частичное соответствие; полное соответствие не подтверждено**. App использует
default Cobalt, но это ещё не означает, что весь внутренний граф получен через DI.

| Область | Подтверждённое замечание |
| --- | --- |
| [AetherHost](../../TrueMoon.Aether.Tooling/Hosting/AetherHost.cs) | Конструктор создаёт Supervisor/FrameSession/GameBuildCompiler/GameReplacement/GameEditor, property initializer создаёт GpuResourceHost. Зависимости агрегата собираются вручную вне DI registration factory или внедрённой IFactory |
| [Runtime factory](../../TrueMoon.Aether.Runtime/Sessions/SessionSupervisor.cs), [options](../../TrueMoon.Aether.Tooling/Hosting/AetherOptions.cs) | IRuntimeFactory внедрён, но не реализует общий IFactory; viewport выбран через Func. Factory-based ownership уже есть, унификация контрактов ещё не выполнена |
| [GameBuildLoader](../../TrueMoon.Aether.Runtime/GameBuildLoader.cs) | Игровой IGameSession создаётся через Activator.CreateInstance; DI/IFactory не участвует, constructor dependencies игрового entry point получить нельзя |
| [Editor composition](../../ManualTests/AetherEditorHost/EditorApplication.cs), [runtime composition](../../ManualTests/AetherEditorHost/RuntimeEntryPoint.cs) | Workspace/binding/runtime factory/commands и runtime protocol/frame producer/IPC services создаются вручную. Часть зависимостей захватывается callbacks вместо регистрации в графе App |
| [SceneResolver](../../TrueMoon.Aether.Runtime/Scenes/SceneResolver.cs) | Статический pipeline вручную создаёт EntityResolver с каталогами. Для применения правила к authoring services нужна явная factory/service boundary; документы и immutable results остаются данными |

Правильные существующие границы сохраняются: UseAether snapshots options,
registers App-local runtime factory/host/lifecycle, запрещает duplicate registration.
Прямой IServiceResolver/Resolve найден в registration callbacks и process bootstrap,
не в прикладных системах; EntityResolver.Resolve не является DI resolution.
GameEditor/GameReplacement получают зависимости через конструкторы. Disposable
children host не зарегистрированы как отдельные owned aliases; low-level GPU/pipe/
mapping resources внутри владельцев и обычные DTO/UI elements сами по себе
не считаются нарушением. GPU resource creation требует проверки роли фабрики,
а не механической регистрации каждого handle в контейнере.

### Приведение к правилу Cobalt/IFactory

Исходный аудит выше сохранён как снимок до исправлений. По следующему запросу
пользователя2026-10-22 реализованы DI1–DI4; подробности и текущие проверки —
в [HISTORY](HISTORY.md#единые-фабрики-и-di--2026-10-22).

| ID | Исходный объём и критерий, выполненный2026-10-22 |
| --- | --- |
| DI1 | Выделить создание owned service aggregate AetherHost в DI/внедрённые IFactory и передавать зависимости явно. Сохранить единственного владельца, stop/drain order, startup rollback, cleanup retry и отсутствие disposable aliases на обоих providers |
| DI2 | Подключить Editor workspace/binding/commands и runtime services через App-local registrations/factories. View/window/session остаются у своих владельцев, UI context живёт до drain; root factory получает dependencies из DI |
| DI3 | Определить IFactory-based activation для runtime leases, viewport strategies и выбранного game entry, с типизированными launch arguments. Учесть artifact pin/AssemblyLoadContext, generated registration и constructor dependencies без нового reflection fallback или удержания child instances в Editor |
| DI4 | Выделить authoring resolver service/factory без DI для каждого immutable document/component/value; проверить source/package graphs, constructor injection, borrowed/owned disposal, startup failure и native Editor/child cleanup |

Результат2026-10-22: DI1 — AetherHostFactory и injected child factories с reverse
rollback; DI2 — App registrations Editor и UseAetherRuntime/AetherRuntimeHost;
DI3 — общий IFactory<T,TArguments>, typed runtime/viewport/pipe/loader factories и
IGameSessionEntry static Create с runtime DI; DI4 — SceneResolutionService с
document-specific resolver factory, а также factory bridges Enerit/Mithril/Alloy.
Borrowed service/lifecycle facades предотвращают duplicate provider disposal.

Shared factory/lifecycle contracts находятся в provider-neutral Contracts.
Фабрики переопределяются предварительной registration; factory products принадлежат
вызывающему aggregate, container ownership возникает только при явной регистрации.
Данные, UI elements и native handles создаются владельцами. Независимые low-level
adapters сохраняются; массовая миграция остальных consumers не назначена.

Миграция игровых проектов: реализовать IGameSessionEntry static Create, добавить
non-copying TrueMoonContractsPath reference наряду с AetherContractPath. HostId и
ContractHash учитывают обе общие assembly; старые artifacts пересобираются вместе
с host/runtime. Game instances принадлежат loader, зависимости App заимствуются.
Constructor reflection fallback отсутствует, collectible types не кешируются.
Wire versions и функциональный ENG5c/ENG7 backlog сохраняются.
[Текущие проверки переименования и исходные locations](HISTORY.md#переименование-редактора-и-аудит-di--2026-10-22).

## ENG0: принятый scope первого прототипа — 2026-10-15

По решению пользователя после UI package/Hosting quality начинается ENG0.
Зафиксирован ограниченный прототип «Editor запускает игру, показывает кадр и
переживает замену/сбой child». На дату ENG0 это было проектирование без engine code
и собственных build/test/process/GPU результатов. Численные limits ниже — требования
предстоящих проверок, а не измеренная производительность.

### Сцена, платформа и границы

- Рабочая сцена для ENG5: одна комната, пол, несколько примитивов, одна камера
  и переключатель, меняющий цвет/свет одного объекта. WASD/мышь — перемещение
  камеры, E — взаимодействие, Escape — возврат ввода редактору. Это техническая
  demo-сцена; окончательный жанр игры не выбран.
- Первые ENG1–ENG3 используют детерминированный CPU pattern с номером кадра,
  identity и цветом из Game.Logic. 3D renderer, импорт моделей, physics/audio,
  generic ECS, Hot Reload и GPU sharing в эти этапы не входят.
- Baseline: Windows x64, net10.0, текущий .NET10 SDK по global.json, Cobalt default.
  Microsoft DI adapter сохраняется; отдельная engine provider matrix не требуется
  до появления нужной интеграции. Unit/protocol checks — xUnit.
- Editor UI: Alloy/Argentis, OpenGL/Skia с explicit fonts; одно основное окно,
  viewport и минимальные Play/Stop/Pause/Step/Rebuild команды/диагностика.
  Не требуется полный beta editor или новые меню/докинг/инспектор.
- Стартовый viewport1280×720, target30CPU frames/s; диапазон16..1920 ×16..1080
  физических pixels, при zero-size производство приостанавливается.
  UI Scale применяется только при переводе input coordinates.
- Проверочная GPU-конфигурация — текущая Windows x64/NVIDIA; это reference,
  а не minimum hardware promise. Целевой 3D API — Vulkan в ENG4/ENG5; выбор
  shared GPU transport и совместимого Editor backend проверяется отдельно.
  Первые CPU frames не требуют Vulkan presentation.

Допуск прототипа принят с открытыми K3 physical DPI, K7 NVIDIA, K8 real loss,
VRAM и final UI alpha. Эти проверки не являются условием ENG1–ENG3 и не считаются
пройденными. OpenGL выбран для первого Editor; это не исправление/обход K7.
Driver/Windows settings и остановка workaround search сохраняются.
Обычный child crash проверяется; изоляция общих GPU/driver faults не обещается.

### Состав первого host и ownership

Имена ниже выбраны в ENG0; probe projects созданы в ENG1, точные границы уточнены
в его разделе ниже:

| Часть | Назначение и зависимость |
| --- | --- |
| EngineSessionProbe | Один executable с ролями Editor и Game.Runtime в разных процессах; повторные сессии при живом Editor App |
| Engine.Probe.Contracts | Immutable domain snapshots/identity, control version и Game.Logic contract; wire DTO semantics уточнены в ENG1, frame codec/metadata реализованы в ENG2; без Alloy/Mithril/Skia типов |
| Game.Logic | Отдельная versioned DLL: меняет pattern/поведение и минимальный checkpoint через стабильный contract |

Первое размещение — ManualTests/EngineSessionProbe и соседние probe projects.
Публичные production namespaces/packages вводятся по результату прототипа.
Editor и runtime не делят CLR objects/devices. Раздельные Editor/Runtime executable
и самостоятельная поставка игры остаются последующими этапами ENG5/ENG7.

Минимальная Game.Logic boundary живёт только внутри child: entry создаёт одну
game session из SceneSnapshot; session принимает fixed Tick/input, выдаёт данные
pattern/interaction, поддерживает CaptureState/RestoreState и Dispose.
В contracts только primitives/DTO; timer, RPC, process lifetime и graphics resources
принадлежат host. Candidate DLL загружается один раз в новый child из build-ID
каталога. Отдельный collectible ALC/unload не требуется: release assembly связан
с reap её процесса. Scene/snapshot версии проверяет host до вызова logic.

Editor владеет supervisor, authoring model, документом сцены/его Dirty flag,
выделением, логом, compiler job, RPC client, frame receiver и presentation.
Child владеет live world/tick и frame producer. Изменения Play не записываются
в authoring document автоматически. Stop/Replace/crash сохраняют Editor state.

Supervisor — engine composition поверх **нового owned ChildProcessUnitHandle
на каждое поколение**. Объект не перезапускается после Stop. RestartPolicy=Never,
IsControlAppLifetime=false; смерть child не отменяет Editor lifetime.
Специализированный handle в probe передаёт session/bootstrap параметры через
свой ProcessStartInfo; process-wide environment редактора не меняется.
Используется тот же entry executable с child-role bootstrap и parent-exit handler.
Mithril остаётся владельцем launch/stop/kill/reap и process diagnostics.

Это выбранный ENG1 маршрут по существующим protected extension points; его
повторяемость ещё должна быть доказана. Запрещены reflection-доступ к handles,
borrowed attach, обход ownership через Process.GetProcessById и assumption,
что IUnitsController можно запускать после Stop. Если потребуются общие изменения
Mithril, выделить задачу в его плане; готовность external restart не заявлять.

### Identity и состояние сессии

Identity v1: SessionId(Guid), SessionGeneration(UInt64), HostContractId(строка
SHA256 стабильных host/contracts binaries), GameBuildId(строка SHA256 manifest).
Текущие версии: ControlVersion=4, FrameVersion=2, SnapshotVersion=3.
Editor и Runtime используют matching binaries; автоматического wire fallback нет.
SnapshotVersion — версия TMCK, не authoring aggregate и не схема сохранения игры.
TMCK3 переносит tick/camera/interaction, stable-ID object switches и необязательные
данные игры (до 24 КиБ strict UTF-8). Игра версионирует и проверяет свои данные.
TMCK1/2 и будущие версии отклоняются без implicit migration.
SessionId принадлежит открытой Editor session; generation увеличивается при каждом
запуске/rollback child и не используется повторно. PID — только ownership/diagnostics.
SurfaceGeneration(UInt64) отдельно увеличивается при новой frame allocation/resize.

Supervisor сериализует Start/Stop/Replace; UI не ждёт процесс/RPC/lock синхронно.
Состояния: Stopped → Starting → Ready(Paused) → Playing/Paused → Stopping → Stopped.
Failure переводит в Faulted с фазой/исходной причиной. CleanupFailed блокирует
следующий Start до явного успешного cleanup; failed reap не объявляется Stopped.
Building — отдельное состояние compiler job, текущая игровая сессия продолжает жить.

OS Started, Hello accepted, Scene loaded, Surface ready и FirstFrame presented —
раздельные отметки. Session Ready требует Hello и применённой сцены/режима;
ENG1 проверяет его без viewport. Viewport Ready в ENG2 дополнительно требует
surface acknowledgement и первого completed/presented frame текущего identity.
Поздние responses/frames старого
generation отбрасываются; после crash прежний кадр может остаться с явной отметкой
«runtime недоступен», но input и счётчики активной сессии к нему не относятся.

### Control v1: Enerit same-build pipes

Enerit передаёт только typed commands/DTO. Одинаковые host/contracts binaries
обязательны; Hello не превращает same-build wire protocol в schema negotiation.
Game.Logic меняется независимо, общий RPC contract при её rebuild не меняется.

| Операция | Результат/граница |
| --- | --- |
| Hello | Проверка expected SessionId/generation/HostContractId/GameBuildId/versions и launch nonce; mismatch завершает startup до normal operation |
| LoadScene | SceneId, DocumentRevision, до64entities со stable IDs/transforms/interaction flag; reply подтверждает применённую revision |
| SetMode / Step | Paused/Playing, fixed tick60Hz; Step разрешён только Paused и выполняет ровно1tick |
| InputBatch | Sequence, viewport/surface identity, нормализованные coordinates и pressed/released events; reply содержит applied sequence/tick |
| ConfigureSurface | Новый SurfaceGeneration, mapping descriptor/размеры/format; acknowledgement до публикации нового surface |
| CaptureCheckpoint / RestoreCheckpoint | SnapshotVersion/HostContractId/SceneId/revision/tick, camera/interaction/object switches и необязательные данные игры; restore подтверждает точный повторный capture |
| GetStatus / Stop | Текущая phase/last applied sequence/tick/frame; stop acknowledgement не заменяет process exit/reap |

CommandSequence монотонен в generation; commands выполняются последовательно,
одна обычная операция in-flight. Reply подтверждает применение на tick boundary,
а не только получение bytes. Deadline/cancellation отменяет локальное ожидание,
не обещает remote handler cancellation. Interrupted command не повторяется
автоматически в новой сессии. Stop/cancel fence прекращает выдачу новой работы.

Serialized control payload ограничен64KiB включая scene/checkpoint/envelope,
ниже текущего Enerit1MiB. Assets передаются IDs/hash, не blobs внутри RPC.
Input queue ≤256events/≤64KiB: pointer-move/resize coalesce; key-up не теряется
молча — при overflow batch сбрасывается, отправляется ResetInput и фиксируется
diagnostic. При focus loss, Pause, Stop/Replace input capture освобождается.
Viewport принимает input только при focus и принадлежности активному surface.

Bootstrap descriptor передаётся только своему child: уникальные local endpoint/
mapping names, identity, ожидаемые versions и случайный nonce. Child проверяет
descriptor до открытия frame resources. Это локальная same-user модель доверия,
а не boundary против произвольного вредоносного процесса пользователя.

### Frame v1: CPU/shared RAM

Один producer/consumer,3slots фиксированной capacity. Editor создаёт mapping и
owns allocation; child открывает её после Hello и ConfigureSurface.
Header: magic/version/header length, session/generation/surface identity,
capacity, slot count и layout. Slot descriptor: slot index/state, UInt64 FrameId,
tick, width/height/stride/payload length, GameBuildId, pattern checksum и pixels.
Integers little-endian, explicit codec/checked offsets; CLR struct layout и
raw pointers не являются wire format. Точные offsets закрепляются codec tests ENG2.

Pixels: BGRA8, premultiplied alpha, sRGB, top-left, stride=width×4,
payload=stride×height; первый pattern opaque (A=255). Width/height/length/identity
валидируются до копирования. FrameId монотонен внутри session generation.
Runtime сообщает completed frame только после окончания записи bytes.

Slot states: Free → Writing → Ready → Reading → Free.
Metadata transitions защищены общим named mutex; pixels записываются/копируются
только после claim слота, вне metadata lock. Producer не трогает Reading;
consumer выбирает newest Ready, освобождает более старые Ready под lock.
При отсутствии Free producer пропускает frame: queue и память не растут.
Frame-ready event служит hint; scan header выполняется и после timeout, сигнал
не является доказательством наличия complete frame. Abandoned/corrupt metadata
делает весь transport terminal; продолжать чтение частично изменённого header нельзя.

Receiver работает вне UI thread, копирует Reading в свой bounded CPU buffer,
возвращает slot и публикует не более1pending latest image для UI. UI/graphics
доступ остаётся на owner thread; GPU никогда не читает чужой mapped slot.
Viewport/upload adapter реализован в ENG2 через owned CopyBgraPixels;
динамический CPU upload имеет свой bounded proof. Pattern corners/counter/CRC
проверяют actual pixels и отсутствие torn frames.

Resize создаёт новый SurfaceGeneration/mapping; одновременно допускается только
одна замена surface. Старый mapping живёт до завершения локальной copy/reader
и detach producer; UI image/texture освобождается после своего graphics use.
При crash/EOF invalid generation не публикуется, waits отменяются и ресурсы
закрываются после завершения readers. Переиспользовать mapping старого child нельзя.

### Limits, recovery и replacement

| Ограничение ENG1–ENG3 | Требование к реализации/проверке |
| --- | --- |
| Одновременные процессы |1game child +1compiler job; старый child полностью reap до candidate start; rollback не параллелен |
| Memory | Mapping ≤25MiB,3slots; при resize ≤2mappings/50MiB; ≤2private full-frame copies, UI textures/resources учитывать отдельно |
| Tick/frame | Fixed simulation60Hz, pattern target30fps; записать p50/p95 copy/upload/frame latency и dropped frames; performance pass до baseline не заявлять |
| Startup | Общий deadline15s: OS start/Hello/scene, а с ENG2 также surface/first frame; фаза failure обязательна |
| Command/checkpoint | Обычная операция2s; heartbeat раз в1s, отсутствие ответа5s → Faulted; paused runtime heartbeat сохраняет |
| Metadata lock | UI thread не обращается к mutex; receiver/producer short waits, недоступность100ms → transport fault |
| Stop | Graceful3s, затем owned kill/reap≤5s; ошибка cleanup остаётся наблюдаемой |
| Build/Replace | Build deadline120s; replace отдельно≤45s включая checkpoint/stop/start/restore и максимум1rollback attempt |
| Окружение | Debug apphost и published Release, framework-dependent Windows x64; минимум20Start/Stop и20Replace cycles в одном Editor process |

Rebuild собирает candidate Game.Logic в новый build-ID каталог с manifest/hashes;
активные DLL не перезаписываются. Compile failure оставляет текущую сессию,
последний рабочий build и Editor state неизменными. Последовательность replacement:
pause на tick boundary → bounded checkpoint → stop/reap → candidate start →
restore поддержанного snapshot → first frame → возврат прежнего Playing/Paused.

Checkpoint failure оставляет старую paused session с ошибкой и возможностью Resume;
автоматического разрушительного reset нет. Snapshot mismatch не мигрируется
произвольно: default replacement отменяется, Reset-from-document — явный выбор.
Если candidate не стартовал/не восстановился, supervisor один раз пытается запустить
last-known-good build с сохранённым checkpoint под новым generation. Неудачный
rollback оставляет Editor usable/Faulted; loops/скрытого autorestart нет.

После crash восстановление возможно только из последнего успешно сохранённого
checkpoint; automatic restore не обещает состояние умершего процесса.
Хранятся last-known-good и candidate build directories; удалять загруженную версию
или каталог с незавершённым cleanup нельзя. Closing Editor отменяет owned compiler,
останавливает child и drains workers/readers; только после этого закрывается UI.
Forced parent-exit проверяется отдельно от graceful Editor close.

### Первый исполнимый шаг: ENG1

Исходный scope: создать probe host/contracts/minimal Game.Logic stub и engine-owned supervisor.
ENG1 пока headless: доказать identity/Hello/status,20повторных Start/Stop в одном
живом Editor App, два sequential child generations, stale reply rejection,
startup timeout/cancel, child crash/disconnect и own cleanup/parent exit.
State fixture (document revision/Dirty/selection/панели) должна пережить эти сценарии.
Все waits bounded, logs содержат identity/phase/PID/reap и исходную error.

ENG2 добавляет одно Alloy/OpenGL окно, CPU ring и visible pattern; ENG3 — compiler,
versioned DLL replacement/checkpoint/rollback. Это следующие code этапы,
а не результаты ENG0. На каждом этапе отдельно проверяются success/fault/cleanup;
unit checks и Debug/published Release process reports не подменяют друг друга.

## ENG1: headless supervisor — 2026-10-17

Реализованы ManualTests/EngineSessionProbe, Engine.Probe.Contracts, Game.Logic
и EngineSessionProbe.Tests; зарегистрированы в TrueMoon.slnx, folder Engine.
Это probe-only API, не production engine packages. [Подключение/запуск](../../ManualTests/EngineSessionProbe/README.md),
[датированные команды/failures/evidence](HISTORY.md#eng1-headless-supervisor--2026-10-17).

Supervisor сериализует Start/Stop и control commands; fresh owned Mithril handle
и Enerit client принадлежат каждому launch. Editor Cobalt App живёт между сессиями.
OS start/Hello/scene acknowledgement/Paused разделены; identity/nonce/versions,
sequence/operation/PID и applied revision/mode/tick проверяются до публикации state.
Stop отменяет локальный wait и ставит fence на queued/late work, повтор команд
не выполняется. Crash/disconnect/timeout дают Faulted с фазой и причиной; owned
cleanup обязателен. CleanupFailed блокирует launch до успешного явного retry cleanup.

На завершении ENG1 Game.Logic — минимальный fixed-tick stub без frames/checkpoint/restore.
Поддержаны Hello, LoadScene, SetMode, Step, GetStatus, Stop; surface и frame transport
добавлены ENG2. InputBatch остаётся отдельной будущей engine input задачей;
compiler/versioned replacement и checkpoint/restore относятся к ENG3.
Число60Hz в stub — target timer, не измеренная performance guarantee.
Контракт полного Game.Logic checkpoint/restore из ENG0 остаётся требованием ENG3.

Явные уточнения реализации относительно концептуальных DTO ENG0:

- Enerit generator поддерживает mutable DTO classes и Int64 scalar. Wire generation,
  sequence/tick несут точные UInt64 bits в Int64; unsigned domain counters и checked
  increments сохранены, bit conversion применяется только на wire boundary.
  Domain identity/SceneSnapshot immutable; scene проверяется и копируется до game mutation.
- Generated request/response payload ограничивается actual serialized length≤64KiB
  probe adapter, без изменения общего Enerit1MiB limit или schema negotiation.
- HostContractId — SHA256 manifest host/contracts/Enerit/Mithril binaries,
  GameBuildId — SHA256 manifest Game.Logic.dll. Bootstrap сверяется child с собственными
  binaries до RPC. Same-build/local same-user trust scope сохраняется.
- До ENG2 readiness проверяется без surface/first-frame. Native proof остаётся
  headless; отсутствие UI/driver faults не объявляется их изоляцией.

Acceptance выполнен на Windows x64/net10.0/SDK10.0.402:31engine cases Debug и
Release,32native cases Debug apphost/published Release, включая по20Start/Stop,
stale reply/startup/command cancel/timeout/crash/disconnect/heartbeat/forced kill/
parent exit и authoring fixture. Полный Debug solution test entry point прошёл
1305tests; nonincremental build0errors/1207warnings. Source/binary fingerprints
зафиксированы; новый independent engine package consumer не создавался.
На завершении ENG1 следующим шагом назначен ENG2; его реализация описана ниже.
Остальные criteria и UI hardware blockers сохраняются.

## Границы и владельцы

Новая часть: игровой цикл, world/scene, камеры, 3D renderer, assets, интеграция
физики/звука, редактор и процессная связь viewport. Engine implementation и contracts
теперь объединены в TrueMoon.Aether. Editor/Game.Runtime остаются ролями отдельного
примерного executable, Game.Logic — отдельной игровой DLL. Production Editor/
standalone delivery и versioning уточняются в своих этапах; текущая
экспериментальная сборка не закрывает их.

| Направление | Ответственность |
| --- | --- |
| Engine/editor integration | Общий сценарий, game sessions, build replacement, frame transport, состояние и editor viewport |
| [Core](../core/PLAN.md) / [Cobalt](../cobalt/PLAN.md) | Bootstrap/configuration/diagnostics, DI и lifetime подсистем; новые общие изменения принадлежат этим модулям |
| [Mithril](../mithril/PLAN.md) | Owned process startup/stop/reap/restart; изменение unit lifecycle остаётся модульной задачей |
| [Enerit](../enerit/PLAN.md) | Команды/события и wire contracts; передача кадров имеет отдельный контракт |
| [Alloy/Argentis](../alloy/PLAN.md) | UI редактора/HUD, input/focus/layout и интеграция viewport; существующие K1–K9/PA1–PA10 сохраняются |
| Game | Конкретные правила игры, игровые компоненты, контент и поддерживаемые snapshot migrations |

Bootstrap/DI/IPC/units сохраняют независимость от UI и 3D renderer. Подсистемы
создаются через DI при startup; frame/tick loop работает с прямыми ссылками.
Сначала простой world/entities/components по потребностям игры. Generic ECS,
render graph и распределённая симуляция не назначаются обязательными этапами.
Физика и audio могут использовать готовые библиотеки; выбор следует из игры.

## Предлагаемая архитектура

```mermaid
flowchart LR
    subgraph EP["Процесс Editor"]
        E["Alloy UI, документы и инструменты"]
        A["Aether: supervisor и IPC client"]
        E <--> A
    end
    subgraph RP["Процесс Runtime"]
        R["Runtime host: world, simulation, renderer"]
        L["Game.Logic: версия игровой сборки"]
        H["План ENG5c.4: Alloy HUD, View/Data/styles"]
        F["Runtime composition: game + HUD frame"]
        R -->|"Загрузка и выполнение"| L
        R -->|"Bounded HUD state"| H
        H -->|"Typed commands"| R
        R -->|"Game scene"| F
        H -->|"UI texture"| F
    end
    A -->|"Mithril: запуск, остановка, reap"| R
    A <-->|"Enerit IPC: команды, input, состояние"| R
    F -->|"Frame transport: RAM или GPU"| E
```

Editor владеет своим окном, UI, authoring documents и приёмником кадров.
Game.Runtime владеет live game world, game loop, renderer и producer ресурсов
кадров. Общая библиотека движка может загружаться в обоих процессах, но их
objects/devices/lifetimes независимы. Editor передаёт DTO, asset/entity IDs и
версии, а не ссылки на CLR objects или raw native pointers другого процесса.
HUD и composite path на схеме — запланированный optional UI consumer ENG5c.4;
headless/no-HUD профиль и отсутствие UI dependencies в Aether core сохраняются.

Редактируемый scene document является источником authoring данных. Runtime
получает snapshot/deltas и владеет состоянием симуляции. Сохранение результатов
Play обратно в документ должно стать явной операцией. Scene editing и Play
различаются simulation policy: pause, resume и single-step; камера preview,
viewport resize и input доступны в обоих режимах по согласованным правилам.

В runtime Editor-mode рендеринг offscreen; окно presentation принадлежит Editor.
В standalone-mode runtime создаёт своё окно/presentation. Симуляция использует
фиксированный шаг, renderer получает подготовленное состояние сцены. Потоки,
частоты и необходимость нескольких frames in flight выбираются после baseline.

## ARCH1: Entity, Components и API — 2026-10-22

Принято по обсуждению с пользователем2026-10-22. Runtime, игровой API, API
редактирования/управления, Editor, Game.Logic, content pipeline и Player являются
логическими частями архитектуры. Engine implementation/contracts сохраняются
в одной TrueMoon.Aether assembly; Editor UI и игровые consumers подключают её
через App. Новые проекты или зависимости этой записью не создаются.

### Процессы, запуск и IPC

Уточнено пользователем2026-10-22: Editor-mode использует отдельный процесс
редактора с UI и отдельный owned процесс Runtime. Aether — библиотека в этих
процессах; Mithril выполняет launch/stop/reap, дополнительный процесс-посредник
для запуска не требуется. Editor App подключает модуль через UseAether;
App startup подготавливает сервисы, игровая сессия запускается явной командой.

Aether supervisor в Editor координирует создание свежего child, Hello/readiness,
scene/surface, Stop и Replace. Runtime host загружает Game.Logic, владеет live
World, simulation и producer/render resources. Editor сохраняет UI/documents
при обычном child crash/Stop/Replace. App shutdown drains операции и освобождает
owned child/resources; parent exit обнаруживается Runtime. Arbitrary GPU/driver
fault isolation не обещается существующим own-process proof.

| Логический поток | Содержание и требования |
| --- | --- |
| Управление через Enerit IPC | LoadScene, Play/Pause/Step, queries, edit/snapshot, Stop/Replace coordination; typed DTO, versions, operation result, session/generation и revision checks |
| Input через IPC | Editor focus/capture и viewport mapping, bounded/coalesced packets, release/reset; Runtime потребляет staged input на fixed tick, получение пакета не продвигает мир |
| Наблюдение через IPC | Readonly state, диагностика, результаты и progress jobs; ограниченные объёмы и наблюдаемые disconnect/stale results |
| Отдельный frame transport | Pixels в shared RAM или shared GPU resources; IPC несёт descriptors/notifications, pixels не передаются в control payload |

Это разделение потоков данных, а не требование отдельного pipe/thread для каждого.
Admission/queues должны исключать starvation Pause/Stop input-трафиком; при
disconnect/focus loss или смене generation transient input не остаётся зажатым.
Command handler в Runtime проверяет и применяет изменения на tick boundary.
Snapshot захватывается самим Runtime после подтверждённой паузы; Editor не читает
изменяемую память другого процесса. Неизвестный результат edit после disconnect
требует recovery по identity/operation, без слепого повторного apply/resume.

Editor API выполняет authoring операции локально в своём сервисе; runtime target
передаётся через supervisor/IPC. CLI и MCP adapter используют те же операции,
включая headless authoring profile; собственный обход lifecycle/валидации им не
нужен. В standalone Player использует тот же Runtime с собственным presentation.
Текущий probe уже выполняет Editor/Runtime роли одного executable в разных
процессах. Решение2026-10-29: один пользовательский executable может выбирать
Editor или Player при запуске; отдельные executables остаются вариантом поставки.
Контракт двух процессов в Editor сохраняется. Подробности —
[ENG7b](#eng7b-режимы-запуска-editor-и-player--2026-10-29).

### ENG7b: режимы запуска Editor и Player — 2026-10-29

Согласовано с пользователем: режим выбирается при запуске до App.Build и
построения DI-графа. Первый профиль имеет две пользовательские роли; переключение
живого Player в Editor и обратно сейчас не требуется. Play/Pause/Stop внутри
Editor управляют игровой сессией и сохраняют роль родительского приложения.
**ENG7b.1–2 завершены 2026-11-12 в минимальном Windows x64 scope.**
[API/defaults/ownership](PLAYER.md), [проверки и точные границы](HISTORY.md#eng7b12-2026-11-12), [manifest/SHA](ENG7B12_BASELINE.json).
Same-exe child остаётся отдельной внутренней ролью. ENG7b.3 завершён2026-11-16: [launch acceptance](LAUNCH_ACCEPTANCE.md), [manifest/SHA](ENG7B3_BASELINE.json).

| Роль | Запуск и владение |
| --- | --- |
| Editor | Создаёт Editor App, окно, проект/документы и инструменты. Play запускает owned Runtime child через существующий supervisor/Mithril; Stop завершает игру, Editor продолжает работу |
| Player | Создаёт собственный Runtime App, игровое окно/presentation, input и выбранный game artifact. Родительский Editor, его bootstrap и IPC для запуска не требуются; Editor services/View не создаются |
| Runtime child редактора | Внутренняя роль с проверенным RuntimeBootstrap, parent/session/generation identity и offscreen output. Получает ввод/управление по Enerit, отдаёт итоговый кадр через существующий frame transport |

CLI зафиксирован: --editor (default combined), --player (default Player-only),
--artifact/--scene и явный --scene-format; Editor --runtime-host. [Полный контракт](PLAYER.md). Внутренний --runtime не превращается в публичный
standalone запуск путём ослабления bootstrap checks. Launch role не смешивается
с состояниями Playing/Paused или текущими RuntimeRole Game/EditPreview.

Один и тот же exe может запускать Editor и дочерний Runtime через явный
CurrentProcess("--runtime"). Существующий explicit separate-runtime descriptor
также сохраняется. Main выбирает одну composition до App startup; runtime и Editor
остаются подключаемыми пакетами. В комбинированном deployment могут присутствовать
Editor dependencies; Player branch не должна создавать Editor graph. Чистый
headless/runtime consumer по-прежнему подключает Aether без Editor/UI, отдельный
Player-only host допустим для самостоятельной игровой поставки.

Player использует те же game entry/factory, scene/build/checkpoint и lifecycle
contracts. Для запуска опубликованной игры выбирается доставленный artifact и
scene/content; автоматические Build/SDK/source-checkout lookup не требуются.
Данные старта snapshot/revision/selected artifact фиксируются до создания сессии.
Play не записывает live game state в authoring document автоматически; parent
сохраняет документ/history при Stop и обычном child crash. Приёмка прикладного
Build/Play/Stop из документа принадлежит [ED6b](EDITOR_PLAN.md#ed6b-buildplaystop-из-редактора--2026-10-29).
Runtime-edit/full snapshot ARCH1c и горячая смена launch role остаются дальнейшим
развитием, не prerequisites этого профиля.

| Подэтап | Результат и проверка |
| --- | --- |
| ENG7b.1 **завершён 2026-11-12** | Контракт role selection/Main, mutually exclusive arguments и pre-App validation; выбрать default/inputs для combined host. Подтвердить DI generation/registration и один App/owner graph на роль на Cobalt/MS DI, отсутствие Editor graph в Player и обязательный bootstrap у child |
| ENG7b.2 **завершён 2026-11-12** | Standalone Player composition: local runtime/session/window/input и опциональный HUD. Закрытие окна, cancellation/startup failure/Stop освобождают owned UI/session/render resources; Editor package не требуется Player-only consumer |
| ENG7b.3 **завершён 2026-11-16** | [Матрица/границы](LAUNCH_ACCEPTANCE.md), [manifest/SHA](ENG7B3_BASELINE.json): combined/separate hosts source Debug/published Release/fresh NuGet, startup selection, selected game/content, child identity rejection, повторные Play/Stop/crash/reap, game isolation и сохранность документа/history; дополнительно SDK-free Player |

<a id="eng7b3-launch-acceptance"></a>
#### ENG7b.3 — расширенная launch/delivery matrix, 2026-11-16

**Завершён по запросу пользователя** в Windows x64/.NET11/runtime-async scope,
версия `1.2611.16.1-alpha`. [Контракт/матрица](LAUNCH_ACCEPTANCE.md),
[команды/проверки/ограничения](HISTORY.md#eng7b3-2026-11-16), [manifest/SHA](ENG7B3_BASELINE.json).

- [x] Combined/default Editor/Player и отдельный Runtime: source Debug, published
  Release, independent package-only consumers, оба DI;20CLI cases/profile с причиной
  отказа,12native окон реальных entry points и34instrumented profiles.
- [x] Выбранные game artifact/content, presentation fence и последовательность
  Play/Pause/Step/Stop/crash/recovery:54cycles; Editor не загружает игру и не
  компилирует prebuilt artifact; view/selection/document bytes/Undo/Redo сохраняются.
- [x] Child самостоятельно отклоняет forged fingerprint/claimed entry до App:
  36direct-child отрицательных запусков; cleanup/reap проверены.
- [x] 19archives одной **сохранённой** версии,7closed-feed graphs/0ProjectReference,
  exact shared/native/font payloads и4SDK-free Player runs.
- [x] Исправлен GPU generation mismatch второго Play после Stop; новый unit case
  и actual native сценарий проверяют переход1→resize2→новый runtime1 со stale fences.
- [x] Полные16suites по9111passed каждый D/R,0failed/0skipped; solution D/R0errors.

Этап не включает Kton/Kul activation, subsystem native-state migration, physical
input/DPI/device loss/other OS/performance или общий release. Старые ARCH3.9 proofs
не переписаны. PHYS6 завершён16.11.2026; далее выбрать import g.1→g.2/ED/PHYS8 functional scope; Requests/
Claims/Decisions этим завершением автоматически не закрываются.

Уточнение очереди 2026-11-12: минимальные ENG7b.1–2 выполняются после ARCH1f.4
и до ARCH3.1 как поведенческий Player baseline: selected artifact/content, окно/input,
role validation и cleanup без создания Editor graph. HUD optional; расширенная
ENG7b.3 matrix была отдельным этапом и завершена2026-11-16 в указанном выше scope. Физическое исключение compiler/Tooling
из нынешней Aether DLL подтверждается после ARCH3.3, не выдаётся за готовое здесь.
Полный World/ECS и новый DI scope API сами по себе для выбора роли не требуются.

<a id="eng7b4-tales-consumer"></a>
#### ENG7b.4 — пакетный оконный сценарий TrueMoon.Tales

Сценарий использует существующие ARCH1f.4 и ENG7b.1–3. Приложение вызывает
`UseAetherPlayer` через App/Cobalt, получает готовый артефакт игровой DLL и
загружает выбранную сцену в World. Вход из Player проходит через публичный
`IInputGameSession`. Владелец окна и графики — композиция Player.

- [x] Поставить closure Player и Runtime из одной версии, повторить native
  матрицу на source Debug, published Release и свежем NuGet feed.
- [x] Собрать TrueMoon.Tales из пакетов, показать техническую сцену и два
  действия `E` в окне, сверить контрольный объект и штатное закрытие.
  [Приёмка 21.11.2026](HISTORY.md#eng7b4-tales-consumer-2026-11-21).
- [x] В игре на `1.2611.22.1-alpha` отказ при загрузке сцены без игровых
  сущностей и последующий успешный запуск корректной заставы. Профиль
  HUD прошёл resize и Stop с нулевыми открытыми handles и живыми слотами.
- [ ] Для standalone Player определить смену сцены или сборки и исходы
  отката при отказе кандидата. Device loss остаётся отдельным профилем.

<a id="eng7b-tales-debug-editor"></a>
#### ENG7b — Debug Editor, привязанный к TrueMoon.Tales

В явном профиле разработки игровой EXE передаёт абсолютный путь проекта
из метаданных сборки. Aether проводит роль через прежний парсер и открывает
указанный проект и начальную сцену. Play использует штатные Build и
RuntimeChild того же EXE. Хост ограничивает Build и Play своим проектом.
Пакеты Editor и подготовка исходной сцены входят только в Debug граф игры.

### Модель мира и наследование

- World содержит Entity с устойчивыми IDs, Components и отдельной parent/child
  иерархией сцены. Начальная модель следует потребностям игры; generic ECS не
  является обязательным требованием.
- Наследование данных задаётся шаблоном, его вариантом и экземпляром сцены.
  Вариант имеет одну основу; цепочки разрешены, циклы запрещены. Scene parent
  определяет иерархию/локальную transform, base definition — наследование данных.
  Это независимые связи; наследование C# классов не заменяет эту модель.
- Вариант/экземпляр хранит ссылку на основу, overrides свойств, добавленные
  компоненты и явные исключения удалённых унаследованных компонентов. Компоненты
  имеют устойчивые IDs; адресация не зависит от позиции в списке.
- Изменения основы распространяются на значения без override. Локальное значение
  сохраняется; reset override восстанавливает наследование. Explicit null/default
  отличается от отсутствующего override. Удаление унаследованного компонента
  и сброс локального исключения — разные операции.
- Inspector показывает effective value и источник значения. Удалённая/недоступная
  основа, несовместимая schema или нарушение зависимостей компонентов дают
  диагностируемую ошибку, без молчаливого удаления локальных данных.
- Authoring document и live World раздельны. Runtime получает разрешённый snapshot
  с версиями definitions/assets; изменение шаблона не переписывает работающий
  World в обход операции редактирования.

<a id="arch1e-ecs"></a>
<a id="arch1e-runtime-ecs-и-мост-компонентов--проработка-2026-11-05"></a>
### ARCH1e. Runtime ECS и мост компонентов — план 2026-11-06

Обсуждение2026-11-05 включено в план по запросу2026-11-06 и уточняет будущий
runtime World из ARCH1a. Authoring модель Scenes/IDs/schema/inheritance сохраняется.
Принято направление: components как данные, systems через App/DI/IFactory, отдельные
persistent IDs/runtime handles, phase structural commands и owned render snapshots.
[ECS_DESIGN](ECS_DESIGN.md) хранит проект и открытые вопросы; таблица ниже —
единственное место ведения детальных этапов. Storage/singleton/value policy первого
профиля выбраны в [World v1](ECS_DESIGN.md#world-v1); full load/batch/resource
contracts ещё уточняются. Запись в плане не закрывает implementation gates.

| Этап | Предлагаемый результат | Проверяемый критерий до закрытия |
| --- | --- | --- |
| ARCH1e.0 | Storage/execution/load/primitive profiles выбраны; functional workload10000entities, caller ownership, count limits и batch/fault/stop определены. Render resource budgets/leases выбраны в [ARCH1f.0](RENDERING_CONTRACTS.md); latency SLA не заявлен | Ясно разделены authoring/runtime state/cache/assets, GUID/handles, refs и batch error outcomes; renderer service не становится компонентом с native handles; никаких скрытых новых wire limits |
| ARCH1e.1 | Реализован первый headless World/EntityHandle/pools и UseAetherEcs; результаты проверок отдельно в STATUS | Stale/cross-world/disposed/retirement, singleton/value admission, growth/type limits/options и App factory ownership; authoring multiplicity validation относится к e.3 |
| ARCH1e.2 | Реализован headless execution profile:1/2component queries, до8exclusions, scoped read/write callbacks, bounded reusable phase commands, scheduler и App/IFactory registration | Preflight FIFO/allocator/types до commit, deferred batch IDs и invocation-fenced writers; graph/access/phase/lifetime/cancel/fault/failed cleanup проверяются отдельно. Steady allocation measurement scoped в STATUS; Runtime integration ещё e.3/4 |
| ARCH1e.3 | Registry/materializer/full document codec и e.3b initial Runtime transfer/activation реализованы; проверки отдельно в STATUS | Defaults/nullable/finite conversions, stable type/property IDs, references/dependencies/multiplicity, unknown/version mismatch; no partial active World; Runtime/parent same-build provenance, bounded transfer/cancel/drain/cleanup и independent consumer proof |
| ARCH1e.4 | Реализован [primitive ECS profile](ECS_PRIMITIVES.md): typed Local/Parent/World Transform, parent-space velocity, ordered systems и detached snapshots; проверки отдельно в STATUS | Iterative10k hierarchy, finite/unit/range/parent/cycle/stale/cancel/cache checks, no shear loss;64enabled drawables отдельно от logical count; initial prepare/failed cleanup и сцена→movement→existing renderer, source/published/package evidence |
| ARCH1e.5 | Logical World checkpoint, schema migrations и Replace integration | Entity remap/tick/RNG/state participants, failed restore/late generations/resource cleanup; явные transport budgets, capability unavailable без нужного snapshot support |

Первый профиль: typed sparse/dense pools и внешне сериализованный owner. Direct
reads возвращают copies; scoped query callbacks дают ref/in только до возврата.
World запрещает direct structural/Set/dispose/playback во время query; systems
записывают команды через active-invocation writer, commit выполняется после фазы.
Archetype/chunk остаётся измеряемой альтернативой. Массовая reflection в tick, service locator
и Dispose скопированных value components не являются предлагаемыми contracts.
Полный ARCH1c live edit, parallel jobs и новый renderer не prerequisites первого
headless slice. Конкретные Health/Patrol/Inventory принадлежат Tales/Lore.

<a id="arch1e3-scene-loading"></a>
#### ARCH1e.3a/b. Registry, scene materialization и подключение Runtime — 2026-11-06

E.3a реализует [выбранный load contract](ECS_LOADING.md): immutable exact registry,
same-type version bindings, typed validation/import scopes, full neutral SceneDocument
payload и TMWL codec (existing authoring body,4MiB+44bytes). Before World: source/
resolved budgets, schemas/refs/RequiredTypes/multiplicity и asset validation. Before
publish: complete typed values и tracked exclusive resource leases. SceneWorld owns
private World и leases; context не получает mutable World, cancellation/error cleanup
reverse, failures retain CleanupOwner. App factory не удерживает successful products.

| Этап | Состояние/результат | Критерий до закрытия |
| --- | --- | --- |
| ARCH1e.3a | Реализован headless registry/codec/materializer, проверки в STATUS | Exact schema/default/null/kind/range, forward/dangling refs, same-World identity, quotas/resources/cleanup retry, full data fidelity и Cobalt/MS DI проверены; no silent unknown data drop |
| ARCH1e.3b | Реализован [initial Runtime profile](ECS_RUNTIME_LOADING.md): Hello capability,32KiB chunks/один staging до4MiB+44, один transfer/generation, SceneWorldGameSession и StartWorldAsync | Session/build/registry-generation/operation identity, exact source counts/hash, corrupt/stale/cancel/drain/failed activation outcomes и no partial active World. Actual selected-game/CPU frame source/published/fresh-package proof фиксируется в STATUS; game CLR не загружается в parent |

E.3a сохраняет headless materializer. E.3b использует прежний SendAsync с appended
operations/DTO fields, explicit optional game base и отдельный StartWorldAsync;
IGameSession.Load(SceneSnapshot), preview и64primitive projection не мигрируют.
Выбран initial-only contract: failed/aborted transfer требует новый runtime generation,
а existing64KiB control limit сохранён. Новые same-build DTO требуют rebuild peers.
Builtin Transform mapping/extraction реализованы в e.4 ниже; existing preview
и Editor Play не мигрируют автоматически и не получают4096drawable limit.
Полный runtime state/checkpoint/Replace остаётся e.5; asset revisions и async/native
resource queues — ARCH1f. Caller-driven scheduler e.2 подключается к published World.

<a id="arch1e4-primitive-extraction"></a>
#### ARCH1e.4. Transform, movement и primitive extraction — 2026-11-06

Реализован [выбранный профиль](ECS_PRIMITIVES.md): existing v1 Transform/Appearance/
Interaction IDs/defaults сохранены, runtime helper добавляет optional Velocity schema.
Local stores parent-space position/unit quaternion/positive scale; iterative graph
считает S*R*T и local*parentWorld, сохраняя shear. Default parent=root; destroy не
делает cascade/reparent. Complete Local/Parent/World cache roles, same-World/liveness/
cycle/numeric/budget checks предшествуют cache commit; ошибки preflight сохраняют
прошлые matrices/stamp. First tick0, затем строгое увеличение.

Ordered owned graph: Movement→Transform→Extraction. Private initial preparation
создаёт identity groups/derived roles и frame0 до ActiveScene publication. Snapshot
с World/scene/revision/tick копирует values; новые frames публикуются только после
успешного scheduler tick. Failed preparation/cleanup сохраняет graph/World owners.
UseAetherPrimitiveEcs и runtime lazy defaults работают через typed factories; native
resources не попадают в компоненты. Fixed render-view camera — настройка профиля,
не новый Camera component или input selector.

Functional10k deep hierarchy и64enabled drawables имеют разные admission limits.
Source Debug/published Release/fresh NuGet headless checks и source/published native
Vulkan geometry/validation/cleanup записываются в STATUS/HISTORY. Mid-loop cancel
timing/unknown commit injection, новый renderer/backend/mesh/material resources,
Editor Play/preview migration и checkpoint не объявляются этим этапом.

Контракты ECS/render продолжения зафиксированы в [ARCH1f.0](RENDERING_CONTRACTS.md):
exact mesh/material schemas, slots/revisions/color encoding, resource/snapshot leases
и budgets. F.1 CPU contracts реализованы; следующий кодовый этап — f.2.
Logical checkpoint/Replace e.5 ждёт явных state participants/remapping policy.

<a id="arch1f-rendering"></a>
### ARCH1f. Компоненты отображения, материалы и ресурсы — план 2026-11-06

Новый запрос расширяет ECS план ролями MeshRenderer/Camera и общими material/mesh/
texture/shader assets. [RENDERING_DESIGN](RENDERING_DESIGN.md) описывает проект;
детальные этапы и acceptance принадлежат этой таблице. Renderer — сервис/подсистема,
MeshRenderer — данные entity, MaterialAsset — разделяемый versioned ресурс; instance
overrides не мутируют общий asset. World не владеет borrowed GPU handles.
Авторское создание и редактирование Material/Texture/Mesh относится только к
[ED4i](EDITOR_PLAN.md#ed4i-authoring-assets); в ARCH1f остаются runtime-контракты.

| Этап | Запланированный результат и зависимости | Проверяемый критерий до закрытия |
| --- | --- | --- |
| ARCH1f.0 | Завершён этап решений до кода2026-11-06: [opaque-unlit/1](RENDERING_CONTRACTS.md), [запись](#arch1f0-render-contracts) | Reserved IDs/v1 shapes, P3f32/UInt32/8exact slots, binding set/linear tint, explicit perspective camera, sRGB conversion, strict CPU/GPU fences, leases/completion и count/byte budgets выбраны; C# API/native proof этим не объявлены |
| ARCH1f.1 | Реализован2026-11-07: platform-neutral MeshRenderer/Camera schemas, exact unmanaged asset keys и immutable mesh/material/binding-set definitions; TMRA canonical codec и frozen CPU manifest/fingerprint | Reserved IDs/versions/defaults/required Transform, finite/conversion/index/range/layout/exact slots/bounds/gray vectors/dependency/type/unknown-version/budget checks проверяются в unit/source/package scope; [конкретный API](RENDERING_CONTRACTS.md#cpu-v1), текущие результаты в STATUS. Legacy schemas/document/history и native protocol сохранены |
| ARCH1f.2 | Реализован2026-11-07: [resource owners/leases/preparation](RENDER_RESOURCES.md), frozen in-memory catalog, App/IFactory integration, atomic World binding и standalone Vulkan upload | Bounded old/candidate/retiring allocations и metadata, counted CPU/preparation leases, stale owner/device/slot rejection; cancel/late completion/failed creation/reload/drain retry. Explicit pinned-key rebind, no sync GPU wait в scene loader; unit/source/published/fresh-package CPU и actual Vulkan upload/readback проверены отдельно. Surface rendering/Playing fence — f.3/4; external-file delivery отдельно |
| ARCH1f.3 | Реализован2026-11-09: [owned render snapshots](RENDER_SNAPSHOTS.md), explicit camera/mesh/material extraction, bounded mailbox/recording/submission owners, App/IFactory | Same-tick complete matrices/exact keys/masks/tint/shear bounds, drop/coalesce/reload retain, actual backend completion/cleanup contract, generation fence/retry/budgets;1376scoped D/R и source/published/fresh7package CPU proofs. [Evidence/limits](HISTORY.md#render-snapshots-2026-11-09); actual Vulkan surface — f.4 |
| ARCH1f.4 | Реализован2026-11-12: [Vulkan consumer/Playing fence](RENDER_SURFACE.md), built-in cube/shared opaque unlit material/independent tint | Две entities/один shared asset, изменение override не меняет соседа, reload/delete/resize/suspend/Stop/Replace/failed startup не нарушают retirement; actual source Debug/published Release pixels/core+sync validation/ownership и затронутый fresh-package consumer проверяются отдельно от headless |
| ARCH1f.5 | [Build → Runtime → Vulkan](#arch1f5-base-color-texture) поддерживает RGBA8 sRGB, UV0 и `NearestClamp`. [Импорт glTF](#arch1f5-imported-png) проводит внешнюю PNG через Nom. Editor проверен при [перезапуске](#arch1f5-editor-texture-restart) и [переимпорте после правки PNG](#arch1f5-editor-texture-reimport). [Переимпорт и Replace из интерфейса](#arch1f5-editor-playing-texture-workflow) проверены в Playing. [Отдельный Player](#arch1f5-player-imported-png) проверен в A → B → A | Layout/capability, color/data texture semantics, formats/uploads/budgets, явные unsupported/fallback outcomes и performance/native evidence для каждого нового профиля. Light/lighting/PBR — последующие этапы |
| ARCH1f.6 | Content revisions и runtime material overrides в checkpoint/Replace после ARCH1e.5 | Logical IDs/revisions вместо handles, required content preparation до resume, remap/migration/failed restore/stale generation; render cache восстанавливается, capability недоступна без полного support участников |
| ARCH1f.7 | [Ортографическая камера игрового World](#arch1f7-orthographic-camera) для блочного маршрута TrueMoon.Tales | Сохранённая сцена и точные ресурсы Build открываются в пакетном Player. Vulkan подтверждает видимость улицы, ступеней, крыльца и комнаты и сохранение масштаба по высоте при изменении пропорций окна |
| ARCH1f.8 | [Первый прототип динамического GI без аппаратного RT](#arch1f8-software-gi) для блочных сцен Tales. DDA-сетка с точной геометрией, CPU BVH для сверки попаданий, автоматическое размещение проб | Сверены попадания, покрытие пробами, протечки, отклик на изменения и стоимость кадра на контрольной сцене и маршруте Tales. Сохранены линейные замеры света, кадры и профилирование |
| ARCH1f.9 | [Освещение сцены](#arch1f9-lighting) на основе ARCH1f.7–8. День, ночь, интерьер и отдельное исследование рассеяния в воздухе | На одном маршруте различимы рельеф, персонаж и вход при смене света. Выключение дополнительных эффектов сохраняет читаемость. Для каждого варианта нужны кадры и стоимость |
| ARCH1f.10 | [Карты освещаемых материалов](#arch1f10-material-maps) | Цвет и оттенок экземпляра, нормали и свойства поверхности проходят через импорт, Build и Player. Повтор рисунка сохраняет масштаб на стыках и скосах |

<a id="arch1f5-base-color-texture"></a>
#### ARCH1f.5. Первый срез базовой текстуры — 2026-11-19

Один меш и один sampler `NearestClamp`. Build сохраняет точный ключ текстуры
в материале и включает её в замороженный артефакт. Runtime выделяет один Vulkan
image и sampler на используемую ревизию и удерживает их вместе со snapshot.
Приёмка запускает A → B → A с общим логическим ID и двумя ревизиями, сравнивает
Vulkan upload, пиксели, digest манифеста и освобождение ресурсов.
[Контракт](RENDERING_CONTRACTS.md#base-color-texture),
[приёмка](RENDER_SURFACE.md#base-color-texture).

<a id="arch1f5-base-color-samplers"></a>
#### ARCH1f.5. Сэмплеры LinearClamp и NearestRepeat

**Реализовано и проверено 28.11.2026.** Отдельный коммит `39b1cc4`
проверен на `1.2611.28.3-alpha`. На одном
индексированном меше одновременно проверены `NearestClamp`, `LinearClamp`
и `NearestRepeat` с общей текстурой. Vulkan Runtime и отдельный нативный
OpenGL-проход дали одинаковые пиксели.
[Контракт](RENDERING_CONTRACTS.md#base-color-texture) ·
[проверка](RENDER_SURFACE.md#base-color-samplers) ·
[результаты](HISTORY.md#arch1f5-base-color-samplers-2026-11-28).

<a id="arch1f5-base-color-mips"></a>
#### ARCH1f.5. Mip-цепочка и бюджет базовой текстуры

**Реализовано и проверено 28.11.2026 на `1.2611.28.4-alpha`.**
`LinearClampMip` запрашивает цепочку до 1×1. Vulkan учитывает фактические
выделения GPU и временные буферы. Один меш проверен на дистанциях 2 и 10
в Vulkan Runtime и отдельном нативном OpenGL-проходе. Критерии включают
различие с LOD 0 вдали, освобождение памяти и отказ при превышении бюджета.
[Контракт](RENDERING_CONTRACTS.md#base-color-texture) ·
[проверка](RENDER_SURFACE.md#base-color-mips) ·
[результаты](HISTORY.md#arch1f5-base-color-mips-2026-11-28).

<a id="arch1f5-imported-png"></a>
#### ARCH1f.5. Внешняя PNG из glTF — 2026-11-20

Захватываем PNG вместе с glTF и BIN. Worker сохраняет UV0 для текстурного
материала, а ledger назначает постоянный ID по пути PNG внутри модели. Nom
публикует точный ключ текстуры вместе с материалом и сохраняет обе ревизии
в отдельных снимках для Build. Приёмка меняет только PNG, проверяет
`Current → Stale → Current`, сохранение ID и геометрии и пиксели A → B → A.
[Сценарий приёмки](RENDER_SURFACE.md#imported-base-color-texture).

<a id="arch1f5-editor-texture-restart"></a>
#### ARCH1f.5. Текстурированная модель в Editor после перезапуска

Сценарий использует штатные команды импорта, размещения из каталога,
сохранения и Build. Один слот двухслотового меша читает PNG через
`NearestClamp`, второй использует исходный одноцветный материал. Второй
процесс Editor восстанавливает сцену и выбор импорта. Приёмка сравнивает
точные ключи текстуры, материалов, меша и привязки из Nom и Build, проверяет
ревизию Vulkan upload, ориентацию четырёх texels и совпадение кадра.
[Контракт Editor](MODEL_BUILD_DELIVERY.md#первичный-импорт-из-editor),
[результаты](HISTORY.md#arch1f5-editor-texture-restart-2026-11-20).

<a id="arch1f5-editor-texture-reimport"></a>
#### ARCH1f.5. Переимпорт внешней PNG в открытом Editor

Сценарий меняет только PNG в открытом проекте. Панель статуса сама показывает
устаревание, проверка Build подтверждает отказ для старого импорта. Штатный
переимпорт обновляет ревизию текстуры и поколение выбранного импорта с теми же
ID модели, слотов и текстуры. Build и Vulkan проверяют новую ревизию и изменение
одного texel. Соседний слот и остальные texels сравниваются с исходным кадром.
[Приёмка](HISTORY.md#arch1f5-editor-texture-reimport-2026-11-20).

Дополнительные sampler
modes, data textures, mipmaps, lighting и PBR ведутся отдельно.

<a id="arch1f5-editor-texture-replace"></a>
#### ARCH1f.5. Горячий Replace сцены после переимпорта PNG

В одной сессии Editor менять только внешний PNG, пока исходная сборка играет.
API документа переимпортирует выбранную модель, компилятор публикует новый
кандидат. До Replace сверять тот же BuildId, Runtime и побайтно тот же
viewport при растущем тике. После Replace из меню сверять новую ревизию
текстуры с тем же ID, Playing, продолжение тика и изменение одного texel
при неизменном соседнем слоте. Stop выполнять после приёмочного кадра.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1f5-hot-texture-replace),
[приёмка](HISTORY.md#arch1f5-editor-texture-replace-2026-11-20).

<a id="arch1f5-editor-playing-texture-workflow"></a>
#### ARCH1f.5. Переимпорт, Build и Replace из интерфейса во время Playing

Завершено 20.11.2026, коммит `a1764fb`. Переимпорт выбранной модели
публикует новую ревизию и сохраняет открытый документ. Build фиксирует
актуальные ресурсы. Диалог замены предлагает BuildId кандидата.
На Vulkan проверены пиксели исходной сборки после отклонённого Build и
после публикации кандидата, затем точная новая ревизия текстуры и
продолжение тика после Replace. Отмена Build проверена в тестах Editor.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1f5-hot-texture-replace),
[приёмка](HISTORY.md#arch1f5-editor-playing-texture-workflow-2026-11-20).

<a id="arch1f5-player-imported-png"></a>
#### ARCH1f.5. Импортированная PNG в отдельном Player — проверено 2026-11-20

Профиль glTF с внешними BIN и PNG прошёл штатный [путь запуска Player](PLAYER.md).
После Build A изменили только PNG, переимпортировали и собрали B с тем же
ID текстуры, документом сцены, мешем и DLL игры. Три отдельных процесса
Player открыли один документ с точными BuildId в порядке A → B → A.
Исходники и Nom вынесены до запуска, в граф Player входят готовые артефакты.

Точные ревизии загрузки и ожидаемые цвета показаны на оконном Vulkan
surface. Оба кадра A совпали побайтно. В B изменился один texel, остальная
область кадра совпала. Playing и освобождение ресурсов прошли в шести
профилях Windows x64, включая независимый Player из закрытого feed.
[Приёмка](HISTORY.md#arch1f5-player-imported-png-2026-11-20),
[воспроизведение](../../ManualTests/ModelBuildConsumer/README.md#play-two-revisions-of-an-imported-png-offline).

<a id="arch1f0-render-contracts"></a>
#### ARCH1f.0. Первый mesh/material/resource contract — 2026-11-06

По запросу перейти к ARCH1f.0 завершён выбор профиля до кода. Нормативные решения
находятся в [RENDERING_CONTRACTS](RENDERING_CONTRACTS.md), общий design согласован с ним.
MeshRenderer/Camera component IDs1101/1102 и asset kinds1201–1203 зарезервированы;
это ещё не public types. Fixed vertex/index layout и exact binding slots отделены
от renderer-wide linear tint, shared revision не изменяется instance operation.
Strict readiness разделена на CPU-before-World и GPU-before-render-ready; existing
synchronous loader/IDisposable hook не становятся async GPU owner.

Content scope первого сквозного результата — builtin/typed in-memory definitions
в pinned build, без передачи mesh bytes через прежний scene/control payload.
Bounded current/pending/recording/submitted/candidate leases и resource retirement
описаны отдельно от existing external surface ledger; неизвестный completion не
разрешает timeout-based release. Decisions/budget consistency и документационные
проверки записаны в STATUS/HISTORY; новых build/test/native passing results нет.
Кодовая очередь f.1→f.2→f.3/4 сохранена; checkpoint e.5/f.6 и ED4i отдельно.

<a id="arch1f1-cpu-contracts"></a>
#### ARCH1f.1. CPU types, schemas и validation — 2026-11-07

Реализован [CPU v1](RENDERING_CONTRACTS.md#cpu-v1): RenderContentHash/RenderAssetKey,
immutable definitions, exact slot bindings, RenderBounds/RenderColor, canonical
TMRA codec и TMRM manifest fingerprint. Definitions вычисляют hash после validation;
manifest сверяет supplied keys с content/dependencies и фиксирует project/build/keys,
отделяя process-local generation. Это CPU value/data scope без resource lifetime.

Explicit MeshRenderingComponents добавляет только две schemas и frozen callbacks
к existing App/IFactory scene loading. Numeric Number domain проверяется до/после
Single conversion, masks unsigned32; invisible/off values также проходят validation.
Appearance+MeshRenderer ambiguity отвергается; default/foreign/stale content keys не
переходят в native commands. PerspectiveCamera helper проверяет rigid explicit pose,
но scene-wide active-camera/WorldTransform extraction остаётся f.3.

Unit/source Debug/published Release/fresh isolated NuGet CPU acceptance —
[датированная запись](HISTORY.md#render-cpu-2026-11-07). IRenderGameSession/GpuFrameData,
native shaders/transport/dependencies не менялись. Реализованный f.2 ниже создаёт
App-owned catalog/device/preparation services и реальные counted leases/readiness/drain;
pure manifest f.1 не подменяет их. ED4i/Editor Play/preview не мигрированы.

<a id="arch1f2-resource-owners"></a>
#### ARCH1f.2. Resource owners, leases и preparation — 2026-11-07

[Контракт и API](RENDER_RESOURCES.md): copied options, counted canonical CPU scopes,
exact-key mesh cache, owner/device/slot generations, bounded preparation queue и
retained cleanup owners. App owns host/catalog; typed factories создают caller-owned
devices, operations и World bindings, Host сохраняет fallback ownership. CPU import
остаётся synchronous; SceneWorld owns import leases, World содержит только values.

World binding готовит candidate до commit, сверяет membership/values/revisions и
атомарно rebinds pinned keys без изменения tint/masks. Failed candidate сохраняет
старый current; failed old cleanup после commit сохраняет retired owner для retry.
Host stop сразу закрывает CPU/device admission, затем drains bindings/preparations,
devices и последним catalog; отмена ожидания не означает завершение cleanup.

Уточнение bounded profile принято явно: один device и один required World binding
на host, максимум4096renderers;64CPU scopes/16384lease wrappers/2048slot records.
Geometry/staging limits учитывают actual allocations до AllocateMemory, включая
old/candidate/retiring и failed cleanup. Standalone lazy Vulkan context выбирает
первый graphics device; adapter matching/sharing с surface renderer относится к f.3/4.

Unit D/R, source Debug/published Release/fresh7-package consumers и actual Vulkan
upload/readback/validation/zero-budget denial — [датированная запись](HISTORY.md#render-resources-2026-11-07).
Mesh snapshots, submitted-frame leases, surface/pixels и required-view Runtime Playing
fence ещё f.3/4; новый backend не меняет прежний primitive renderer/transport.

Порядок первого сквозного результата: e.0/f.0 → e.1/2 → e.3 + f.1/2 → e.4 →
f.3/4. Headless World и existing primitive consumer не ждут PBR/нового asset browser.
Logical checkpoint e.5 и f.6 развиваются отдельным срезом перед полным ARCH1c live edit.
Editor mesh/material inspector — [ED4i](EDITOR_PLAN.md#ed4i-render-components), не
вторая копия resource lifecycle. HUD/Alloy external composition остаётся ENG5c.4,
generic controls — в UI плане. Новый пакет/backend/render graph/DI scope автоматически
не назначены. K7/K8/VRAM/final release сохраняют прежний незакрытый scope.

<a id="arch1f7-orthographic-camera"></a>
#### ARCH1f.7 — ортографическая камера и изометрический маршрут

[Требования TrueMoon.Tales](../../../../TrueMoon.Tales.Game/docs/PLAN.md#block-world-design).
Камера в World имеет отдельный v1 ECS-тип. `verticalSize` задаёт полную
высоту в мировых единицах. Проекция вычисляет ширину по физическому
aspect ratio. Сцены с перспективной камерой сохраняют прежнюю схему и
путь рендера. На выбранной сущности допускается ровно одна проекция.
Маску слоёв, clear color, Vulkan depth [0,1] и владение кадрами сохраняет
общий mesh-путь.

Проверочный маршрут использует единичный игровой блок, четыре ступени на
один блок подъёма, крыльцо и комнату с полом 3×3. Build фиксирует игровой
артефакт и материалы. Пакетный Player проверил этот масштаб при
1200×810 → 1560×810 на Vulkan. Повтор на текущей игровой сцене включает
пандус и временного персонажа.
[Приёмка и кадры](HISTORY.md#arch1f7-tales-route-2026-11-21).

Следующие требования игры:

- Проход персонажа через ступени и скосы, обратный спуск, сохранение опоры
  и открытие обзора при входе в комнату через слои или видимость. Контракт
  контроллера ведётся в [PHYS6](../physics/PLAN.md#phys6).
- Выбор и редактирование проекции в инспекторе, затем импортированная
  геометрия в Edit Preview. [Очередь Editor](EDITOR_PLAN.md#ed4i-next).
- Для сменных частей чиби-персонажа определить импорт общего скелета,
  клипы и замены мешей. Для блочного ландшафта определить доставку областей
  с идентичностью по координатам, сиду и версии генератора, проверкой швов
  при разном порядке загрузки. Эти этапы развиваются по игровым профилям.

<a id="arch1f8-software-gi"></a>
#### ARCH1f.8 — первый прототип динамического GI без аппаратного RT

03.12.2026 UTC — готов CPU-эталон геометрии. Для сравнения с DDA использовать
[корпус контрольных лучей](../../TrueMoon.Aether.Tests/Rendering/Lighting/GiRayCorpus.cs)
и [CPU BVH](../../TrueMoon.Aether.Tests/Rendering/Lighting/GiReferenceBvh.cs).
[Проверки CPU-эталона](HISTORY.md#arch1f8-cpu-ray-reference-2026-12-03).

03.12.2026 UTC — Vulkan DDA сверена с CPU BVH на всех 37 контрольных лучах.
[Проверка DDA](HISTORY.md#arch1f8-vulkan-dda-2026-12-03).

03.12.2026 UTC — проверен один диффузный отскок от точечной лампы на фиксированной
решётке из 24 проб. На двух комнатах проверены цветной отскок через открытый проём,
перекрытие света закрытой дверью и переключение лампы.
[Проверка отскока](HISTORY.md#arch1f8-one-bounce-2026-12-03).

03.12.2026 UTC — автоматическая расстановка и выборка с проверкой видимости
сравнены с фиксированной решёткой на двух комнатах при том же лимите 24 проб.
Покрытие у стен выросло с 28/66 до 63/66, у проёма оба варианта покрыли 30/30.
При закрытой двери автоматический вариант покрыл все 48 точек правой комнаты,
непрямой свет там равен нулю. [Проверка расстановки](HISTORY.md#arch1f8-probe-placement-2026-12-03).

03.12.2026 UTC — локальное уплотнение добавило одну пробу в двух комнатах и
покрыло все 66 точек у стен при сохранении видимости 30/30 у проёма и нулевого
света в 48 покрытых точках за закрытой дверью. На геометрии изометрического
маршрута Tales четыре дополнительные пробы повысили покрытие с 102/125 до 125/125.
Для полного обновления и выборки при 512 лучах на пробу GPU p95 вырос с 32.42 до
34.90 мс. [Уплотнение и профиль Tales](HISTORY.md#arch1f8-local-refinement-tales-cost-2026-12-03).

03.12.2026 UTC — обновление проб распределено по Vulkan-кадрам Player.
При 64 направлениях и бюджете 1024 луча обновляются восемь проб за кадр.
На двух комнатах свет у проёма изменялся через один или два кадра, а все 96
точек совпадали с полным пересчётом к четвёртому кадру. На маршрутах через
лестницу и пандус измерено время подготовки и показа кадров Player с GI и без
него. Профиль применяет одну выборку на диапазон отрисовки.
[Задержка и замеры Player](HISTORY.md#arch1f8-budgeted-probes-player-2026-12-03).

03.12.2026 UTC — снимок Player для GI содержит отдельные CPU-диапазоны всех
включённых мешей. Маска камеры выбирает диапазоны отрисовки. Контрольная крыша
блокирует отскок и при скрытом слое. На сиде `26` оконный Player прошёл по
берегу под уступ, остановился у низкой перемычки и подтвердил её повторный
упор. DDA измерила просветы около двух и одного блока и сохранила линейный свет
из видимых проб в трёх точках маршрута.
[Проверка крыши и уступа](HISTORY.md#arch1f8-independent-geometry-seed26-2026-12-03).

03.12.2026 UTC — выборка GI перенесена в пиксельный шейдер Vulkan. Проба
участвует в интерполяции там, где её видно из конкретного пикселя по точной
DDA-геометрии. На той же сцене сида `26` появился переход света внутри первой
плиты под уступом. Два полных прогона каждого режима дали p95 подготовки
кадра 31.62 и 31.61 мс при выборке на меш и по пикселям соответственно.
[Кадры и время Player](HISTORY.md#arch1f8-pixel-probes-seed26-2026-12-03).

03.12.2026 UTC — оконный профиль сида `26` измеряет обновление проб, отдельную
проверку видимости для выборки на меш и проход мешей метками Vulkan.
При переходе на пиксельную выборку p95 прохода вырос с 0.057 до 0.478 мс,
а p95 суммы измеренных GPU-этапов — с 3.07 до 3.35 мс. Интервал показа измерялся
отдельно и в обоих режимах дал около 32.3 мс p95.
[GPU-таймстемпы и данные](HISTORY.md#arch1f8-gpu-timing-seed26-2026-12-03).

03.12.2026 UTC — одна группа Vulkan из 64 потоков обновляет одну пробу.
При прежнем бюджете на сиде `26` GPU p95 обновления сократился с 3.080
до 0.188 мс. В двух комнатах сохранились задержка отклика от одного до двух
кадров и сходимость всех контрольных точек к четвёртому кадру.
[Сравнение ядер и отклик света](HISTORY.md#arch1f8-parallel-probes-2026-12-03).

03.12.2026 UTC — пиксель получает кандидатов из битовой маски своей мировой
ячейки. На контрольных кадрах под уступом в списке до 10 проб из 25, хеши
кадров и граница тени совпали с полным перебором. Для этой сцены GPU p95
прохода вырос с 0.505 до 0.569 мс. В двух комнатах все 48 покрытых точек
за закрытой дверью сохранили нулевой свет.
[Индекс проб и профиль Player](HISTORY.md#arch1f8-probe-cells-2026-12-03).

03.12.2026 UTC — оконный Player на том же сиде `26` сравнил полный перебор
и ячейки при 25, 64, 128 и 256 активных пробах. При бюджете 1024 луча на
обновление и радиусе 1.75 блока полный перебор быстрее на всех четырёх
плотностях. При 256 пробах GPU p95 прохода составляет 2.795 мс для перебора
и 3.084 мс для ячеек. Контрольные PNG и свет совпадают внутри каждой пары.
[Замер масштабирования](HISTORY.md#arch1f8-probe-scaling-seed26-2026-12-03).

03.12.2026 UTC — при тех же 256 пробах и 1024 лучах в кадре сравнили
выборку после расширения области расстановки на сиде `26`. В точке под
уступом число кандидатов в ячейке снизилось с 70 до 14. На прежнем
наборе пиксельных мешей ячейки сократили GPU p95 прохода с 0.732 до
0.639 мс. В компактной раскладке полный перебор быстрее в обоих повторах.
[Разрежённая расстановка и тайминги](HISTORY.md#arch1f8-probe-spread-seed26-2026-12-03).

03.12.2026 UTC — выбор пути пиксельного GI учитывает самый плотный
участок внутри AABB каждого меша. Пробный порог для индекса — до 1/8
активных проб среди кандидатов ячейки, начиная с 64 проб в раскладке.
При 256 пробах Player выбрал полный перебор для компактной раскладки
и ячейки для 98.6% вызовов широкой. Во всех трёх режимах контрольные PNG
внутри каждой раскладки совпали. [Правило выбора и замеры](HISTORY.md#arch1f8-auto-probe-lookup-seed26-2026-12-03).

03.12.2026 UTC — экспериментальное GI доступно в обычном локальном Player
через явное включение. Геометрия и точечные источники приходят из снимка
мира. В Tales 26 переключение двух сценовых источников изменило контрольные
кадры, а при выключенных лампах PNG совпал с базовым режимом.
[Интеграция и приёмка](HISTORY.md#arch1f8-runtime-gi-2026-12-03) ·
[Динамические тени и Soft Shadows](#arch1f8-dynamic-visibility-and-soft-shadows).

Согласовано 03.12.2026 UTC. Цель — один динамический диффузный отскок в блочных
сценах. Свет за дверью и под уступом реагирует на изменение освещения и геометрии.
Прототип использует данные из снимка рендера Aether и отдельную видимость для
освещения. Крыша, скрытая изометрической камерой, может затенять комнату.
Tales предоставляет контрольные сцены и ожидаемое поведение. Основание выбора —
ограниченный блочный объём и доступная точная геометрия скосов, ступеней и уступов.
[Маршрут Tales](#arch1f7-orthographic-camera) ·
[Формы блоков](../../../../TrueMoon.Tales.Game/docs/PLAN.md#voxel-terrain-prototype).

19.12.2026 UTC. [Интерполяция и поздний ввод](HISTORY.md#motion-2026-12-19)
проверяются по позам и событиям показа. Дальнейшие шаги в [ARCH4](#arch4-threading).
Остаются перенос окна между мониторами, длинные прогоны и разделение
задержек потока окна и драйвера. Цель для экрана 120 Гц — p95 полного
кадра до 8,33 мс с исходным качеством.

Первое сравнение [солнечных теней](HISTORY.md#sun-maps-2026-12-18) выполнено
на ортографической камере. Перед сменой стандартного режима проверить
тонкие окклюдеры и движение границы каскадов при низком солнце, стоимость
на широком поле и на второй видеокарте. [Выбор профиля](RENDERING_CONTRACTS.md#directional-shadows).

**Трассировка.** В Vulkan compute лучи обходят ограниченную трёхмерную сетку по
DDA. Стартовый шаг — один игровой блок. Для полного куба достаточно попадания
в грань ячейки. Для скоса, ступени, тонкой стены или подвижной двери проверяем
точную геометрию в интервале луча внутри ячейки. Геометрия, пересекающая несколько
ячеек, учитывается во всех них. Попадание содержит расстояние, нормаль и материал.
При движении двери обновляются ссылки в старом и новом положении. CPU BVH строится
по тем же треугольникам и служит эталоном попаданий. Бинарная сетка используется
как контроль упрощения геометрии. [Алгоритм DDA](https://www.eecs.yorku.ca/~amana/research/grid.pdf).

**Пробы.** Сначала проверить DDGI на фиксированной решётке с ограниченным числом
обновлений за кадр. Пробы накапливают направленное рассеянное освещение и данные
о видимости для интерполяции между пробами. Затем автоматически размещать их на
отдельной решётке в мировых координатах рядом с освещаемыми поверхностями, включая
внутренние поверхности закрытых комнат. Кандидатов внутри геометрии или у стены
сдвигать в пределах их ячейки с проверкой свободного места и видимости. Если
подходящей позиции нет, ячейка остаётся без активной пробы. При недостаточном
покрытии проверить локальное уплотнение. Проверочные сцены должны работать без
ручного размещения проб. Для того же участка и той же геометрии положения
воспроизводятся. Лампа обновляет свет, дверь — видимость и затронутый свет.
При загрузке участка или правке постоянной геометрии размещение проверяется локально.
[DDGI](https://www.jcgt.org/published/0008/02/01/paper-lowres.pdf) ·
[Смещение и классификация проб](https://github.com/NVIDIAGameWorks/RTXGI-DDGI/blob/main/docs/DDGIVolume.md#probe-relocation).

| Проверка | Сценарий и наблюдения |
| --- | --- |
| Точность попаданий | Одинаковые лучи через проём, у тонкой стены, по краям скоса и под уступом. Сравнить точную DDA-сетку и бинарную занятость с CPU BVH. Для точной сетки сверить попадания и пропуски, расстояние, нормаль и материал с заданным допуском и явным правилом для попаданий на общих гранях |
| Непрямой свет | Две комнаты с цветной стеной, дверью и переключаемой лампой. Затем изометрический маршрут Tales с крыльцом, ступенями и скосом и проход под уступом на сиде `26`. При фиксированных экспозиции, лучах и бюджете обновления сравнить линейный непрямой свет в выбранных участках и PNG. Зафиксировать цвет отскока, протечку за закрытой стеной, стабильность при движении камеры и число отрисованных кадров до установления света после движения двери или выключения лампы |
| Автоматическое размещение | Сравнить с фиксированной решёткой. Проверить покрытие видимыми пробами с обеих сторон стены, на лестнице и под уступом, отсутствие активных проб внутри преград и повторяемость положений при повторной загрузке |
| Стоимость | Снять GPU p50/p95/p99 для трассировки, обновления и выборки проб, CPU-время подготовки, объём загрузок и пиковую VRAM. Измерить устойчивый кадр, движение двери и проход через границу загружаемой области. Считать отдельно лучи проб и лучи проверки видимости источников. В отчёте фиксировать GPU, разрешение, дальность лучей, шаг решётки, бюджеты обновления и ревизию сцены |

Порядок работ — корпус лучей и CPU BVH → GPU DDA с фиксированной решёткой →
автоматическая расстановка → сравнение на сценах Tales в пакетном Player.
Численные пороги качества и бюджет кадра уточнить на целевом GPU по результатам
первого измерения. При высокой стоимости длинных лучей сначала измерить пропуск
пустых областей сетки. Если стоимость определяют пересечения с произвольными мешами
или DDA не укладывается в бюджет, сравнить с GPU BVH при одинаковой геометрии,
дальности, лучах и качестве GI. [Сценарные прогоны Player](SCENARIO_TESTING.md).

<a id="arch1f8-dynamic-visibility-and-soft-shadows"></a>
##### После интеграции GI — динамические тени и Soft Shadows

03.12.2026 UTC — реализован прямой свет от точечных источников с жёсткой
DDA-тенью. Дверь и движущийся блок проверены при полной перестройке сетки.
В контрольной сцене прямая тень реагирует в кадре изменения геометрии, а
отклик GI измерен отдельно. Локальное обновление ячеек реализовано и сверено
с полной перестройкой на той же сцене. Прогрев на загрузке устранил всплеск
компиляции при первом открытии двери. Повторная сверка подтвердила совпадение
кадров и отклика GI.
[Результаты](HISTORY.md#arch1f8-hard-dynamic-shadows-2026-12-03) ·
[Локальная перестройка](HISTORY.md#arch1f8-local-dda-2026-12-03) ·
[Прогрев DDA](HISTORY.md#arch1f8-dda-first-move-jit-2026-12-03).

Геометрия видимости для света берётся из снимка мира независимо от слоёв
камеры. Один снимок должен давать согласованные трансформы поверхностей,
окклюдеров и источников для прямого света и проб. В линейной композиции
прямой свет, один диффузный отскок и окружающий вклад считаются отдельно.
Видимость от источника применяется к его прямому вкладу. Попадания
теневых лучей при обновлении проб учитываются в непрямом вкладе.

1. **Прямой свет и подвижные окклюдеры.** Начать с жёстких теней от
   точечных источников. Пиксель проверяет конечный отрезок до выбранного
   источника по точной DDA-геометрии. Отдельно ограничить число источников
   и бюджет теневых лучей. Для движения двери или блока учитывать
   старые и новые границы окклюдера. Локальное обновление затронутых ячеек
   сверено с полной перестройкой. Компиляция первого локального обновления
   перенесена на подготовку первого кадра. Приоритет проб по расстоянию
   до объёма перемещения окклюдера проверен на Tales 26.
   Сверить пределы
   луча, смещение от поверхности и попадания с CPU BVH. Для подвижной двери
   проверить появление и исчезновение прямой тени, отдельно записать время
   отклика непрямого отскока.
   [Трассировка и прогрев DDA](HISTORY.md#arch1f8-dda-first-move-jit-2026-12-03).
2. **Soft Shadows.** Реализован первый прототип с восемью выборками по диску
   и радиусом в схеме `PointLight` v2. Ширина полутени и GPU p95 измерены
   в Player на двери и блоке. При 960×540 p95 отрисовки вырос с 0,345 до
   1,745–1,764 мс. [Замеры](HISTORY.md#arch1f8-dda-soft-shadows-2026-12-03).
   Вариант с двумя лучами на кадр и окном из 16 выборок проверен в Player.
   Сброс истории при движении дал тот же кадр просветления в проверенных областях,
   а GPU p95 отрисовки снизился с 1,722 до 0,657 мс. [Замеры накопления](HISTORY.md#arch1f8-dda-temporal-shadows-2026-12-04).
   Перепроекция с проверкой глубины и нормали и локальный сброс по источнику
   проверены на движении камеры, двери и блока. [Сравнение в Player](HISTORY.md#arch1f8-dda-shadow-reprojection-2026-12-04).
   Четыре луча при сбросе и два при валидной истории примерно вдвое уменьшили
   медианный скачок на движущемся крае. GPU p95 вырос на 0,244 мс на маршруте
   с подвижной камерой. Режим доступен для экспериментов. [Замеры](HISTORY.md#arch1f8-dda-four-rays-on-reset-2026-12-04).
   Условная вторая пара при сбросе снизила GPU p95 отрисовки на маршруте
   с подвижной камерой с 1,017 до 0,820 мс. Медианный скачок на движущейся
   тени блока вырос с 0,250 до 0,362. Режим доступен для экспериментов.
   [Сравнение условного сброса](HISTORY.md#arch1f8-dda-extra-rays-on-mixed-reset-2026-12-04).
   Дополнительная пара по прежней полутени дала медианный скачок 0,256 при
   подвижной камере. В том же билде четыре луча при каждом сбросе дали 0,250.
   GPU p95 отрисовки на маршруте составил 0,918 и 1,086 мс соответственно.
   [Сравнение трёх режимов](HISTORY.md#arch1f8-dda-extra-rays-on-penumbra-reset-2026-12-04).
   Четыре луча при отклонении перепроекции дали GPU p95 отрисовки 1,143 мс
   против 0,843 мс на маршруте с подвижной камерой. Максимальные скачки
   у блока совпали на всех проверенных тиках. Самая крупная ступень лежала
   в области локального сброса с подтверждённой перепроекцией.
   [Проверка отклонённой перепроекции](HISTORY.md#arch1f8-dda-four-rays-on-reprojection-reject-2026-12-04).
   Учёт прежней полутени в восьми соседях при локальном сбросе снизил
   максимальную ступень у блока с 0,432 до 0,399 при фиксированной камере
   и с 0,416 до 0,399 при подвижной. GPU p95 маршрута с подвижной камерой
   снизился с 0,951 до 0,794 мс, с фиксированной вырос с 0,708 до 0,872 мс.
   [Проверка соседней полутени](HISTORY.md#arch1f8-dda-neighbor-penumbra-on-reset-2026-12-04).
   Радиус два пикселя уменьшил крупнейшую ступень с 0,399 до 0,382 при
   обеих камерах. GPU p95 отрисовки на маршруте с подвижной камерой
   составил 0,767 мс против 0,804 мс в объединённой выборке. Разница
   меняла знак между отдельными прогонами.
   [Сравнение радиусов](HISTORY.md#arch1f8-dda-neighbor-penumbra-radius-2-2026-12-04).
   Радиус три пикселя уменьшил крупнейшую ступень с 0,382 до 0,349 при
   обеих камерах. На кадрах движения блока с фиксированной камерой GPU p95
   вырос во всех трёх парах запусков и составил 0,984 мс против 0,696 мс
   в объединённой выборке.
   [Проверка радиуса три](HISTORY.md#arch1f8-dda-neighbor-penumbra-radius-3-2026-12-04).
   Радиус четыре уменьшил крупнейшую ступень с 0,349 до 0,332 при
   фиксированной камере и до 0,333 при подвижной. По 72 кадрам движения
   блока на режим и камеру GPU p95 отрисовки составил 1,030 мс против
   1,032 мс при фиксированной камере и 1,174 мс против 1,160 мс при подвижной.
   [Проверка радиуса четыре](HISTORY.md#arch1f8-dda-neighbor-penumbra-radius-4-2026-12-04).
   Радиус пять уменьшил крупнейшую ступень с 0,332 до 0,326 при
   фиксированной камере и с 0,333 до 0,314 при подвижной. На 72 кадрах
   движения блока на режим и камеру GPU p95 отрисовки вырос с 0,894
   до 0,953 мс при фиксированной камере и с 0,853 до 1,103 мс при подвижной.
   [Проверка радиуса пять](HISTORY.md#arch1f8-dda-neighbor-penumbra-radius-5-2026-12-04).
   Радиус четыре включён в рабочий профиль экспериментального GI обычного
   Player. На маршруте Tales 26 GPU p95 отрисовки при движении камеры
   снизился с 22,13 до 11,17 мс относительно восьми фиксированных лучей.
   Ступени в полосе у персонажа чаще крупнее. Измеренный участок совпал
   с установившимся кадром через восемь кадров после остановки камеры.
   [Проверка обычного Player на сиде 26](HISTORY.md#arch1f8-tales26-runtime-soft-shadows-2026-12-04).
   Отдельный профиль PlayerProbe при движении камеры пересчитывает вторую
   пару лучей в полутени с валидной историей. На том же маршруте шаг
   видимости в контрольной полосе совпал с радиусом четыре. Остаток истории
   на первом кадре после остановки уменьшился. К восьмому кадру оба режима
   совпали с установившимся кадром. GPU p95 отрисовки при движении камеры
   в повторной серии составил 9,94 мс с радиусом четыре, 12,57 мс с новой
   опцией и 19,68 мс с восемью фиксированными лучами.
   [Сравнение трёх профилей](HISTORY.md#arch1f8-tales26-camera-penumbra-four-rays-2026-12-04).
   Для Tales выбран Forward как основной рендер. Замер 1, 4 и 8 ламп
   показывает рост стоимости и при разнесении по комнатам, и при
   перекрытии света в зале.
   [Замеры Forward на маршруте Tales](HISTORY.md#arch1f8-tales26-forward-light-scaling-2026-12-04).
   Сравнение при радиусе влияния 4 завершено для обеих раскладок с
   четырьмя и восемью лампами. Плитки 16×16 с построением на CPU дали
   те же кадры. Выигрыш при восьми разнесённых лампах менялся между
   повторами, а в зале объединённый p95 был практически
   одинаковым. Для этой нагрузки предпочтителен отсев во фрагменте.
   [Таймстемпы и сверка PNG](HISTORY.md#arch1f8-tales26-forward-light-tiles-2026-12-04).
   Штатный Forward отсекает прямой свет по `PointLight.InfluenceRadius`
   до DDA. Схема 3 сохраняет радиус на лампе, схемы 1 и 2 читаются с
   нулём, который означает затухание без ограничения дальности. На сиде 26 кадры с радиусом из сцены
   совпали с диагностическим радиусом 4, GPU p95 отрисовки для восьми
   ламп составил 1,72 мс по комнатам и 1,84 мс в зале.
   [Приёмка радиуса влияния](HISTORY.md#arch1f8-tales26-pointlight-influence-radius-2026-12-04).
   Обновление GI-проб проверяет тот же радиус в точке отскока.
   Планировщик учитывает достижимость области каждой лампы при
   резервировании лучей. При бюджете 1024 и восьми лампах на Tales 26
   медиана обновлений выросла с одной до трёх проб по комнатам и до
   двух в зале. GPU p95 вычисления проб составил 0,40–0,44 мс.
   [Бюджет, таймстемпы и кадры](HISTORY.md#arch1f8-tales26-probe-light-range-2026-12-04).
   Автоматическое размещение над поверхностями у точечных ламп покрыло
   все пять контрольных точек на полной сцене Tales 26. При бюджете 1024
   до 90% перехода прошло 1–16 кадров после выключения лампы и 19 кадров
   после открытия двери. С закрытой дверью вклад лампы в трёх точках
   коридора равен нулю.
   [Покрытие, переходы и эталон](HISTORY.md#arch1f8-tales26-auto-probe-coverage-2026-12-04).
   Приоритет ближайших проб сократил отклик стены до тика выключения
   лампы, а отклик коридора после открытия двери — с 19 до одного кадра.
   Сверка при том же бюджете подтвердила совпадение установившегося света
   и нулевой вклад переключаемой лампы за закрытой дверью.
   [Приоритет и циклическая очередь](HISTORY.md#arch1f8-tales26-probe-update-priority-2026-12-04).
   При постоянном движении двери и блока приоритет снизил сдвиг GI
   у порога с 24 до 4 кадров, а максимальный интервал обновления
   отдельной пробы вырос с 48 до 192 кадров.
   [Замер непрерывного движения](HISTORY.md#arch1f8-tales26-probe-priority-motion-2026-12-04).
   С ограничением возраста максимум составил 64 кадра, а сдвиг
   у порога — 7 кадров. В этой раскладке измеренная стоимость GPU
   осталась в разбросе повторов прежнего приоритета.
   [Предел возраста и сравнение очередей](HISTORY.md#arch1f8-tales26-probe-age-limit-2026-12-04).
   Пределы 80 и 96 кадров сократили сдвиг у порога до 5 кадров.
   При 80 меньше максимальный интервал, при 96 меньше ошибка
   яркости у порога и на полу рядом с движущимся блоком. GPU p95
   измерен в двух повторах на предел.
   [Три предела возраста](HISTORY.md#arch1f8-tales26-probe-age-sweep-2026-12-04).
   Рабочий предел экспериментального Player — 96 кадров.
   При одновременном движении камеры, двери и блока Tales 26
   задержка у порога составила 5 кадров вместо 7 при пределе 64,
   а GPU p95 обновления и отрисовки остался в разбросе повторов.
   [Обычный Player и измерения](HISTORY.md#arch1f8-tales26-probe-age96-moving-camera-2026-12-04).
   Дальше сравнить с многолучевым эталоном и проверить контакт тени с поверхностью,
   шум и восстановление качества при
   появлении ранее закрытой поверхности. [Area Lights](https://pbr-book.org/4ed/Light_Sources/Area_Lights) ·
   [Spatiotemporal Variance-Guided Filtering](https://research.nvidia.com/labs/rtr/publication/schied2017spatiotemporal/).
3. **Ambient Occlusion.** Для Tales нужна отдельная поддержка контактного
   затенения окружающего света. Первый вариант — экранный GTAO.
   [Требования и критерии проверки](#arch1f8-screen-space-effects).

Для решения о поставке каждого этапа нужны контрольные кадры двух комнат
и прохода под уступом, линейная яркость в контрольных точках, число кадров
от изменения до устойчивого результата, GPU p95/p99 отдельно для прямых
теней, обновления проб и выборки, CPU-подготовка, ожидание и пиковая VRAM.
Параметры качества и пороги приёмки выбираются после базового замера.

<a id="arch1f8-forward-plus-and-rendering-research"></a>
##### Исследование Forward+ и новых техник рендеринга

После повторной сверки текущего освещения в оконном Player первый эксперимент
по оптимизации — адаптивное распределение лучей. [Проверка условий сравнения](#arch1f9-lighting).
Рабочая основа для сравнения — Forward
с ранним отсевом ламп по радиусу, точная DDA без аппаратного RT, история
мягких теней и приоритетная очередь GI-проб.

- **Forward+.** На Tales 26 измерены CPU-списки для 4 и 8 ламп,
  GPU-списки и кластеры по глубине для 8, 16 и 32 ламп, а также GPU-плитки
  для 64 и 128 ламп с малым перекрытием. GPU-сравнение включает построение
  списков и сверку PNG. Рабочий режим — Forward с ранним отсевом по радиусу.
  Перед включением GPU-списков проверить материалы с прозрачностью и
  обработку переполнения. Если вариант использует предварительный проход
  глубины, включить его в GPU p95/p99 вместе с построением списков.
  Сравнивать также CPU-подготовку и память.
  [Повторное использование слова индексов](HISTORY.md#arch1f8-tales26-light-word-reuse-2026-12-04) ·
  [Чтение списков отдельно от DDA](HISTORY.md#arch1f8-tales26-light-list-read-2026-12-04) ·
  [Маски и компактные списки](HISTORY.md#arch1f8-tales26-gpu-compact-light-lists-2026-12-04) ·
  [GPU-таймстемпы по этапам](HISTORY.md#arch1f8-tales26-forward-stage-timestamps-2026-12-04) ·
  [Замер с 64 и 128 лампами](HISTORY.md#arch1f8-tales26-wide-gpu-light-tiles-2026-12-04) ·
  [Замер GPU-списков на Tales 26](HISTORY.md#arch1f8-tales26-gpu-forward-plus-2026-12-04) ·
  [Forward+](https://doi.org/10.2312/conf/EG2012/short/005-008) ·
  [Clustered Deferred and Forward Shading](https://diglib.eg.org/items/6342d4d6-5220-4376-a5c6-a153058f4a3c).
- **Адаптивное распределение лучей для мягких теней и GI.** Для теней
  проверить перераспределение лучей из пикселей с устойчивой историей
  в полутень и области, где история отклонена по глубине и нормали,
  поверхность только появилась или окклюдер сдвинулся. Для GI проверить
  распределение выборок между затронутыми и видимыми пробами при бюджете
  1024 луча на кадр и рабочем пределе возраста в 96 кадров. Измерить
  фактический максимальный интервал обновления при постоянном движении.
  На Tales, сид 26, с восемью лампами и движением камеры, двери и блока
  сравнить с рабочим профилем при одинаковом суммарном бюджете лучей.
  Снять GPU p95/p99 отдельно для теней и обновления проб, число
  трассировок и стоимость обхода DDA. Сверить ступени и шлейф полутени,
  кадры до 90% перехода GI при открытии двери и выключении лампы,
  остаточный свет и протечки при закрытой двери. Для контроля качества
  использовать восемь фиксированных лучей для теней и полный пересчёт
  для GI. [Variable Rate Ray Tracing на SIGGRAPH 2026](https://www.advances.realtimerendering.com/s2026/index.html).
- **Split Radiance Cascades.** Собрать ограниченный прототип одного
  диффузного отскока с разреженными мировыми пробами и программной DDA.
  Проверить разделение вкладов по расстоянию попадания луча, более
  плотную пространственную выборку вблизи и более детальную угловую
  выборку вдали. В двух комнатах и под уступом сравнить с текущими
  пробами при сопоставимом бюджете лучей и оценить стоимость достижения
  сопоставимого качества. Измерить GPU p95/p99, VRAM, отклик на движение
  двери и блока и протечки через тонкие стены. Проверить вклад крыши,
  скрытой камерой. [Авторы Split Radiance Cascades](https://arxiv.org/abs/2607.20384).
- **Видимость и геометрия на GPU.** На маршруте с подгрузкой чанков
  измерить CPU-подготовку команд, число вызовов отрисовки и повторную
  обработку непрозрачных фрагментов. Если существенна стоимость CPU,
  сравнить обычный Forward и Vulkan indirect draw с отсечением чанков
  на GPU. Проверить в оконном Player на тех же чанках, экземплярах
  и ракурсах, сверить кадры, CPU-подготовку, GPU p95/p99 и память.
  Геометрия скрытой крыши должна остаться в DDA для теней и GI.
  Meshlets и visibility buffer исследовать при подтверждённой стоимости
  обработки геометрии или фрагментов. Учесть возможности Vulkan, выбор
  материалов, прозрачность, восстановление атрибутов в шейдере и цену
  дополнительного прохода.
  [Vulkan Multi-Draw Indirect](https://docs.vulkan.org/samples/latest/samples/performance/multi_draw_indirect/README.html) ·
  [Visibility Buffer](https://jcgt.org/published/0002/02/04/) ·
  [Vulkan Mesh Shader Culling](https://github.khronos.org/Vulkan-Site/samples/latest/samples/extensions/mesh_shader_culling/README.html).
- **Стохастический отбор источников.** Если на игровых сценах заметный
  вклад в один пиксель дают многие лампы, проверить общих кандидатов
  для пикселей плитки, фиксированное число выборок и проверку видимости
  через DDA. В сценарии с дверью сохранить точную оценку прямого вклада
  значимой лампы. Сравнить с текущим Forward при сопоставимом качестве
  на участке с перекрытием света. Снять GPU p95/p99 с построением
  кандидатов и измерить ошибку яркости, шум, шлейф, задержку отклика
  и свет у закрытой двери.
  [Stochastic Lighting in HypeHype](https://advances.realtimerendering.com/s2025/content/s2025_stb_lighting_v1.1_notes.pdf).
- **Временное масштабирование изображения.** Если кадр ограничен
  пиксельной отрисовкой, сравнить на Tales, сид 26, исходное разрешение
  и пониженное внутреннее разрешение с восстановлением до того же
  вывода, например через FSR на Vulkan. Подать глубину и векторы движения,
  согласовать перепроекцию с историей теней и рисовать HUD в разрешении
  вывода. При движении камеры сверить резкость ступеней и скосов,
  появление ранее закрытых поверхностей, полутень и шлейф. В GPU p95/p99
  включить восстановление изображения, отдельно снять обновление проб
  при том же бюджете и пиковую VRAM.
  [AMD FidelityFX Super Resolution](https://gpuopen.com/manuals/fidelityfx_sdk/techniques/super-resolution-upscaler/).

<a id="grove-light-roadmap"></a>
**Порядок работ по ландшафту и свету** · 21.12.2026 UTC

[Первое сравнение дальних проб](HISTORY.md#voxel-sky-26) завершено.
Штатные карты неба остаются основным режимом. [Дробное пропускание](HISTORY.md#canopy-sky-26)
доступно в экспериментальном варианте для дальних плоских поверхностей.
Далее проверить смешение на границе с точным расчётом и затенение
соседних поверхностей под несколькими кронами.
Ниже — остальные проверки выбранного профиля.

1. [Экранный GTAO и геометрический AO](HISTORY.md#gtao-26). Сравнение в роще
   при поворотах выполнено с рассеянием и без него. До выбора обычного профиля
   проверить ступени, углы, уход препятствия за экран и контакт с полом.
2. [Лучи между деревьями и согласование с дымкой](HISTORY.md#shafts-26).
   Далее проверить туман у воды, пыль в руинах, перекрытия у проёмов,
   фон без геометрии и стоимость уменьшенного разрешения.
3. [Мягкие тени при низком солнце](HISTORY.md#low-sun-26).
   [Построение карт неба](HISTORY.md#sky-orbit-26) проверено при повороте камеры.
   [Стоимость основного прохода на 0° и 15°](HISTORY.md#main-pass-26).
   [Формы затенения проверены потребителем](HISTORY.md#nom-prepared-content).
   Расширить замер на полный оборот и ночь.
   Отдельно проверить выход из диапазона общего обхода на движущемся
   солнце и длинную полутень у самого горизонта.
   Устранить тёмные треугольники под елями, проверить границы
   крон, стыки каскадов и устойчивость при повороте. Сохранить два каскада.
4. LOD2. Объединять совместимую дальнюю геометрию, проверить силуэты,
   стыки уровней, видимость и стоимость подготовки при подгрузке участков.
5. Воксельное непрямое освещение. Сравнить локальные отражения рассеянного
   света с текущими пробами, проверить утечки через тонкие стены, обновление
   изменённых ячеек и дублирование AO.
6. Пройти контрольные сцены днём, ночью при каждой луне и при обеих,
   в дождь и снег, внутри помещений и на границе с улицей.
7. После выбора качества профилировать CPU, GPU и показ на длинном проходе
   в густой роще с дождём. Цель на RTX 5070 Ti при 1440×960 и 120 Гц —
   120 FPS с p95 интервала показа до 8,33 мс при сохранении качества.
   Повторить с частотой монитора и без ограничения.

<a id="render-and-module-studies"></a>
**Связанные исследования** · 21.12.2026 UTC · До выбора итогового профиля качества

1. **Сглаживание.** Сохранить одинаковые кадры без фильтра и сравнить
   FXAA, SMAA, затем MSAA для геометрии Forward. Отдельно оценить TAA
   с векторами движения камеры, персонажей и ветвей, отбраковкой истории
   при смене LOD, вырезе кроны, телепорте и загрузке сектора. Сопоставить
   мерцание тонкой травы и граней блоков, резкость текстур, шлейфы дождя,
   границы GTAO и лучей на обороте 15° и коротких отрезках 1°. HUD рисовать
   после сглаживания. На одинаковом разрешении измерять GPU p50/p95/p99,
   память, задержку показа и стоимость сброса истории.
2. **Система частиц.** Сначала повторяемый эмиттер с сидом, лимитом живых
   частиц и временем жизни, инстансингом, отсечением и мягким пересечением
   по глубине. Сравнить подготовку на общем пуле CPU и GPU-симуляцию
   при равной видимой плотности. Проверить ветер, крышу, мокрые брызги,
   снег, искры, дым костра, пыль в лучах, ночную эмиссию, порядок
   полупрозрачности и стоимость наложения на объём. Сравнить с текущими
   режимами осадков. Исключить случайную запись частиц в карты теней.
   Измерить пропуски при достижении лимита, память и освобождение при выгрузке.
3. **Звук и физика.** Проверить пакетную композицию опциональных мостов
   Kul и Kton в Player по отдельности и вместе. Сравнить запуск без модулей,
   повтор сцены и Stop/Replace. Учитывать задержку, бюджеты голосов и тел,
   освобождение native-ресурсов. Измерить стоимость при том же профиле
   освещения. Не менять обычный профиль до приёмки.

[Контракт Kul](../audio/ECS_BRIDGE.md) · [контракт Kton](../physics/ECS_BRIDGE.md).
Адаптеры существуют. Проверку их подключения в игре вести отдельно от проверок модулей.

Aether предоставляет проходы, параметры и диагностику. Сценарии рощи, правила
агрегации вокселей и художественные профили остаются в Tales.

<a id="arch1f8-screen-space-effects"></a>
##### Ambient Occlusion и другие экранные эффекты

05.12.2026 UTC — для читаемости углов, ступеней и контактов объектов
в блочных сценах Tales в план включён Ambient Occlusion. Остальные
экранные эффекты вводить по результатам проверки на материале игры.

- **Ambient Occlusion (AO).** [Геометрический эталон](HISTORY.md#forward-volume-26)
  доступен в локальном объёме. [Первое сравнение](HISTORY.md#gtao-26) проведено с GTAO в Forward
  на глубине и нормалях видимых поверхностей. Короткие DDA-лучи использовать
  как геометрический эталон на выбранных контактах. Применять AO только
  к предусмотренной для него части окружающего освещения. На кадрах с AO
  и без него проверить стабильность прямого света и отсутствие двойного
  затемнения при включённом GI. На Tales, сид 26, проверить угол комнаты,
  ступени, порог и контакт движущегося блока с полом. Повторить при движении
  камеры и уходе окклюдера за экран. Сверить линейную яркость у контактов,
  ореолы у силуэтов, мерцание и шлейф.
  [GTAO](https://research.activision.com/publications/archives/atvi-tr-16-01practical-realtime-strategies-for-accurate-indirect-occlusion).
- **Экранные контактные тени.** Проверить короткие лучи по буферу глубины,
  если в сценах заметны пробелы в тенях у тонких деталей. Сравнить с текущими
  DDA-тенями на свету и у силуэта. Проверить, что тень не удваивается,
  а при выходе детали за экран сохраняется результат DDA.
- **Экранные отражения (SSR).** Оценить на отражающих материалах, если
  они понадобятся на игровых сценах. Проверить отражения при движении
  камеры и на границе экрана. Для луча без экранного попадания проверить
  плавный переход к отражению от окружения.
- **Экранный непрямой свет (SSGI).** Исследовать, если между GI-пробами
  теряется заметный локальный цветовой перенос. Сверить с DDA на цветной
  стене, у закрытой двери и под уступом. Учесть вклад скрытой геометрии
  из проб и проверить, что экранное дополнение не удваивает освещение.

Данные камеры и поверхностей переиспользовать между включёнными эффектами
по мере необходимости. Глубина и нормали нужны для AO, а векторы движения —
для вариантов с временным накоплением. Для каждого эффекта измерять GPU
p95/p99 с подготовкой входных буферов и фильтрацией, а также пиковую VRAM
при одинаковом разрешении. Сверять кадры в оконном Player с эффектом и без
него и сохранять контрольные кадры при движении камеры и объектов.

<a id="arch1f9-lighting"></a>
#### ARCH1f.9 — освещение улицы и интерьера

18.12.2026 UTC. Цель для обсуждения — с игровой камеры различить высоту
ступени, силуэт персонажа и открытый проход и днём, и ночью. Смена обзора
при входе в комнату не должна сама по себе освещать помещение.

**Что есть в исходниках.** Обычный [mesh-путь](../../TrueMoon.Aether.Runtime/Gpu/Vulkan/Shaders/mesh.frag)
выводит цвет без расчёта освещения. В локальном [Player](../../TrueMoon.Aether.Runtime/PlayerSession.cs)
для игрового снимка отдельно включается `ExperimentalGlobalIllumination`.
В [Forward с DDA](../../TrueMoon.Aether.Runtime/Gpu/Vulkan/VulkanDdaSnapshotLighting.cs)
есть прямой свет `PointLight`, история мягких теней и один диффузный отскок.
Рабочие параметры эксперимента — радиус соседства полутени 4, бюджет проб
1024 луча на кадр и предел возраста 96 кадров. [Лимит снимка](../../TrueMoon.Aether.Runtime/Rendering/Snapshots/RenderSnapshotData.cs)
составляет 8 активных ламп. До 128 ламп допускает отдельный режим измерений.
[Замер теней](HISTORY.md#arch1f8-tales26-runtime-soft-shadows-2026-12-04) ·
[Замер проб](HISTORY.md#arch1f8-tales26-probe-age96-moving-camera-2026-12-04).

В [пиксельном шейдере](../../TrueMoon.Aether.Runtime/Gpu/Vulkan/Shaders/mesh-gi.frag)
профиль с небом или направленными источниками начинает с нулевой освещённости.
Даже при выключенных лампах остаются видимость неба и прямые тени до границы
загруженной сетки. Пять направлений оценивают небо с весом по косинусу.
Каждый удалённый источник добавляет один луч для жёсткой тени или восемь
выборок по диску. История теней и отскок пока относятся только к лампам.
Без неба и направленных источников сохраняется единичная базовая яркость
[ARCH1f.8](HISTORY.md#arch1f8-runtime-gi-2026-12-03). Явный нулевой цвет неба
позволяет получить тёмную сцену без источников.

<a id="arch1f9-pipeline"></a>
##### Модульная настройка рендера в App

18.12.2026 UTC. В локальном Player введена [композиция Forward](../../TrueMoon.Aether.Runtime/RenderPipelineConfigurationExtensions.cs).
App фиксирует один профиль при запуске. Для сцены с мешами можно выбрать
исходный цвет, прямой свет, историю мягких теней и один отскок через пробы.
Порядок исполнения определяется зависимостями стадий. При прямом свете
без GI пропускаются размещение, обновление и выборка проб.

```csharp
using TrueMoon;
using TrueMoon.Aether.Player;
using TrueMoon.Aether.Runtime;
using TrueMoon.Aether.Runtime.Rendering;
using TrueMoon.Configuration;

using var app = App.Build(c => c
    .UseAetherRenderPipeline(p => p.UseDirectLighting()
        .UseSkyLight(new(0.13f, 0.15f, 0.25f))
        .AddDirectionalLight(new(-0.9f, 0.85f, 0.7f), new(0.49f, 0.47f, 0.68f), 0.085f)
        .AddDirectionalLight(new(0.92f, 0.68f, -0.58f), new(0.09f, 0.34f, 0.81f))
        .UseToneMapping(exposure: 1)
        .UseTemporalShadows()
        .UseProbeGi(rayBudget: 1024, ageLimitFrames: 96))
    .UseAetherPlayer(start, fonts));
```

Для [слоёв настроек](../core/CONFIGURATION_GUIDE.md#layered-configuration)
добавить `AetherRenderPipelineOptions.Schema` в профиль, вызвать
`UseLayeredConfiguration(profile).UseConfiguredAetherRenderPipeline()`
вместо прямой регистрации. Оба варианта работают с `UseAetherLocalRuntime`
и его оконной обёрткой. Повторная регистрация отклоняется. Без профиля
действует прежний флаг `ExperimentalGlobalIllumination`. Явный профиль,
включая `UseUnlit()`, приоритетнее флага. Внутренние измерительные настройки
PlayerProbe по-прежнему могут подменять профиль для контрольного прогона.

| Ключ в Aether:Rendering | По умолчанию | Условие |
| --- | --- | --- |
| DirectLighting | false | Включает прямое освещение с DDA. Обязателен для настроек света и вывода ниже |
| DynamicEnvironment | false | Брать небо и направленные источники из текущего снимка при наличии SceneEnvironment |
| SkyLight | null | Линейный RGB неба для открытой горизонтальной поверхности |
| DirectionalLights | [] | До четырёх источников сверх лимита ламп. TowardLight направлен от поверхности к источнику, Y вверх. LinearRgb задаёт цвет и силу, AngularRadius — радиус в радианах от 0 до 0,25 |
| Exposure | 1 | Линейный множитель в диапазоне (0, 256] до вывода |
| ToneMapping | false | Выше 0,6 по максимальному каналу плавно сжимает все три компоненты общим множителем до кодирования sRGB. HUD компонуется отдельно |
| TemporalShadows | false | Нужен DirectLighting и ненулевой радиус тени лампы для накопления |
| ProbeGi | false | Нужен DirectLighting |
| ProbeRayBudget | 1024 | Минимум 576 для одной пробы при 64 направлениях и восьми лампах |
| ProbeAgeLimitFrames | 96 | Ноль отключает ограничение возраста, планировщик учитывает достижимый интервал |

<a id="arch1f9-dynamic-environment"></a>
В `1.2612.18.4-alpha` динамическое освещение подключается через App.

```csharp
using var app = App.Build(c => c
    .UseAetherRenderPipeline(p => p.UseDynamicEnvironment().UseToneMapping())
    .UseAetherPlayer(start, fonts));
```

Перед извлечением снимка игра добавляет на одну сущность мира
`SceneEnvironment` из `TrueMoon.Aether.Runtime.Rendering` и обновляет её
через `world.SetComponent`. Компонент содержит линейный RGB неба и четыре
необязательных `DirectionalLight`. Направления мировые, `null` выключает
слот. Компонент целиком заменяет статические небо и направленные источники,
сохраняя лампы, экспозицию и компрессию. При удалении компонента
возвращается исходный профиль. Два компонента в снимке отклоняются.
Переходы, время и положение светил вычисляет игра. [Суточная проверка](HISTORY.md#arch1f9-dynamic-2026-12-18)
выполнена в одном оконном PlayerProbe.

Дальше подключать каждую новую стадию через расширения App и типизированный
профиль. Указывать зависимости, входные и выходные буферы, владельца ресурсов
и стоимость отключённого режима. Проверять повторное создание поверхности,
resize и освобождение истории. Произвольные пользовательские GPU-проходы
и перестройка графа на лету остаются открытыми вопросами.

##### Дальнейшее развитие света

**Порядок работ для обсуждения.** API новых эффектов, бюджеты и включение в
поставку остаются открытыми. Aether отвечает за источники, материалы,
видимость и вывод. Игра задаёт время, погоду, состояние ламп и художественные
настройки. Видимость для NPC вычисляет симуляция независимо от камеры и
качества графики.

1. **ARCH1f.9a. Контрольный прогон и цвет.** Повторить в оконном PlayerProbe
   [маршрут](#arch1f7-orthographic-camera) и тест двух комнат с выключенными
   и включёнными лампами. Сохранить исходные кадры для обратной совместимости.
   На этом профиле сравнивать [бюджеты лучей](#arch1f8-forward-plus-and-rendering-research).
   Для нового освещаемого материала проверить раздельные вклады неба, прямого
   света, отскока и собственного свечения. Использовать линейный цвет до
   композиции, фиксированную экспозицию, затем тональную компрессию и одно
   кодирование в sRGB. Проверить светлую стену у лампы и детали в тени.
   Сохранить [вывод старых материалов](RENDERING_CONTRACTS.md#color) и цвета HUD.
2. **ARCH1f.9b. Открытое небо и помещение.** [Первые шесть профилей и контрольные пары](HISTORY.md#arch1f9-outpost-2026-12-18)
   проверены на одной камере без ламп. Далее измерить стоимость неба, жёсткого
   и мягкого источников по отдельности и вместе на маршруте. На стыке участков
   сверить с расширенной областью окклюдеров, включая низкое солнце.
   Скрытая камерой крыша продолжает закрывать свет. Физически снятая крыша
   открывает небо. Сравнить закрытую и открытую дверь, погашенную и горящую
   лампу, в том числе при отключённых пробах. Светящийся материал фонаря
   виден сам, освещение соседних поверхностей задаёт отдельный источник.
   Для двух направленных источников проверить в движении две раздельные
   тени персонажа и читаемость ступеней в области их пересечения.
3. **ARCH1f.9c. Контакты и атмосфера.** На стабильном освещении проверить
   [GTAO](#arch1f8-screen-space-effects) под ногами и на ступенях отдельно
   от теней и GI. Затем сравнить варианты воздуха ниже. Списки Forward+,
   SSR и SSGI остаются самостоятельными исследованиями со своими условиями.

<a id="screen-precipitation"></a>
##### Экранные осадки в Forward

[Прототип и границы проверки](HISTORY.md#precipitation-26) ·
[сценарии потребителя](../../../../TrueMoon.Tales.Game/docs/design/terrain-materials/Precipitation.md).

В сцене с захватом окружения можно задать
[ScreenPrecipitation](../../TrueMoon.Aether.Runtime/Rendering/ScreenPrecipitation.cs)
через `SceneEnvironment.Precipitation`. Отсутствие значения выключает
проход. Игра задаёт центр и размеры области, зерно, тип осадков, высоту
и прямоугольник крыши. Внутреннюю область можно отдать пространственным
частицам. Камера ортографическая с ненулевой проекцией горизонтальной
плоскости. Вариант с историей теней и перспективные камеры пропускают проход.

[Проверены](HISTORY.md#wind-26) снос по XZ на единицу падения и размер
частиц. Проверить плавный обмен частицами на границе ближней области,
ввод скорости падения, частоты появления и цвета от игры. Для нескольких крыш и этажей
сравнить текстуру верхних поверхностей и запросы к [воксельной сетке](#voxel-lighting).
Сохранить привязку к миру и сравнить при одинаковой видимой плотности
на двух масштабах и в непрерывном движении. При необходимости нескольких
сред согласовать порядок с [объёмным рассеянием](#arch1f9-volumetric-light).

После [проверки mip и просвечивания](HISTORY.md#leaf-sun),
[масштабирования групп](HISTORY.md#crown-groups) и
[прохода глубины масок](HISTORY.md#mask-depth) измерили
[вызовы фрагментного шейдера](HISTORY.md#gpu-visibility-26).
[Измерили первый проход хвои](HISTORY.md#mask-stages-26).
[Проверили покрытие и причины переходов к DDA](HISTORY.md#sun-focus-26).
[Сравнили 8 и 2/4/8 лучей на скользящих углах](HISTORY.md#sun-adaptive-26).
Сравнить раздельное размещение каскадов для объёмного света и поверхностей
с общей проекцией по видимым объектам. Проверить затраты дополнительных карт,
границы теней на снегу и хвое. [Проверены движение камеры с шагом 1°,
ветер и движение солнца](HISTORY.md#sun-motion-26). Сохраняем адаптивную
выборку как перспективную оптимизацию. [Проверены плавные веса и минимум
четыре](HISTORY.md#sun-weights-26). [Проверили возврат 4→8 и лучевой
эталон](HISTORY.md#sun-blend-26). [Проверили ограничение 4→8 по
просвечиванию](HISTORY.md#sun-thin-26). [Разобрали фильтр каскадов
и время GPU](HISTORY.md#sun-angles-26). [Внедрили подбор центра карт неба
и проверили ограничения проекции](HISTORY.md#sky-center-26).
[Упростили фильтрацию узкой полутени и уточнили тени на бликах](HISTORY.md#penumbra-26).
[Проверили засветку на 21° и обход по строкам](HISTORY.md#solar-reflection-26).
[Измерили группы, чтение вершин и точные пересечения на 12–23°](HISTORY.md#dda-packet-26).
[Проверили отсечение до чтения вершин и повторы по X/Z](HISTORY.md#dda-cull-26).
[Проверили кеш меток, стоимость CPU и интервалы показа](HISTORY.md#dda-cache-26).
[Проверили перенос геометрии и частичную запись буфера](HISTORY.md#dda-stream-26).
[Сравнили раздельные буферы на повторных переходах](HISTORY.md#dda-resident-26).
[Сравнили три схемы адресации треугольников](HISTORY.md#dda-address-26).
[Сравнили перевод ссылок и интервалы показа на 10939 и 11122](HISTORY.md#dda-packed-26).
Для следующих опытов взять общий буфер MaskSunCull как контроль.
Отделить начальные пики сбора сцены и подготовки света от записи
команд Vulkan после прогрева. Сопоставить длинные ожидания fence
с метками GPU, очередью окна и копированием текстуры на длинном пути.
Отдельно оценить повторы между слоями Y.
Оценить границы бликов при смене материала и ширины солнечного диска.
Отдельно проверить устойчивость
четырёх направлений на подвижной границе тени при 190–192° вечером
и при 230–231° в дождь.
До приёмки оставить новый
центр и адаптацию опциональными.
По [интервалам показа](HISTORY.md#frame-path) проверить в живом Player
перекрытие кадров и задержку ввода, разбить пики времени сбора снимка.
После [проверки адаптивной области](HISTORY.md#dda-domain) изолировать
стоимость выхода за границы локальной проекции неба при удалении камеры
и проверить поведение сетки при многократном развороте на одном участке.
Отдельно оценить повторное использование буферов при смене числа диапазонов.
Проверить сочетание с будущим
сглаживанием, стабильность отдельных областей атласа и движение источника
просвета относительно поверхностей в сухую погоду.

<a id="hybrid-visibility-gi"></a>
##### Гибридное освещение и определение видимости

**Архитектура принята к реализации 23.12.2026 UTC.** Рабочий путь — Forward.
Общий принцип — отделить выбор видимой поверхности от дорогой оценки света,
а подробные меши камеры от геометрии, участвующей в освещении. Изменяемые
мировые данные принадлежат сессии, экранные — конкретному виду и поколению
поверхности. Aether отвечает за ресурсы, зависимости проходов, диагностику
и выбор реализации через конфигурируемый пайплайн App. Игра задаёт данные
мира, профили качества и сценарии. Новые публичные методы пока не утверждены.

Целевой поток кадра — снимок сцены и версии геометрии → видимость →
материал видимой поверхности → прямой свет и тени плюс непрямой свет из
мировых проб → контактные и экранные уточнения → рассеяние в атмосфере →
тональная компрессия, сглаживание и композиция UI. Уточнить положение каждого
фильтра с учётом линейного цвета и истории. Два каскада солнца сохранить.
Отделить вырезанные по альфе поверхности от полупрозрачных, осадков и UI.
Не учитывать одну и ту же окклюзию дважды.

После [разбора записи команд](HISTORY.md#record-26) проверить кеш разрешённых
ресурсов в Resolve и повторное использование неизменяемых команд. Проверять
смену слота, поколения устройства, ревизии привязок, мешей и карт материала.
Кешировать только при подтверждённой выгоде без Vulkan Validation. Отдельно сопоставить
передачу в окно через CopyTexture с прямой композицией Vulkan.
Сохранить контроль MaskSunCull, границы прогрева и метки ожидания GPU.
Далее завершить сравнение видимости по ID с Deferred, объединить разреженные
страницы геометрии света, подключить DDGI на потоковой карте. После этого
вернуться к параллельной записи и асинхронному обновлению света с кешами.
Выбор конкретных алгоритмов и смена штатного профиля зависят от измерений.

Порядок экспериментов уточняет существующие ARCH1f.8–10. Сравнение на каждом
шаге включает стоимость подготовки, выдачи команд, памяти и полного кадра
вместе с дополнительными проходами. Новый вариант остаётся опциональным,
пока его выигрыш и визуальная устойчивость не подтверждены.

| Этап | Задача и критерий |
|---|---|
| 1 | [Глубина масок на обратном пути](HISTORY.md#return-masks-26). Контроль для дальнейших сравнений — MaskDepth без перестановки. Проверить ещё сухую сцену и зум перед изменением обычного профиля. |
| 2 | [Сопоставили запуски шейдера и прошедшие образцы](HISTORY.md#gpu-visibility-26). [Замеры глубины, ID и освещения](HISTORY.md#mask-stages-26). Для строгого подсчёта повторов сверить карту уникальных пикселей с финальной глубиной сцены. |
| 3 | [Маски с повторной растеризацией](HISTORY.md#gpu-visibility-26). Сравнить с чтением атрибутов по ID в экранном проходе и Deferred с G-buffer. Оценить полный кадр, трафик, память и совпадение цвета, глубины и силуэтов. |
| 4 | [Разреженные страницы вокселей](#voxel-lighting) для геометрии освещения. Хранить плотность листьев отдельно от жёстких стен. Инвалидировать изменённые страницы и зависимые пробы на стыках. Скрытая камерой крыша сохраняет тени. |
| 5 | Перенести существующие DDGI-пробы на потоковый ландшафт. Один диффузный отскок, видимость при интерполяции, перенос и классификация проб, ограничение возраста. Проверить прохождение света через дверь и утечки через тонкие стены. |
| 6 | Два уровня кеширования. Стабильный мировой кеш переиспользовать при поворотах. Экранный уточняет близкие детали, сбрасывается при смене вида, размера, разрыве глубины и изменениях нормали. Уточнения SSGI сравнить отдельно. |
| 7 | [Split Radiance Cascades](#arch1f8-software-gi) сравнить с DDGI при равной цене и при равном качестве. Проверить дальние вкладчики за пределами кадра и шум движения. |
| 8 | Сравнить программный DDA, воксельный обход и Vulkan Ray Query при наличии возможностей устройства. Включить в цену обновление структур ускорения и память. Сохранить программный путь. |
| 9 | Связать непрямой свет с объёмным рассеянием и погодой. Сверить затухание, цвет, лучи и отсутствие двойного вклада неба в помещении и снаружи. |
| 10 | Профили качества по возможностям устройства. Проверить 60/120 Гц и снятое ограничение, CPU/GPU p50/p95/p99, пики подгрузки, время показа и задержку ввода. Целевой бюджет на 120 Гц — 8,33 мс, частоту определяет профиль. |

**Visibility Buffer.** Для экранного восстановления сохранить R32_UINT с нулём для
фона и ссылкой на таблицу треугольников кадра, отдельно глубину. Прямая
индексация требует границ и проверки переполнения. Сохранять таблицу мешей,
диапазонов, экземпляров и материалов до завершения работы слота. На первом
проходе учитывать деформацию, маску, вырез вокруг героя и правило равной
глубины. На втором восстанавливать позицию, UV, нормаль и градиенты текстур,
включая границы примитивов. Проверить трипланарное смешивание, мипы, ветер,
LOD и смену ресурсов. Учитывать стоимость и непрозрачных объектов перед хвоей.
Для несовместимых материалов оставить Forward.

**Адаптивные лучи** проверять параллельно с этапами 2, 5 и 7.
[Начальный тест Vulkan](HISTORY.md#return-masks-26) оценивает пространственное
уточнение. Далее сравнить с фиксированными 2/4/8 лучами, с перераспределением
при равном суммарном бюджете и временной историей. Давать приоритет полутени,
новым поверхностям и движению препятствий. Сбрасывать историю на изменении
света, контролировать худший пропуск тонкой геометрии, шлейф, задержку
реакции и максимальный возраст GI. Бюджет проб и число лучей на пиксель
измерять раздельно.

<a id="voxel-lighting"></a>
##### Воксельное освещение — эксперимент с видимостью неба

[Проверено ограниченное окно на CPU](HISTORY.md#voxel-sky-26).
Для следующего этапа ввести источник данных для разреженной мировой решётки.
Вход — снимки изменившихся трёхмерных областей, координаты, размеры,
заполнение и версия. Генератор, биомы и правила контакта остаются у игры.
Учесть несколько интервалов в колонке, скосы, тонкие преграды и проёмы.
Отделить статическую занятость от направленной видимости и текущей энергии
источников. Проверить пересчёт освещённости при смене неба без перестройки
занятости. Сохранить тени динамических объектов и оба каскада.

Сохранить независимое включение оценки видимости неба вдали. Ближняя
зона, границы преград и промахи кэша используют штатный путь. Вынести выбор
масштаба, радиусов от точки интереса, перекрытия зон, бюджета обновлений и
памяти в профиль. Привязка сетки к миру должна переживать поворот
ортографической камеры. Проверить фильтрацию без переноса света сквозь стены,
инвалидацию тени за дверью, запоздалый результат после выгрузки и повторное
использование страниц. Измерить долю точных запросов, возраст проб и время
обновления вместе с GPU p50/p95 на [маршруте игры](../../../../TrueMoon.Tales.Game/docs/design/terrain-materials/VoxelLighting.md).
Оставить штатную реализацию по умолчанию.

<a id="arch1f9-volumetric-light"></a>
##### Объёмный свет — нужен ли отдельный проход

[Первый путь C в Forward](HISTORY.md#forward-volume-26) работает внутри
материала. [В роще проверены B и C](HISTORY.md#shafts-26) при одинаковой
высотной плотности. Проверить пыльный проём с движущейся дверью,
перспективу, фон без геометрии и
прозрачные объекты. Сравнить полное разрешение с интегрированием на
более редкой сетке, раздельно оценить утечки, полосы и стоимость.
Сохранить возможность выключить эффект и вернуть прежние кадры.

Гипотеза для ARCH1f.9c — при косом свете в пыльном проёме важно увидеть
границу луча и её движение за дверью. Для чистого воздуха оставить эффект
выключенным. Во всех вариантах сохранить камеру, освещение поверхностей
и экспозицию. Для B и C задать одинаковый профиль плотности среды.

| Вариант | Что проверяем |
| --- | --- |
| A. Чистый воздух | Контроль без дополнительных проходов и выделений под объём. Сохраняются световое пятно на полу, тени и читаемость пути |
| B. Дымка | Ослабление по длине пути и высоте с заданным цветом дымки. Достаточно ли этого для разделения планов на улице |
| C. Локальное однократное рассеяние | Одна ограниченная область пыли или тумана и один источник. Видно ли из изометрии, как стена, дверь и движущийся объект перекрывают луч внутри среды |

Для C пройти по отрезку луча камеры внутри области до первой видимой
непрозрачной поверхности или выхода из среды. В ортографической проекции
начала лучей различаются, направления параллельны. Проверить и перспективу.
Плотность привязать к миру. В точках вдоль луча проверять видимость источника
по геометрии света, включая скрытую крышу. Тень на полу не описывает тень
в воздухе. Смешивать в линейном пространстве до тональной компрессии
`C = T × Cповерхности + Lрассеяния`, где T — пропускание среды. При нулевой
плотности получить A. Отдельно проверить прозрачные поверхности на их
глубине и HUD поверх готовой сцены.

Дополнительный опыт для C с [воксельной сеткой](#voxel-lighting) —
сравнить точные проверки источника с выборкой направленной видимости
и уточнением у преград. Пропускать интервалы лишь при подтверждённом
отсутствии среды. Пустая ячейка геометрии может содержать туман.
Плотность среды и видимость источника хранить отдельно. Исключить
повторный учёт дымки на том же отрезке. Проверить сквозной луч у двери,
стоимость обновления и кадр при отключении каждого эффекта по отдельности.

Начать без накопления истории. Сравнить расчёт в полном разрешении с расчётом
в половинном по каждой оси и восстановлением по глубине. Сетку по объёму камеры (froxels)
рассматривать при множестве пересекающихся областей или источников, если
стоимость повторных проверок видимости ограничивает кадр. При добавлении
истории проверить сброс на смене камеры и шлейфы от движущихся ламп.
[Рассеяние в среде, PBRT](https://pbr-book.org/4ed/Volume_Scattering/Volume_Scattering_Processes) ·
[Объёмный туман и ограничения временного фильтра, Epic](https://dev.epicgames.com/documentation/en-us/unreal-engine/volumetric-fog-in-unreal-engine).

**Критерий выбора.** Через [PlayerProbe](SCENARIO_TESTING.md) снять на
одинаковых тиках PNG и JSON с параметрами, линейной яркостью и временем
кадра. На Tales 26 проверить улицу, ступени и уступ, в двух комнатах —
проём и тонкую стену. Повторить в движении и при смене масштаба. Проверить
контраст силуэта и кромки ступени, протечки при закрытой двери, ореолы,
мерцание и задержку после выключения лампы. Сравнить GPU p95/p99 всего
кадра и отдельно подготовку глубины, расчёт среды и восстановление,
CPU-подготовку и пиковую VRAM при одном разрешении на одном GPU.
До сравнения зафиксировать допустимую добавку к времени кадра по замеру A.
Оставить C опцией только для сцен, где эффект различим с игровой камеры,
сохраняет читаемость и укладывается в бюджет. Иначе выбрать A или B.

<a id="arch1f10-material-maps"></a>
#### ARCH1f.10 — карты освещаемых материалов

18.12.2026 UTC. В `1.2612.18.3-alpha` для процедурного меша реализован
[контракт BaseColor и Normal](RENDERING_CONTRACTS.md#lit-material).
[Проверены шесть пар кадров](HISTORY.md#arch1f10-material-patch-2026-12-18)
в [Forward](#arch1f9-pipeline). В `1.2612.18.4-alpha` добавлены
[поворот и сдвиг UV0 на экземпляр](RENDERING_CONTRACTS.md#instance-uv).
В `1.2612.18.5-alpha` работают [ORM и маска Emissive](RENDERING_CONTRACTS.md#lit-surface).
[Суточное сравнение](HISTORY.md#arch1f10-surfaces-2026-12-18)
закрывает первый процедурный пример. Открыты импорт, редактор, Replace,
фильтрация и проверки на большом ландшафте.

В `1.2612.18.10-alpha` проверена [трипланарная проекция](RENDERING_CONTRACTS.md#terrain-projection)
на процедурных мешах. [История измерений](HISTORY.md#terrain-projection-2026-12-18).
После [сравнения видимости солнца](HISTORY.md#sun-maps-2026-12-18)
отдельно проверить стоимость лучей неба, раннее отсечение невидимых
фрагментов и фильтрацию палитры вдали.

1. Распространить версионированное описание освещаемого материала, семантику
   карт и проверку зависимостей на импорт и Replace.
   Сохранить старые unlit-материалы. BaseColor декодировать из sRGB один раз,
   умножать на цвет материала и оттенок экземпляра в линейном пространстве.
   Для отсутствующих карт использовать белую основу, плоскую нормаль и
   константы материала. Отсутствие заявленного ресурса диагностировать.
2. Для граней с разрывами UV сравнить восстановление базиса по производным
   с хранением касательной и знака в импортированном меше. Проверять
   зеркальные UV, вырожденные треугольники и неравномерный масштаб. Normal
   читать как линейные данные в касательном пространстве с явным знаком Y.
   Возмущённая нормаль меняет освещение. Смещение лучей, отсечение обратных
   граней и геометрия для теней используют геометрическую нормаль.
3. Расширить проверку ORM и Emissive на лампу, два направленных источника
   в движении и пробы GI. Изолировать вклад AO при выключенном небе и
   отскоке, проверить прямой свет и свечение при смене экспозиции.
   При добавлении GTAO проверить двойное затемнение углублений.
4. Проверить повтор UV, выбор области атласа на экземпляр, фильтрацию,
   mip-уровни с нормализацией нормалей и отсутствие протечки соседних тайлов.
   Приёмка в PlayerProbe включает куб, скос, ступень, боковины разной высоты
   и шов двух участков. Сравнить однотонную основу, BaseColor, Normal и ORM
   по отдельности и вместе. Измерить память, загрузки, число привязок,
   время GPU и освобождение ресурсов при замене материала и выгрузке.
5. [Первая проверка отсечения и покрытия в Player](HISTORY.md#mesh-visibility-2026-12-18)
   прошла на фиксированной камере. Для отдельных мешей добавлен
   [локальный просвет](RENDERING_CONTRACTS.md#camera-cutaway),
   [проверенный на двух масштабах](HISTORY.md#camera-cutaway-2026-12-18).
   Для блочных мешей доступен [контурный свет](RENDERING_CONTRACTS.md#box-rim).
   Сравнить полную и сокращённую выборку
   на 600 и 5000 экземплярах по числу draw, байтам снимка, CPU и GPU.
   Повторить при повороте камеры и смене масштаба, проверить Replace,
   второй backend и стоимость discard на полностью непрозрачной сцене.
   Для мелких деталей на блоках замерить повторное использование меша,
   материалов и стоимость видимых экземпляров вблизи и на удалении.
   Сравнить отсечение и группировку по участкам. Состав набора и
   размещение по биому определяет игра. Решение о новом API для групповой
   отрисовки принять после замеров.
6. [Минимальная видимость неба на меше](RENDERING_CONTRACTS.md#mesh-sky-visibility)
   проверена в динамическом дневном освещении. Проверить на наклонных
   нормалях, при лунном свете, в помещении и с непрямым светом GI.

<a id="arch1g-model-assets"></a>
### ARCH1g. Импорт и загрузка ассетов моделей — план исследования 2026-11-07

Состояние на 19.11.2026. **Ограниченный glTF2/GLB CPU producer g.1 завершён** —
[source capture](#arch1g1a-source-capture), [isolated parser](#arch1g1b-isolated-import),
[persistent IDs/atomic ledger](#arch1g1c-subasset-ledger). [Текущий контракт](MODEL_SUBASSET_LEDGER.md).
AssimpNetter/Assimp6.0.5 в отдельном Windows x64 worker; producer-local authoring
sidecar хранит complete candidate+ledger checkpoint. Срезы g.2a–j проверили
доставку точных ревизий через Nom, запуск и Replace на GPU, наблюдение за
исходниками. [g.2k](#arch1g2k-editor-model-imports) добавил статусы и допуск Build,
[g.2l](#arch1g2l-editor-reimport) — реимпорт выбранной модели,
[g.2m](#arch1g2m-persisted-model-selection) — восстановление выбора,
[g.2n](#arch1g2n-project-model-catalog) — каталог моделей проекта,
[g.2o](#arch1g2o-place-catalog-model) — добавление в сцену. Выбор меша и материала
размещённого экземпляра ведётся в [ED4i](EDITOR_PLAN.md#ed4i-render-components).
Владелец — engine/content; общие render contracts f.1/f.2 не переносятся в storage.

[Research7.11.2026](MODEL_IMPORT_RESEARCH.md#decision-2026-11-07) и
[исходный captured contract](MODEL_IMPORT_CAPTURE.md#capture-v1) сохраняют свои даты,
профили и проверки. Historical broader format/performance questions ниже не обещают
current SLA, другие форматы, GPU или release readiness. Детали/проверки у владельца
в этом плане; общий PLAN только ссылается на них.
| Этап | Результат и зависимости | Критерий завершения |
| --- | --- | --- |
| ARCH1g.0 | Исследование форматов, importer libraries и content pipeline; доступно до f.3/4 | Матрица вариантов по возможностям, лицензиям/redistribution, managed/native зависимостям, поддержанным OS/RID, determinism и стоимости. Decision record выбирает ограниченный первый profile, явные unsupported cases, численные budgets и протокол измерений; определены fixtures и план прототипа |
| ARCH1g.1 | После g.0: ограниченный CPU importer prototype вне tick/render loop | Лицензированные fixtures дают ожидаемые geometry/slots/transforms/dependencies и stable canonical revisions; повторный import воспроизводим. Corrupt/oversized/missing/unsupported inputs и cancel не публикуют частичный manifest; limits проверены до крупных allocations |
| ARCH1g.2 | После g.1: captured asset inputs, build artifact/delivery и Runtime activation; визуальный consumer требует f.3/4 | Изменение model/dependency/import settings меняет captured build; complete immutable manifest и bytes доступны child без Game.Logic в Editor. Source/published/fresh-package load, reload/delete/cancel/Stop/Replace ownership проверены; actual native render proof отдельно от CPU import |

Вопросы ARCH1g.0:

- Сравнить glTF/GLB как кандидата первого профиля с OBJ/FBX и другими вариантами.
  Уточнение2026-11-07: выбран low-level AssimpNetter6.0.5 для Editor/build import;
  captured proof — static GLB/glTF+BIN/OBJ+MTL, FBX остаётся experimental. Runtime
  должен получать engine artifacts, production format/unsupported policy ещё закрыть.
- Разделить source model, import settings, generated mesh/material/texture assets
  и scene/prefab instances. Определить stable AssetId при reimport/rename, exact revisions,
  dependency closure и происхождение данных; paths не становятся runtime handles.
- Зафиксировать axes/units/handedness, winding, index widths, node hierarchy и transforms,
  material-slot mapping, bounds, instancing. Для normals/tangents/UV/textures/PBR,
  animation/skinning/morphs/compression/extensions выбрать поддержку либо явную policy
  отказа/сохранения. Текущий position-only opaque-unlit profile не расширяется молча.
- Описать dependency resolution для embedded/external buffers и textures: разрешённые
  roots/URIs, missing files и недопустимые внешние обращения; remote delivery — отдельное
  решение. Выбрать limits для input/decompressed bytes, vertices/indices/nodes/depth,
  dependency count, temporary/resident memory и concurrent imports; оценить worker isolation.
- Согласовать source watcher/build capture с model dependencies и import settings,
  cache invalidation, artifact retention, validation до World publication и preparation
  через существующих resource owners. Наличие managed source watcher не считается
  готовым asset watcher; no IO/decode/import/DI resolution в simulation query.
- Выбрать небольшой воспроизводимый набор fixtures с разными slots/hierarchy/units,
  повторным использованием mesh и повреждёнными dependencies. Измерить import time,
  peak memory, artifact size и upload cost на заявленном workload; SLA до замеров не обещать.

Результат исследования — decision record, схема source→import→artifact→CPU manifest→
leases/preparation→render snapshot, перечень ограничений и конкретный g.1 prototype.
Общие importer/content contracts принадлежат TrueMoon; конкретные модели, игровые
правила и лицензированные assets — приложению/TrueMoon.Tales. Asset browser и inspector
UX потребуют отдельного прикладного Editor шага после определения engine contracts.

Принято2026-11-07: [captured import v1](MODEL_IMPORT_CAPTURE.md) задаёт32files,
16MiB/file и32MiB/closure,128MiB cumulative read,64meshes,65536vertices/mesh,
4096nodes/instances,64depth,8MiB detached payload; native worker —512MiB committed
memory,1active/0queued, finite≤30s deadline, kill+actual exit перед release. Stable
SourceId/subasset ledger не зависит от content revision; rename/restore требуют
explicit mappings, publication atomic по generation. Числа — bounded research profile,
не latency SLA; существующие f.1/2 budgets не расширяются.

G.0 format policy и CPU g.1 завершены в ограниченном glTF2/GLB профиле через
[g.1a](#arch1g1a-source-capture), [g.1b](#arch1g1b-isolated-import), [g.1c](#arch1g1c-subasset-ledger).
Следующий g.2: Nom/build/runtime captured bytes, complete manifest и activation;
прочие форматы, GPU/Editor preview и release gates остаются отдельными проверками.

Storage boundary2026-11-07: persistent catalog/bytes/snapshots принадлежат
[самостоятельному TrueMoon.Nom](../nom/PLAN.md#nom-own-queue) вне Aether. Пользователь
утвердил полную замену LiteDB собственным KV/CAS хранилищем; [решение](../nom/STORAGE_DESIGN.md#nom-own-store-2026-11-07)
и detailed NOM0–NOM7 ведутся только у Nom. NOM2 переключил App/catalog на свой KV; далее NOM3. G.1 владеет
import/decode/CPU validation, g.2 — consumer/build/runtime integration. Engine f.3/f.4
не получают новой зависимости; публичные render contracts не переносятся в storage.

<a id="arch1g1a-source-capture"></a>
#### ARCH1g.1a — App/IFactory и handle-verified model source capture

Реализован и проверен первый законченный срез g.1, 17.11.2026: optional Tooling factory создаёт
caller-owned одноразовый capture. Он автоматически собирает glTF/GLB+BIN либо
OBJ+MTL, фиксирует ancestor/file handles без delete/write sharing для файлов,
проверяет reparse/final paths и повторно SHA перед возвратом immutable bytes.
Budgets: максимум32files/16MiB file/32MiB closure, JSON depth64/131072tokens,
OBJ/MTL line4096UTF8bytes, raw name1024chars/normalized path256UTF8bytes,
directory depth128; request может только снизить
file/count/closure limits. Relative local names без parent/URI/percent/device aliases;
case collisions, duplicate JSON properties и неподдержанные texture/extensions
дают явный отказ. SourceId явный и persistent; source revision не canonical mesh key.
Метод захвата не декодирует geometry и не публикует ledger/artifacts.

Проверены оба App DI, lazy/no-IO registration, deterministic dependency bytes/revision,
missing/unsafe/reparse/locked inputs, limit boundaries, malformed GLB/JSON/UTF8,
cancel/Dispose/single-use и отсутствие handles после всех outcomes. Source D/R и
fresh isolated Tooling consumer; SDK/TFM/features общие. 54new cases, Aether3608/Editor1507 tests каждый D/R; 8profiles/40groups/272assertions, 11packages, Version1.2611.17.2-alpha. [API/границы](MODEL_SOURCE_CAPTURE.md), [проверки](HISTORY.md#arch1g1a-2026-11-17), [SHA](MODEL_SOURCE_CAPTURE_RESULTS.json). Native Assimp, semantic
subasset matching, CPU candidate+ledger transaction, Nom/build/runtime delivery
остаются следующими срезами g.1/g.2. Общий g.1 не объявляется завершённым.

<a id="arch1g1b-isolated-import"></a>
#### ARCH1g.1b — isolated Assimp worker и validated CPU candidate

Реализован и проверен 17.11.2026. [API/format policy/ownership](MODEL_IMPORT_WORKER.md),
[фактические команды и scope](HISTORY.md#arch1g1b-2026-11-17), [manifest/SHA](MODEL_IMPORT_WORKER_RESULTS.json).
Optional App/typed factory в Tooling; отдельный непакетируемый worker с pinned
AssimpNetter/Assimp6.0.5. Захваченные glTF2/GLB bytes, явные RH/+Y/meters и unlit
material rules. Existing CPU codecs/validators дают mesh/material/instance candidate.
Native parser не подключён к Runtime/Tooling dependency graph consumers.

App владеет single-admission1/0 и stop/drain, caller — factory product и candidate.
Job512MiB/one-process/kill-on-close до native activation; finite≤30s deadline,
bounded callbacks/packets/pipes, exact native ABI/hash и pinned deployment.
Actual kill/reap и cleanup retry обязательны перед release admission/publication.
Проверены оба DI, source Debug/published Release, fresh package Debug/published
Release и отдельный Debug worker:10profiles/50groups/870assertions/210reaped workers,
11matching local packages; Aether/Editor full D/R в manifest. Version1.2611.17.3-alpha.

Candidate indices **не persistent identity**. На этапе g.1b следующий **g.1c** включал —
native semantic locators, persistent subasset matching/explicit rename/restore и
atomic candidate+ledger transaction. Затем g.2 Nom/build/runtime integration.
OBJ/FBX decode, textures/animation, GPU preview, other OS/AOT и release acceptance
не включены. Общие планы ссылаются сюда; отдельная заявка приложения не создавалась.

<a id="arch1g1c-subasset-ledger"></a>
#### ARCH1g.1c — persistent subasset IDs и atomic candidate+ledger publication

Завершён 17.11.2026 в bounded static glTF2/GLB scope, Version1.2611.17.4-alpha.
[Контракт/schema/limits/ownership](MODEL_SUBASSET_LEDGER.md), [команды/результаты](HISTORY.md#arch1g1c-2026-11-17),
[immutable manifest/SHA](MODEL_SUBASSET_LEDGER_RESULTS.json).

Source→native provenance tags дают авторские locators; ambiguity, включая unused
objects и node ancestors, не позволяет автоматический matching. Permanent random
IDs для meshes/materials/slots/bindings/instances сохраняются при reorder/content edit;
same-kind rename и tombstone restore требуют explicit mappings. Typed session factory
в Tooling/App; readonly Open, caller ownership, shared1/0 и Stop/drain. Единый bounded
checksummed sidecar атомарно публикует CPU candidate+ledger+associations по generation CAS.
Этот producer-local checkpoint не заменяет Nom asset catalog/CAS.

Проверены real native geometry/slots/material/hierarchy, source array reorder, explicit
rename/delete/restore/disambiguation, unused duplicate namespace и Unicode; новые
reader processes, concurrent reads, abrupt publisher kill/reap и lease release;
source→fresh package durable handoff, оба DI, D/R worker/consumer и Aether/Editor full D/R.
74new cases,10profiles/100groups/1425assertions,400reaped processes,11matching packages.
Limits1024active/4096total ledger, locator256UTF8bytes, candidate8MiB/record12MiB;
native/CPU limits прежние. Failed/stale/cancelled precommit сохраняет exact old head.

В `1.2611.26.19-alpha` замена head переведена на `FileRenameInfoEx` с POSIX.
Конкурентное открытие и удержание старого поколения проверены; 10/10
профилей исходниковой и пакетной приёмки.
[Повторная проверка](HISTORY.md#model-ledger-atomic-replace-2026-11-26).

**Ограниченный CPU g.1 завершён. Далее g.2 — Nom/build/runtime captured assets и
activation; actual GPU/Editor asset consumer проверяется отдельно.** Прочие форматы,
OS/AOT и release gates не закрываются этим срезом.

<a id="arch1g2a-model-delivery"></a>
#### ARCH1g.2a — одна модель через Nom → Build → Runtime

Завершён 18.11.2026. Мост Nom публикует канонические mesh/material/
binding-set bytes и строит точный снимок. Build включает снимок в артефакт.
Runtime открывает проверенный CPU render scope выбранного BuildId. Реимпорт
сохраняет постоянные ID, обе сборки получают собственные geometry revisions.
Доказаны исходники и independent fresh packages на обоих DI.
[Контракт](MODEL_BUILD_DELIVERY.md), [проверки](HISTORY.md#arch1g2a-2026-11-18).

<a id="arch1g2b-model-scene-gpu"></a>
#### ARCH1g.2b — экземпляры модели в сцене и проверка GPU

Завершён 18.11.2026. Сцена использует постоянные ID экземпляров, меша и привязки
материала. Player загружает одинаковые байты сцены с выбранным BuildId.
После реимпорта новая сборка показывает изменённую форму, повторно открытая
старая даёт прежнюю маску GPU. Подтверждено для source Debug и fresh published
Release на обоих DI. [Контракт](MODEL_BUILD_DELIVERY.md#arch1g2b-scene-gpu),
[проверки](HISTORY.md#arch1g2b-2026-11-18).

<a id="arch1g2c-model-editor-builds"></a>
#### ARCH1g.2c — смена выбранной сборки в Editor через Stop/Start

Завершён 18.11.2026. API Editor запускает полный открытый документ на точном
опубликованном BuildId. В одном Editor проверена последовательность старая
сборка → Stop → новая → Stop → старая. GPU-кадры имеют штамп соответствующего
манифеста, каждый Stop освобождает runtime child и viewport. Документ
сохраняет ту же ревизию. [Контракт](MODEL_BUILD_DELIVERY.md#arch1g2c-editor-builds),
[проверки](HISTORY.md#arch1g2c-2026-11-18).

<a id="arch1g2d-full-scene-replace"></a>
#### ARCH1g.2d — горячий Replace полной сцены

Завершён 18.11.2026. В одном Editor заменена выбранная сборка полной сцены
с сохранением checkpoint и Playing. Повреждённый артефакт отклонён до
смены child. При отмене после активации сцены кандидата восстановлена
предыдущая сборка и её геометрия в новом child. Фактические GPU-кадры и
освобождение ресурсов подтверждены в четырёх профилях.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2d-world-replace),
[проверки](HISTORY.md#arch1g2d-2026-11-18).

<a id="arch1g2e-build-selection-ui"></a>
#### ARCH1g.2e — выбор опубликованной сборки в Editor

Завершён 18.11.2026. Меню проекта открывает поле BuildId или пути к артефакту
для зафиксированных проекта, сцены и целевой сессии. Из интерфейса проверены
запуск и горячий Replace полной сцены, отказ на повреждённой сборке и
восстановление после отмены. Заголовок показывает фактический BuildId.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2e-editor-build-picker),
[проверки](HISTORY.md#arch1g2e-2026-11-18).

<a id="arch1g2f-fresh-editor-packages"></a>
#### ARCH1g.2f — независимый Editor на свежих пакетах

Завершён 18.11.2026. Независимые Authoring и полный Editor восстановлены
из закрытого NuGet feed версии 1.2611.18.5-alpha. В publish подтверждены точные
DLL архивов. UI Start/Replace, отклонение повреждённой сборки, отмена и откат
прошли на GPU на Cobalt и Microsoft DI. [Приёмка](HISTORY.md#arch1g2f-2026-11-18).

<a id="arch1g2g-dependency-settings-deletion"></a>
#### ARCH1g.2g — ревизии зависимости, настройка импорта и удаление ресурса

Завершён 18.11.2026. Три BuildId одной сцены зафиксировали исходную модель,
изменённый BIN и ту же зависимость с масштабом геометрии 1.5. После удаления
heads, снимков и объектов из Nom каждый артефакт показал свою геометрию
на GPU. Ревизия сцены и постоянные ID сохранены.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2g-model-revisions),
[проверки](HISTORY.md#arch1g2g-2026-11-18).

Доказан сквозной профиль одной статической модели. Производственные
форматы, платформы и критерии выпуска ведутся в соответствующих этапах.

<a id="nom-prepared-content"></a>
#### Готовый графический каталог через Aether.Nom

[Проверено 21.12.2026 UTC](HISTORY.md#nom-prepared-content).
`PublishRenderContentAsync` публикует изменения из `GameBuildRenderContent`
и возвращает полный набор снимков для `CaptureSnapshotsAsync`.
Хранение и срок жизни снимков принадлежат инструменту. Далее измерить
повторный захват большого каталога, оценить индекс по идентификаторам
и приёмку совместно с импортированными моделями.

<a id="arch1g2h-multiple-models"></a>
#### ARCH1g.2h — несколько моделей в одной сборке

Завершён 18.11.2026. Мост Nom захватывает несколько точных снимков одного проекта
для единого артефакта. Перестановка и повтор снимков дают прежний BuildId,
разные версии одного AssetId отклоняются. Реимпорт одной из двух статических
моделей меняет только её геометрию на GPU. Та же сцена открывается на обеих
сборках после закрытия Nom и перемещения обоих исходников.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2h-multiple-models),
[проверки](HISTORY.md#arch1g2h-2026-11-18).

<a id="arch1g2i-import-freshness"></a>
#### ARCH1g.2i — проверка актуальности импорта

Завершён 18.11.2026. Явная проверка в Tooling сравнивает свежий захват
зависимостей и запрошенный масштаб с импортом выбранного снимка.
В двухмодельном сценарии изменение внешнего BIN пометило устаревшей одну
модель при неизменном корневом glTF. Новая сборка прошла проверку после
реимпорта. Player подтвердил геометрию обеих сборок.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2i-import-freshness),
[проверки](HISTORY.md#arch1g2i-2026-11-18).

<a id="arch1g2j-model-source-watch"></a>
#### ARCH1g.2j — наблюдение за исходниками моделей

Завершён 19.11.2026. Tooling использует события Windows для корня модели и
известных зависимостей, объединяет сигналы и выполняет проверку g.2i. Периодический
захват покрывает пропущенные события. У двух моделей проверены изоляция
изменения BIN, удаление и восстановление, опрос без уведомлений и остановка App.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2j-model-source-watch),
[проверки](HISTORY.md#arch1g2j-2026-11-19).

<a id="arch1g2k-editor-model-imports"></a>
#### ARCH1g.2k — статусы импорта и Build открытого документа

Реализован и проверен 19.11.2026, версия `1.2611.19.2-alpha`.
Открытие документа владеет наблюдателями выбранных опубликованных импортов.
Editor показывает состояние каждой модели в панели статуса. Перед Build,
Start или Replace из документа Tooling заново захватывает исходники и допускает
только актуальные версии, соответствующие выбранному замороженному содержимому.
Закрытие или открытие другой сцены освобождает наблюдателей.
Выбор уже опубликованной сборки остаётся независимым от исходников.

Критерий приёмки — в окне Editor изменить только внешний BIN одной из двух
моделей, увидеть состояние обеих и получить диагностику при нажатии Build.
После выбора поколения реимпорта обе модели актуальны, сборка проходит.
Проверено 19.11.2026 на Cobalt и Microsoft DI в трёх профилях поставки.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2k-editor-model-imports),
[проверки](HISTORY.md#arch1g2k-2026-11-19).

<a id="arch1g2l-editor-reimport"></a>
#### ARCH1g.2l — реимпорт выбранной модели из Editor

Реализован и проверен 19.11.2026, версия `1.2611.19.3-alpha`. Сцена открыта,
две модели явно привязаны к документу через g.2k. После изменения внешнего BIN пользователь запускает
«Переимпортировать» для одной модели в панели статуса. Первый сценарий использует
статический glTF с теми же экземплярами и идентификаторами ресурсов.

- Команда захватывает актуальные исходники и запускает существующий изолированный
  worker. Использует тот же `SourceId` и публикует в ledger с ожидаемым поколением.
- Замороженный набор ресурсов берёт новый точный снимок выбранной модели в Nom
  и сохраняет точные ресурсы второй из прежнего набора. Editor меняет выбор
  после проверки всего набора и только для того открытия документа, из которого
  была запущена команда.
- При ошибке, конфликте или отмене до смены выбора документ сохраняет прежний
  набор. Уже опубликованные поколения учитываются при повторе. Закрытие или
  смена документа исключают применение запоздавшего результата.

Приёмка в нативном Editor. Только одна модель становится устаревшей. После
реимпорта обе актуальны и Build проходит. Новый артефакт содержит обновлённую
геометрию одной модели с прежними ID. Старая сборка по своему BuildId загружает
старую геометрию. Ошибка или отмена оставляют текущую сцену и предыдущую сборку
доступными. Сохранение выбора между открытиями ведётся в g.2m. Каталог ассетов
и общий инспектор [ED4i](EDITOR_PLAN.md#ed4i-render-components) остаются отдельными задачами.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2l-editor-reimport),
[проверки](HISTORY.md#arch1g2l-2026-11-19).

<a id="arch1g2m-persisted-model-selection"></a>
#### ARCH1g.2m — восстановление выбора импортов при открытии сцены

Реализован и проверен 19.11.2026, версия `1.2611.19.4-alpha`.
Editor восстанавливает точные поколения выбранных моделей из записи проекта
по `SceneId`. При открытии запись читается до смены документа. При явном выборе
или успешном реимпорте публикуется новый набор с проверкой исходного отпечатка.
Относительные пути дают переносимый выбор в пределах проекта. Приложение
предоставляет параметры worker и публикации для восстановленного реимпорта.

Приёмка на двух моделях. После отмены и повторного открытия остаётся выбранное
старое поколение, даже когда ledger уже содержит новое. После успешного повтора
новое открытие возвращает обновлённую ревизию той же модели. Конфликт записи
и повреждённый checkpoint не изменяют активный документ. Старый и новый BuildId
сохраняют свои геометрии.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2m-persisted-model-selection),
[проверки](HISTORY.md#arch1g2m-2026-11-19).

<a id="arch1g2n-project-model-catalog"></a>
#### ARCH1g.2n — каталог импортированных моделей проекта в Editor

Реализован и проверен 19.11.2026, версия `1.2611.19.5-alpha`.
Записи каталога привязаны к проекту и опубликованному ledger модели. В панели
состояния Editor можно показать список моделей и отметить ресурсы текущей сцены.
Добавление берёт точное поколение из ledger. Изменение состава сохраняется через
запись выбора g.2m. Сборка проверяет, что все размещённые модели получили ресурсы.

Приёмка на двух импортированных моделях. Список открывается из панели состояния.
Флажки меняют выбор, повторное открытие сцены возвращает выбранные модели или
пустой набор. Build сообщает об отсутствующей геометрии при неполном выборе.
Для полного набора проверяются старый и новый BuildId на GPU.
[Контракт](MODEL_BUILD_DELIVERY.md#arch1g2n-project-model-catalog),
[проверки](HISTORY.md#arch1g2n-2026-11-19).

<a id="arch1g2o-place-catalog-model"></a>
#### ARCH1g.2o — добавить модель из каталога в сцену

Реализован и проверен 19.11.2026, версия `1.2611.19.6-alpha`.
Действие «Добавить в сцену» использует выбранное поколение импорта для
текущего открытия документа. Оно добавляет экземпляры с ID и позами из ledger,
определения мешей и необходимые схемы одной транзакцией истории. Один Undo
восстанавливает прежнюю сцену. Флажок выбора ресурсов сохраняется для Build.

Приёмка начинается со сцены с камерой и одной уже размещённой моделью.
Editor добавляет вторую модель из каталога, выполняет Undo и Redo, сохраняет
и заново открывает сцену. Новая сборка должна вывести добавленную геометрию
на GPU с ID и ревизией сохранённой сцены. Исходная модель остаётся на месте.
[Подключение и поведение](MODEL_BUILD_DELIVERY.md#arch1g2o-place-catalog-model),
[проверки](HISTORY.md#arch1g2o-2026-11-19).

<a id="arch1g-editor-import-proposal"></a>
<a id="arch1g2p-initial-model-import"></a>
#### ARCH1g.2p — первичный импорт из Editor

Команда меню «Проект» принимает проектный путь к glTF/GLB. Настроенный
приложением worker читает захваченный исходник с зависимостями, ledger
закрепляет идентичности, Nom сохраняет точные ресурсы. После этого Editor
публикует строку каталога и обновляет список. Модель можно выбрать и разместить
штатными командами. Повтор после отказа регистрации продолжает с опубликованного
ledger, если ревизия источника совпадает.

Приёмка начинается с пустого каталога и двухслотовой glTF с внешним BIN.
Независимые процессы Editor подтвердили запись каталога, точные ID слотов и
пиксели новой сборки после повторного открытия сцены.
[Контракт](MODEL_BUILD_DELIVERY.md#первичный-импорт-из-editor), [проверки](HISTORY.md#arch1g2p-2026-11-19).

<a id="arch1h-audio"></a>
### ARCH1h. Аудиомодуль и ECS integration — план исследования 2026-11-07

Статус2026-11-12: **самостоятельный TrueMoon.Kul Windows x64 AUD1 реализован и проверен**.
По запросу пользователя audio package/API/App ownership выделены в [единственный Audio PLAN](../audio/PLAN.md#current-audio-queue).
[API и сборка](../audio/README.md), [23tests D/R +source/publish/fresh-package Kul proofs](../audio/HISTORY.md#kul-rename-2026-11-12),
[manifest](../audio/KUL_RENAME_RESULTS.json). UseAudio/UseConfiguredAudio, IFactory<AudioSession>,
shared decoded clips/independent voices, native music streaming и stop/drain/Dispose готовы
в bounded Windows scope. Cobalt и MS-DI adapter проверены, actual WASAPI приглушён.
Зависимость — исправленный локальный TrueMoon.MiniAudioEx4.0.1-truemoon.1;
[исторический native fix](HISTORY.md#audio-native-fix-2026-11-12) и [исследование](AUDIO_RESEARCH.md) сохранены.
App-модуль готов в AUD1 scope;2026-11-15 завершён [ARCH1h.2a](#arch1h2a-kul-session)
— optional nonspatial Aether ECS/captured-content adapter. Nom/Editor import и
автоматическое расширение fixed game ABI/ALC остаются отдельными задачами.
Device loss, long RT workload, hard peak budgets/command queues, spatial audio и Linux/macOS
остаются AUD2–3. Исторические широкие h.0–2 критерии ниже не закрываются автоматически
первым AUD1 или ограниченным ARCH1h.2a профилем; renderer/Player gates сохраняются.

| Этап | Результат и зависимости | Критерий завершения |
| --- | --- | --- |
| ARCH1h.0 | Исследование backend/codec вариантов, real-time модели, App/lifetime и границ модуля; независимо от renderer | Decision record сравнивает лицензии/поставку, OS/RID/native ABI, latency/CPU/memory, device handling и testability. Выбран scope первого результата, численные budgets, ownership diagram, public integration proposal и fixtures; новый пакет/provider ещё не объявлен реализованным |
| ARCH1h.1 | После h.0: headless/offline prototype и выбранный минимальный sound profile | Decode/mix/commands проверены по известным PCM vectors: timing, gain, loop, pause/stop, sample rate/channels, clipping policy и bounded voice admission. Null/offline mode явно выбран, не выдаётся за успешное открытие physical device; invalid/cancel/overload/cleanup проверены |
| ARCH1h.2 | После h.1: App-owned audio service/device и ECS source/listener consumer | App/IFactory/lifetime, startup failure, source deletion, pause/resume, session switch/Stop/Replace и device loss/disconnect имеют явные outcomes. Captured audio assets доступны Runtime; source/published/fresh-package proof, callback drain/owners и фактическое воспроизведение проверяются отдельно от offline tests |

<a id="arch1h2a-kul-session"></a>
#### ARCH1h.2a — Kul nonspatial scene bridge, 2026-11-15

По запросу пользователя после общего ARCH1j и Kton PHYS5 подключён Kul к игровой
сессии. **Завершён ограниченный Windows x64 nonspatial sound/music profile**;
[контракт/API](../audio/ECS_BRIDGE.md), [команды/evidence](HISTORY.md#kul-ecs-2026-11-15),
[manifest/SHA](../audio/KUL_ECS_RESULTS.json). Это единственная детальная engine задача;
самостоятельные AUD2–3 и широкие исторические h.2 criteria сохраняются отдельно.

- [x] Neutral SDK: ref-free Source/Command/State, stable optional source schema,
  полные phase commands; без Runtime/Kul/native/UI dependencies.
- [x] Public UseAetherKul/UseConfiguredAetherKul, copied common configuration,
  Cobalt/MS DI factories и AddKulAudio в одном общем subsystem builder.
- [x] Explicit captured directory/manifest SHA, bounded all-file validation и pins;
  decoded shared sounds/fixed prepared sound+music voices до publication, silent
  preparation. В tick только controls, без file open/decode/native voice allocation.
- [x] Monotonic commands, gain/loop/seek/EOF, source deletion/rebinding/generation,
  complete preflight и limits; actual Play/Pause/Stop, silent paused Step, fresh
  candidate/replacement и reverse cleanup/retry с сохранением World lease.
- [x] 103adapter tests и27native-module tests каждый D/R; same-entity Kton/Kul,
  extraction failure before audible commit;104common+68PHYS5 regression каждый D/R.
  Non-incremental solution0errors/1570existing warnings и финальные incremental
  D/R0errors/0warnings; exact slnx discovery103cases.
- [x] Source Debug/published Release/fresh NuGet Debug/published Release, каждый с
  обоими DI:4offline reports×59checks и4muted actual WASAPI reports×43checks.
  Closed13archive feed/18library runtime closure, exact managed/native SHA,
  final native owners/resident bytes0, files unlocked;3metadata/payload checks.

Не входят: spatial/listener/occlusion, Editor import/Nom integration, автоматическое
audio extension fixed GameBuildArtifact ABI/ALC policy, native-state reload/migration,
device loss, long soak/hard RT/peak/async budgets и другие OS. Физическое
прослушивание и native rebuild не выполнялись; patched backend binary прежний.

#### Исторические вопросы ARCH1h.0 — 2026-11-07

- Определить границу общего audio package/backend и Aether integration: устройство,
  decoder, mixer, clip/stream owners — сервисы; source/listener/settings — данные ECS.
  Имена AudioSource/AudioListener здесь обозначают роли, не утверждённые public types.
  World не хранит managed buffers, device handles или lease owners; игровая sound policy
  и выбор конкретных клипов принадлежат приложению.
- Исследовать первый профиль: short effects и music, 2D/3D positioning, one listener,
  attenuation/panning, buses/master gain/mute, pause/time-scale и streaming. Для WAV/PCM
  и compressed codecs выбрать поддержку, loop/seek/sample-rate/channel semantics;
  formats/backend/bindings и их лицензии проверяются по официальным источникам до выбора.
- Предложить публичное App-подключение и typed IFactory для session/source resources,
  explicit injection и native ownership. Выбрать owner thread/callback model, bounded
  command queue, voice limits/stealing и observable overload/fault; не выполнять file IO,
  decode, DI resolution, блокирующие ожидания или непредсказуемые allocations в callback.
- Определить clip/stream identity/revisions и leases, peak PCM/decode/stream buffers,
  old/candidate/retiring ownership, cancel/late completion и порядок stop/drain/dispose.
  RenderAssetKey/RenderDeviceOwner не становятся audio API автоматически; общие asset
  contracts требуют отдельного решения. Не освобождать callback resources до actual drain.
- Согласовать audio assets с g.0 captured-input/delivery решениями, сохранив независимость
  playback от model importer и GPU. Описать headless/muted mode, переключение проекта,
  Editor preview versus Runtime playback, device reopen/failure и checkpoint eligibility;
  wire/checkpoint capability не расширяется без полного support участников.
- Подготовить generated PCM fixtures, bounded command/voice stress и известные mix
  reference vectors, затем тест реального устройства. Отдельно измерять callback time,
  underruns, latency и resource trends; audible output/OS settings не менять автоматически
  при headless CI. Численные цели выбираются по workload, результаты не предполагаются.

Исследование заканчивается выбором backend/scope, схемой data→commands→audio owner→
callback→completion и планом h.1. Модели g.0 и audio h.0 могут исследоваться параллельно;
их решения не объявляют f.3/4, PBR, анимацию или весь игровой движок готовыми.

<a id="arch1i-physics"></a>
### ARCH1i. Kton: самостоятельная физика и ECS integration — 2026-11-12

Пользователь выбрал **TrueMoon.Kton** и BEPUphysics v2 как приоритетный backend.
**Единственный подробный план физического модуля и bridge — [PHYS0–8](../physics/PLAN.md#current-physics-queue).**
[Текущий статус](../physics/STATUS.md), [имя из лора](../physics/NAMING.md).
Здесь не ведётся вторая очередь реализации физики.

Kton API/provider независимы от Aether/Tooling/UI/GPU. Aether потребляет физику
через value components, phase synchronization и session ownership; размещение
bridge contracts/runtime systems согласуется с ARCH3.1–3. Подробные критерии
интеграции — [PHYS5](../physics/PLAN.md#phys5), персонажа — [PHYS6](../physics/PLAN.md#phys6), простой ragdoll —
необязательный PHYS7. Backend types и world owners не помещаются в ECS values.
Headless PHYS0 выполнен независимо от surface renderer: exact beta.33,
по114checks source Debug/published Release на общем .NET11,64cleanup cycles/
owners0/pool bytes0; [границы и known CCD/material предел](../physics/HISTORY.md#phys0-2026-11-12).
PHYS1 neutral TrueMoon.Kton API/IDs/limits/CCD/validation выполнен:131checks source/
fresh-package D/published R, dependencies0; [контракт](../physics/CONTRACTS.md),
[evidence](../physics/HISTORY.md#phys1-2026-11-12). PHYS2 rigid-body provider выполнен:
184checks source/fresh-package D/published R, current neutral131; [границы](../physics/PROVIDER.md).
PHYS3 queries/events реализованы:309checks source/fresh-package D/published R,
[policy](../physics/QUERIES_CONTACTS.md), [evidence](../physics/HISTORY.md#phys3-2026-11-12).
PHYS4 public App/configuration/DI/lifecycle завершён:192checks/profile обоих DI,
current provider regression309×3; [App guide](../physics/APP.md),
[evidence](../physics/HISTORY.md#phys4-2026-11-12). PHYS5 завершён2026-11-15: [API/профиль](../physics/ECS_BRIDGE.md), [68tests D/R и independent acceptance](../physics/HISTORY.md#phys5-2026-11-15). PHYS6 завершён2026-11-16: [контракт/fixtures](../physics/CHARACTERS.md), [124tests D/R и independent acceptance](../physics/HISTORY.md#phys6-2026-11-16). PHYS8.1 baseline завершён2026-11-16: [метод/наблюдения](../physics/PERFORMANCE.md). [PHYS8.2](../physics/PLAN.md#phys82) allocation attribution/оптимизация завершён16.11.2026: [результат](../physics/ALLOCATION_OPTIMIZATION.md),155tests D/R,Version1.2611.16.3-alpha. [PHYS8.3](../physics/PLAN.md#phys83) завершил shared command allocation срез: [результат/границы](../physics/DEFERRED_COMMAND_ALLOCATIONS.md), Version1.2611.16.4-alpha; full Aether3554/Kton157/Kul103tests D/R. [PHYS8.4](../physics/PLAN.md#phys84) добавил [локальный visual consumer](../physics/VISUAL_PLAYGROUND.md): 16 автоматических CPU/native профилей; ручной Win32 input/close и остальные PHYS8 gates открыты. Kul ARCH1h.2a также завершён; дальнейший выбор — по общей очереди.
Текущая очередь Player → ARCH3 сохраняется;
proposed game Request/Claim/Decision не изменены.

### API и владельцы изменений

Игровой API внутри Runtime предоставляет создание/удаление объектов, изменение
компонентов, input и доступ к подсистемам. Game.Logic и системы обновляют World
через этот API на согласованном шаге; IPC в обычном tick path не требуется.
Runtime остаётся владельцем мутаций World и выдаёт renderer подготовленный
снимок. Simulation имеет fixed tick, presentation/render cadence независима.

API редактирования работает с документами сцен, definitions, assets и исходниками;
Runtime API — с конкретной сессией, её состоянием и рабочим миром. Editor UI, CLI
и агенты используют общие операции этих API. UI не обходит валидацию прямой
записью в backing model; сервисы authoring доступны без открытого окна.

Команды задают target (authoring или runtime), устойчивые entity/component IDs,
ожидаемую revision и operation ID; runtime target дополнительно fenced по
session/generation. Authoring revision, live world revision и tick различаются.
Нужны queries, схемы свойств/компонентов, bounded atomic batches, undo/redo
документа, conflict results, история автора изменений и события completion.
Повтор operation ID не должен повторно применять уже завершённую мутацию;
срок хранения результата и поведение после reconnect/restart определить в contract.

Редактирование кода использует workspace/build/Replace API: изменяются исходники,
готовится новый Game.Logic artifact, затем выполняется проверенный replacement.
Совместимость schema/state и migration проверяются явно. Изменение кода и обычная
транзакция свойств World имеют разные contracts и не смешиваются автоматически.

### Play: readonly и транзакция редактирования

Обычный просмотр Play — readonly. Query/inspector/viewport не останавливают
симуляцию и не предоставляют прямые mutable references. Изменение live World
требует явной операции редактирования, общей для Editor и API/агента:

1. Проверить права, identity, expected revision и поддержку snapshot участников;
   сериализовать доступ к edit transaction. Предварительно проверить batch.
2. Поставить Runtime на паузу на безопасной tick boundary, согласовать jobs и
   захватить полный согласованный snapshot поддержанного World/подсистем.
3. Подготовить изменения/ресурсы, проверить компоненты, ссылки и схемы. Применить
   batch атомарно, опубликовать новую world revision и результат операции.
4. После успешного commit продолжить симуляцию, если до операции был Playing.
   Исходный Paused остаётся Paused. Время редактирования не вызывает catch-up ticks;
   transient input очищается и не воспроизводится после resume.
5. При ошибке/cancel восстановить исходный snapshot до возобновления. Если исходное
   состояние подтверждённо восстановлено, вернуть прежний режим. Неизвестный outcome
   или failed restore оставляет Paused/Faulted с явной диагностикой и recovery;
   продолжение из частично изменённого состояния запрещено. Stop/закрытие App
   отменяет операцию и исключает последующий автоматический resume.

Результат относится к runtime target. Authoring document остаётся самостоятельным:
перенос поддержанных изменений из Play в документ/шаблон — отдельная явная команда
с preview diff, проверкой revision и undo/redo. Runtime-generated объекты и transient
поля не сохраняются в документ без определённого правила преобразования.

Полный snapshot — версионированное логическое состояние: объекты/компоненты,
связи, игровой state, tick/время, RNG и состояния участвующих подсистем по их
snapshot contracts. Новая подсистема должна определить capture/restore и границу
согласованности до допуска к edit transaction. Необратимые внешние эффекты не входят
в атомарный batch. GPU/OS handles и CLR references не сериализуются: ресурсы
восстанавливаются по проверенным IDs/версиям с явным ownership.

Текущий demo checkpoint содержит tick/camera/interaction и в schema v2 ещё
per-entity switch states; это не полный World snapshot. Перед его реализацией
требуются schema/version/limits, правила migration,
resource preparation и проверка restore. Существующие64KiB wire/checkpoint bounds
не отменяются молча: larger state требует отдельного bounded transport contract.
Участник без нужного snapshot support делает edit недоступным с явной причиной;
в рамках объявленного профиля сохраняются все необходимые состояния участников.

### Локальные агенты и MCP adapter

Уточнение2026-10-30 по обсуждению с пользователем. Состояние — запланировано:
ARCH1b.1 и существующие supervisor/build/diagnostics services дают основу, но
не подтверждают готовый agent adapter, runtime world editing или Game AI.

Первый сценарный профиль подключает агента к общим операциям через
[CLI ENG9b.1](#eng9b1-player-scenario-capture). Локальный MCP adapter для работы
с открытым Editor следует [условиям ENG9b.4](#eng9b-mcp-adapter).
CLI и MCP используют одно ядро API. MCP переводит tools/resources в его операции.
Runtime и authoring сохраняют независимость от поставщика модели. Адаптеры
и сервисы с собственным lifetime подключаются через App. Первый MCP-профиль
работает локально. Удалённый доступ относится к последующему профилю.

Целевые возможности: discovery схем и capabilities, queries проекта/сцен/объектов,
authoring edits, build/Play/Pause/Step/Stop/Replace, логи, jobs и viewport capture.
Runtime editing подключается по ARCH1c; чтение и управление сессией могут появиться
раньше полного snapshot/rollback. Неподдержанные операции объявляются через
capabilities. Для длительных jobs нужны status/cancellation и наблюдаемый terminal
result; доступ к authoring сохраняется без Editor UI.
Права разделяют чтение, authoring edits, runtime control и изменение кода;
actor/operation/revision фиксируются в истории. Агент использует ту же валидацию,
конфликты и edit transaction, что и пользователь, без отдельного обходного пути.

#### Общий путь внешнего и встроенного агента

- Внешний MCP adapter и встроенный task host редактора вызывают одинаковые typed
  операции Aether. UI consumer — [ED7a](EDITOR_PLAN.md#ed7a-помощник-и-задачи-агентов--2026-10-30).
  Model/provider integration остаётся optional adapter/host; Aether Runtime не
  получает зависимости от Editor, LLM SDK или конкретного agent framework.
- До реализации определить local attach к уже открытому Editor и headless profile:
  точную project/document/session identity, владельца adapter/task host, lifetime
  соединения и bounded transport. Подключение к открытому проекту использует его
  действующий owner/history; второй независимый mutable document/world не создаётся.
- Queries возвращают immutable bounded snapshots с entity/component IDs, schemas,
  document/world revision и session/generation/tick по назначению. Пагинация,
  truncation/unavailable и происхождение данных явны; viewport capture связан с
  actual frame identity. Агент не получает mutable World/CLR references.
- Команда задаёт target, actor, operation ID, expected revision и runtime identity.
  До реализации зафиксировать budgets запросов/ответов/очередей/истории, deadlines,
  deduplication horizon и recovery неизвестного outcome. Reconnect не повторяет
  мутацию вслепую; авторство из transport metadata не считается проверенным правом.
- Authoring patch имеет preview diff и atomic commit через общую history/Undo/Redo.
  Конкурирующая правка человеком или другим агентом даёт conflict с актуальной
  revision. Изменение исходников идёт через workspace/build/artifact/Replace с
  отдельным контрактом; scene Undo не обещает откат кода или внешних эффектов.
- Runtime queries/control проходят через supervisor/Enerit и применяются своим
  owner. Query по умолчанию readonly; Pause/Step/Stop сохраняют приоритет при
  agent flood. Произвольный live World patch требует полного ARCH1c, а перенос
  результата Play в authoring — отдельной команды с diff/history.
- Services/options/factories регистрируются публичной App integration через Cobalt
  и внедрённые IFactory; application services не получают resolver. Явно определить
  owned и borrowed task/provider/transport resources, failed startup и retry cleanup.
  Close/Switch/Stop отменяют и drain accepted work; поздний ответ не публикуется в
  другую document/session generation. Закрытие панели само по себе не завершает
  заимствованную игровую сессию; task lifetime задаётся контрактом host.

#### Подэтапы ARCH1d

| ID | Результат и зависимости | Критерий завершения |
| --- | --- | --- |
| ARCH1d.1 | Сверка существующих общих API; contract capabilities/identity/operations и local attach/headless ownership | Определены targets/права, schemas/budgets/terminal outcomes, conflict/dedup/reconnect/cancel, App registration и provider boundary; выбран минимальный поддержанный набор без требований полного World/ECS |
| ARCH1d.2 | [Локальный MCP для открытого Editor](#eng9b-mcp-adapter): discovery, readonly authoring/runtime queries, диагностика/capture и существующие session controls | Внешний клиент обращается к нужному открытому проекту и headless services; stale generation/disconnect/overload/Stop и failed startup/cleanup проверены; runtime observation не требует ARCH1c |
| ARCH1d.3 | Authoring patch/diff/commit и jobs build/Replace поверх реализованных ARCH1b/ENG3; ED7a использует тот же API | Agent edit → Undo/Redo → Save/reopen, human/agent conflict и duplicate operation не теряют данные; compile failure сохраняет рабочий artifact, cancel не публикует late result; code edits и scene transactions проверены отдельно |
| ARCH1d.4 | Агентные эксперименты с поведением через ENG9a–c: подготовить сценарий → запустить → наблюдать → изменить → повторить | Проверяемые assertions и report связаны с версиями поведения, input/seed и runtime identity; неподдержанные probes явны. Произвольные live edits добавляются только после ARCH1c с rollback/failure proof |

Чтение и первые controls можно реализовывать поверх доступных services без полного
Game AI и встроенного чата. ED7a развивается после минимального общего API;
ENG9d с LLM-персонажем — отдельный optional профиль, не условие ARCH1d.1–4.
SDK/model/provider, численные budgets и transport/schema versions выбираются перед
соответствующей реализацией. Текущие wire/frame/checkpoint limits сохраняются.

### Декомпозиция и критерии ARCH1

ARCH1a.1/2 реализованы/проверены2026-10-22; ARCH1a в целом частичен.
Первый локальный ARCH1b.1 реализован/проверен2026-10-23; остальные подэтапы запланированы.
Успешные ENG3/ENG5b checks не являются их proof.

| ID | Результат и зависимости | Критерий завершения |
| --- | --- | --- |
| ARCH1a | Частично: ARCH1a.1/2 immutable model, scene aggregate/resolver и projection проверены; ENG5c.1 static runtime consumer добавлен | IDs/schema/inheritance, overrides, parent graph, versioned resolved authoring snapshot и primitive projection реализованы; live runtime world/full snapshot ещё нужны |
| ARCH1b | Частично: первый локальный Transform/query/history срез ARCH1b.1; остальные authoring операции запланированы | UI и headless client используют одинаковые команды; atomic batch, undo/redo, revision conflict, duplicate operation и schemas/history проверены |
| ARCH1c | Полный snapshot и runtime edit поверх ARCH1a/b | Readonly default; Playing/Paused success, cancel/error rollback, unsupported participant, failed restore, stale generation, concurrent Stop и input/time reset проверены; данные вне snapshot не объявлены сохранёнными |
| ARCH1d | Запланированы d.1–4: общий agent API, локальный MCP, authoring/jobs и эксперименты ENG9; встроенный UI — ED7a, live edits требуют ARCH1c | Внешний и встроенный consumers используют общие права/transactions, snapshots/jobs/conflicts и lifecycle; Game AI scenario проверяет наблюдение и изменение поведения, без заявления готовности полного World edit |
| ARCH1e | Storage e.1, execution e.2, registry/load/initial Runtime e.3a/b и builtin Transform/primitive extraction e.4 реализованы2026-11-06, [этапы e.0–5](#arch1e-ecs) | Authoring/schema/IDs сохранены; проверки/открытые failures отдельно в STATUS; checkpoint e.5 и общий mesh/material renderer ещё впереди |
| ARCH1f | [F.0/f.1 CPU contracts](RENDERING_CONTRACTS.md) и [f.2 resource services](RENDER_RESOURCES.md) реализованы по своим scope2026-11-06/07; f.3–6 запланированы | CPU/unit/package и actual Vulkan resource upload/readback имеют отдельные checks; owned extraction/submitted-frame leases/surface renderer proof ещё нужны; primitive64 не объявлен новым renderer |
| ARCH1g | [Model assets/import research](#arch1g-model-assets): выбран AssimpNetter6.0.5 low-level после [8-profile spike](MODEL_IMPORT_RESEARCH.md#decision-2026-11-07), production graph не менялся | G.0 ещё требует captured-I/O/identity/budgets/cancel decisions перед g.1; current builtin/in-memory profile не считается file importer |
| ARCH1i | [Kton/BEPU и отдельный физический модуль](#arch1i-physics): PHYS4 App/configuration/DI/lifetime,192checks/profile обоих DI и provider regression309×3; далее PHYS5 bridge | Детальная реализация/приёмка bridge только в [PHYS5](../physics/PLAN.md#phys5), общий модуль — [PHYS0–8](../physics/PLAN.md#current-physics-queue) |
| ARCH1h | [TrueMoon.Kul AUD1](../audio/PLAN.md#current-audio-queue), 2026-11-12: App/DI/sound/music/cleanup,23tests D/R и source/publish/fresh-package muted WASAPI | Общий модуль готов в Windows v1 scope; optional [ARCH1h.2a](#arch1h2a-kul-session) ECS/captured-content bridge завершён2026-11-15. Audio AUD2–3: device loss/RT/queues/other OS |

Порядок уточнён2026-10-23: для приложения Editor первый минимальный ARCH1b.1
выполнен; независимый Edit preview и ED1a также реализованы в своих границах.
Прикладной consumer Transform/history/preview ведётся в ED3a, дальнейшие create/delete
остаются частью ARCH1b/ED3. ARCH1a.1/2,
интеграция scene data ENG5c.1 и reach/interaction ENG5c.2 выполнены; при возврате
к gameplay далее collisions ENG5c.3. Полный toolset ARCH1b–d
развивается вместе с ENG7; новый контракт не закрывает ENG5/ENG7 или прежние
UI/hardware ограничения.
Первый profile schema IDs/multiplicity/dependencies зафиксирован ниже. Для
оставшихся этапов уточнить disk/wire storage, вложенные варианты/коллекции,
snapshot participants/bounds и lifecycle MCP adapter. Эти implementation details
не меняют согласованную модель выше.

### Основа API перед редактируемым UI — 2026-10-23

Сверка базовых модулей2026-10-23: текущих Core/Cobalt/factory contracts достаточно
для локальных шагов1–3 ниже. Первый finite admission/async stop и loaded-child
control профиль [ENE6a/b и MIT6a](../PLAN.md#сверка-основы-перед-aether--2026-10-23)
проверен; перед частыми preview/input RPC шага4 выбрать limits и подтвердить
domain lifecycle. Полный fault matrix/trends остаётся отдельным, не требование
закончить весь roadmap foundations.
Текущие Aether64KiB payload bounds, command deadlines, Hello/heartbeat и fencing
сохраняются; они не являются общей гарантией queue/in-flight bounds Enerit.

По обсуждению с пользователем минимальные общие API и системы Aether реализуются
перед их подключением к редактируемому UI. Завершение всего ARCH1a/b, generic
World/ECS, physics/audio или runtime edit ARCH1c не требуется для первого среза.
Подробные задачи приложения остаются в [ED1–ED8](EDITOR_PLAN.md).

Порядок реализации и критерии:

1. Уточнить contracts проекта/сцены: identity, versioned SceneDocument, document
   revision, queries и ownership сессии. Использовать существующие immutable
   ARCH1a.1/2 и resolver. ED1a project description/ProjectSession может идти
   параллельно; прикладные пути/toolchain/settings принадлежат Editor.
2. Реализовать минимальный ARCH1b: чтение сцены и изменение Transform по устойчивым
   entity/component IDs с expected revision и operation ID. Валидировать значение,
   применимость и resolved result до публикации; mutation/history/Undo/Redo имеют
   одного владельца authoring session. Определить bounded history, redo policy,
   atomic commit и поведение повторного operation ID в пределах сессии.
3. Проверить этот API headless до подключения inspector/tools: успешная мутация,
   validation/revision conflict, повтор operation, error/cancel до commit без
   частичного изменения, Undo/Redo и атомарность поддержанных batches. Явно
   определить точку commit: поздний cancel не маскирует уже применённый результат.
   Сервисы подключаются через App/Cobalt/IFactory с явным session ownership;
   authoring service не зависит от UI, темы, renderer или запущенного Runtime.
4. Реализовать минимальный независимый Edit preview: принимает текущий resolved
   документ и его revision, работает без ручного Build/Play и Game.Logic. Для
   первого Transform достаточно существующей scene→render projection; полный
   live World не требуется. Установить связь document revision с runtime
   session/generation и presented frame, ошибки/замену/cancel и cleanup.
5. После headless authoring и preview proof подключить минимальные ED3–ED5:
   inspector/tools вызывают тот же API, UI не владеет второй реализацией mutations
   или undo history. Срез проверяет Transform → preview → Undo/Redo → Save/reopen.

Authoring API изменяет документ локально; Runtime API управляет отдельной живой
сессией. Play не записывает состояние обратно в документ автоматически.
Полные live snapshot/edit transactions остаются ARCH1c, MCP — ARCH1d; их будущие
возможности не объявляются реализованными минимальным authoring/preview срезом.

### ARCH1b.1: локальная Transform authoring session — 2026-10-23

По следующему запросу пользователя выбран законченный первый API/headless срез
шагов1–3 выше. Он использует SceneDocument/SceneResolver ARCH1a.1/2, не вводит
новый World/ECS или общий command framework. Реализован/проверен:87новых cases,
full Debug/Release2448/2448 в каждой configuration. Точные проверки/границы — в
[HISTORY](HISTORY.md#arch1b1-headless-transform-authoring-и-история--2026-10-23).

- Публичный UseAetherAuthoring подключается независимо от UseAether и совместим
  с ним в любом порядке. App фиксирует limits и регистрирует stateless resolution
  и IFactory<ISceneAuthoringSession,SceneDocument>. Нужен один вызов регистрации.
  App startup не открывает session/runtime/IPC/window/device. Consumer владеет
  product и Dispose до App, dependencies заимствуются; factory не удерживает products.
- Сессия — единственный serialized владелец document/history/receipts. Read выдаёт
  согласованные immutable Document/Resolved, ContentRevision и Undo/Redo counts.
  SceneId сохраняется; Document.Revision увеличивается на Apply, Undo и Redo.
  ContentRevision восстанавливает session-local content checkpoint при Undo/Redo.
- Apply принимает frozen TransformEditBatch с operation GUID, actor и expected
  revision. Entity/component occurrence IDs устойчивы; поддержан только visible
  built-in Transform v1. Все9свойств заменяются instance overrides; catalogs,
  parents, структурные patches и данные других компонентов сохраняются.
- До единой публикации проверяются revision, targets/duplicates, finite float/
  positive scales, shared scene resolution, exact Transform schema и nonsingular
  parent-composed world matrices. Нет authoring limit64entities или material
  validation renderer. Неожиданный preparation failure и cancel до commit не
  оставляют частичных content/history/receipts. После commit cancel не меняет успех.
- Combined Undo/Redo history ограничена MaxHistoryEntries (default100,0..1024).
  0отключает историю; новый successful Apply, включая равные значения, создаёт
  transaction и очищает Redo. Batch limit default64,1..4096, constructor ceiling4096.
- Terminal success/reject receipts хранятся до Dispose с MaxOperations(default4096,
  1..65536), без старых документов. Exact ID+intent/actor/revision/payload возвращает
  исходную квитанцию даже после новых commits/Undo/cancel. Иной payload конфликтует.
  При заполнении journal новые IDs отклоняются, записи не вытесняются: слепого
  повторного apply нет. Cancel/unexpected failure до commit не фиксирует receipt.
  Гарантия ограничена этой сессией, не переживает close/restart/reconnect автоматически.

Критерии этого подэтапа: headless read/success, local/inherited Transform и patch
preservation, atomic invalid batch/failed resolution, precommit cancellation,
revision conflict/concurrency, exact/changed duplicate, bounded history/redo,
operation journal capacity, Dispose/failed Create и App options/duplicate/both
providers/composition. Команды и фактические результаты — у evidence, не в checklist.

Следом — независимый Edit preview по шагу4, параллельно ED1a project/session.
ED1/ED2 persistence, UI inspector/tools, create/delete/reparent, generic property/
reset edits, полный audit/discovery/completion API и runtime edits остаются
отдельными задачами. ARCH1b целиком и первый Editor save/reopen срез не закрыты.

### Edit preview: первый engine profile — 2026-10-23

Уточнение приоритета2026-10-24: для [ED4c.1](EDITOR_PLAN.md#ed4c-обозреватель-сущностей--начат-2026-10-24)
реализован следующий минимальный ARCH1b срез — atomic ReparentBatch через ту же
ISceneAuthoringSession, receipt journal, revision и Undo/Redo, что Transform edits.
Сохраняются local component values и definition inheritance; candidate graph и
composed transforms проверяются общим resolver до единой публикации. Missing/
self/cyclic parents, stale/duplicate intent и cancellation не допускают частичной
мутации. JSON v1 уже хранит ParentId, отдельный UI-only формат не требуется.
Persistent rename/sibling order и create/delete следуют в ED4c.2/3 с собственными
contracts/compatibility; текущий Guid order не меняется неявно.

Уточнение приоритета2026-10-24 после дерева: [ED4d динамический inspector](EDITOR_PLAN.md#ed4d-динамический-инспектор-компонентов--начат-2026-10-24)
расширяет тот же ARCH1b минимальным ComponentEditBatch для scalar Set/Reset и
component Add/Remove/Restore/ResetRemoval. Общие exact schemas/resolution,
revision/receipts/history сохраняются; definitions не мутируются. Данные уже
представимы в scene JSON v1. ECS authoring не требует заранее вводить runtime
World/storage/scheduler; live runtime и игровые системы данным срезом не меняются.

Реализовано2026-10-24: общий `EditComponents` публикует frozen batch атомарно,
Set меняет только указанные поля; Reset убирает instance override и исходное явное
значение локально добавленного компонента. Restore+Reset допустимы в одной batch.
Remove очищает property overrides occurrence, Undo возвращает весь patch.
Общий resolver проверяет exact kinds/nullability, multiplicity/requiredTypes и
built-in Transform; ошибки не меняют committed state или history. Результаты —
[ED4d HISTORY](HISTORY.md#ed4d-динамический-инспектор-компонентов--2026-10-24).

Следующий запрос пользователя реализует шаг4 после ARCH1b.1. Общий engine API,
bootstrap и native acceptance находятся в Aether; прикладное подключение к
редактору остаётся [ED5](EDITOR_PLAN.md#ed5-edit-preview-и-инструменты-viewport).
Это минимальный статический preview, не runtime World editing или новый renderer.

- AetherHost владеет ScenePreview через injected IFactory<ScenePreview,FrameSession>.
  Контроллер заимствует Frames/Supervisor/Gpu; один viewport owner используется
  последовательно для game или preview. Неиспользованный preview не останавливает
  игру. Active/unclean game нужно явно остановить до Show; factory rollback и App
  close включают preview stop/drain до освобождения GPU/frame dependencies.
- ShowAsync принимает immutable ResolvedSceneSnapshot и положительный extent.
  PrimitiveSceneAdapter проверяет весь bounded render snapshot до остановки
  рабочего preview. Первый profile — explicit Windows x64 Vulkan/OpenGL GPU;
  existing CPU pattern transport отклоняется до изменения состояния.
- Обновление — full snapshot replacement: старые connection/child drain/reap,
  новая generation, Hello/LoadScene через bounded Enerit, затем existing GPU
  frame transport и actual first-present. Build/Play/game project не нужны.
  Профиль не обещает частые incremental updates; latency/trends измеряются отдельно.
- RuntimeRole.EditPreview явно хранится в SessionLaunch bootstrap. PreviewId
  основан на Aether/profile, не Game.Logic.dll. UseAetherPreviewRuntime допускает
  только этот role/identity, Build=null и RequireRestore=false; shared runtime
  host owns встроенный PreviewGameSession вместо GameBuildLoader. Camera(0,1,6),
  tick0; Play/Step/input запрещены. Ordinary selected game role/loader сохранены.
- ScenePreviewDocument связывает SceneId/Revision с полной runtime identity.
  Describe и Presented проверяют current generation/surface и revision; исходный
  ticket хранится рядом с image. LastPresented — только фактически показанный
  кадр; старый ticket нельзя объявить новой revision. Show завершается после
  первого Presented, текущий Document скрыт до readiness. Resize поддерживает
  suspend0x0/resume и новое actual first-present; native bounds16..1920×16..1080.
- Show/Resize допускают одну операцию, concurrent calls fail-fast без очереди.
  Stale lower revision того же SceneId отклоняется; Stop сбрасывает границу для
  новой authoring session. Stop/Dispose fencing исключает late readiness/frame
  publish. Cancel/start/delivery/cleanup failures сохраняют исходную ошибку и
  ownership до drain/retry. Preview не меняет authoring document/history.
- Native proof выявил штатное GPU peer-close как ошибку producer. Исправлено
  только wire boundary: clean EOF до header и точные Win32 broken-pipe HRESULT
 109/232/233 завершают producer с обязательным native cleanup. Partial header/
  payload, invalid data, callback/native/cleanup errors остаются failures;
  client ReadMessage остаётся strict. Broad IOException suppression не вводится.

Критерии первого engine profile: headless immutable consumer/role, revision и
actual-presentation fencing, preflight preservation, replacement/Undo/Redo,
cancel/failure/retry/ownership, both DI providers и precision peer-close regressions;
native Transform→pixels→Undo/Redo, resize/suspend/resume и close с pending start
в Debug и published Release вне repo без Game.Logic.dll. Существующий game Editor
native workflow повторяется как regression. Фактические scopes/команды — в
[HISTORY](HISTORY.md#edit-preview-независимый-engine-profile--2026-10-23).

ED1a project/session и ED2a/b document/persistence/UI commands реализованы.
Следующий прикладной шаг — Transform inspector/Undo/Redo и подключение общего
authoring/preview к normal Editor; project/runtime workflow развивается в ED1/ED6.
Первый ED1–ED5 save/reopen сценарий, camera/picking/navigation, incremental live
preview и полный runtime edit остаются открытыми. Новые Core/DI/IPC contracts,
общие UI capabilities и протоколы frame/control этим этапом не создаются.

### IPC Editor и Runtime: Enerit — 2026-10-23

По решению пользователя **TrueMoon.Enerit — штатный IPC модуль Editor↔Runtime**:
типизированные invocation contracts и generated adapters для управления, input,
queries, operation results/progress/errors и frame descriptors/notifications.
Текущая основа — same-build named pipes; новые preview/edit методы требуют своих
bounded DTO, fencing, cancellation/disconnect semantics и совместимости с
существующими wire versions/limits. Выбор модуля не означает готовность этих методов.

Pixels/shared GPU images передаются отдельным существующим frame transport,
а не payload управляющего IPC. Mithril сохраняет запуск/stop/reap процессов;
локальные authoring операции не требуют IPC. Границы Enerit и transport readiness
ведутся в [плане IPC](../enerit/PLAN.md); новый параллельный RPC stack не вводится.

### ARCH1a.1: первый шаг, модель и разрешение наследования

Первый code этап — минимальные immutable authoring contracts и чистый resolver
effective entity. Текущий SceneEntity содержит только Id/XYZ/Interactive;
SceneSnapshot — ограниченный snapshot этого probe. Поэтому сначала определить
доменную модель, затем подключать её к существующим consumers с явной миграцией.

Результат подэтапа:

1. Устойчивые entity/component/definition IDs; definitions с optional base,
   варианты и instances с property overrides, добавленными компонентами и
   исключениями удалённых inherited компонентов. Согласовать schema/version
   свойств и допустимые значения, правила component multiplicity/dependencies.
   Base definition и scene parent представлены разными связями.
2. Resolver из immutable входов получает effective components/properties и их
   provenance. Один и тот же набор входов даёт одинаковый результат; ошибки
   имеют IDs/path и не меняют входные данные. Query model пригодна для inspector
   и будущего API, без загрузки Game.Logic в процесс Editor.
3. Воспроизводимый пример Door → RedDoor → два instances сцены: вариант меняет
   одно свойство, экземпляры имеют собственные transforms/overrides. Проверки
   подтверждают наследование, add/remove/reset компонента и независимость instances.

Готовность: автоматические проверки покрывают override/reset и explicit
null/default, изменения основы, цепочку вариантов, component add/remove/reinstate,
duplicate IDs/type conflicts, циклы/недоступную основу, независимость scene hierarchy,
provenance и неизменность исходных данных. Точный формат хранения, supported
property types и multiplicity фиксируются в этом же модульном плане при реализации.

Начальный scope — модель и её поведение. Следующий результат ARCH1a — validated
scene/world snapshot и адаптация потребителей для ENG5c с проверкой существующих
scene/control/checkpoint contracts. Full runtime snapshot/edit transaction и
MCP adapter остаются ARCH1c/d с отдельными acceptance и проверками.

#### Реализация ARCH1a.1 — 2026-10-22

В `TrueMoon.Aether.Scenes` добавлены immutable definitions/instances/patches,
typed GUID IDs, component data/schema, scalar PropertyValue и EntityResolver.
Variants представлены EntityDefinition с BaseDefinitionId; scene parent —
отдельная ссылка EntityInstance.ParentId. Resolver держит frozen catalogs,
строит base-to-instance chain и independent immutable result с source definition
revision/instance, schema-default flag и component presence provenance.

Первый in-memory profile: component schema version≥1, property IDs ordinal
ASCII1..128 (`A-Z/a-z/0-9/._-`), null/bool/Int64/finite double/string≤4096UTF16.
Null/default и отсутствие override различны, implicit numeric coercion отсутствует.
AllowMultiple по умолчанию false; dependencies проверяются на итоговом visible
наборе. Несколько exact schema versions могут сосуществовать без implicit migration.

В каждом слое применяются add/remove/restore/property overrides; конфликтующие
structural operations и duplicate IDs/addresses запрещены. Remove скрывает
occurrence с сохранением inherited state; restore возвращает его с отдельным
presence source. Повторное использование скрытого ID для add запрещено.
WithoutPropertyOverride/WithoutComponentRemoval возвращают новый patch и
сохраняют остальные изменения; сброс локальной маски не отменяет маску предка.

Depth bound64definitions; graph/schema/property/component failures имеют code/path.
Catalog duplicate identities отклоняются при создании, остальные graph/data ошибки
проверяются для разрешаемой instance; другой valid instance остаётся доступным.
Parent self-reference запрещён локально, cross-entity parent graph — ARCH1a.2.
Storage первого этапа — immutable in-memory graph; disk/wire codec отдельно,
прежние SceneEntity/SceneSnapshot/control/TMCK не изменены. Stateless utilities
не требуют фиктивного UseX; engine-owned resources по-прежнему подключаются через App.

Новые78xUnit cases прошли; full Debug/Release2046/2046/configuration, Aether640.
[Requirement/evidence и команды](HISTORY.md#arch1a1-immutable-модель-и-resolver--2026-10-22).
Эти результаты не проверяют native/GPU/package drawing, полный snapshot или MCP.

### ARCH1a.2: следующий шаг, агрегат сцены

**Реализован/проверен2026-10-22** в scope ниже. Изначальный checklist сохранён.

Объединить immutable instances/definition/schema catalogs в scene aggregate:
проверить уникальность EntityId, существование parent и отсутствие parent cycles,
разрешить все instances и получить согласованный resolved scene snapshot.
Snapshot сцены описывает authoring данные, не заменяет полный simulation checkpoint.
Контракт scene revision/definition versions и диагностику определить до интеграции.

Затем задать явную адаптацию минимальных component данных к текущим scene/game
consumers для ENG5c; изменения control/checkpoint schemas выполнять только при
явной versioned миграции. Проверки: несколько instances, independent inheritance
и parent hierarchy, missing/cyclic parent, duplicate IDs, atomic failed resolution,
immutable aggregate и прежние scene/control/checkpoint regressions. Полный runtime
edit и агентский adapter сохраняют собственные ARCH1c/d acceptance.

#### Реализация ARCH1a.2 — 2026-10-22

SceneDocument фиксирует SceneId (непустой GUID), document revision≥0 и frozen
catalogs instances/definitions/schemas. SceneResolver проверяет duplicate entity IDs,
catalog conflicts, missing/cyclic parents и effective entities через EntityResolver.
Проверка graph и parent-first traversal итеративны; public HierarchyOrder — preorder,
root/sibling order задан Guid comparison. Inheritance и scene parent независимы.

ResolvedSceneSnapshot публикуется только после полного успеха: immutable entities,
roots/children/order, source revision, referenced definition revisions и exact
visible-component schemas. Unused definitions не попадают в version metadata;
их inheritance graphs проверяются при использовании, как в ARCH1a.1. Catalog
duplicate identities отклоняются даже для пустой сцены. Новый scene snapshot —
authoring data, не simulation/checkpoint snapshot. Concurrent resolution не делит
изменяемое состояние; cancellation проверяется между операциями и перед return.

SceneResolutionException содержит code/path, failing EntityId и original cause.
SceneSnapshotAdapter.Project преобразует whole resolved snapshot в прежний
SceneSnapshot с canonical GUID strings/revision. Local projector получает snapshot
и entity и явно возвращает world-space XYZ/Interactive; семантика component roles
и вычисление transforms не угадываются. Legacy limit64entities проверяется до
callbacks, invalid coordinates/projector errors не дают partial result. Cancellation
сохраняет OperationCanceledException; внешние эффекты callbacks — caller-owned.
Сам authoring aggregate не ограничен64entities; deep4096parent chain проверен.

52новых xUnit cases; все scene tests130/130. Full Debug/Release2098/2098/configuration,
9TRX/failed0/skipped0, Aether692. [Requirement/evidence и команды](HISTORY.md#arch1a2-агрегат-сцены-и-адаптер--2026-10-22).
Проверен direct ProbeGame.Load/tick/checkpoint consumer; native/GPU/package
checks не повторялись. Старые SceneSnapshot/control/frame/TMCK contracts и
интерактивный sample не изменены. Публичный профиль и [пример](../../TrueMoon.Aether/README.md#агрегат-сцены-и-совместимый-snapshot)
не объявляют disk/wire codec aggregate, runtime editing или MCP готовыми.

<a id="eng5c1-следующий-шаг-scene-consumers-и-несколько-примитивов"></a>

### ENG5c.1: scene consumers и несколько примитивов — 2026-10-22

Определить минимальные стабильные component roles/schema IDs для Transform,
primitive appearance и interaction. Подключить authoring/resolved scene к runtime
consumer с явной world-transform policy и frame snapshot нескольких примитивов;
развить первый Vulkan draw в пол/стены/несколько объектов комнаты. Сохранить
App ownership, fixed-tick input, scene revision/checkpoint/Replace и GPU surface
lifecycle. Изменения wire/checkpoint выполнять только с явной versioned миграцией.

Критерий: позиции/материалы нескольких объектов наблюдаемы из scene data, parent
transforms определены и проверены, прежние input/resize/suspend/Replace/failure
regressions проходят; managed contracts и native Debug/published Release pixels/
validation/cleanup имеют отдельные evidence. Осмысленный reach/raycast/collisions
и Alloy HUD/pause развиваются оставшейся частью ENG5c; текущий aggregate их не
подтверждает. Full runtime snapshot/live editing/MCP остаются ARCH1c/d/ENG7.

Реализация2026-10-22: `BuiltInComponents.Schemas` задаёт single-occurrence v1 roles
Transform (`...1001`), Appearance (`...1002`), Interaction (`...1003`), полный prefix
`6fc9fce0-9547-42f5-b4df-f05f306f`. Exact defaults/kinds/nullability/dependencies
проверяются consumer; неявного изменения schema под стабильным ID нет.
Transform Number x/y/z/pitch/yaw/roll=0, sx/sy/sz=1, positive scale; Appearance
Number r/g/b=1, opaque origin-centered unit cube; Interaction Boolean enabled=true
означает eligibility. Appearance/Interaction требуют Transform. Неизвестные роли
не исполняются; no Appearance=no draw, no Transform у группы=identity.

`PrimitiveSceneAdapter` вычисляет row-vector local `S*R*T` с
Quaternion.CreateFromYawPitchRoll; `world=local*parentWorld` сохраняет shear.
Правая система,+Y вверх,-Z forward. Nonfinite/singular/overflow и RGB вне[0,1]
отклоняются до публикации. Limit64entities сохраняется только для runtime snapshot.
`SceneEntity.Primitive` переносит16row-major floats+RGB; SceneSnapshot копирует DTO
и массив при ingress/egress. Control v3 — явная breaking migration; frame1/TMCK1
не меняются. Scene revision обязана меняться вместе с geometry/definitions.

`PrimitiveScene(camera, primitives)` фиксирует до64immutable RenderPrimitive,
пустой список очищает фон; прежний constructor сохраняет compatibility cube.
Vulkan выполняет несколько draws в одном depth-tested pass/существующий export
image; slot depth/pipeline/ownership и shader/SPV прежние. `Game.Logic.RoomGame`
в отдельной DLL получает статичную комнату через обычный App/Editor/control и
прежний input. `--room` использует 30Hz sender, `--room-proof` проверяет pixels/
resize/suspend/Replace. Геометрия reload из той же scene revision, checkpoint
только camera/tick/interaction; это не full runtime world restore.

Проверки2026-10-22:36новых cases, full Debug/Release2134/configuration,
Aether728; native58/58cases Debug/published Release, новая room pixel matrix
и прежние input/resize/suspend/Replace/failures, core/sync0/0/zero ownership.
Local pack/payload SHA совпал с published proof; package drawing отдельно не
проверялся. [Точные requirements/evidence/команды](HISTORY.md#eng5c1-scene-consumers-и-несколько-примитивов--2026-10-22).

<a id="eng5c2-следующий-шаг-reachraycast-и-interaction"></a>

### ENG5c.2: reach/raycast и interaction — 2026-10-22

Добавить ограниченный запрос взаимодействия из камеры к ближайшему eligible
объекту с явной максимальной дистанцией и occlusion policy; E действует только
на найденную цель и даёт наблюдаемый результат. Определить минимальное mutable
состояние объектов и его versioned checkpoint до изменения gameplay: сохранить
атомарность capture/restore/Replace и default read-only Play для editor tools.
Проверить target selection, вне reach, заслонённую/отключённую цель, input rising
edge и восстановление состояния managed/native Debug/published Release.
После этого — необходимые collisions и Alloy HUD/pause; не закрывать весь ENG5
раньше воспроизводимых level load/unload и standalone ENG7.

Реализация2026-10-22: stateless `Interactions.PrimitiveRaycast` проверяет до64
distinct opaque InteractionBody на forward ray камеры. Reach finite(0,1000],
граница inclusive; inverse affine unit-box slabs сохраняют world distance, rotation,
nonuniform scale/shear. Local direction не нормализуется. Origin внутри/на body
даёт distance0. Ближайшее тело occludes независимо от Interactive; равная distance
предпочитает disabled/ineligible blocker, затем ordinal ID. Hit содержит ID,
world distance и eligibility; miss=null. Невалидные/непредставимые данные отклоняются.

RoomGame применяет input к камере, затем E pulse с reach4 переключает только
nearest eligible object: active stored-sRGB(1,.8,.1), повторный pulse — authored RGB.
Состояния независимы, геометрия и editor authoring snapshot не меняются.
RoomScene normal включает3interactive objects; отдельные proof fixtures с revision8/9
подтверждают disabled blocker перед target и disabled target без rear target.

TMCK2: прежние offsets через scene ID сохранены, затем UInt16 object count и
для каждого ordinal ID UInt16 UTF8length/ID/Boolean byte, общий SHA256 в конце.
FixedBytes149, max payload64KiB; до64unique IDs (1..128UTF16, strict UTF8≤512bytes).
GameObjectStates копирует/сортирует immutable entries и обеспечивает value equality
между capture/codec/restore. Noncanonical order/duplicates/count/flags/UTF8/trailing
data отвергаются. GameCheckpointState.Objects по умолчанию Empty; RoomGame
проверяет exact eligible-ID set и Interaction=Any(Active) до atomic commit.
ProbeGame/CameraGame отвергают nonempty Objects без mutation. SnapshotVersion2
требует rebuild matching binaries; control3/frame1 прежние, TMCK1 отвергается.
Это ограниченный gameplay checkpoint, не full runtime World/Play edit/MCP.

`--interaction-proof`/runner IncludeInteraction используют обычный App/Editor/
Enerit/GPU pipeline:10cases/9PNG, approach/toggle/resize/suspend/Replace/off и
occluded/disabled scenes,4owned children. Прежний room proof5PNG и UI input proof
с Silk callback сохраняются. Точные команды/results ведутся в HISTORY/STATUS.

Проверки2026-10-22:52новых cases, final full Debug/Release2186/configuration,
Aether780. Fresh native60/60cases Debug/published Release, interaction18PNG,
core/sync0/0/zero ownership; найденная JSON compatibility regression исправлена
и вся матрица повторена. Local pack/payload SHA совпал с final proof, package
drawing отдельно не запускался. [Requirements/evidence](HISTORY.md#eng5c2-reachraycast-и-interaction--2026-10-22).

### ENG5c.3: следующий шаг, collisions камеры

Определить минимальный camera/player volume и движение со столкновениями с
opaque scene geometry: fixed-tick sweep/slide, предсказуемые границы, отсутствие
tunneling и корректный старт у/внутри препятствия. Сохранить raycast/interaction,
камера и нужное dynamic state должны входить в versioned checkpoint до изменения
gameplay. Проверить стены/углы/diagonal movement/большой шаг и Replace managed/
native Debug/published Release. Затем [ENG5c.4: Alloy HUD и pause](#eng5c4-runtime-hud-поверх-alloyargentis--2026-10-29);
raw cursor и full World/edit/MCP остаются отдельными задачами.

### ENG5c.4: Runtime HUD поверх Alloy/Argentis — 2026-10-29

<a id="eng5c4-tales-outpost-hud"></a>
#### HUD заставы в standalone Player

HUD использует текстовый снимок `IGameHudSource` той же игровой сессии. Aether читает
его после загрузки и применённого тика; Player рисует поверх текущего кадра
через существующий Alloy canvas. Пять строк журнала, подсказка и статус
передаются отдельно от технической диагностики. Прежний путь ввода и кадра
используется и без HUD. Stop закрывает admission и очищает снимок.

Этот срез покрывает неинтерактивный Player HUD. Общий HUD Editor RuntimeChild,
пауза, интерактивность и очистка при горячей смене сессии остаются в следующих
срезах ENG5c.4 и ENG7b.4.

Пользователь задал HUD внутри игрового Runtime на нашем UI модуле. Принята
архитектурная граница ниже; конкретные renderer hooks, input packet additions,
App extension names и budgets требуют контракта до реализации. Этап запланирован,
существующие standalone/external HUD probes и Skia4.154 interop proof подтверждают
низкоуровневые возможности, но не готовый игровой HUD.

<a id="eng5c4-player-hud-overflow"></a>
#### ENG5c.4 — читаемость текстового HUD в Player

**Запланировано 28.11.2026.** При изменении размера окна расположить карточку
в видимой игровой области. Использовать измеренную ширину текста. При нехватке
места отдавать приоритет клавише и действию, затем статусу и последним событиям.
Для действия проверить перенос до двух строк в пределах доступной высоты.
Для строк журнала проверить сокращение с многоточием по ширине.

- На снимках с обычными данными и с допустимой длинной кириллической подсказкой
  и пятью событиями сверить кадры 16:9, 21:9 и компактного окна. Подсказка
  читается, карточка остаётся в видимой области, журнал уступает место первым.
- Проверить клик через HUD, движение и взаимодействие с видимой подсказкой
  на штатном вводе Player. Сверить, что при Stop снимок снимается.
- Сохранить размеры окна, масштаб, версию пакета, кадры и результат ввода.
  Отдельно зафиксировать, в каком профиле проверялось поведение окна.

#### Расположение и композиция кадра

- HUD живёт в Runtime вместе с игровой сессией. Его дерево строится через
  Argentis/Alloy View<TData>, Fluent API и IViewStyle<TView>, с отдельными Data/VM
  и Theme по [UIA1](../alloy/PLAN.md#uia1-view-dataviewmodel-и-scoped-styles--2026-10-22).
  Конкретные показатели/действия выбирает игра; Editor panels не являются HUD.
  Первый профиль включает HUD в game Play/Player; Edit preview по умолчанию
  сохраняет прежний профиль без игрового HUD. HUD preview в authoring — отдельный consumer.
- Runtime рисует game scene → прозрачный HUD → итоговый кадр. Editor child
  экспортирует этот кадр через RAM/GPU transport, Player выводит его в собственное
  окно. Представление HUD и игровая логика одинаковы для обоих profiles.
- Первый GPU-профиль опирается на существующий последовательный Vulkan interop:
  borrowed device/graphics queue, premultiplied alpha, явные acquire/return/layout
  и подтверждённое completion. HUD lease возвращается до reuse/export/teardown.
  CPU readback допустим для assertions; readback/upload на каждый игровой кадр
  не добавляется в этот GPU-путь. Async multi-queue/frames-in-flight — отдельный PA9.
  Format/color space/origin, scale и compositing bounds согласуются с game target;
  unsupported сочетание явно отклоняется, без неявного swizzle/alpha conversion.
- Aether engine assembly сохраняет независимость от Alloy/Argentis/Skia/Editor.
  Runtime host подключает UI через публичный App путь и optional integration
  adapter; минимальный hook композиции определить в ENG5c.4.1. Adapter принадлежит
  UI integration/consumer, не core engine. Новую сборку или scope не вводить без
  подтверждённой нужды; один manual example не заменяет module App registration.
- Headless/no-HUD runtime остаётся без UI. В HUD-enabled profile загрузка Alloy/
  Skia ожидаема; Editor graph не нужен. Существующие no-UI proofs сохраняются для
  headless profile, их assertions нельзя молча ослабить для всех consumers.

#### Данные, ввод и пауза

- World/game logic остаются владельцем состояния. Runtime публикует ограниченный
  immutable HUD snapshot на согласованной границе обновления; UI применяет latest
  state на своём owner thread. Binding не читает изменяемый World между потоками.
  Частоты, размеры и bounds mailbox/очередей фиксируются в первом контракте.
- View обновляется адресно по изменившимся данным, сохраняет focus/capture и
  retained tree; полная перестройка каждый tick/frame не используется. UI commands
  — типизированные запросы к injected game/session services, с generation/revision
  checks; stale callbacks после Stop/Replace/scene switch отклоняются.
- В Player native input поступает в runtime router. В Editor сначала обрабатываются
  его tools/overlays; только input игрового viewport передаётся Runtime по существующему
  transport. Далее порядок единый: modal/focused/captured HUD → unhandled game input.
  Один click/key не исполняет и UI action, и игровое действие повторно.
- Для interactive HUD сохранить порядок PointerDown/Up, KeyDown/Up и text input;
  coalescing применим только к разрешённым transient событиям. Существующий gameplay
  InputBatch не считается достаточным UI transport без проверки этих semantics.
  Нужное расширение/capability/version согласовать в ENG5c.4.1; новый pipe не требуется
  автоматически. Overflow наблюдаем, Pause/Resume/Stop не голодают за UI трафиком.
- Явно согласовать Editor viewport → runtime pixels → HUD logical coordinates,
  DPI/scale/resize и keyboard/text focus. Focus/capture loss, modal open, Pause,
  Stop и смена generation сбрасывают transient held-game input. HUD capture не
  отдаёт pointer игре при движении за границы элемента.
  В Editor отдельно согласовать parent viewport/native capture и virtual HUD capture
  в child: drag/up за пределами viewport, release/cancel и stale generation. UI owner
  не блокируется ожиданием IPC round trip; raw native handles между процессами не идут.
- Gameplay mutations применяются на fixed-tick границе. Pause/Resume/Stop и UI
  input/render/animations обрабатываются независимой control/UI фазой, доступной
  при остановленной симуляции: Resume не ждёт следующего simulation tick.
  UI clock не продвигает World. Политика host focus loss и конфликты Escape/Editor
  shortcuts фиксируются явно, без двух конкурирующих получателей input.
- Первый HUD: target/reach/interaction state и модальное pause menu с Resume.
  Действия выхода задаются host policy: остановить Play либо завершить Player;
  lifecycle owner выполняет Stop/drain, View не завершает чужой процесс напрямую.
  HUD не меняет authoring document; transient focus/capture/UI caches не входят
  в game checkpoint. Persisted game/UI state требует отдельного логического contract.

#### Ownership и приёмка

Data/VM, styles и factories регистрируются через App/DI; UI/session products
создаются injected IFactory на owner thread. Game session владеет своим HUD,
borrowed dependencies не освобождаются View и aliases. Runtime host владеет
window/device/presentation; HUD использует external-host путь без второго окна,
вложенного App или собственного несогласованного render loop. Fonts/Theme/content
явно доставляются host/game package, не ищутся в Editor/ManualTests.
Первый профиль размещает View/style в runtime UI composition игры/host; новый
UI markup/asset editor не требуется. Доставку HUD code/content и его поведение при
Game.Logic Replace определить явно, сохраняя текущие game artifact/scene formats
до отдельного versioned решения.

На scene unload/Stop/Replace сначала прекращаются input/state updates и callbacks,
drains UI work и возвращаются leases, затем освобождаются View/subscriptions и
UI GPU/context resources, после них — runtime-owned render device/window. Failed
creation/cleanup сохраняет исходную ошибку и владельца для retry; неподтверждённое
GPU completion не позволяет разрушить borrowed resources. Hud failure наблюдаем
в session diagnostics; скрытый fallback или успешный Stop при незавершённом drain
не объявляются нормальным результатом.

| Подэтап | Проверяемый результат |
| --- | --- |
| ENG5c.4.1 | До прикладного HUD определить minimal compositor/input/state contract и bounds. Offscreen proof одной game scene + Alloy HUD на runtime device: alpha/layout/return/redraw, отсутствие лишнего readback, owner-thread/failure cleanup и no-HUD regression |
| ENG5c.4.2 | Подключить retained HUD/VM/style и pause menu к игре: изменения target/interaction без rebuilding, HUD/game input arbitration, capture/focus/scale, Resume при frozen simulation, bounded updates/commands и stale-generation fence |
| ENG5c.4.3 | Editor Play и standalone Player из одного HUD composition: scene unload/reload, repeated Play/Stop/Replace, resize/zero-size/restore, crash/cancel и actual GPU/UI cleanup. Source Debug/published Release и затронутый package consumer, validation и resource/latency baseline фиксируются раздельно |

Порядок room consumer: ENG5c.3 → ENG5c.4. Контракт/offscreen proof можно готовить
после ARCH2 независимо от полного World/ECS; standalone приёмка зависит от ENG7b.2,
Editor document workflow — от ED6b. Общие input/layout/rendering capabilities и
их критерии принадлежат [UI плану](../alloy/PLAN.md#runtime-hud-aether--2026-10-29).
Этап не закрывает K3/K7/K8/VRAM или весь ENG5/ENG7 автоматически.

## Управление игровой сессией

- Каждая сессия имеет session ID, generation, game build ID и версии общих
  control/frame/snapshot contracts. PID используется для ownership/диагностики,
  но не заменяет session identity.
- Различать OS start, runtime readiness, готовность surface и первый completed
  frame. Timeout/ошибка каждого шага наблюдаемы; malformed/stale сообщения не
  переключают viewport на чужое поколение.
- Game crash, disconnect и исчерпание restart budget переводят editor viewport
  в наблюдаемое состояние unavailable. Editor lifetime при этом сохраняется;
  его закрытие останавливает принадлежащие ему game sessions и compiler jobs.
- Замена runtime является явной операцией supervisor. Automatic restart policy
  и работа под debugger задаются отдельно; нельзя скрывать причину crash.
- Нужны повторные Play/Stop/Replace без пересоздания Editor App. Конкретный API
  адаптера/supervisor и расширения Mithril определяются по ownership contract.
- Deadlines/cancellation не блокируют UI thread. Failed cleanup диагностируется;
  ownership не считается завершённым, пока нужные процессы/resources не очищены.

Текущий [IUnitsController](../../TrueMoon.Mithril/IUnitsController.cs) содержит
Spawn, а [UnitsController](../../TrueMoon.Mithril/UnitsController.cs) запрещает
launch после Stop/failed Start и не поддерживает nonempty launch parameters.
Это существующая граница, а не готовый editor session supervisor. Child handle
запускает текущий entry application; отдельный Game.Runtime executable требует
явно выбранного owned launch path. Attach к чужим процессам не подразумевается.

## Обновление игровой логики и состояния

Для C# изменение исходников требует новой сборки либо compiler/runtime deltas.
Цель — обновлять игровую часть, сохраняя Editor и неизменившиеся engine binaries.
Общие editor/runtime contracts остаются стабильными при смене Game.Logic.

Базовый цикл:

1. Собрать candidate game version в отдельном каталоге; идентифицировать build.
2. При compile failure показать diagnostics и сохранить предыдущую рабочую
   игровую версию. Загруженные DLL не перезаписываются новым build.
3. На границе tick получить поддерживаемый checkpoint/snapshot с version/schema.
4. Полностью остановить/reap старую сессию и запустить candidate. Для ENG3 принят
   только один game child; overlapping sessions потребуют отдельного решения.
5. Применить поддержанный snapshot, согласовать transport и подтвердить первый
   presented frame восстановленного состояния. Произвольная migration не обещается.
6. Показать кадры нового generation; retire прежние ресурсы после их использования.
7. При candidate failure оставить Editor usable, сохранить исходную причину и
   обеспечить явный возврат к последней рабочей версии или исходной сцене.

Сначала snapshot включает сцену, камеру и минимальное игровое состояние.
Полное восстановление arbitrary runtime object graph не обещается. Новые/удалённые
компоненты и поля требуют правил migration либо явного reset. После crash
доступен последний сохранённый checkpoint, а не snapshot уже умершего процесса.

.NET compiler/runtime delta Hot Reload остаётся отдельным ускорением для
поддерживаемых изменений; rude edits сохраняют маршрут через child replacement.
Уточнение 2026-11-12: collectible ALC выбран для модулей и их горячей замены в
[ARCH3.6–8](#arch3-6); прежний статус «альтернативное исследование» исторический.
Cooperative unload, type identity, migration и cleanup имеют отдельные критерии
ARCH3. Это не уже реализованная замена в живом World и не смена ENG3 semantics.

## ENG3: уточнение плана перед реализацией — 2026-10-19

Документальная сверка после завершения UI INF7. На дату сверки ENG3 не реализован; результаты
ENG1/ENG2 и INF7 имеют прежние даты/scopes. Порядок остаётся ENG3 → ENG4,
без обязательного расширения INF5/RTE, без production engine packages/Hot Reload.
Ниже декомпозиция существующего ENG3; она не добавляет новый игровой renderer/input.
[Findings и ссылки на code](HISTORY.md#сверка-плана-после-ui-inf7--2026-10-19).

### Подэтапы и наблюдаемый результат

| ID | Работа | Критерий перехода дальше |
| --- | --- | --- |
| ENG3a | Compiler job, immutable build artifact и выбор GameBuild на каждый launch | Candidate собирается без пересборки/перезаписи активного host. Manifest/hashes и разрешённые dependencies проверены; child загружает выбранную DLL, Editor её не загружает. Compile failure/cancel/timeout сохраняют действующую session/build/document |
| ENG3b | Минимальный checkpoint/restore contract | На tick boundary фиксируются version/host/scene/revision/tick, camera transform и interaction flag. Payload ограничен64KiB; invalid/mismatched snapshot не применяется частично. Состояние восстанавливается до первого показываемого кадра candidate |
| ENG3c | Serialized Replace и однократный rollback | Pause/capture → stop/reap → start/restore/first-present → прежний mode. Новые generation/identity, один game child; failed cleanup блокирует launch. Candidate failure сохраняет исходную ошибку и допускает не более1rollback; rollback failure оставляет usable Editor/Faulted |
| ENG3d | Интеграция команд Editor и воспроизводимый proof | В Debug apphost и published Release по20Replace при одном Editor App/window. Поведение/pixels меняются между builds, checkpoint и authoring state сохраняются; compile/candidate/rollback/cancel/close/cleanup failures проверены отдельно. Повторены релевантные ENG1/ENG2 regressions |

ENG3a–d/ENG4a–d2 реализованы2026-10-20; ENG4e baseline получен2026-10-21,
следующий функциональный этап — ENG5.
Production Core/Cobalt/Enerit/Mithril/UI APIs заранее не расширяются; общая проблема
модуля при обнаружении получает свою задачу.

### ENG3a: принятые контракты — 2026-10-20

По согласованному порядку сначала зафиксирована исходная точка dc64b63, затем
реализованы compiler/artifact/child loader в TrueMoon.Aether. Checkpoint/Replace/
rollback и UI команды replacement не входят в ENG3a.

- `Builds.GameBuildRequest`: trusted local SDK net10.0 csproj, entry DLL/type,
  SourceRevision и explicit private DLL names; request/options snapshots. Project
  потребляет frozen AetherContractPath как Reference/Private=false; ProjectReference
  builds и shared build servers отключены. Compile outputs/obj идут в owned job.
- `GameBuildArtifact`: schema1/net10.0, HostContractId, SHA256 общей Aether assembly,
  entry DLL/type, SourceRevision, sorted file names/lengths/SHA256. Hash manifest
  задаёт directory/BuildId. Manifest≤64KiB,1..16flat managed DLL,≤64MiB/file и
  ≤128MiB total; paths/links/duplicates/extra payload/framework/Aether copies и
  undeclared managed references отвергаются. Полный candidate публикуется atomic
  directory move, active artifacts автоматически не удаляются/не перезаписываются.
- `GameBuildCompiler`: один owned job/App, отдельный от session gate;120s maximum
  build budget (options могут уменьшить). Cancel/timeout/failure reaps compiler
  tree, сохраняет bounded stdout/stderr (по1Mi characters) и удаляет staging/work.
  Timeout отличается от caller/close cancellation. Failed cleanup удерживает
  ownership и блокирует новый job до явного successful disposal retry.
- `AetherHost.Builds` — borrowed App-owned compiler, не отдельный disposable alias.
  App Stop закрывает compiler/session admission и независимо drains build/frames/
  supervisor; viewport Closing выполняет terminal engine cleanup до UI disposal.
- Completion только возвращает artifact с SourceRevision, без auto-apply. Caller
  сопоставляет revision с текущими исходниками и явно выбирает следующий Start.
  Stop во время build не запрещает получить candidate, но completion не запускает
  новую game generation. Supervisor/Frames принимают artifact на каждый launch;
  existing session сначала полностью Stop/reap. Legacy fixed build path сохранён.
- Native lease pins все artifact files до successful child reap. Runtime bootstrap
  несёт directory/expected BuildId; child повторно проверяет manifest/contract/hash,
  GameBuildLoader создаёт IGameSession в отдельном AssemblyLoadContext, sharing
  только loaded Aether contract и framework. Private dependencies — только manifest;
  native game dependencies/assets вне scope. Editor читает metadata/bytes без load.
  Это trusted-local dependency policy, не security sandbox; unload cooperative,
  окончательная runtime resource boundary — process exit.
- Self guard примера явно изменён с абсолютных2minutes на2minutes без успешного
  control request. Heartbeat живого Editor продлевает его, поэтому build120s не
  прерывает old session. Parent monitor и startup/command/heartbeat limits прежние.
  Replace45s/rollback budget относится к ENG3c и этим шагом не реализован.

[Публичный пример](../../TrueMoon.Aether/README.md#сборка-и-выбор-игровой-версии--eng3a),
[тесты/команды/границы](HISTORY.md#eng3a-compiler-artifacts-и-child-loader--2026-10-20).

### ENG3b: принятые контракты — 2026-10-20

Минимальный checkpoint реализован в Aether.Contracts без новой bootstrap/UI
dependency. Optional `ICheckpointGameSession` сохраняет возможность запуска игр,
реализующих только IGameSession; capture/restore такой игры возвращает Unsupported.

- Snapshot v1: host SHA256, source-build SHA256, scene ID/revision, UInt64 tick,
  camera XYZ + pitch/yaw/roll в radians и interaction bool. Capture выполняется
  в Paused под runtime gate на tick boundary и не меняет игру. Camera finite,
  scene1..128 UTF16 characters со strict UTF8, revision≥0. Игра применяет Restore
  атомарно после полной проверки; expected rejection не меняет состояние.
- Canonical little-endian TMCK: magic/version@0/4, host/build32bytes@8/40,
  scene UTF8 length UInt16@72, revision Int64@74, tick UInt64@82,6float32@90..113,
  flag@114, scene@115 и SHA256 последних32bytes. Fixed147bytes + scene1..512bytes;
  общий accepted payload≤64KiB, без trailing bytes. Codec проверяет схему,
  integrity/length/UTF8/finite values и поля до вызова game restore. Это integrity,
  не аутентификация недоверенного кода; same-user trusted-local scope сохраняется.
- GameCheckpoint.ValidateFor проверяет host/scene/revision до остановки старого
  child и создания нового generation. Source build — provenance; новая совместимая
  сборка может отличаться. Generic object graph/schema migration не добавлены.
- CaptureCheckpoint/RestoreCheckpoint — новые same-build generated control commands.
  Captured/Restored/Unsupported/CaptureRejected/RestoreRejected подтверждают sequence.
  Только валидированный explicit capture rejection сохраняет paused child,
  heartbeat и Resume. Неподтверждённое исключение, timeout/disconnect, mutation или
  malformed acknowledgement сохраняют ENG1 Faulted/cleanup policy.
- Restore доступен только при fresh startup с SessionLaunch.RequireRestore:
  Hello → LoadScene → RestoreCheckpoint → SetMode(Paused) → ConfigureSurface →
  first-present. Pending restore блокирует tick/mode/surface/frame production.
  Runtime проверяет полное recaptured state после применения. Failed candidate
  restore очищается и не объявляется ready. Startup15s включает restore/first-present.
- Supervisor/Frames.StartAsync overloads принимают checkpoint с fixed или выбранным
  artifact. Start без checkpoint явно reset из документа. Live in-place restore и
  автоматический Stop/Replace/rollback не добавлены. Stop/close отменяют pending
  restore и drains child/frames по прежним ownership/fence rules.

[Публичный пример](../../TrueMoon.Aether/README.md#checkpoint-и-восстановление--eng3b),
[тесты/native evidence](HISTORY.md#eng3b-checkpoint-и-startup-restore--2026-10-20).
Следующий ENG3c должен объединить эти primitives в serialized Replace с общим45s
monotonic budget/резервом однократного rollback и восстановлением прежнего mode.

### ENG3c: принятые контракты — 2026-10-20

App-owned `AetherHost.Replacement.ReplaceAsync(request)` объединяет primitives ENG3a/b.
Request фиксирует candidate artifact, expected current session identity, immutable
scene и актуальную expected source revision. До Pause/Stop проверяются identity,
source revision, scene ID/revision, manifest/host/dependencies; оба managed artifacts
удерживаются pins до завершения transaction. Fixed old build поддержан отдельно.

- Общая reservation Supervisor/Frames запрещает конкурирующие Start/Step/mode/
  capture/Resize и вторую Replace. Начатые раньше операции сначала drains. Stop и
  terminal App close отменяют reservation до ожидания gates; поздний rollback или
  candidate не создаёт child. Heartbeat/frame fault monitoring остаются активными.
- Default monotonic total45s начинается при принятии reservation. Forward window18s
  включает preflight/Pause/capture/old stop/reap/candidate startup/first-present/
  возврат прежнего mode. Остальные27s зарезервированы для candidate cleanup≤10s,
  rollback startup/first-present≤15s и mode≤2s. Каждый wait получает оставшийся
  budget; local maxima не суммируются независимо. Options могут уменьшить бюджеты:
  Total≤45s, Forward≤18s, Cleanup≤10s, все положительны, Forward+Cleanup<Total.
- До destructive Stop подтверждённый capture rejection/локальная отмена сохраняют
  old process; прежний mode восстанавливается при здоровом канале. Unknown command
  outcome сохраняет Faulted/cleanup policy. Snapshot совместим с exact scene revision.
- После old reap candidate failure допускает не более одного запуска прежнего
  artifact/fixed build с тем же snapshot, fresh generation/nonce и first-present,
  затем прежний mode. Исходная candidate error остаётся InnerException результата
  ошибки, recovery error хранится отдельно. Rollback failure не вызывает новый retry.
- Caller cancellation после Stop также пытается восстановить old build в оставшемся
  budget; caller token не отменяет recovery. Explicit Stop/close отменяют и recovery,
  не возобновляют игру. Ошибка transaction содержит phase/rollback outcome и cause.
- Истёкший deadline не означает reap. Незавершённый owned cleanup task и lease
  удерживаются в CleanupFailed, новый launch запрещён до явного успешного Stop retry.
  Late cleanup наблюдаем, сам не запускает игру и не снимает failure. App drain
  ждёт завершения accepted Replace перед освобождением зависимых engine resources.

Это ENG3c scope. Команды UI,20Replace cycles и полный failure/pixel proof относятся
к следующему ENG3d; отдельные native/viewport regression cases проверяются уже здесь.
[Публичный API](../../TrueMoon.Aether/README.md#замена-игровой-сборки--eng3c),
[точные tests/команды/evidence](HISTORY.md#eng3c-serialized-replace-и-rollback--2026-10-20).
Visible surface и headless поддержаны; suspended surface отвергается до Pause.
Caller задаёт актуальную source-input revision и expected identity; UI отменяет
запрос при смене selection/document. Автоматическая подписка на editor model в Aether
не вводится. Уже начатый Resize завершается до принятия reservation; ожидающий
Replace, superseded by Stop/close, не принимается и не запускает child.

### ENG3d: принятые контракты — 2026-10-20

`AetherHost.Editor` — App-owned UI-independent controller Build/Select/Start/Replace/
Play/Pause/Step/Cancel/Stop. Immutable context фиксирует build request/source revision,
scene snapshot и selection ID; каждое SetContext меняет editor version, отменяет
текущую работу и снимает candidate. Build completion также проверяет исходную
session identity: поздний artifact не становится выбором для другой session.
Select готового artifact — явная команда. Replace не совмещён с автоматическим build.

Cancel завершает текущую операцию с обычной recovery policy ENG3c; Stop инвалидирует
выбор и немедленно fences runtime/recovery, затем drains command/compiler. Close
permanently closes admission; App drains Editor до disposal зависимых ресурсов.
UI показывает operation/source/active/candidate и полную исходную/recovery error.
Scene/Dirty/selection/panels автора не меняются при симуляции и failure.

Уточнение2026-10-31: GameEditor.StartBuildAsync(width,height,expectedContextVersion)
атомарно требует exact context version и selected candidate перед startup, без
fixed-build fallback. Старый StartAsync contract сохранён. Прикладная in-memory
scene copy/shared document admission и fresh-build policy принадлежат
[ED6b.1](EDITOR_PLAN.md#ed6b1-запуск-runtime-копии-открытой-сцены--2026-10-31).
Опциональный `GameBuildRequest.TrackInputs` и process-local `GameBuildArtifact.Inputs`
проверяют наблюдаемые SDK inputs до/после Build и перед GameEditor Start. Schema1
не меняется; reopening artifact не восстанавливает witness. Детальный bounded profile
и ограничения — [ED6b.2a](EDITOR_PLAN.md#ed6b2a-наблюдаемые-входы-сборки-и-stale-start--2026-10-31).
`CaptureCompilation` дополнительно сохраняет actual Csc inputs/compiler bytes в owned
job; artifact.Compilation — process-local identity, без изменения schema1. General
MSBuild/postbuild semantics не подменяются: [ED6b.2b.1](EDITOR_PLAN.md#ed6b2b1-захваченная-c-компиляция--2026-10-31).

Native proof в Debug apphost и published Release: один Editor App/Alloy OpenGL
window,20последовательных A/B Replace в Paused/Playing, фактические selected DLL
path/hash, dynamic body color в GPU pixels, restored first-frame tick и полный
camera/interaction checkpoint из runtime diagnostics. Отдельный Step после restore
проверяет новое поведение игры. UI/session/window identity и authoring сохраняются.
Существующий viewport smoke и headless matrix остаются regression runs.

Failure cases: compile error/deadline/cancel, missing/tampered artifact, capture
reject/unknown outcome, candidate Hello/restore/first-frame failure, rollback failure,
Stop/close во время build/replace, stale completion и failed cleanup/retry. Последний
случай использует явно обозначенную injected lease Stop failure с реальным owned
child, без заявления о воспроизведении OS kill failure. Proof уменьшает compiler/
replacement deadlines в допустимых limits; default ENG3c отдельно повторяется.
Runner выделяет отдельный editor-proof process на конфигурацию, deadline300s для
всего proof; individual build/Replace limits сохраняются. Драйверы/Windows settings
не меняются, UI hardware/release/performance и ENG4–ENG8 остаются отдельными.

Реализация и фактические проверки ENG3d завершены; [tests/commands/evidence](HISTORY.md#eng3d-команды-editor-и-20replace-proof--2026-10-20).

### Что уточнить до реализации соответствующего подэтапа

Ниже вопросы исходной сверки2026-10-19. Artifact/loader и build cancellation
решены ENG3a выше, checkpoint/recovery — ENG3b; transaction budget/fences — ENG3c.
Editor context/proof — ENG3d. Вопросы ниже сохранены как исходный checklist; текущая точка — ENG5.

1. **Artifact/loader boundary (ENG3a).** Нынешние direct ProjectReference и
   `new ProbeGame()` не выбирают versioned DLL; supervisor хранит fixed GameBuildId,
   BuildIdentity читает DLL из AppContext.BaseDirectory. Нужен validated descriptor
   выбранного build на каждый generation, включая rollback. Build job сначала пишет
   в собственный staging directory, build-ID определяется по готовому manifest;
   неполный output не становится candidate. Определить разрешённый dependency set
   и единый contract assembly; не создавать второй несовместимый экземпляр contracts.
   Active/last-known-good artifacts неизменяемы и не удаляются до успешного reap.
2. **Publication/compatibility (ENG3b).** Текущий FrameSession.StartAsync уже ждёт
   first-present. Для Replace restore должен предшествовать разрешению публикации
   candidate frames; первоначальный default-state кадр не считается restored readiness.
   Проверяемую version/scene/revision совместимость определить до остановки старого
   child. Отказ внутри candidate restore относится к rollback. Reset-from-document
   остаётся явным выбором; миграция произвольного object graph не входит в ENG3.
3. **Recoverable checkpoint failure (ENG3b).** Сейчас любой CommandAsync error
   вызывает FailAsync/cleanup, а RuntimeProtocol не подтверждает command sequence
   при exception. Это не даёт обещанного Resume после отказа CaptureCheckpoint.
   До кода определить подтверждённый nonterminal отказ checkpoint отдельно от
   transport/protocol fault с неизвестным исходом; проверить sequence, heartbeat,
   сохранность paused old child и возможность Resume. Не обещать recovery после
   произвольного RPC timeout без отдельного согласования с fault policy ENG1.
4. **Races и cancellation (ENG3a/ENG3c).** Build job не держит session gate120s.
   Его результат связан с job/source revision и ожидаемым session/generation/build;
   завершившаяся после Stop/нового Start/правки документа сборка не применяет себя
   автоматически к другой сессии. До остановки old runtime отмена сохраняет его;
   после остановки отдельно определить recovery и обязательный owned cleanup.
   Editor close ставит fence, отменяет compiler и drains workers/child/readers до UI
   disposal; поздний build/rollback не запускает новый child после close.
5. **Единый deadline (ENG3a/ENG3c).** Сохранены build120s и replace45s из ENG0.
   Local maxima startup15s/command2s/stop3+5s нельзя независимо суммировать для
   candidate и rollback. До кода записать распределение общего monotonic budget,
   резерв rollback и правила cleanup при исчерпании deadline; timeout не означает
   успешный reap. Runtime self guard2minutes тоже сверить: он не должен прерывать
   допустимый build120s при живом Editor. Изменение принятого общего лимита требует
   явной записи решения, эта сверка численные limits не меняет.

### Proof и границы вывода

До запуска зафиксировать сценарии, counts/deadlines и cleanup assertions. Нужны
различимые builds A/B, фактический loaded path/hash в child и отсутствие Game.Logic
в Editor CLR; одних changed manifest/цвета toolbar недостаточно. Для checkpoint —
non-default state до Replace и восстановленный tick/state/pixels после него,
отдельно Playing/Paused, mismatch и explicit reset. Authoring revision/Dirty/
selection/panels и живой Editor App/window сохраняются при failure.

Matrix включает compile error/timeout/cancel, missing/tampered artifact, snapshot
reject/capture error, candidate startup/restore/first-frame failure, rollback failure,
Stop/close во время build/replace, stale completion и failed reap/retry. Задачи и
результаты отражаются в engine STATUS/HISTORY; source/binary/native/report hashes,
partial logs, owned child/compiler completion и mappings0 проверяются явно.
INF7 UI runner не подменяет ENG3 proof; engine runner расширяется в своём scope.
Package/standalone/3D/shared GPU/long performance остаются ENG4–ENG8.

## Команды и передача кадров

### ENG4a: capabilities и transport decision — 2026-10-20

Первый подэтап ENG4 проверяет только eligibility следующего import-probe. Pure
contracts/decision находятся в Aether/Gpu без UI/native dependencies; transient
collectors — в существующем EngineSessionProbe. GPU resources/handles не создаются,
transport не переключается автоматически. Unsupported/invalid evidence оставляет
CPU path с явным reason. Actual import/pixels/completion ещё не проверены.

Windows x64 profile v1: Vulkan1.1 producer, одна graphics-capable physical device,
совпадение ненулевых deviceUUID и driverUUID с единственным GL device. Query именно
R8G8B8A8_UNORM/2D/optimal/single sample, usage ColorAttachment|Sampled|TransferSrc|
TransferDst; max extent/resource size покрывают запрошенный viewport в16..1920×16..1080. OPAQUE_WIN32 NT
memory/semaphore export и compatible handle bits обязательны; DedicatedOnly
сохраняется в результате, Importable Vulkan диагностируется без требования, поскольку
importer — OpenGL. GL требует memory_object/semaphore +обе win32 extensions,
все используемые entry points, RGBA8 support/optimal tiling и fence polling.
OS bitness/version/session identity/profile errors не превращаются в GPU readiness.

Native command запускает App-owned runtime с read-only Vulkan instance/physical
queries, получает correlated diagnostics и сравнивает с текущим Alloy OpenGL
context на UI owner. Это local prototype evidence, не расширение control wire v1.
Schema1 и full SessionIdentity проверяются до capability decision; production
capability exchange/OS handle transfer вводятся ENG4b отдельным contract.
Debug apphost/published Release сохраняют raw query results/extensions/UUIDs,
typed decision/reasons, cleanup/process и source/binary fingerprints.

ENG4b должен сначала доказать dedicated image import и CPU-reference pixels.
OPAQUE_WIN32 handles дублируются только в owned peer, recipient closes свою копию
по правилам API; descriptor несёт session/surface/slot generations, format/color/
alpha/origin, allocation size/offset и dedicated flag. Producer выполняет layout/
queue release и сигнализирует ready binary semaphore. Editor не ставит GPU wait
на ещё не подтверждённый signal: отдельное CPU-visible fence completion/notification
предшествует enqueue wait, identity/generation перепроверяются. GL completion
polling и return semaphore не позволяют переиспользовать slot до завершения UI use.
ImportAck/Ready/Release/Retire имеют bounded deadlines, disconnect/crash/cancel
fence, retained ownership при unconfirmed GPU use и явный unavailable outcome.
Точный bounded wait/device-loss cleanup требует executable proof ENG4b–d; наличие
extensions не доказывает отсутствие GPU hang/driver isolation. Следующие шаги:
ENG4b one-frame import/completion/pixels; ENG4c slots/resize/stop/restart/crash;
ENG4d integration/actual first-present/replacement и resource/validation checks.
UI K3/K7/K8/VRAM/final alpha, drivers/Windows settings и остановка K7 workaround
search сохраняются. CPU-only режим остаётся рабочим до отдельного выбора GPU path.

ENG4a реализован/проверен; reference допускает ENG4b import-probe, CPU selected.
[Результаты/границы](HISTORY.md#eng4a-gpu-capabilities-и-transport-decision--2026-10-20).

Нормативные основания сверены2026-10-20:
[Vulkan ID properties](https://docs.vulkan.org/refpages/latest/refpages/source/VkPhysicalDeviceIDProperties.html),
[external image tuple](https://docs.vulkan.org/refpages/latest/refpages/source/VkPhysicalDeviceExternalImageFormatInfo.html),
[GL memory/semaphore/tiling/wait semantics](https://registry.khronos.org/OpenGL/extensions/EXT/EXT_external_objects.txt),
[Win32 import/NT handle ownership](https://registry.khronos.org/OpenGL/extensions/EXT/EXT_external_objects_win32.txt).

### ENG4b: one-frame import contract — 2026-10-20

Implementation находится в единственной TrueMoon.Aether assembly: GpuResourceHost
на AetherHost.Gpu owns connections/producer/imports и closes admission/drains до
обычного session shutdown. App startup не создаёт GPU. Low-level resources доступны
через этот owner, UI context/resolver/owner dispatch заимствованы и живут дольше
cleanup. Failed cleanup сохраняет resource/error для explicit retry. Добавляется
существующий Silk.NET.Vulkan2.23.0 dependency; UI/Skia references в Aether нет.

Отдельный same-build probe pipe (CurrentUserOnly, bounded64KiB frames, strict
session/surface/frame/slot/schema/sequence) не меняет control/frame wire v1.
Offer содержит RGBA8_UNORM/sRGB/premultiplied/top-left profile, dedicated offset0
allocation≤64MiB, exact adapter/driver и3различных NT handle tokens. Editor pulls
duplicates только через owned NativeRuntimeLease process handle; OpenProcess/PID
attach/inheritance не используются. GL не получает ownership NT handle: originals
и duplicates освобождаются каждым владельцем, imports держат native references.

Один Vulkan optimal image и staging upload формируют asymmetric RGBA reference
с alpha/channel/origin markers; это transport proof без3D renderer. ImportAck
предшествует Produce. Queue-family release в EXTERNAL/layout GENERAL и ready
binary semaphore включены в submission с fence. Ready reply требует observed
CPU fence completion; только после него GL wait/readback. GL signal return +fence
poll timeout0 завершают use, Release требует CPU-observed GL completion. Vulkan
acquire/return wait ставится только после этого подтверждения; fence/Retire
предшествуют освобождению. Нет DeviceWaitIdle/glFinish; fence waits на UI заменены
polling с timeout0. Диагностический ReadPixels синхронен и не является production
presentation/performance path; stored sRGB/premultiplied bytes проверяются без
утверждения о window compositing/color conversion.

Probe проверяет actual whole-image pixels, validation/errors, return completion,
failed import/descriptor/stale/early phase, cancel/timeout/crash до ready и cleanup,
native close с live imports. Неизвестный GPU outcome сохраняет ownership; process
guard не обещает прервать driver hang. Peer death до Ready запрещает enqueue wait;
после submitted use cleanup требует local GPU completion. Slots/resize/restart/
обычный viewport integration остаются ENG4c/d, GPU transport не включается default.
Debug apphost/published Release и прежний regression сохраняют отдельные reports.

ENG4b реализован/проверен2026-10-20 в one-frame scope:3whole-image roundtrips,
14transfer/failure/cleanup checks на каждой configuration, core/synchronization validation
errors0/warnings0. [Точные результаты и границы](HISTORY.md#eng4b-one-frame-import-и-retirement--2026-10-20).
Следующий шаг ENG4c: bounded reusable slots, surface/slot generations и retirement
перед reuse, resize/suspend/Stop/restart/crash со stale completions. Обычный
viewport/GPU presentation переключается только после отдельного ENG4d proof.

### ENG4c: reusable slots и surface lifecycle — 2026-10-20

Отдельный explicit surface API в AetherHost.Gpu сохраняет ENG4b/v1. Surface protocol2
использует3persistent slots с одним Vulkan instance/device/queue. Каждый slot имеет
dedicated allocation и пару reusable binary semaphores; SurfaceGeneration меняется
при configure/zero-size/resume, FrameId — per-slot monotonic reuse generation.
Полный session/surface/slot/frame/version stamp проверяется до native use/wait.
Повторное Produce запрещено до CPU-observed GL return и Vulkan retirement fence.
Разрешены3outstanding Ready frames; channel commands сериализованы и bounded,
не создают unbounded queue. Изменяющийся RGBA pattern доказывает отсутствие stale pixels.

App owns surface session/producer work; GL context borrowed. Один active GPU
surface session на App, failed cleanup блокирует новый до explicit retry.
Configure fences новые Produce, drains Ready/read-complete slots, освобождает GL
imports, подтверждает detach/exporter cleanup и только затем создаёт fresh surface.
0×0 suspends без allocations; partial-zero/invalid extent отклоняются до I/O.
Stop/cancel/unknown command outcome permanently fence connection, drain accepted
work и local GPU use; failed cleanup retains ownership. Runtime exit fences late
operations; restart требует нового owned lease/full session identity. Surface Stop
освобождает GPU ownership, runtime Stop/reap остаётся у Supervisor; App closes GPU
до child/UI. Resize coalescing/ordinary viewport presentation относится к ENG4d.

Native proof проверяет reuse всех slots, bounded outstanding frames, resize с
Ready slots, suspend/resume, stale completions, Stop/cancel/deadline/crash/restart
и WM_CLOSE. Core/synchronization validation включает teardown. Device-loss/driver
hang не получают hard deadline от managed token; ordinary viewport CPU default,
K3/K7/K8/VRAM/final alpha и запрет K7 workaround search сохраняются.

ENG4c реализован/проверен2026-10-20 в diagnostic readback scope:21checks/80frames
на configuration,3persistent slots/shared device, resize/queued resize/suspend,
cleanup retry, cancel/deadline/crash/restart/WM_CLOSE. Core/sync validation
errors0/warnings0; [результаты и границы](HISTORY.md#eng4c-reusable-slots-и-surface-lifecycle--2026-10-20).
Первый ENG4d bridge реализует borrowed texture/use lifetime и GPU copy в retained
UI image; actual draw/first-present/compositing проверяются отдельно от diagnostic
readback. Обычный GameEditor GPU transport/selected DLL/checkpoint replacement
подключён в ENG4d2; CPU path сохраняется самостоятельным default режимом.

Control transport передаёт load scene/asset version, input batches, resize/DPI,
pause/resume/step, параметры объектов, inspection DTO, checkpoints и diagnostics.
Контракты должны задавать ordering, acknowledgement, cancellation, limits и
backpressure/coalescing частых событий. Interrupted request не повторяется
автоматически после restart; новое соединение принимает новые запросы.

Enerit сейчас имеет same-build wire scope и
[лимит payload 1 MiB](../../TrueMoon.Enerit/IO/Pipes/PipesProtocol.cs).
Game.Logic update не должен менять общий generated RPC contract. Совместимость
Editor/Runtime builds проверяется до начала normal operation; update общих
contracts/runtime требует отдельной политики. Frame payload не передаётся как
обычный RPC ответ. CPU shared memory для кадров не доказывает готовность ENE3 MMF.

| Transport | Назначение и требования |
| --- | --- |
| CPU/shared RAM | Первый прототип и возможный явно выбранный fallback: GPU readback, bounded ring, upload на стороне Editor; стоимость/latency измеряются |
| Shared GPU memory | Кандидат для рабочего viewport: export/import совместимой GPU memory и synchronization, без CPU readback; отдельная capability/lifetime проверка |

Frame descriptor задаёт generation, frame/slot ID, dimensions/stride, format,
color space/alpha/orientation и completion/resource ownership. Конкретная схема
и pixel formats выбираются в ENG0. Несколько slots не допускают overwrite
читаемого кадра; exhausted ring пропускает/ограничивает frames по явной policy.
Editor отображает последний completed frame, не ждёт runtime на UI thread.

Для Vulkan/Windows потребуются compatible adapter/driver/handle capabilities,
export/import OS handles, image layout/queue ownership и synchronization.
VkImage/VkDevice/указатель из child не является переносимым handle редактора.
Ready означает наблюдённое GPU completion, а не только command submission.
Необходимо исключить бессрочное ожидание editor GPU queue на сигнал умершего
producer. Resize меняет SurfaceGeneration, restart — SessionGeneration;
старые imports/handles
закрываются только после завершения editor GPU use. Проверить crash до/после
publish, receiver disconnect, stale frame, outstanding lease и device loss.

Текущие [VulkanHostContext](../../TrueMoon.Alloy.Rendering.Skia/VulkanHostContext.cs)
и [UI lease](../../TrueMoon.Alloy.Rendering.Skia/VulkanInteropSurface.cs) —
borrowed handles внутри процесса, последовательная thread-affine работа.
Cross-process frames и async frames in flight являются новым контрактом.
Process isolation не гарантирует изоляцию shared GPU/driver faults.

## ENG8a: диагностика сессий и процессного вывода — 2026-10-25

Согласовано пользователем как развитие framework/engine logging. Общие event schema,
pipeline/sinks/lifecycle и typed generation ведутся только в
[Core CORE6](../core/PLAN.md#core6-структурированная-диагностика--2026-10-25).
Здесь — engine producers, session correlation и захват внешнего process output;
консоль редактора — в [ED6a](EDITOR_PLAN.md#ed6a-консоль-диагностики--2026-10-25),
экспорт — в [ED8a](EDITOR_PLAN.md#ed8a-экспорт-диагностического-отчёта--2026-10-25).
Microsoft.Extensions.Logging и его адаптер пока не требуются. Первый профиль
ENG8a.1/2 реализован частично ниже; оставшийся этап делается до финального ENG8 acceptance.

### Контекст и подключения

- Подключить Aether producers через App/Cobalt и injected IEventsSource/фабрики
  общего pipeline вместо разрозненных AetherEvents callbacks. Определить category,
  event IDs/levels и mapping SessionStatus/UnitProcessDiagnostic без второго
  источника domain state. Логи не подменяют typed results/errors/state contracts.
- События связывать App/process identity, SessionId/Generation, runtime role,
  GameBuildId, operation/command/request correlation и trace context. Scene revision,
  tick/frame/surface identity добавлять там, где они объясняют событие. Не писать
  launch nonce, environment/argv, control endpoints и scene/game payloads целиком.
- Охват первого consumer: Build/Start/Stop/Play/Replace/rollback, IPC timeout/
  disconnect/overload, runtime crash/cleanup и frame transport faults. Renderer/
  device/validation diagnostics подключать к тем же событиям по мере адресной
  интеграции; frame time/latency/drops агрегировать в metrics, verbose capture ограничен.
- Trace context через IPC принадлежит [Enerit ENE6d](../enerit/PLAN.md#ene6d-корреляция-и-диагностика--2026-10-25),
  process run/generation/exit/kill/reap — Mithril MIT5/MIT6. В Aether фиксируется
  соответствие process run и engine session; PID не заменяет session/generation.
  Диагностический traffic имеет собственные bounds и не задерживает Stop/input;
  способ доставки и version/compatibility contract выбрать до изменения wire.

### Захват stdout/stderr и retention

Исходная сверка2026-10-25 до первого профиля: EngineChild включает RedirectStandardOutput/Error,
NativeRuntimeLease сразу начинает два ReadToEndAsync и сохраняет полные строки
StandardOutput/StandardError при StopAsync. Чтение предотвращает заполнение pipe,
но накопление в памяти не ограничено и live history в Editor отсутствует.
GameBuildCompiler читает оба потока непрерывно и сохраняет первые1 048 576char
каждого в build.stdout.log/build.stderr.log; остаток вычитывает без сохранения.
Это лимит символов, не UTF8 bytes; truncation явно не помечена, общий бюджет jobs
и ротация отсутствуют. SDK preflight Editor отдельно сохраняет первые4096char
каждого потока, продолжая чтение. Это чтение исходников, не новый runtime proof.

- [ ] ENG8a.1: подключить события engine/Build/process/IPC к CORE6; зафиксировать
  context и время жизни session resources без удержания старых leases до App exit.
- [ ] ENG8a.2: заменить full-memory runtime capture на постоянное чтение обоих
  потоков с bounded tail/ring и ограниченными файлами; согласовать общий capture
  policy для build output с сохранением DiagnosticsDirectory/exit code. Ограничить
  размер chunk/строки, память, disk bytes/job count/age; показать truncation/drop
  и sink failure. При исчерпании retention чтение продолжается. Не ждать newline:
  child может писать одну неограниченную строку или зависнуть без закрытия потока.
- [ ] ENG8a.3: подключить operation traces/metrics и bounded live diagnostic delivery
  из child; raw stdout/stderr сохранить как fallback для ранних/внешних сообщений.
  Raw output не считать автоматически structured event или надёжным уровнем Error
  только по выбору stderr. Не дублировать один structured event при импорте вывода.
- [ ] ENG8a.4: headless overload/failure/stop proof вместе с CORE6/ENE6d/MIT6c:
  verbose child пишет одновременно в оба потока, длинные сообщения без newline,
  early launch/IPC failure, abrupt exit, Replace и late events старой generation,
  slow/broken sink и EOF/drain timeout. Проверить budgets, исходную причину отказа,
  loss counters, отсутствие starvation control и освобождение process/reader/file
  ownership. Жёсткое завершение может терять buffered хвост; outcome не объявлять
  полным при timeout/truncation. Long trends MIT6c остаются самостоятельным proof.

Первый срез: CORE6a–c + ENG8a.1/2, чтобы headless launch → output flood → failure →
stop давал связанную ограниченную историю. Затем ENG8a.3/4 и Editor ED6a/ED8a;
полный typed generator не prerequisite. Добавление roadmap не меняет текущую
очередь ED4c.2 → ED4c.3 → project/runtime workflow и прежние hardware/quality gates.

### Первый профиль ENG8a.1/2 — 2026-10-25

UseAether/UseAetherRuntime используют App-injected sources для session, process,
compiler и pipes; Session.StateChanged/Runtime.Process/Build.* имеют stable IDs,
session/generation/build/run/job context и отдельный Error без nonce/endpoint.
Editor и runtime включают общий JSONL pipeline. Typed state/results остаются
авторитетными; protocol/wire не менялись и cross-process trace context ещё не передаётся.

NativeRuntimeLease предоставляет live bounded tails/status и8fixed rotating
stdout/stderr files≤1MiB каждый; process factory inspection ограничен256diagnostics/
64leases без передачи actual ownership от supervisor. Compiler использует тот же
continuous capture, UTF8 byte cap и build.output.json с loss/error counters после
drain. [API и ограничения](../../TrueMoon.Aether/README.md#диагностика).

Проверены7новыхmodule cases и полные Aether1149/Editor741 Debug/Release в общем
solution3725/configuration. Headless diagnostics: Debug и опубликованный Release
из OS temp вне checkout, по6verbose children, >2MiChars/stream, tail/file limits,
slot reuse, Step/Stop, launch failure phase/correlation и reap;12started children
освобождены. [Команды/evidence](HISTORY.md#единая-диагностика-первый-профиль--2026-10-25).

ENG8a.1/2 в целом остаются частичными: дополнительные Replace/preview/frame event
coverage ещё нужны; budget/age завершённых build jobs добавлен ниже. ENG8a.3, полный fault/long-load
matrix, IPC trace propagation, metrics, UI console и report export не реализованы.
Hardware/golden/performance/package readiness этим headless proof не подтверждается.

### Retention диагностики сборок ENG8a.2 — 2026-10-26

UseAether фиксирует GameBuildRetentionOptions; default 16 completed jobs / 64 MiB
всех их файлов с ownership marker / 7 суток от completion UTC. До compiler launch
и после reap/drain/staging cleanup — best-effort sweep по старейшим jobs.
Exact count/bytes/age equality сохраняется. Последний completed job и явно
защищённый текущий job сохраняются даже сверх лимитов; это отражено в status.
Активный job удерживает exclusive marker; cleaners согласованы root lease.
RetentionStatus/Warning1205 с JobId показывают failure/busy/overbudget без замены
успешного результата или исходной ошибки компиляции.

Удаляются только versioned completed flat owned GUID jobs, нерекурсивно, с
reparse ancestry/entry checks. Artifacts, active/legacy/incomplete/unknown jobs
сохраняются и не входят в completed diagnostics budget; это не total artifact-root
или Editor-runs cleanup. Age обслуживается при сборках, без фонового таймера.
Произвольная hostile external path replacement вне trusted-local scope.
[API](../../TrueMoon.Aether/README.md#диагностика),
[42cases, полный Debug/Release и границы](HISTORY.md#диагностика-сборок-ограничение-хранения--2026-10-26).

Следующий consumer срез26октября использует [Core emergency/managed runs](../core/PLAN.md#emergency-и-managed-jsonl-runs--2026-10-26):
parent Editor JSONL root постоянный в %TEMP%/TrueMoon/Diagnostics/Editor, smoke
остаётся в report directory; Runtime использует report/diagnostics/runtime.
Каждый sink имеет свой GUID run и closed-run quota. Это не cleanup всего
Editor report root: raw output, published artifacts и старые непомеченные
каталоги имеют отдельный ownership и сохраняются.

### Операции ENG8a.1/3 — 2026-10-26

UseAether внедряет borrowed IDiagnosticTelemetry и events в compiler, replacement,
preview и frame owner. Build, Replace, Preview.Show/Resize/Stop получают operation
traces и count/duration через Core. Replace публикует original cause/phase,
rollback attempted/succeeded и отдельные recovery failures. Preview.Completed
следует за фактическим first-present; Frame.Fault сохраняет исходные identity/
surface generation до drain, cleanup failure имеет отдельное событие.
Per-frame Presented callbacks не создают logs/scopes. Старые standalone constructors
сохранены; consumers не владеют внедрённым telemetry.
Следующий срез26октября включает [ENE6d.1](../enerit/PLAN.md#ene6d1-bounded-trace-header-и-ene6c-compatibility--2026-10-26):
обе штатные control factories opt-in передают context, связывая host/child spans;
генератор и payload unchanged, same-build HostId включает Enerit assembly.
ENG8a.1/3 остаются частичными: дополнительные Start/Stop/Play/command
producers, aggregate frame/queue/latency metrics и Editor live delivery/export
следуют отдельными срезами. [API](../../TrueMoon.Aether/README.md#диагностика).

### Child diagnostic delivery ENG8a.3 / ENE6d.4 — 2026-10-27

Дополнение2026-10-31: [version2 runtime observation](DIAGNOSTICS_DELIVERY.md#runtime-observation-version2--2026-10-31)
переносит bounded numeric child health и last selected device в том же body budget.
Wire envelope, endpoints, queue/request/byte/rate/cleanup limits и same-build guard
сохранены. Version1 records поддержаны; public3-argument standalone forwarder прежний.
Editor UI/report consumer и detailed acceptance ведутся в ED8a, не дублируются здесь.

Следующий срез после ENE6d.3: отдельный same-build diagnostic endpoint
controlEndpoint + -diag. Pixel/control/Mithril endpoints не используются для logs.
Через existing Enerit invocation передаётся version1 identity envelope и bounded
JSON array Core DiagnosticRecord. Новый общий priority/streaming transport API
не вводится. Domain contract и подробная задача находятся здесь; у Enerit остаются
framing/admission, у Core — snapshots/history/import/sinks, у Mithril — reap.

Численные defaults ChildDiagnosticDeliveryOptions: batch16records/32KiB JSON
(hard32/64KiB),128records/s и256KiB/s с1024byte conservative envelope cost,
poll50ms, request250ms, public shutdown wait1s. Bytes/s должен покрывать batch+1024.
Hard configuration bounds: records/s≤4096,bytes/s≤4MiB,poll10ms..1s,
request20ms..2s,shutdown50ms..5s. Стандартные DI pipe factories используют
wire cap72KiB,1connection,1request,0queued; diagnostic tracing/events/metrics
отключены на самом delivery lane во избежание feedback. Standalone custom
transport factories обязаны предоставить соответствующие resource limits.

Sender читает borrowed Core ring через IDiagnosticRecordReader.ReadAfter:
cursor0 захватывает ещё доступный startup prefix; missing sequence slots считаются
Lost. One in-flight packet, без индивидуальной неограниченной очереди. При occupied
remote slot новые records становятся known local loss даже с low-level factory
более широкой capacity. Собственный per-call CTS гарантирует copied request budget.
Переполнение rate/size дропает данные с counters, сеть/timeout/malformed ACK даёт
Unconfirmed: запись могла быть импортирована, но подтверждение неизвестно.
Replay отсутствует. Поля сообщений/props дополнительно clip/freeze; Nonce/Endpoint
props исключаются. Free text не считается автоматически очищенным от secret data.

Receiver проверяет exact SessionId/Generation/Nonce/host/game/role/owned PID,
binds one child appid, monotonic packet/record sequences, version/count/depth/bytes.
Все rows проверяются до первого import; malformed JSON расходует rate budget
до parse. Foreign/stale/duplicate/oversized/rate отказ не меняет domain state.
Importer false/throw отражается rejected records; partial acceptance подтверждается,
последовательность consumed, повторный import отсутствует. ACK status/count/last
sequence проверяются sender. Никакой network exception text/nonce/endpoint не
попадает в health: только bounded error type и numeric snapshots.

Core importer re-bounds/freezes запись и authoritative host context, сохраняет
child timestamp/PID/trace/span/exception strings, назначает local host sequence/appid
и DiagnosticOrigin(child appid/sequence). Импорт не re-emits DiagnosticListener;
Origin!=null не forwardится снова. Host filters, ring, sink queues/retention общие.
UseDiagnostics(pipeline) регистрирует nondisposable reader/importer views; Aether
не получает dependency на конкретный bootstrap/pipeline implementation.

UseAether копирует options и регистрирует factories. Default NativeRuntimeFactory
включает bootstrap lane только при наличии host importer. Lease создаёт receiver
после получения owned PID и удерживает до child reap/raw-output drain; затем
реально закрывает transport. Receiver timeout/cancelled wait сохраняет ownership.
UseAetherRuntime/PreviewRuntime создаёт sender через RuntimeHostFactory: runtime
владеет результатом, source/client factories заимствованы. Отсутствующий reader,
null/disabled launch config дают no-op без IO. Legacy low-level signatures сохранены.

Stop sender фиксирует конечный cursor, половину shutdown budget отдаёт log drain,
затем отменяет exchange и закрывает actual client. DrainComplete=false отличает
обрезанный tail; known loss и unconfirmed раздельны. Blocking custom reader/importer
не объявляется прерванным по timeout: actual cleanup остаётся owned для retry.
Control/game resources останавливаются до optional sender cleanup. Диагностика
не служит источником session/game state. Local JSONL и continuous raw stdout/stderr
capture сохраняются; raw output не импортируется вторично и stderr не задаёт severity.

Готовность первого профиля требует direct Core import tests, codec/options/identity/
rate/capacity/duplicate/ACK tests, both-DI ownership/rollback, blocked/broken consumer
и actual headless child flood + control/stop/reap. GPU/native display, mixed-version
negotiation, abrupt parent containment и long trends остаются отдельными acceptance.
Статус/команды/evidence — в STATUS/HISTORY; полный ENG8a/ENE6d не закрывается.
Первый профиль реализован и проверен27октября:
[direct/both-DI/3-child proof и full Debug/Release](HISTORY.md#child-diagnostic-delivery--2026-10-27).

## ENG9: ИИ мобов и агентные проверки — 2026-10-30

Запланировано по запросу пользователя: агенты помогают создавать, настраивать и
отлаживать поведение мобов с доступом к Editor и Runtime. Отдельный последующий
профиль допускает LLM как участника игрового поведения. Общий agent API/MCP —
[ARCH1d](#локальные-агенты-и-mcp-adapter), инспектор поведения —
[ED4h](EDITOR_PLAN.md#ed4h-ai-inspector).

### Состояние, решения и наблюдение

- Game AI — предметная подсистема Runtime/игры. Игра определяет perception,
  память/blackboard, цели и действия; общий engine contract предоставляет schemas,
  versioned snapshots/commands и diagnostic probes. Первый профиль — небольшая
  state machine охранника; behavior tree/utility подходы расширяются по потребности,
  универсальный ECS или графовый редактор не становятся prerequisites.
- Разделить authoring definition/parameters и runtime instance: память, текущую
  цель/состояние, таймеры и исполнение действия. Stable IDs и behavior/schema
  versions связывают их со сценой. Сохраняемые параметры проходят обычные
  authoring history/validation/persistence, live state принадлежит Runtime.
- Perception описывает видимые цели, услышанные события и последнюю известную
  позицию. Readonly snapshot показывает память/blackboard, цель, активное поведение,
  доступные действия и причины решений/отказов. Только поддержанные probes
  объявляются capabilities; отсутствующая информация отмечается unavailable.
- Decision trace фиксирует проверенные условия, выбранный переход, старт/результат
  действия и причину: потеря видимости, истечение памяти, cooldown, недостижимая
  цель и другие определённые игрой outcomes. Это факты исполнения; пояснение LLM
  не подменяет recorded trace. Correlation: entity/behavior version, session,
  generation, world revision/tick, scenario и operation.
- Runtime собирает snapshot на своей безопасной границе. Частоты/число наблюдаемых
  мобов, trace ring/retention/payload и export budgets определить до реализации;
  loss/truncation различимы. UI/agent не читает World между потоками и не вызывает
  запрос на каждого моба каждый frame. CORE6/ENG8a несут bounded diagnostics;
  большие structured state queries остаются отдельной ограниченной операцией.
- Game debug controls, параметры и полноценное редактирование live World различны.
  Pause/Step и сценарный input используют штатный control path; debug action
  объявляет capability/validation и применяется на tick boundary. Произвольная
  правка live AI state требует ARCH1c и capture/restore всех участников.

### Воспроизводимые эксперименты

Первый acceptance: одна комната, один охранник, маршрут из точек и состояния
Patrol → Investigate → Chase с возвратом в Patrol. Агент проверяет задачу:
«охранник слышит шум, ищет источник и возвращается к патрулю, если никого не нашёл».

Сценарий задаёт начальную сцену/behavior artifact, seed/RNG, fixed-tick input и
stimuli, лимит шагов/времени и явные assertions на переходы/результаты. Известные
ожидаемые результаты и заведомо ошибочный вариант проверяют сам runner. Агент
получает trace/report, изменяет authoring-параметр либо код через build/Replace и
повторяет сценарий; baseline/candidate связаны с точными версиями и inputs.
Вывод об успехе основан на assertions, а текстовое объяснение хранится отдельно.

Headless runner использует те же Game AI системы и simulation semantics, что Play;
GPU/input/presentation acceptance фиксируется отдельно. Cancel/crash/timeout,
unsupported probe и unknown outcome имеют terminal result; Stop/Switch исключают
поздний apply/resume. Сценарный прогон не изменяет открытый unsaved document.

### Optional LLM-персонаж

LLM может выбирать высокоуровневую цель/действие или диалог. Игровые системы
выполняют движение, столкновения и действия на fixed tick. Персонаж получает
разрешённое ему perception/knowledge; developer-agent имеет отдельный debug scope.
Доступ отладчика ко всему миру не передаётся персонажу автоматически.

Inference выполняется асинхронно вне simulation/render loop через optional
provider adapter. До реализации определить bounded concurrency/queues/context,
частоту решений, timeout/cancellation и token/cost budgets по выбранному provider.
Ответ — typed proposal с entity/session/generation, behavior/state version и
сроком актуальности; игра валидирует доступность действия и принимает его на
tick boundary. Stale/invalid/timeout/provider failure приводит к определённому
детерминированному fallback; ожидание модели не блокирует tick/Pause/Stop.

Accepted decisions фиксируются с inputs/versions и applied tick для replay.
Повторный live model call не объявляется детерминированным replay. При checkpoint/
Replace определить сохранение логической памяти, RNG, pending decision IDs и
отмену/отклонение прежних callbacks; Task/connection/provider handles не входят
в snapshot. Ownership и drain provider work согласуются с App/game session.

### Подэтапы ENG9

| ID | Результат и зависимости | Критерий завершения |
| --- | --- | --- |
| ENG9a | Минимальные runtime entity/perception/behavior contracts и один охранник FSM; versioned authoring parameters | Patrol/Investigate/Chase/return исполняются на fixed tick; memory/timers/RNG и capture/restore scope определены, unsupported snapshot блокирует live edit; код/данные игры не загружаются в Editor CLR |
| ENG9b | Bounded snapshots/decision traces, [общий сценарный запуск](#eng9b-scenario-testing) и consumer API для UI/MCP | Воспроизводимый seed/input, assertions, baseline/candidate report, trace loss/unavailable и cancel/crash/timeout проверены; observer не меняет игровой результат, отдельный headless proof |
| ENG9c | Сквозной agent workflow ARCH1d.2–4 + ENG9a/b, ED4h/ED7a по готовности UI | Агент находит ошибку поведения по evidence, меняет authoring-параметры или код, повторяет сценарий и подтверждает исправление assertions; conflicts/Undo/save/reopen и failed build/Replace сохраняют документ/рабочий artifact |
| ENG9d | Optional LLM policy/диалоги поверх игровых capabilities и provider adapter | Проверены perception scope, async budgets, validation/fallback, stale response после смены состояния/Stop/Replace, decision replay и lifecycle; вызовы модели не находятся в tick/render path |

Порядок для профиля ИИ: общий ARCH1d contract → bounded observation/control и authoring
tools → ENG9a/b → agent experiment ENG9c. ED4h/ED7a подключаются к готовым API.
ENG9d выбирается отдельным implementation срезом. Работа может идти headless;
расширение игровой комнаты учитывает ENG5c.3, а HUD/Player сохраняют свои этапы.
Новый roadmap не меняет текущую очередь ED6a/ED8a → ED4c.2/3 → project/workflow,
не вводит выбранный SDK, новую assembly или требование полного ARCH1c для queries.

<a id="eng9b-scenario-testing"></a>
### ENG9b. Сценарный инструментарий для агентов и CI — 2026-11-22

Aether владеет контрактом сценария, прогона и отчёта. Alloy предоставляет
[снимок UI, поиск целей и маршрут ввода](../alloy/PLAN.md#uiqa-agent-checks).
Игра объявляет поддержанные наблюдения и хранит собственные фикстуры, seed,
маршруты и ожидания. Editor использует тот же формат сценария и отчёта
в отдельном тестовом профиле.

**Контракт для первых срезов.**

- Версионированный сценарий задаёт профиль, идентичность входов, действия,
  именованные контрольные точки, ожидания и лимиты времени, шагов и артефактов.
  Пакетный Player принимает готовый Build и сцену, в которой зафиксирован seed.
  Действия игры привязаны к fixed tick, действия UI — к обработке ввода и
  завершению Update/layout. У каждого ожидания есть наблюдаемое условие и дедлайн.
  Порядок ввода, тика, наблюдения и запроса кадра фиксируется в результате шага.
- Тестовый хост вызывает штатный routing Player или UiSession. Он владеет
  тестовой сессией, её часами и остановкой. Определить точку синхронизации,
  которая связывает наблюдение на границе тика с фактически отрисованным кадром.
  Отчёт хранит запрошенный и фактический тик, идентификатор кадра и поколение
  поверхности. Устаревший кадр и недоступный захват дают явный исход.
  Захват обозначает, что было снято. Поддерживаемые цели — сцена, композиция с
  HUD или окно приложения.
- Игровой адаптер возвращает ограниченный неизменяемый снимок на границе тика.
  Он объявляет доступные ключи, версию наблюдений и единицы измерения.
  Первое проверяемое ожидание использует числовое состояние или событие сценария.
  Неподдержанное наблюдение, пропущенная контрольная точка и переполнение
  буфера различимы в отчёте. Runner оценивает проверяемые ожидания по снимку,
  комментарий агента может пояснить результат.
- Каждый прогон пишет версионированный JSON и сохраняет доступные PNG в новый
  каталог. В отчёте есть версии приложения и пакетов, BuildId, идентичность и ревизия сцены,
  хеши входов, backend, размеры и масштаб, ожидаемые и фактические значения,
  ссылки и хеши артефактов, диагностика и cleanup. Использовать существующий
  [контур диагностики ENG8a](#eng8a-диагностика-сессий-и-процессного-вывода--2026-10-25).
  Сохранять завершённые шаги при отказе, публиковать итог после
  остановки сессии. Нарушение ожидания, таймаут, отмена, ошибка запуска и ошибка
  cleanup имеют отдельные причины и документированные ненулевые коды выхода.

<a id="eng9b1-player-scenario-capture"></a>
#### ENG9b.1. Пакетный оконный Player и захват кадров

Первый результат — отдельная точка входа для тестового запуска из CLI с
пакетами Aether, без ProjectReference к фреймворку. За основу взять запуск
и readback из [PlayerProbe](../../ManualTests/PlayerProbe/README.md).
Обычный Release Player сохраняет точку входа и граф зависимостей. Первый срез
выполняется до трассировок ИИ, headless и MCP. Для поставки использовать точный
состав артефактов из [PackageDelivery](../../ManualTests/PackageDelivery.ps1).

- [x] Windows x64, Vulkan для сцены и OpenGL для оконной композиции. Прогнать
  один пакетный Build и сценарий синтетической фикстуры в двух свежих каталогах.
  Сверить тики, различие кадров до и после ввода и их повторяемость при одинаковом
  размере и масштабе.
- [x] Подключить объявленные приложением наблюдения. Сверить состояние на
  контрольных тиках, используя единицы и допуски профиля, и вывести явный
  результат для недоступного наблюдения.
- [x] Проверить неверное ожидание, таймаут и прерванный прогон. Для каждого
  проверить диагностическую запись и освобождение окна, поверхности, слотов
  и owned процессов.

24.11.2026 на `1.2611.23.12-alpha` выполнен повторный запуск пакетного
`PlayerProbe --scenario` по [синтетическому примеру](SCENARIO_TESTING.md#synthetic-scenario).
На `1.2611.23.13-alpha` проверены числовые ожидания на том же тике, что и PNG,
а также несовместимые и недоступные наблюдения. **ENG9b.1 завершён.**
[Проверки и границы](HISTORY.md#eng9b1-observations-2026-11-24).

<a id="eng9b-agent-guide"></a>
##### Приёмка руководства и скилла

- [x] Подготовить [руководство SCENARIO_TESTING.md](SCENARIO_TESTING.md) вместе с первым CLI.
  Включить синтетический пример запуска и разбора отчёта.
  Описать версию схемы, входные артефакты, требования к окну, GPU и пакетам,
  контрольные точки, таймауты, коды выхода и артефакты при сбое. Показать
  вызов тех же операций из тестового хоста на C# через общий API.
- [x] Добавить репозиторный `SKILL.md` для `truemoon-scenarios` и ссылку из
  `AGENTS.md`. Скилл ведёт агента от выбора сценария и свежего каталога до
  сверки ожиданий с фактическими значениями и ссылки на отчёт и кадры.
  Команды, схемы и примеры поддерживать в руководстве. Проверить пример с
  независимо собранным пакетным PlayerProbe.

<a id="eng9b2-ui-scenarios"></a>
#### ENG9b.2–4. Editor, сравнение прогонов и агентский API

| Этап | Результат и критерий приёмки |
| --- | --- |
| ENG9b.2 — выполнен | Версионированный сценарий Editor подаёт ввод по ID через Alloy `UiSession` и проверяет контрольные точки после layout. На пустой сцене пройдены создание объекта, редактирование Transform, Apply/Undo/Redo, сохранение, закрытие и открытие файла. Сверены фокус, доступность команд, ID объекта и компонента и значение после повторного открытия. [Запуск](SCENARIO_TESTING.md#editor-scenario) · [Проверка](HISTORY.md#eng9b2-editor-scenario-2026-11-24). |
| ENG9b.3 — выполнен | Отчёт по ID контрольных точек показывает различия состояния и геометрии и сохраняет исходные кадры и diff PNG. Явная запись принятых действий тестовой сессии создаёт редактируемый сценарий. Значения параметров вводятся при воспроизведении. Повторный прогон записанного сценария совпал с исходным по девяти точкам. [Сравнение](SCENARIO_TESTING.md#editor-scenario-comparison) · [Запись](SCENARIO_TESTING.md#editor-scenario-recording). |
| ENG9b.4 — выполнен | Оконный и headless Player используют `IPlayerScenarioDriver`. Сверены Build, сцена, сценарий, ввод и игровые наблюдения на тех же тиках. Отчёт обозначает доступность кадра в каждом профиле. [Запуск](SCENARIO_TESTING.md#headless-player-scenario) · [Проверка](HISTORY.md#eng9b4-player-parity-2026-11-24). Долгая сессия открытого Editor относится к локальному MCP-адаптеру ARCH1d.2. |

<a id="eng9b-mcp-adapter"></a>
##### Условие для локального MCP

Уточнение 22.11.2026. Возвращаемся к MCP после проверенного сценария
[ENG9b.2](#eng9b2-ui-scenarios) с семантическим снимком и устойчивыми ID
элементов. Повод для адаптера — работа агента с уже открытым Editor в одной
длительной сессии. Агент читает актуальное дерево, запускает действие, ждёт
результат, получает кадр и отменяет длительную операцию.

Первый локальный адаптер [ARCH1d.2](#локальные-агенты-и-mcp-adapter) использует
общий API для снимков и кадров, запуска, статуса и отмены тестовой задачи.
Он проверяет идентичность открытой сессии и актуальность цели. В приёмке
сверить эквивалентный сценарий из CLI и MCP по тем же входам и контрольным
точкам. Приёмка ENG9b.1 использует CLI, руководство и скилл.

## Этапы будущей реализации

ENG0 **определён документом2026-10-15**; ENG1 проверен2026-10-17 в headless scope;
ENG2 CPU viewport реализован/проверен2026-10-17; ENG3–ENG8 запланированы.
Таблица задаёт границы; точные runs остаются в STATUS/HISTORY.

Уточнение порядка2026-10-14 по решению пользователя: перед ENG0 довести текущие
модули до рабочего уровня качества, начиная с Cobalt. [Общие критерии](../PLAN.md#качество-модулей-до-engineeditor--2026-10-14).
Engine architecture/ENG0–ENG8 сохраняются. После quality прохода пользователь
2026-10-15 выбрал ограниченный ENG0 с открытыми UI рисками; подробный scope выше.
ENG1 и ENG2 proof выполнены2026-10-17; следующий code этап — ENG3 replacement.

| ID | Результат | Критерий завершения |
| --- | --- | --- |
| ENG0 | Scope и минимальные contracts — определены2026-10-15 | Demo-сцена, Windows/net10/OpenGL+CPU prototype, identity/control/frame v1, pause/checkpoint/rollback и limits записаны выше; code/protocol verification ещё нет |
| ENG1 | Headless Editor/child skeleton и supervisor — реализован/проверен2026-10-17 | Hello/scene readiness,20Start/Stop/configuration, generations/stale replies/cancel/timeouts/crash/disconnect/parent exit, owned cleanup при живом Editor; Game.Logic replacement отдельно ENG3 |
| ENG2 | CPU frame viewport — реализован/проверен2026-10-17 | Детерминированный pattern/counter из child виден в Editor; bounded ring, корректные generations/resize/slow receiver/EOF и resource cleanup |
| ENG3 | Сборка и replacement Game.Logic — реализован/проверен2026-10-20 | Смена поведения через новую игровую DLL без restart Editor; compile failure сохраняет рабочую версию; checkpoint/reset и rollback candidate проверены |
| ENG4 | Vulkan shared GPU prototype — ENG4a–d2 проверены; ENG4e baseline получен2026-10-21 | Ordinary GPU Editor Build/Replace/checkpoint/first-present/lifecycle и measured CPU/GPU reference path подтверждены; Debug CPU budget breaches/temporary staging allocations сохранены, hardware/final acceptance открыты |
| ENG5 | Небольшая играбельная 3D-сцена — ENG5a/b/c.1/2 room/reach/interaction реализованы | Далее ENG5c.3 collisions камеры и ENG5c.4 runtime Alloy HUD/pause; level load/unload и standalone Player ENG7b ещё нужны |
| ENG6 | Модовые ALC и отдельный delta Hot Reload | Детальные загрузка/замена/миграция — [ARCH3.6–8](#arch3-6), запланировано 2026-11-12; compiler deltas исследуются отдельно, existing child replacement сохранён |
| ENG7 | Рабочее приложение редактора и доставка; ENG7a/UIA1 — существующая основа, ENG7b launch roles/Player запланирован | [ED1–ED8](EDITOR_PLAN.md): project/documents/editing/preview/workflow/extensions/reliability; ED6b запускает Play из Editor. Роль выбирается до App.Build, горячая смена ролей не требуется. Scene/asset/runtime возможности не объявляются реализованными наличием shell |
| ENG8 | Финальные robustness/performance checks; [ENG8a diagnostics](#eng8a-диагностика-сессий-и-процессного-вывода--2026-10-25) разрабатывается отдельным ранним срезом | Frame time/latency/allocations/resource trends измерены на фиксированной сцене; reload/resize/crash/cancel/close и diagnostic overload/retention проходят в объявленных limits |
| ENG9 | Запланированы [ИИ мобов и agent experiments](#eng9-ии-мобов-и-агентные-проверки--2026-10-30), затем optional LLM-персонаж | Детальные ENG9a–d ведутся выше; общий API/MCP — ARCH1d, UI — ED4h/ED7a. Readonly/control возможны до полного ARCH1c; поведение проверяется trace/scenario assertions |

ENG4 может быть заменён проверенным transport для выбранной платформы после
явной записи решения. Производительный GPU path не является условием ENG1–ENG3.
UI feature work связывается с PA1/PA2 и остальными этапами по реальной потребности;
новый план не отменяет alpha acceptance и внешний K7 блокер.

## Критерии готовности и проверок

- Editor переживает обычный owned child exit/crash/hang и не теряет authoring data;
  при shutdown очищены процессы, RPC workers, mapped buffers, imported resources.
- Update игрового кода наблюдаем в следующей успешной сессии; compile/candidate
  failure имеет предсказуемый recovery, snapshot schema mismatch явно обработан.
- Frame identity/pixels/ordering/ownership корректны при slow receiver, resize,
  overlapping generations и crash; нет torn frames либо ожидания мёртвого peer.
- Preview input учитывает focus/capture, scale/viewport mapping и pause/step.
- Один runtime scenario работает standalone и в editor-mode на выбранной сцене.
- Unit/protocol checks и bounded own-process Debug/published Release probes
  имеют отдельные результаты; package proof выполняется независимо от source refs.
- Перед stress фиксируются repetitions, warmup, timeout, budgets и наблюдаемые
  CPU/GPU/OS counters. Pixel tests не заменяют latency/resource trend proof.
- Исторические TrueMoon UI/IPC/process результаты не считаются engine checks.
  По мере реализации STATUS содержит только текущую сводку, длинные runs — HISTORY.

## Вопросы до начала и дальнейшее развитие

В ENG0 принят Windows x64/net10.0 Cobalt/OpenGL Editor+CPU frame prototype,
target30fps и fixed tick60Hz, versioned child replacement с минимальным checkpoint.
Это ограниченный reference scope. Окончательный жанр, minimum hardware/performance
budget, 3D renderer/GPU transport acceptance, assets format, physics/audio libraries
и standalone delivery уточняются для ENG4/ENG5/ENG7. Успех prototype не создаёт
поддержку других OS/RID/deployment modes или arbitrary state migrations.

Развитие по потребности одной игры: более удобные scene/tools, asset import/build,
валидация контента, новые snapshots/migrations и measured optimizations.
Большой универсальный editor/ECS, network multiplayer, streaming worlds и
multi-platform release не добавляются автоматически.

## Источники исследования

Проверено при обсуждении2026-10-13; ссылки объясняют constraints, не являются
passing evidence собственной реализации:

- [Microsoft: dotnet watch/Hot Reload и unsupported edits](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch).
- [Microsoft: cooperative assembly unloading](https://learn.microsoft.com/en-us/dotnet/standard/assembly/unloadability).
- [Khronos: external memory и synchronization](https://docs.vulkan.org/guide/latest/extensions/external.html).
- [Khronos: compatible Vulkan external memory handle types](https://docs.vulkan.org/refpages/latest/refpages/source/VkExternalMemoryHandleTypeFlagBits.html).

## ENG4d: GPU viewport bridge — 2026-10-20

Первый проверяемый результат ENG4d — callback-scoped borrowed GL texture и
независимое retained GPU image в Skia. Aether не зависит от UI; consumer вызывает
UseTextureAsync на ready stamp. Callback синхронно submits все uses, включая
exception path; native name нельзя сохранять. После callback Aether signals return,
polls GL fence, затем explicit ReturnAsync retires slot. GPU completion и actual
FramePresented — разные события. UI image живёт на исходном surface/context owner
до замены/dispose и позволяет вернуть imported slot до следующей UI перерисовки.
Это одна GPU copy на кадр, не zero-copy presentation и не CPU readback delivery.

Reference proof выбирается явно `--gpu-viewport`: whole viewport pixels с background,
premultiplied alpha/stored sRGB/top-left, scaling/clipping, first actual presentation,
retained image после slot reuse/resize/suspend, runtime-generation replacement,
Stop/crash/cleanup. Diagnostic readback применяется только для проверки результата.
Ordinary CPU GameEditor остаётся default; подключение GPU transport к его
Build/Replace/checkpoint/first-present pipeline выполнено в ENG4d2 после
этого bridge proof. Успех reference proof не закрывает ENG4 в целом.

ENG4d2 acceptance: consumer-neutral viewport transport/presentation contract
в Aether, явный CPU/GPU selection и runtime GPU producer; Start/Build/Replace/
checkpoint/rollback сохраняют authoring и принимают first-present только актуального
stamp. Проверить selected Game.Logic DLL/state behavior в одном App/window, оба
transport modes, resize/cancel/Stop/close и safe resource drain. Новую engine
assembly или UI dependency в Aether не вводить. [Текущий proof](HISTORY.md#eng4d-gpu-viewport-bridge--2026-10-20).

ENG4d2 concrete contract2026-10-20: FrameSession сохраняет общий serialized
Start/Resize/Stop/first-present lifecycle и optional App-owned IGameViewportTransport
connection. ViewportSurface не содержит memory/native handles; ViewportFrame ticket
принадлежит одной ViewportPresentation, latest issued ticket подтверждается через
FrameSession после actual UI FramePresented. Старый CPU API сохраняется. Connection
drain предшествует child Stop; failed cleanup сохраняет connection и блокирует
новый Start до retry. Strategy factory задаётся в UseAether options; default CPU,
GPU selection explicit, без автоматического переключения при fault.

GpuViewportTransport borrows App GPU owner/GL callbacks, pumps ProduceFrame →
owner GPU copy → Return. Первый frame pinned до first-present; resize останавливает
только pump admission и drains accepted use, Stop cancels/fences connection. Runtime
GPU provider возвращает RGBA reference pattern + metadata из атомарного capture
loaded/restored selected game tick/color. Пока это CPU-generated pattern/Vulkan
staging; полноценный 3D renderer относится к ENG5. Pixels не передаются в pipe и не
читаются из imported texture для доставки. Ordinary Editor использует тот же View/
commands с explicit GPU mode и независимой retained UI image.

## ENG2: CPU frame viewport — 2026-10-17

Probe implementation: explicit codec в Engine.Probe.Contracts, SharedFrameRing,
FrameProducer/FrameReceiver/FrameSession и одно Alloy/OpenGL окно в EngineSessionProbe.
Production изменение ограничено `SkiaImageSource.CopyBgraPixels(width,height,pixels)`:
собственная копия tight BGRA8 premultiplied/sRGB/top-left data, checked shape/length.
IImageSource/Argentis.Image borrowing contract сохраняется; новый engine package
не создаётся. [Запуск](../../ManualTests/EngineSessionProbe/README.md#cpu-viewport--eng2),
[фактические проверки](HISTORY.md#eng2-cpu-frame-viewport--2026-10-17).

### Точный frame layout v1

Header1024bytes; mapping=`1024+3*width*height*4`. Все integers little-endian.
Identity96bytes: SessionId ASCII Guid N32bytes, GameBuildId raw SHA25632bytes,
HostContractId raw SHA25632bytes. Nonce остаётся в authenticated same-build control
stamp/bootstrap; mapping names случайные и никогда не переиспользуются.

| Header offset | Значение |
| --- | --- |
|0..7 | ASCII TMFRAME1 |
|8/12/16 | UInt32 version1/header1024/slot count3 |
|20/24/28/32 | UInt32 width/height/stride/payload length |
|36 | UInt32 slot capacity=payload length |
|40/48/56 | UInt64 child generation/surface generation/mapping length |
|64..159 | Identity96bytes |
|160 | UInt32 producer ended0/1 |
|256+slot*192 | Slot descriptor192bytes; slots0..2 |
|1024+slot*payload | Pixel payload outside header |

| Slot-relative offset | Значение |
| --- | --- |
|0/4 | UInt32 state/index |
|8/16 | UInt64 FrameId/tick |
|24/28/32/36 | UInt32 width/height/stride/payload length |
|40 | CRC32/IEEE of actual pixel bytes |
|48 | Int64 Stopwatch timestamp; shared Windows QPC timebase |
|56/64 | UInt64 child/surface generation |
|72..167 | Identity96bytes |

Reserved bytes initially zero. Unknown version/state, invalid shape/length/identity,
future/invalid timestamp, abandoned mutex,100ms metadata timeout и CRC failure
делают local transport terminal. EOF likewise terminates receiver; events только
hints, scan повторяется после timeout. Stale Ready frame IDs освобождаются без
публикации. FrameId counter сохраняется при resize и возрастает внутри child;
receiver учитывает последний полученный и последний presented frame.

ConfigureSurface wire DTO содержит generation(Int64 bits),3resource names,width,height;
reply отдельно подтверждает SurfaceGeneration и сообщает producer DroppedFrames.
Wire UInt64 representation следует ENG1 Int64 bit mapping. Zero-size configuration
не имеет resource names/mapping. Runtime открывает новую mapping, finishes old
writer и detach до ack. Editor сначала drains old receiver/private copies, после
ack закрывает old mapping. Simultaneously≤2mappings/50MiB, один replacement;
receiver имеет ровно2reusable buffers/≤1pending frame, UI держит lease только на
время собственного image copy. Latency diagnostics ring≤256samples, presentation
tracking хранит только последний frame key. UI не ждёт mutex и не читает mapping.

Start/resize ждать не только first copied frame, но и owner-thread presentation;
Start total15s включает ENG1 launch/Hello/scene. Stop fences queued work и отменяет
first-frame wait до operation gate. Transport/process failure invalidates display;
readers drained before mapping close, CleanupFailed сохраняет mappings до reap retry.
Window close drains controller work/child before releasing its UI. Interactive
resize coalesces150ms; zero-size suspends production, heartbeat продолжает работать.

Уточнение scope2026-10-17: ENG2 реализует CPU frame viewport и existing control
кнопки. InputBatch/focus/key overflow contract выше сохраняется как будущая задача
engine input; он не входит в результаты ENG2. ENG3 остаётся compiler/checkpoint/
versioned DLL replacement/rollback. UI K3/K7/K8/VRAM/final alpha не закрываются
этим bounded engine proof, target30fps/60Hz не становится performance guarantee.

## ENG4e: CPU/GPU viewport baseline перед 3D — 2026-10-21

**Выполнен в reference scope2026-10-21:**12cases/36intervals, Debug/published
Release ×CPU/GPU ×3повтора. [Метрики, raw evidence, failures и ограничения](HISTORY.md#eng4e-cpugpu-baseline--2026-10-21).
Advisory budgets не подгонялись: Debug CPU1280×720 имеет2FPS и6latency breaches;
Release budgets выполнены. Это measured baseline, не performance guarantee.

На той же Windows x64/reference configuration измерить оба явных transport modes
с одинаковыми game pattern, extent/tick/frame cadence и сценариями Start/resize/
Replace/Stop в одном Editor window. Сначала записать warmup/repetitions/measurement
interval и выбранные budgets; затем p50/p95 production/copy/import/retained-copy/
actual-present latency, received/presented/dropped frames, CPU allocations и
доступные process/GPU counters. Отсутствующие counters отмечать unavailable, а не0.
Сохранить raw samples и воспроизводимые Debug/published Release commands. Сравнение
reference CPU-generated/Vulkan-staging pattern не объявляет производительность
будущего 3D renderer. Оптимизации выбирать только после измерений. Long VRAM trend,
physical DPI/driver loss/final UI acceptance и K7 остаются отдельными открытыми
проверками; driver/Windows settings не менять. Далее ENG5 renderer/input/3D scene.

### ENG4e: протокол измерений — 2026-10-21

До первого полного запуска зафиксирован workload: одна App/Editor/window на case,
явный CPU или GPU transport, одинаковая DLL Game.Logic/FramePattern/color.
Start640×360 → Resize1280×720 → Replace1280×720 → Stop; A/B artifacts отличаются
revision/manifest identity при одинаковых DLL bytes. Simulation60Hz, production30Hz,
UI continuous60Hz; cadence является target, фактический throughput измеряется.
На каждом из трёх участков после pixel verification —2s warmup и5s measurement.
Три повтора каждого mode отдельно Debug apphost/published Release; порядок пар
чередуется CPU/GPU и GPU/CPU. Native validation выключена только в measurement
процессах; correctness runs с validation имеют отдельные результаты.

Предварительные advisory budgets: presented≥24fps, production-start→actual-present
p95≤100ms, Editor managed allocation≤32MiB/s, runtime≤256MiB/s,
каждая операция Start/Resize/Replace/Stop≤15s. Нарушение фиксируется в отчёте;
Completed означает полноту experiment/ownership cleanup, а не прохождение budgets.
Бюджеты не изменять задним числом по полученным результатам.

Opt-in EventSource хранится в bounded capture каждого процесса. Raw QPC samples
связываются по session/runtime generation/surface generation/frame number;
повторная presentation одного frame не увеличивает throughput. Общий latency
начинается до production у обоих modes: прежние wire ProducedTimestamp имеют
разную границу CPU/GPU и напрямую для сравнения не используются. CPU production
включает pattern/CRC/MMF write, CPU copy — MMF read/CRC; GPU production — CPU
pattern и Vulkan staging/observed ready, retained-copy — CPU submission независимого
Skia image, gpu-use — owner queue/callback/observed GL fence. Import — отдельная
configuration latency. GPU execution timestamps/physical-display latency этим
не измеряются. Instrumentation/polling overhead включён в CPU/allocations.

Process counters каждые200ms: cumulative managed allocations, CPU time,
private/working-set bytes, handles, GC collections; rates имеют собственные
sample interval endpoints. GPU timestamp/utilization/VRAM counters без provider
явно unavailable. Raw data, commands, environment, source/binary hashes и полный
report сохраняет `ManualTests/EngineSessionProbe/RunViewportBaseline.ps1`.
Короткие1s smoke до matrix проверяют инструмент, не являются baseline.

### Продолжение после ENG4e

Уточнение2026-10-21, **ENG5b**: optional `IInputGameSession` получает input только
на fixed tick (60Hz/Step), commands не меняют camera/game state. Новый control
wire v2 добавляет bounded input state/ack; frame/checkpoint versions прежние.
WASD — движение по XZ, нормализация диагонали, mouse delta — yaw/pitch с clamp,
E — одно действие на rising edge (пока toggle demo color при наличии interactive
entity). Click по fitted viewport захватывает focus/pointer; Escape возвращает
focus Editor. Потеря focus/capture, Pause, resize/suspend, Stop и смена runtime
сбрасывают held/look/actions. OS cursor lock/raw mouse не входят в этот этап:
движение мыши использует logical deltas существующего UI pointer capture.
Отдельная CameraGame сохраняет reference ProbeGame и его старые сценарии.

Input transient, не checkpoint state. В packet нет caller dt/world pose; server
ограничивает flags/look и lease12fixed ticks (200ms) без повторного refresh.
Один UI sender,30Hz, ограниченный coalescing buffer, без task/queue на event.
Перед exchange проверяется exact ожидаемая runtime identity: старый packet не
переадресуется новому child после Replace. При reset не replay held input;
новая capture требует click. App host остаётся owner lifecycle; sample sender
drains до host/UI teardown. Unsupported optional input capability возвращает
явный ack, не разрушает working legacy runtime.
Acceptance: unit math/bounds/edge/lease/paused/restore/stale identity и Enerit
roundtrip; native actual UI routing + GPU pixels/камера/E/Escape/focus/resize/
Replace без stuck input, Debug/published Release с validation/cleanup; interactive
sample с работающими Editor commands. Комната/HUD/collisions — далее ENG5c.

Уточнение2026-10-21: первый ограниченный подэтап **ENG5a** — настоящий Vulkan
draw куба с depth buffer, perspective camera и простым opaque материалом в
существующем App-owned GPU viewport. Immutable render snapshot захватывается
под тем же lock, что simulation/checkpoint; это optional capability Game.Logic,
старый CPU/reference workload остаётся доступным. Пиксели3D не генерируются CPU.
Renderer/depth/pipeline принадлежат surface slots и освобождаются до device.
Проверки: геометрия/камера/материал, resize/suspend/resume, checkpoint Replace,
Debug/published Release с core/sync validation и нулевым live ownership после stop.
WASD/mouse/E/Escape, комната/HUD и standalone остаются ENG5b/ENG7; ENG5a не
объявляет весь ENG5 выполненным. Новый input wire contract будет уточнён в ENG5b.

Первый renderer contract/настоящий3D frame реализован в ENG5a.
Input contract/camera control реализованы в ENG5b. Порядок уточнён2026-10-22:
ARCH1a.1/2 и ENG5c.1/2 выполнены; далее [ENG5c.3](#eng5c3-следующий-шаг-collisions-камеры).
Далее развить согласованную небольшую комнату/HUD/управление
и отдельный standalone сценарий по ENG5/ENG7. Сохранить CPU default/явный GPU выбор,
App ownership, checkpoint/Replace, surface generations и cleanup.

Measured backlog: CPU generation/CRC/copy и callback cadence в Debug1280×720,
новый RGBA buffer на frame в reference GPU producer (~107MiB/s allocation).
Для оптимизаций воспроизводить этот baseline до/после; при переходе к настоящему
GPU renderer сначала заменить workload и повторить измерения, не переносить
reference timings на3D. VRAM/utilization providers, long resource trend,
physical DPI/loss/K7/final alpha остаются отдельными задачами.

## ENG7a: основной экран редактора — 2026-10-22

Этот исторический bounded этап остаётся реализованной основой. Дальнейшие
прикладные задачи и acceptance развёрнуты в [ED1–ED8](EDITOR_PLAN.md), без
дублирования checklist в общем engine плане.
Исторический WinExe/IsPackable=false и current-executable launch ниже описывают
профиль2026-10-22; целевая поставка заменена решением
[ARCH2](#arch2-aether-и-editor-как-пакеты--2026-10-27): library/App переход уже реализован,
runtime/assets/independent package acceptance остаются открыты.

По запросу пользователя после PA8a приоритетно реализовать первый основной экран
редактора; ENG5c.3 collisions и остальные engine задачи сохраняют свою точку
продолжения. Это ограниченный UI этап ENG7, не завершение всего toolset.

- Отдельное application `TrueMoon.Aether.Editor` (net10.0, IsPackable=false), default
  custom WindowFrame Alloy: borderless, minimize/maximize/restore/close/grip,
  Dark/Light и стандартные квадратные controls.
- Toolbar сверху: Build/Start/Play/Pause/Step/Stop/Replace/Cancel через существующий
  App-owned GameEditor. UI не блокируется IPC/compiler, команды отключены по
  acknowledged runtime state/candidate/operation. Stop/Cancel прерывают pending
  work; close прекращает admission и ждёт drain до освобождения borrowed context.
- Список объектов слева, живой runtime viewport в центре, read-only property grid
  справа и status/error presentation. Выбор сохраняется при pause/replace/stop и
  смене темы. Inspector пока читает authoring SceneSnapshot, не full runtime World.
- Первый dataset — demo room,7объектов; properties ID/XYZ/interactive/geometry/RGB.
  Список плоский, без притворной tree inheritance. Editable scene/asset/project
  persistence, runtime snapshot transactions, picking/gizmos/docking/logging и
  editor camera/gameplay input ведутся по ED1–ED8 и общим ARCH1c/d contracts.
- Нет references на ManualTests executable. Source checkout использует Game.Logic
  как внешний пример входного проекта; game assembly загружается только в child.
  RuntimeProtocol/rendering/IPC/process lifecycle остаются в Aether, UI composition
  и adapters — в приложении. Новый engine assembly не создаётся.
- Current-executable NativeRuntimeFactory запускает отдельный процесс `--runtime`;
  это два процесса при одном application binary. Отдельная runtime executable
  поставляется позже. Render surface960x540 вписывается в resizable central region.

Acceptance: exact command availability/selection/properties/layout/readonly/theme/
ownership tests в TrueMoon.Aether.Editor.Tests (xUnit); Debug/published Release native
smoke с3D pixels, distinct runtime PID, actual UI commands/checkpoint Replace,
selection/resize/theme/close/drain и zero resources; Vulkan validation включая
runtime teardown. Проверки DPI1/1.5/2 logical layout отделять от physical monitors.
Первый screen не закрывает K3/K7/K8/VRAM/final alpha, full World edit/MCP и
performance. [Приложение/запуск/границы](../../TrueMoon.Aether.Editor/README.md),
[фактические результаты](HISTORY.md#eng7a-основной-экран-редактора--2026-10-22).
