# Alloy / Argentis: состояние и точка продолжения

<a id="current-ui-baseline"></a>
## Текущее состояние

03.12.2026 UTC — элемент может объявить `OnWindowInput` с приоритетом. Argentis сохраняет приоритет модального диалога, а при равном приоритете обходит обработчики в порядке дерева. Viewport Aether использует декларацию для отмены жеста до оконной команды. На `1.2612.3.46-alpha` прошли 90 тестов оконного ввода Alloy. [Результаты](../engine/HISTORY.md#editor-viewport-window-input-2026-12-03).

03.12.2026 UTC — Aether использует маршрутизацию Argentis для сочетаний документов, Transform и инспектора. Проверены приоритет текстового ввода, Escape в диалоге и при числовом перетаскивании. На `1.2612.3.45-alpha` прошли 1779 Release-тестов редактора. [Результаты](../engine/HISTORY.md#editor-panel-shortcuts-2026-12-03).

03.12.2026 UTC — контекстный `BindItems` может получить строки преобразованием свойства модели. Запасная панель свойств Aether использует эту перегрузку и сохраняет строки по ключам. На `1.2612.3.41-alpha` прошли 83 теста привязок Alloy. [Результаты](../engine/HISTORY.md#editor-fallback-properties-2026-12-03).

03.12.2026 UTC — Fluent `BindItems` принимает свойство списка текущей модели и сохраняет строки по ключам. `BindText` с преобразованием принимает запасное значение для пустого контекста. На `1.2612.3.38-alpha` прошли 83 теста привязок Alloy и сценарий запасного обозревателя в полном наборе редактора. [Результаты](../engine/HISTORY.md#editor-fallback-explorer-2026-12-03).

03.12.2026 UTC — проекты могут включить генерацию внутренних Fluent-сеттеров для своих контролов. На `1.2612.3.25-alpha` в изолированной копии коммита прошли 64 теста генератора и 6 сценариев независимого пакетного потребителя. [Результаты](HISTORY.md#uia1f4a-local-fluent-setters).

03.12.2026 UTC — при сборке Argentis Fluent-сеттеры генерируются автоматически из CLR-обёрток `UiProperty<T>`. На `1.2612.3.21-alpha` прошли 62 теста генератора, 85 тестов заголовка Aether и 6 сценариев независимого пакетного потребителя. [Результаты](HISTORY.md#uia1f4a-automatic-fluent-setters).

02.12.2026 — `TreeView.WithContextMenu` открывает контекстное меню по правому клику или Shift+F10. Смена выбора закрывает меню, Escape возвращает фокус в дерево. Иерархия Aether объявляет команды и ключ актуальности. [Проверки](HISTORY.md#uia6-tree-context-menu).

02.12.2026 — `WithPopup` передаёт жизненный цикл немодального popup overlay-хосту. На пакетной форме напрямую и через Hosting проверены Escape, Tab, резервный фокус и очистка при отсоединении кнопки. Сведения и Edit Preview в строке состояния Aether переведены на декларацию. [Проверки](HISTORY.md#uia6-modeless-popup).

02.12.2026 — на `1.2612.2.18-alpha` в Release прошли 1429 тестов Alloy, 247 Hosting и 1755 Editor. [Отчёты проверки перед публикацией UIA6](HISTORY.md#uia6-delivery-1-2612-2-18).

02.12.2026 — popup привязан к подключению своего владельца. Смена подключения закрывает прежний popup при следующем проходе хоста. [Проверки на строке состояния Aether](../engine/HISTORY.md#editor-status-bar-contextual-overlay).

02.12.2026 — `CreateRefreshQueue` привязывает обновления к элементу окна. Последнее ожидающее действие выполняется на UI-потоке после подключения, а освобождение очереди снимает подписку и отбрасывает работу. [Проверки](HISTORY.md#uia6-window-refresh-queue).

02.12.2026 — `ui.MenuBar()` выбирает ближайший overlay-слой, а из заголовка — слой содержимого окна. При переносе меню меняет хост и освобождает старый popup. Для ручного открытия доступен `IOverlayHost`. [Проверки](HISTORY.md#uia6-contextual-overlay-host).

02.12.2026 — `OnWindowInput` объявляет действие после закрытия меню текущего окна. Argentis закрывает popup, сворачивает раскрытые полосы и восстанавливает фокус. [Проверки](HISTORY.md#uia6-window-input-menus).

02.12.2026 — однострочный `Text` поддерживает `Ellipsis()` и `CenterTextVertically()`. Подпись заголовка Aether использует штатный презентер и сохраняет полный текст для доступности и подсказки. [Проверки](HISTORY.md#uia6-standard-text-caption).

02.12.2026 — `ui.Icon(UiSymbol)` показывает пассивную иконку через штатный презентер. Логотип в заголовке Aether использует этот контрол. [Проверки](HISTORY.md#uia6-passive-icon).

02.12.2026 — `Gestures` предоставляет общие сочетания редактирования и сохранения. Ими пользуются текстовые редакторы Argentis и заголовок Aether. [Проверки](HISTORY.md#uia6-gestures).

02.12.2026 — `WithTitleBarActivity` связывает раскрытие оконного заголовка с состоянием меню. Проверены фокус в popup и сворачивание после закрытия. [Результаты](HISTORY.md#uia6-title-bar-activity).

02.12.2026 — односторонние Fluent-привязки поддерживают явный `fallback` при пустом `DataContext`. Заголовок Aether связывает текст, доступные имена, иконки и подсказки с моделью. [Проверки](HISTORY.md#uia6-header-bindings).

02.12.2026 — `OnWindowInput` и `OnInput` объявляют оконную и локальную обработку ввода. Проверены текущий контекст, отсоединение, границы сессии и приоритет диалога. [Результаты](HISTORY.md#uia6-fluent-input).

02.12.2026 — `MenuAction.ToggleTheme` переключает палитру через менеджер сессии, в которой открыто меню. Проверены два заголовка Aether с общей моделью и независимыми темами. [Результаты](HISTORY.md#uia6-menu-theme).

01.12.2026 — `RequestFocusAfterLayout` передаёт фокус после применения привязок и раскладки. Пакетная форма проверена напрямую и через Hosting, интеграция — на двух панелях Aether. [Проверки UIA6](HISTORY.md#uia6-deferred-focus).

01.12.2026 — на `1.2612.1.15-alpha` `ScrollViewer.Follow` задаёт край прокрутки при изменении высоты содержимого или панели. Пакетная форма в двух хостах и диагностика Aether подтвердили начало, конец, паузу и отсутствие отрисовок в покое. [Проверки UIA6](HISTORY.md#uia6-scroll-follow).

01.12.2026 — однострочный `TextBox` ведёт локальную историю при положительном `UndoLimit`. В инспекторе Aether поля RGB обрабатывают отмену и повтор ввода напрямую. На заголовке панели эти клавиши управляют историей сцены. [Проверки UIA6](HISTORY.md#uia6-material-field-history).

01.12.2026 — на `1.2612.1.12-alpha` контейнер объявляет `WithFocusShortcut`. Сессия находит ближайшую доступную команду от элемента с фокусом до границы модального диалога. Пакетная форма прошла сценарий в прямом хосте и через Hosting. [Проверки UIA6](HISTORY.md#uia6-focus-shortcut).

01.12.2026 — на `1.2612.1.11-alpha` сессия восстанавливает фокус по `SemanticId` в объявленной области. На пакетной форме оба хоста подтвердили ввод в пересозданный редактор и активацию резервной кнопки с клавиатуры после удаления поля. [Напрямую и через Hosting](HISTORY.md#uia6-package-focus-recovery) · [Инспектор Transform](HISTORY.md#uia6-tree-focus).

01.12.2026 — в инспекторе Aether проверена замена модели Transform при фокусе в поле X. Существующий редактор показывает черновик новой модели и принимает ввод после синхронизации строк. Подписки View на прежнее поле снимаются при замене контекста. [Тесты и окно Editor/OpenGL](HISTORY.md#uia6-transform-rebind).

01.12.2026 — независимая форма PA1 переключает документ через строку списка. Прямой хост Skia и Hosting/OpenGL на пакетах `1.2612.1.10-alpha` проверили возврат к двум разным черновикам и содержимое обоих файлов. [Результаты](HISTORY.md#uia6-document-list).

01.12.2026 — на `1.2612.1.10-alpha` пакетная форма проверена с управляемыми часами в прямом хосте и через Hosting. До истечения задержки Tooltip оба хоста выполнили ноль дополнительных отрисовок. В срок оба отрисовали подсказку один раз, окно OpenGL показало этот кадр. [Результаты](HISTORY.md#uia6-tooltip-deadline).

01.12.2026 — на `1.2612.1.9-alpha` два экземпляра пакетной формы сохранили собственные тему, фокус и popup. После закрытия одной формы вторая продолжила принимать ввод. Проверены снятие подписок закрытой формы, отмена отложенного сворачивания меню и очистка очереди. [Прямой хост и Hosting](HISTORY.md#uia6-two-forms).

01.12.2026 — пакетная форма на `1.2612.1.9-alpha` прошла асинхронное сохранение в прямой сессии и через Hosting. Ошибка и отмена сохранили прежний файл и черновик. При замене модели старая запись завершилась в своём документе, пока новая модель продолжала собственную запись. [Результаты](HISTORY.md#uia6-async-save).

01.12.2026 — на `1.2612.1.9-alpha` сессия ведёт числовые переходы меню, фона заголовка и строки состояния, а также рамки окна. При `Theme.ReduceMotion` сразу применяется конечное состояние. Проверены пакетная форма в двух хостах и меню заголовка Aether. [Результаты](HISTORY.md#uia6-motion).

01.12.2026 — на `1.2612.1.8-alpha` менеджер тем сессии применяет выбранное оформление ко всему дереву. Смена темы проверена на пакетной форме напрямую и через Hosting, изоляция окон — через две сессии, команда заголовка Aether — в оконном профиле. [Результаты](HISTORY.md#uia6-theme-manager).

01.12.2026 — `WithDialogFocus` задаёт начальную цель, действие Escape и необязательную резервную цель. Сессия отвечает за цикл Tab и возврат фокуса. Независимая форма и диалог документов Aether проверены на `1.2612.1.6-alpha`. [Результаты](HISTORY.md#uia6-dialog-focus).

Сбой повторного показа ошибки сохранения из этого прогона воспроизведён и исправлен в модели документов Aether. [Проверка панели на двух порядках обновления](../engine/HISTORY.md#editor-document-save-retry).

01.12.2026 — инспектор Aether использует штатный `Tooltip`. Выбор сущности задаёт `TooltipContext` для вложенных контролов. Сессия отменяет подсказку при смене выбора и подавляет её во время захвата указателя. [Проверка UIA6](HISTORY.md#uia6-inspector-tooltip).

01.12.2026 — View задаёт `Tooltip` у контрола и при необходимости `DisabledTooltip` для недоступного действия. Сессия будит хост по истечении задержки темы, проверяет геометрию и рисует подсказку. Уход указателя, отсоединение цели и открытие меню отменяют показ. Заголовок и строка состояния Aether используют этот механизм. [Независимая форма](HISTORY.md#uia6-pointer-tooltip) · [проверка Aether](HISTORY.md#uia6-aether-tooltip).

01.12.2026 — первый срез UIA6 на `1.2612.1.1-alpha` перевёл фабрику и хосты
на `IUiSession`. Независимая форма из Argentis прошла сценарий ввода, сохранения
и закрытия напрямую и в окне Hosting. На `1.2612.1.2-alpha` заголовок Aether перешёл на
`WhenWidthAtLeast`, viewport — на `IUiViewportGeometry` и `IInputContext`.
[Проверка фокуса, жестов и отсоединения](HISTORY.md#uia6-aether-width-input). Для сценариев Studio целевым потребителем станет модуль
«Видео» в TrueMoon.Tales.Editor по мере миграции. [Проверка](HISTORY.md#uia6-session-form) · [план UIA6](PLAN.md#uia6-runtime).

30.11.2026 — `BindGroups(data => data.MenuGroups)` следует за текущим
`DataContext`. При замене контекста команды предыдущего popup блокируются
до обновления дерева. Пустой снимок отключает кнопку меню. На
`1.2611.30.2-alpha` прошли 1383 теста Alloy и 246 тестов Alloy.Hosting.
[Контекстная привязка меню](../../TrueMoon.Argentis/PACKAGE.md).

30.11.2026 — `MenuBar.SetGroups` и Fluent-привязка `BindGroups` применяют
снимки групп на UI-потоке. Кнопки групп сохраняются по Id. Изменение или
удаление открытой группы закрывает popup и возвращает фокус кнопке «Меню».
Изменения других групп сохраняют popup и фокус. При перестановке групп
popup следует за кнопкой. На `1.2611.30.1-alpha` прошли 1383 теста Alloy
и 246 тестов Alloy.Hosting.
[Контракт меню](../../TrueMoon.Argentis/PACKAGE.md).

30.11.2026 — `ui.Create<TControl>` принимает `UiArgument.Named` в Hosted и
прямой `UiSession`. Имена различают параметры одного типа. Явный `null`
занимает параметр до разрешения зависимостей и подстановки значений по
умолчанию. На `1.2611.29.9-alpha` прошли 1380 тестов Alloy и 246 тестов
Alloy.Hosting в Debug/net11.0, включая Cobalt и Microsoft DI.
[Контракт аргументов и фабрик](../../TrueMoon.Alloy.Hosting/README.md).

29.11.2026 — при отсутствии фабрики для `ui.Create` штатный Hosted-реестр
выбирает самый длинный публичный конструктор по правилу Cobalt. Аргумент
из разметки передаётся по точному типу, остальные параметры разрешает DI.
Прямая `UiSession` использует конструктор, точно совпадающий с заданными
аргументами. На `1.2611.29.7-alpha` прошли 243 теста Alloy.Hosting и
8 тестов отложенной композиции Alloy в Debug/net11.0.
[Создание контролов и владение](../../TrueMoon.Alloy.Hosting/README.md).

29.11.2026 — `Element.CaptureAttachmentDispatcher()` доступен оконной
композиции. На UI-потоке он возвращает функцию отправки в очередь текущего
присоединения. При отсоединении элемента поставленные через неё вызовы пропускаются.
[Пример с повторным присоединением окна](../../TrueMoon.Aether.Editor.Tests/EditorHeaderViewTests.cs).

29.11.2026 — [UIQA.4](PLAN.md#uiqa-agent-checks) закрыт на инспекторе камеры в
узкой панели 168×620: подпись поля читается, длинная кириллическая диагностика
переносится и не перекрывает поле, фокус, выделение и ошибка различаются,
Ctrl+Enter отклоняется без правки документа, Esc снимает черновик и оставляет
фокус на поле, исправленный черновик коммитится с клавиатуры. Скалярные поля
инспектора получили адресный ID `editor.inspector.field.<componentId:N>.<key>`.
Пара raster-профилей UIQA прошла 10/10, нативный `AetherEditorHost` повторяет
UIQA.3 после переноса probe-хелперов. В профиле потребителя `SourceDebug` случай
`WindowRoot` прошёл, а `Workflow` завершился ошибкой
`Committed asset capture required.` (`EditorPreview.cs:96`). После перехода
на штатную команду запуска Preview `Workflow` прошёл в `SourceDebug` и
`PackageRelease` с одинаковым кадром восстановления.
[Проверка Aether](../engine/HISTORY.md#editor-preview-recovery-command-2026-11-29).
[Профиль и результаты](HISTORY.md#uiqa4-extreme-states-2026-11-29).

29.11.2026 — [UIA5](PLAN.md#uia5-view-composition) завершён на
`1.2611.29.1-alpha`: интерфейсная композиция, динамический слот и
миграция потребителей. [Приёмка](HISTORY.md#uia55-acceptance): оба Editor-хоста,
оба DI, независимые NuGet-потребители, Player HUD и Studio. Пакеты
импортированы локально; полная alpha-матрица остаётся отдельной.
[Композиция экранов Aether](../engine/UI_PLAN.md) остаётся отдельным обсуждением.

28.11.2026 — хедер Editor использует собственную модель окна и создаёт меню
через `ui.MenuBar(...)` с фабрикой сессии. На штатном Windows/OpenGL host
проверены узкое раскрытое меню, горячие клавиши и возврат фокуса.
[Контракт и проверки](HISTORY.md#editor-header-model-2026-11-28).

28.11.2026 — SkiaSharp и расширенная Windows x64 DLL обновлены до `4.158.0`
на `1.2611.28.15-alpha`. Прошли ABI, Vulkan interop, сравнение контрольных
точек трёх бэкендов и 40 пакетных прогонов. Строгий профиль теней по-прежнему
выходит за допуск на той же сцене, что и M157. Проверка размытия прошла.
[Сборка, SHA и результаты](HISTORY.md#skiasharp-41580-2026-11-28).

28.11.2026 — UIA4 завершён в рабочей копии на `1.2611.28.14-alpha`.
Прошли 1374 теста Alloy, 225 Alloy.Hosting, 46 Argentis.Generator и 1675 Editor.
Пакетный `view-composition` прошёл на Raster/OpenGL. Нативная иерархия проверила
счётчик детей, перенос, Undo/Redo и сохранение с повторным открытием.
[Результаты итогового среза](HISTORY.md#uia411-typed-tree-2026-11-28).

Каждый этап имеет отдельную запись. Сохранены фокус и геометрия семи раскладок Editor.
Перенос текста сравнивался с прежней подсказкой по строкам, геометрии и CPU-пикселям.
Подсказки открываются по наведению, тема задаёт задержку. Списки каталога, переимпорта
и слотов сохраняют живую строку при смене снимка. Общие размеры дорожек применяются
в компактных секциях по результату замера 512 ячеек.
[Архив этапов](HISTORY.md#uia4-remaining-archived),
[замеры](PERFORMANCE_BASELINE.md#uia412d-shared-size-2026-11-28).

<a id="uia413b-header-grid-2026-11-28"></a>
28.11.2026 — UIA4.13, этап B закрыт на `1.2611.28.6-alpha`. Меню Editor
занимает оставшуюся ширину. Кнопки симуляции сохраняют положение при раскрытии.
Шапка меняет файловую ветвь при пересечении 368 логических единиц, включая
перераскладку без изменения viewport. Ветвь создаётся фабриками текущей сессии
через `BuildSubtree`. Генератор поддерживает target-typed `new(...)`.
Release — 3296 пройденных тестов. Windows/OpenGL smoke проверил штатный размер
и шапку 350 при масштабе 1,5. Файловое меню открывается мышью, группа «Симуляция»
доступна с клавиатуры. [Результаты](HISTORY.md#uia413b-header-fixes-2026-11-28).

28.11.2026 — в [UIQA](PLAN.md#uiqa-agent-checks) запланирована проверка
сочетания узкой панели, длинного сообщения и клавиатурного ввода. Методика
добавлена в `truemoon-ui`, выполнение критерия остаётся открытым.


<a id="uia412a-grid-stage-a-2026-11-28"></a>
28.11.2026 — UIA4.12, этап A (адресная сетка в движке): `Grid`, `GridTrack` и `GridLength` в
`Argentis/Layout/Grid.cs`, `GridTrack.cs`, `GridLength.cs`. Контрол выдаёт только прямоугольники
ячеек — `Margin`, `Padding`, `Min`/`Max`, `Width`/`Height` и выравнивание остаются в
`Element.Measure`/`Arrange`. Дорожки: `Auto`/`Star(share)`/`Pixel` типизированно или спецификацией
`SetColumns("Auto, 1*, 96")`, у дорожки `Minimum`/`Maximum`; отказ приходит до изменения дерева
(отрицательный `Pixel`, share ≤ 0, `Maximum` меньше `Minimum`, `1**`, незнакомый токен — в сообщении
параметр, позиция и значение). Размещение — attached-свойства `Grid.RowProperty`, `ColumnProperty`,
`RowSpanProperty`, `ColumnSpanProperty`, `RowSpacingProperty`, `ColumnSpacingProperty` и fluent
`.Cell(...)` из `Views/UiBuildExtensions.cs`, который пишет те же attached-значения; `Grid`
зарегистрирован в `Alloy/Runtime/UiControlFactories.cs`, поэтому доступен обычным сессиям и View.
Разрешение: сначала колонки, затем строки; `Auto` доращивается под span, `Star` делит остаток
пропорционально share внутри границ; третий проход measure получают только cells с span по строкам и
cells в `Star`-строке. `Star` на открытой оси остаётся на `Minimum`, при нехватке оси `Star` падает к
`Minimum`, `Auto`/`Pixel` не сжимаются — контент выходит за сетку; перекрытие ячеек разрешено и
рисуется в порядке детей. Граница этапа зафиксирована в `TrueMoon.Argentis/PACKAGE.md`:
`SharedSizeGroup`/`SharedSizeScope` в поставке отсутствуют. Версия сборки
`1.2611.28.1-alpha` → `1.2611.28.2-alpha`.

Проверки этого прогона: `TrueMoon.Alloy.Tests` — 1359 пройдено, 0 не пройдено (из них новые
`GridLayoutTests` — 22 теста: `Auto`/`Pixel`/`Star`, пропорция share, `Star` на открытой оси,
переполнение при малой оси, дорастание `Auto` под span и отказ при `Maximum`, скрытые дети,
перекрытие, `Margin` и выравнивание, адресная смена размещения у присоединённого ребёнка, отказ
`.Cell` до принятия ребёнка, отказ размещения вне дорожек, разбор спецификации и её диагностика);
`TrueMoon.Argentis.Generator.Tests` — 38 пройдено (новые `GridCellTests` — 2 теста: именованная часть
и выводимая роль внутри `.Cell(...)`, генератор править не пришлось); 
`TrueMoon.Alloy.Hosting.Tests` — 225 пройдено. Сборка `TrueMoon.slnx` в Release — 0 ошибок.
`TrueMoon.Aether.Editor.Tests` и нативные smoke этого среза не запускались: `Grid` пока не имеет
прикладного потребителя, пиксельных проверок сетки нет.

Стенд: новая группа `layout-grid` (8 замеряемых операций + `NoOp`, размеры 8/64/512 ячеек) в
`Benchmarks/TrueMoon.Argentis.Benchmarks/LayoutGrid.cs`; `WorkloadVerification.GridLayout` проверяет,
что сетка и её ручной компаратор дают одну геометрию (ширина звёздной колонки ±0.5, одинаковая полная
высота, одинаковый `x` колонки значения, реакция на сужение слота и на более длинную подпись) —
`--verify` даёт `VIEW_BASELINE_VERIFIED`. Первый замер — `TestResults/ViewBaseline/run-grid-stageA-01`
(6 процессов, 54 результата): стационарный проход сетки не аллоцирует вовсе (0 байт против 120…44 272
байт у ручной формы), `StarRemeasure` у сетки быстрее (71/70 µs против 96/93 µs при 512), а чистый
`MeasureRepeat` и сборка сцены — дороже (49/49 против 3/3 µs и 501/508 против 78/76 µs при
аллокаций меньше на 45 472 байта); механизм разницы по времени не установлен. Полные пары, читка и
решение о применении — [база стоимости](PERFORMANCE_BASELINE.md#uia412a-grid-layout-2026-11-28).

Пакетный профиль `view-composition` (`ManualTests/AlloyPackageConsumer`) расширен consumer-сценарием
сетки: `ui.Grid().Named("TrackGrid").WithRows/WithColumns/RowSpacing/ColumnSpacing/Cell(...)` с span
через две колонки и проверкой `Bounds` после layout — `TestResults/AlloyPackages/run-grid-stageA-02`,
9 пакетов `1.2611.28.2-alpha.ui.20261128125453253`, consumers `generated` и `di-only`, Debug,
raster и opengl — пройдены. Этот профиль и нашёл две ошибки в самом проверочном коде consumer
(порядок аргументов перегрузки `.Cell(row, column, rowSpan, columnSpan, child)` и разбор
`GridLength` через `Kind`, а не вымышленные `IsStar`/`IsPixel`) — в репозитории они исправлены до
приёмки.

Особенность инструментальной проверки этого прогона: языковой сервер C# удерживает Debug-выходы
`TrueMoon.Argentis.Generator.dll`, поэтому Debug-сборка этого проекта прерывается MSB3027/MSB3021,
снимок проекта `TrueMoon.Argentis.Benchmarks` в языковом сервере ссылается на устаревшую сборку
`TrueMoon.Argentis` и выдаёт CS0246/CS0103 на `Grid` и `GridLength` в новом файле стенда. Roslyn
из MSBuild те же файлы компилирует: Release-сборка решения — 0 ошибок, а Debug `TrueMoon.Argentis`
с `-p:BuildProjectReferences=false` собирается и содержит новые типы. Проверка этого среза
выполнялась в профиле Release/net11.0.


<a id="uia41-keyed-rebind-allocation-2026-11-28"></a>
28.11.2026 — UIA4.1 (снятие источника в привязке списков): `CollectionBinding` больше не аллоцирует
массив снапшота на каждое обновление и не держит четыре словаря. Источник копируется в переиспользуемый
буфер через `ICollection<T>.CopyTo` (`Argentis/Bindings/CollectionBinding.cs:107-121`, хвост буфера
обнуляется `:172-173`), строка и её запись источника переезжают одним значением
`Dictionary<TKey, BoundRow>` (`:20-21`, `:158-165`), предпроход валидации пишет ключи в `_snapshotKeys` и
использует `_prepared` как множество увидленных ключей (`:134-144`), коммит — обмен `_nodes` и `_prepared`
(`:175-181`). Публичный контракт не менялся, семантика отказа тоже: пустой ключ, дубликат ключа и чужой
subtree по-прежнему отсекаются до создания первой строки (`CollectionBindingTests`, новых тестов срез не
добавлял). Версия сборки `1.2611.27.13-alpha` → `1.2611.28.1-alpha`.

Экономия ровно равна размеру прежнего массива — 8·строк + 32 байта: −344 / −2 528 / −20 000 байт при
39 / 312 / 2496 строках во всех кейсах группы `keyed-binding`, которые снимают источник целиком, и в
охранной группе `collection-binding` (reference-ключи, `ObservableCollection`). Единственное наблюдение
медианой вверх — бимодальный `KeyedAppendRemoveRow` при 312: 84 128 → 85 744 (+1 616), потому что медианы
сторон попадают в разные моды; сами модовые значения падают ровно на формулу (84 128 → 81 600 и
88 280 → 85 744). Время по группе смешано и улучшением всей правки не является:
`KeyedMoveFirstRowToEnd` 1 975 → 1 395 µs и `KeyedRebuildSameKeys` 147 → 95 µs при 2496, но
`KeyedRefreshUnchanged` 173 → 212 µs и `KeyedAppendRemoveRow` 1 652 → 1 964 µs; механизм ухудшения не
установлен. Решение принято по побайтовой формуле. Пара до/после и полные диапазоны проходов —
[база стоимости](PERFORMANCE_BASELINE.md#uia41-keyed-rebind-allocation-2026-11-28).

Заодно исправлено прежнее объяснение в [UIA4.3](PERFORMANCE_BASELINE.md#uia43-addressable-layout-2026-11-27):
рост `KeyedRebuildSameKeys` до 231/243 µs при неизменных байтах причинно не объяснён кэшем валидности. Шесть
проходов незменённого движка на том же размере дают 103…201 µs, но это две сборки с разными отпечатками dll
(`BD205EED…` и `A8C61604…`), а 231/243 лежит выше этой полосы: относить рост к кэшу или к разбросу сборок и
прогонов этими числами нельзя — прежняя атрибуция недоказана, а не опровергнута. Что замер действительно
разделяет, так это совокупную стоимость смены значений на всех строках (`rebind` + присваивание свойства +
инвалидация + перемерка пути): `KeyedSwapPrebuiltModels` стоит 872…891 µs и 579 632 байта при 2496 против
92…118 µs и 270 232 байт у `KeyedRebuildSameKeys` с теми же значениями, то есть по медианам
(882 − 95)/2496 ≈ 315 ns и ≈124 байта на строку; слагаемые стенд не измеряет порознь. Следующий шаг по этой
ветке — коалесинг этой цепочки при массовой смене значений строк, а не адресный сброс черновика привязки.

Стенд: новый кейс `keyed-binding.KeyedSwapPrebuiltModels` (обмен двух предсобранных наборов моделей, без
аллокации модели внутри сэмпла) и набор `RenamedModels` в `Benchmarks/TrueMoon.Argentis.Benchmarks`,
проверка `keyed equal-key swap reuses the row` в `WorkloadVerification.KeyedBinding` входит в `--verify`;
`RunBaseline.ps1` считает группу восемью методами. Артефакты пары — `TestResults/KeyedRebind-20261128/`.

Граница среза: `Bindings/VirtualizingCollectionBinding.cs` намеренно не менялся — у него своя схема
`_nodes`/`_prepared`/`_instances`/`_preparedInstances`/`_seenKeys` (`:28-32`) и своя группа измерения
`virtualized-binding`; расхождение двух реализаций привязки этим срезом не закрывалось. Публичный контракт
`BindItems`/`RefreshItems` и `TrueMoon.Argentis/PACKAGE.md` не менялись: изменён только `internal`-тип,
гарантия «отвергнутый снимок источника не создаёт строк и не трогает выжившие» по-прежнему закреплена
`CollectionBindingTests.DuplicateOrNullItems_RejectSnapshotBeforeFactoryAndPreserveTree`. Пакетный профиль
`RunPackageSmoke.ps1` в срезе не запускался — публичные API и native/GPU-пути те же.

Прогоны (28.11.2026, Release/net11.0, SDK 11.0.100): `TrueMoon.Alloy.Tests` — 1337 пройдено, 0 не пройдено
(счёт совпал с предыдущим срезом), `TrueMoon.Alloy.Hosting.Tests` — 225, `TrueMoon.Aether.Editor.Tests` —
1656, `TrueMoon.Argentis.Generator.Tests` — 36, `TrueMoon.Argentis.Benchmarks --verify` —
`VIEW_BASELINE_VERIFIED`. Нативный smoke инспектора прошёл на новой сборке: `--smoke-inspector --project
TestResults/InspectorSmoke-20261128-keyedrebind/Documents.aetherproj --smoke …/out` — `"Passed": true`,
`"Reaped": true`, `"ViewDisposed": true`, `ValidationErrors: 0` при `ValidationReports: 1`, нули на
`UiSessions`/`Mappings`/`GpuResources`/`GpuHandles`; фикстура — свежая копия
`InspectorSmoke-20261128-ui44` без `out`, `*-edited*` и `*.write-lock`. Project-free профиль хоста
(`--smoke` без `--project`) — `TestResults/KeyedRebind-20261128/native-smoke/report.json`, те же нули.

<a id="uia44-view-scope-2026-11-28"></a>
28.11.2026 — UIA4.4 (четвёртая часть: область View и её слот контента): отдельного объекта области больше
нет — `Argentis/ElementScope.cs` удалён (93 строки), индекс именованных частей, проверка дублей, обновление
индекса при `TreeChange` и разрешение стиля выполняет сам `View` (`Views/View.cs:161-240`);
`Element.OwnedScope` — это `View`, для корня области равный `this` (`Views/View.cs:26`, `Element.cs:379`,
обход `ResolveThemeStyles`/`FindScope`/`RefreshViewStylesCore` не менялся — `Element.cs:607-631`). Узел View
стоит на 32 байта дешевле: объект области (40 байта) и поле-ссылка на него ушли, два слота (словарь частей и
область стиля) переехали в сам View; словарь, как и раньше, заводится при первом именованном элементе.

`View` больше не наследует `ContentControl` — слот контента (`Child`, `Children`, `SetContent`, `MeasureCore`,
`ArrangeCore`) объявлен прямо в `View` (`:17-51`) с теми же правилами владения (`ValidateChildChange`,
`TreeChange.Acquire`, `Orphan`/`Adopt`, откат при отказе проверки). `ContentControl` остаётся обычным
контент-хостом (`SplitView`, legacy-блоки, демонстрационные панели); проверка `element is ContentControl` для
View-узла больше не истина — в репозитории такое место одно, `ManualTests/AlloyVulkanTest/WindowComponentProbe.cs:146`
переведён с fluent-`Content(...)` на `SetContent(...)`. Генератор частей признаёт аргумент `SetContent`
позицией контента по владельцу-`View` (`Argentis.Generator/ViewPartsGenerator.cs:141-148`) вместо типа
`ContentControl`; `ViewStyleBuilder` проверяет принадлежность части сравнением `part.FindScope()` с самим
View (`Styling/ViewStyleBuilder.cs:15`). Формулировка публичного контракта и миграция — в
[PACKAGE пакета](../../TrueMoon.Argentis/PACKAGE.md), версия `1.2611.27.12-alpha`.

Стенд: постоянная группа `view-node` в `Benchmarks/TrueMoon.Argentis.Benchmarks/Cases.cs` (строка = `BenchView`
с контентом из конструктора, 4 узла на строку), проверка `WorkloadVerification.ViewNode` (слот контента View
заполнен, измеряется и отдаёт ненулевую высоту) входит в `--verify`; `RunBaseline.ps1` знает размеры и число
методов группы. Пара до/после — [база стоимости](PERFORMANCE_BASELINE.md#uia44-view-scope-2026-11-28):
сборка сцены −1 248 / −9 984 / −79 872 байта при 39 / 312 / 2496 строках (ровно 32 байта на View), проход по
готовой сцене — те же байты, время в пределах разброса проходов; охранная группа `node-cost` совпала побайтово
на всех размерах. «До» снято на чистом HEAD `73e76e0d` в отдельном ovnfs-чекауте с теми же файлами стенда.

Прогоны (28.11.2026, Release/net11.0, SDK 11.0.100): `TrueMoon.Alloy.Tests` — 1337 пройдено, 0 не пройдено
(до среза 1332); `TrueMoon.Alloy.Hosting.Tests` — 225 (до 224, новых тестов срез не добавлял — счёт
воспроизведён тем же прогонком); `TrueMoon.Argentis.Generator.Tests` — 36; `TrueMoon.Aether.Editor.Tests` —
1656 (до 1654); `TrueMoon.Argentis.Benchmarks --verify` — `VIEW_BASELINE_VERIFIED`.

Нативный smoke инспектора прошёл на новой сборке: `--smoke-inspector --project
TestResults/InspectorSmoke-20261128-ui44/Documents.aetherproj --smoke …/out` — `report.json`
`"Passed": true`, `"ViewDisposed": true`, нули на `UiSessions`/`Mappings`/`GpuResources`/`GpuHandles`,
`ValidationReports: 1` при `ValidationErrors: 0`; экран (иерархия, инспектор, поповеры, блок свойств)
живёт на собственном слоте контента View. Прежняя фикстура `InspectorSmoke-20261128` не переиспользована —
свежая копия с чистым `Scenes/Inspector.aetherscene`.

Хост native smoke запускается прямо: `bin/Release/net11.0/AetherEditorHost.exe` после `dotnet build
-c Release`. Проверенная форма `dotnet run --project src/ManualTests/AetherEditorHost -c Release --nologo
-v q -- <аргументы профиля>` вернула «Invalid editor arguments» в обеих испробованных последовательностях
флагов; прямой exe те же два порядка принимает (парсер доходит до валидации комбинации/открытия файла).
Старый `bin/Release/net10.0` несёт прежние сборки рендеринга и воспроизводит уже исправленные дефекты.

Пакетная приёмка профиля `view-composition`: `ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1
-ViewCompositionOnly -RunDirectory TestResults/AlloyPackages/uia44-view-scope` на версии
`1.2611.27.12-alpha.ui.20261127181900433` (SDK 11.0.100, Debug, растр+OpenGL) — `completed: true`,
`failure: null`, девять упакованных пакетов, шесть сценариев потребителя (`generated` с Cobalt и без него,
`di-only`, каждый на растре и OpenGL) без падений. `TrueMoon.Argentis.dll` в пакете (`lib/net11.0`) побайтово
совпал с продьюсером `bin/Release/net11.0` — SHA-256 `F815586F…`; HEAD до и после прогона `7c9f5b9`,
сборка продьюсера выполнена после коммита среза.

<a id="uia47-generated-view-parts-2026-11-28"></a>
28.11.2026 — UIA4.7 (объявление контента во всех точках и типизированные View-части): для тестов
генератора в репозитории отдельный проект `TrueMoon.Argentis.Generator.Tests` (36 тестов; `TestHelper`
компилирует исходники с генератором, `AssertDiagnostic` проверяет код и строку диагностики).
`ReadContentFactories` (`Argentis.Generator/ViewPartsGenerator.cs:95-146`) признаёт точки объявления
контента View: инлайн-`Content(...)` в конструкторе, `DeclareContent(...)`, метод владельца в один шаг
(`IsFrameworkContent`, `:122-129`) и `SetContent` в `OnContentPrepared` (`:146`). Найденный, но
нераспознанный `Content` даёт ошибку ARG022 (`:27`) вместо тихой потери свойств; ручной
`GetRequiredPart`/`TryGetPart` на месте сгенерированного свойства — предупреждение ARG023 (`:31`,
поиск `:301-303`). Дочерние View-части больше не исключены: часть с типом, выводимым от `View`,
получает типизированное свойство, а область индексирует и имя корня дочерней области — поиск
имени внутри остаётся за самой дочерней областью (тогда `Argentis/ElementScope.cs:31-36`, с 28.11.2026
индекс живёт в `Views/View.cs:161-219`, движковые
`ViewPartScopeTests`). Инспектор переведён на генерацию: из `EditorInspectorView` удалены
`NamedControls _parts = null!` и 13 ручных пробросов, partial-панели (Materials/Textures/Meshes)
объявляют инлайн-ключи `Named(...)` с суффиксом `…Part`, внешние потребители (тесты, ManualTests)
обращаются через сгенерированные свойства; `EditorInspectorPartIdentityTests` проверяет, что свойства
видят живой контрол и после пересоздания строки.
На нативном smoke `--smoke-inspector` всплыла подмена шрифта в Skia: системный face
`Segoe UI Variable Text` на текущем OS не содержит U+FFFD, и explicit catalog бросал
исключение при раскладке rich text с emoji; теперь подмена деградирует в `.notdef`,
раскладка и ввод не падают (`SkiaRichTextLayout.cs:182-196`, формулировка контракта —
`RICH_TEXT_EDITOR.md` и PACKAGE пакета рендеринга).

<a id="uia48-view-registration-contract-2026-11-28"></a>
28.11.2026 — UIA4.8 (контракт регистраций View): выбор конструктора закрытой `.View<TView>()`
регистрации явный. `[ViewConstructor]` (`Alloy.Hosting/ViewConstructorAttribute.cs:6`) отмечает
активирующий конструктор; `ConstructorActivation.SelectedConstructor`
(`CodeGeneration/ConstructorActivation.cs:36-61`) принимает отмеченный (только публичный, ровно один —
иначе ARG020 с причиной) или единственный самый длинный публичный; ничья без отметки — ARG024
(`ViewRegistrationGenerator.cs:24-27`). Генерируемая активация оборачивается в
`ViewConstructor.Construct` (`ViewConstructorAttribute.cs:9,41-58`) — дети, созданные фабриками и не
взятые в дерево, отслеживаются и утилизируются при сбое конструкции или раньше родителя. Второй
`SyntaxProvider` собирает явные регистрации компиляции (`services.View<>()`, `Singleton<>()`,
`Transient<>()`, `Instance<>()`), и генерация проверяет замкнутость графа: не зарегистрированный
дочерний View конструктора — ARG025, незарегистрированный сервис — ARG026
(`ViewRegistrationGenerator.cs:28-35`, отчёт `:234-238`); раньше такие дефекты всплывали только
исключением при создании окна. `ViewConstructorChoiceTests` и `RegistrationGraphTests` прогоняют
контракт и по фактическим регистрациям Player/Editor.

<a id="uia410-deferred-tree-sync-2026-11-28"></a>
28.11.2026 — UIA4.10 (отложенная очередь структурных изменений в движке): в Argentis лежит
`DeferredTreeSync<TRequest>` (`Argentis/DeferredTreeSync.cs:18`) — окно структурной синхронизации одного
элемента. `Request(request)` (`:77-106`) игнорирует значение, равное `none`, иначе сворачивает запросы в
`_pending` переданной `combine` и ставит `Run` через `Element.Dispatch` (`Element.cs:321-329`), то есть в
attach-пост сессии: `post == null` (владелец без сессии) даёт inline-вызов, иначе действие исполняется
только пока элемент жив, подключён и номер attach не изменился (`_attachmentVersion`, `Element.cs:325-328`).
Отказ постановки (`UiDispatcher`: переполнение ёмкости или закрытая сессия, `Alloy/Runtime/UiDispatcher.cs:61-93`)
откатывает окно и снимает поднятую блокировку ввода, чтобы следующий запрос открыл окно заново
(`DeferredTreeSync.cs:90-105`); счётчик окон `_window` не даёт откату задеть окно, открытое повторно.
`Run` (`:107-117`) закрывает окно до колбэка, поэтому синхронизация может открыть следующее окно, не потеряв
запрос. `UiSession.Update` вызывает `_posted.Drain()` раньше `ClearDetachedInput`, `AdvanceParticipants` и
layout (`Alloy/Runtime/UiSession.cs:351-355`), так что проход попадает в безопасную точку: `VerifyTreeAccess`
запрещает структурные правки только внутри tree change (`Element.cs:372-377`), в drain они разрешены.
`Request` дополнительно требует поток владельца (`_owner.VerifyAccess()`, `:80`) — строже, чем `Dispatch`,
потому что свёртка состояния происходит вне очереди.
Блокировка ввода: `BlocksInput(params Element[])` (`:53-60`) задаёт набор поддеревьев, `BlockInput()`
(`:62-71`) поднимает её при открытии окна, `Run` снимает в `finally` — в том числе когда синхронизация
бросила, — а `AttachmentChanged` вызывает `EndWindow` (`:119-125`), который закрывает окно, выбрасывает
запрос и снимает блокировку. Отказ постановки снимает её сразу: `Run` после отказа не выполнится, и без
отката шесть поддеревьев инспектора остались бы заблокированными до следующего прохода или detach.
Отсоединение больше не оставляет поддеревья заблокированными.

Editor перешёл на неё: из `Editing/EditorInspectorView.cs` убраны `_pendingUpdate`, `_contextVersion`,
`_dynamicInputBlocked`, `QueueSynchronization` и `BlockDynamicInput`; остались `_tree` (`:75`), создание в
конструкторе (`:148`), `_tree.BlocksInput(ComponentListPart, AddChoicesPart, RemovedPart, MaterialsPart,
TexturesPart, MeshesPart)` (`:211-212`), `_tree.BlockInput()` при отличающемся контексте плюс
`_tree.Request(All | CloseHint)` в `SynchronizeContext` (`:217-224`) и `_tree.Request(update)` в
`ModelChanged` (`:243`). Тело `Synchronize` и `_presentationGeneration` не менялись — очереди нужен только
свёрнутый набор флагов `InspectorUpdate`; ручная проверка `_contextVersion` исчезла, её делает `Dispatch`.

Фикстуры — `TrueMoon.Alloy.Tests/DeferredTreeSyncTests.cs` (9 фактов) и
`TrueMoon.Aether.Editor.Tests/Inspector/InspectorDeferredTreeSyncTests.cs` (2 факта). Движок: N запросов до
`Update` дают один проход с объединённым запросом; detach до `Update` снимает проход и не создаёт узлов;
повторный attach не воспроизводит снятый проход; отсоединённый владелец синхронизируется inline без окна;
пустой запрос окно не открывает; запрос внутри синхронизации открывает второе окно; окно блокировки
исключает поддерево из маршрутизации ввода до прохода; бросок синхронизации снимает блокировку и приходит
из `Update`; отказ постановки из-за ёмкости очереди (`UiDispatchOptions { Capacity = 2 }`) оставляет ввод
маршрутизируемым, и следующий запрос снова открывает окно с одним проходом. Инспектор: считаются фабрики
секций и строк — три замены контекста до `Update` дают ровно одну сборку, для текущего контекста; detach
при стоящем проходе не строит узлов, а после attach перерисовка возвращает текущий контекст.

Прогоны (28.11.2026, Release/net11.0): `TrueMoon.Alloy.Tests` — 1332 пройдено, 0 не пройдено (до среза
1323); `TrueMoon.Aether.Editor.Tests` — 1654 пройдено, 0 не пройдено (до среза 1652);
`TrueMoon.Alloy.Hosting.Tests` — 224 пройдено, 0 не пройдено, срез их не касался.
`TrueMoon.Argentis.Benchmarks --verify` — `VIEW_BASELINE_VERIFIED`, в проверке нагрузки новая группа
`tree-sync`: у обеих реализаций один проход на N уведомлений, окно блокировки открыто до `Update` и снято
после. Пара «ручная маска против примитива» — в [базе стоимости]
(PERFORMANCE_BASELINE.md#uia410-deferred-tree-sync-2026-11-27).

На момент этого среза остаток UIA4.4 (`ElementScope` на каждый View и обязательный слой `ContentControl`) и
UIA4.11 оставались открыты, а UIA4.7/UIA4.8 закрывались тем же контуром; остаток UIA4.4 закрыт 28.11.2026
([запись в начале раздела](#uia44-view-scope-2026-11-28)), UIA4.11 вне ближайшей очереди. Известный регресс
`KeyedRebuildSameKeys` (231/243 µs при 2496 строках) этот срез не лечит — очередь сворачивает уведомления,
а не снимает черновик привязки по адресу.

<a id="uia49-view-activation-registry"></a>
28.11.2026 — UIA4.9 (делегаты активации View в реестре вкладов): `ViewActivation<T>` больше не держит
единственное изменяемое статическое поле с first-writer-wins (`Alloy.Hosting/Generation/ViewActivation.cs:11-20`
до правки). Делегаты лежат в `Alloy.Hosting/Generation/ViewActivations.cs`: ключ — закрытый тип View и тип
аргумента (`ViewActivation<T>` пишет `arguments = null`, `ViewActivation<TView, TArguments>` — `typeof(TArguments)`,
иначе `View<T>()` и `ViewWithArgs<T, A>()` спорили бы об одном вкладе), внутри ключа — имя вклада
(`StringComparer.Ordinal`). Вклад по умолчанию вносит сборка, в которой вызван `Register`
(`Assembly.GetCallingAssembly()`, пустое имя — `"<anonymous>"`), поэтому генерируемая эмиссия
`ViewActivation<Имя>.Register(фабрика)` не менялась. `Register(create, contribution)` публикует вклад под явным
именем; повторная запись той же пары (тип, вклад) заменяет делегат этого вкладчика, а не молча отбрасывается.
Регистрация контейнера называет вклад: `View<TView>(string)`, `View<TView, TViewStyle>(string)`,
`ViewWithArgs<TView, TArguments>(string)` (`ViewRegistrationExtensions.cs:31-37`, `:64-73`, `:103-114`).
Без имени вклада требуется ровно один вклад; при нескольких — `InvalidOperationException` со списком вкладов,
при неизвестном имени — «No view activation for … with contribution '…'» и список известных. Текст
«No generated view activation for …» (вкладов нет вообще) сохранён дословно: на него опирается подсказка
диагностики ARG020. Вклад стиля остаётся единственным — `View<TView, TViewStyle>` с именем выбирает только
вклад View.

Фикстура — `TrueMoon.Alloy.Hosting.Tests/ViewActivationContributionTests.cs`. Один закрытый тип
`ContributionView` внесён тремя вкладами: сгенерированным вкладом сборки `TrueMoon.Alloy.Hosting.Tests`
(фабрика даёт `Contribution == "generated"`) и явными вкладами `"A"` (фабрика с `Contribution == "A"`) и `"B"`
(фабрика с `Contribution == "B"`). Контейнер App A зарегистрирован `.View<ContributionView>("A")` — в нём
проверены оба создания: `Create()` дважды, у обоих экземпляров `Contribution == "A"`; контейнер App B
зарегистрирован `.View<ContributionView>("B")` — у созданного в нём экземпляра `Contribution == "B"`, и это
не тот же объект, что в App A. Вариант с аргументом: `ArgRowView` + `RowArgument`, вклады `"A"` и `"B"`,
экземпляр App A даёт `Contribution == "A"` и `Argument.Value == 1`, экземпляр App B — `"B"` и `2`. Регистрация
`View<AmbiguousView>()` без имени вклада (вклады `"A"`, `"B"` плюс сгенерированный вклад тестовой сборки)
бросает `InvalidOperationException`, в сообщении перечислены все три; регистрация с неизвестным именем `"C"`
бросает с тем же списком. Тот же ключ `"свой"`, записанный дважды, оставляет второй делегат
(`Contribution == "второй"`). Единственный вклад (`SoloView`) по-прежнему активируется вызовом
`.View<SoloView>()` без ключа и даёт `Contribution == "generated"` — сработал именно сгенерированный делегат.

Прогоны (28.11.2026, Release/net11.0): `TrueMoon.Alloy.Hosting.Tests` с фильтром
`FullyQualifiedName~ViewActivationContribution` — 8 пройдено, 0 не пройдено; полный прогон того же проекта —
224 пройдено, 0 не пройдено (до правок — 216 пройдено, 0 не пройдено, регресса в `ViewRegistrationTests`,
`NestedViewRegistrationTests`, `ViewWithArgsRegistrationTests` нет); `TrueMoon.Alloy.Tests` — 1323 пройдено,
0 не пройдено, то же число, что до правок. Сборки потребителей генерируемой регистрации: `TrueMoon.Aether.Player` —
0 ошибок, эмитированный `ViewRegistrations.g.cs` содержит две прежние строки `ViewActivation<…>.Register(static …)`
без ключа (`PlayerView`, `PlayerViewStyle`); `ManualTests/AlloyTest` — 0 ошибок.
`ManualTests/AlloyPackageConsumer` — пакетный контур (`RunPackageSmoke.ps1 -ViewCompositionOnly`, профиль
`view-composition`): девять пакетов собраны из этого дерева (`1.2611.27.7-alpha.ui.20261127140301096`),
consumer восстанавливается только по PackageReference, компилятор использует ровно один анализатор из пакета
`TrueMoon.Argentis` (его SHA совпадает с producer), набор генерации проверен. Шесть процессов приложения —
Debug/build × (cobalt, di) × (raster, opengl): все пройдено, кадры 6 и 20, cleanup и хэш native Skia совпали
([прогон](../../TestResults/AlloyPackages/run-20261127-140301-085/summary.json)). Эмитированный
`generated/obj/generated/Debug/TrueMoon.Argentis.Generator/…/ViewRegistrations.g.cs` — пять прежних вызовов
`ViewActivation<…>.Register(…)` без ключа: `ConsumerChild`, `ConsumerChildStyle`,
`ConsumerRow` + `ConsumerItem`, `ConsumerStyle`, `ConsumerView`; сам потребитель регистрирует их без имени
вклада (`.View<ConsumerChild, ConsumerChildStyle>()`, `.ViewWithArgs<ConsumerRow, ConsumerItem>()`,
`.View<ConsumerView, ConsumerStyle>()`), то есть единственный вклад по имени собирающей сборки читается из
нового реестра. Две предыдущие попытки того же профиля зафиксировали окружение, а не код: прогон в общем
дереве упал на `Producer/package runtime mismatch` из-за чужого коммита `81411bb` в середине прогона (в сборку
попадает `SourceRevisionId`, сравнение producer/пакет его учитывает), прогон в ovnfs-checkout на другом томе —
на копировании native-зависимостей (MSB3021/MSB3027). Итоговый прогон сделан в общем дереве при неизменном
HEAD `81411bb` до и после. Утверждений о стоимости срез не делает, случай в `TrueMoon.Argentis.Benchmarks`
не добавлялся.

<a id="uia46-binding-converter"></a>
28.11.2026 — UIA4.6 (типизированное преобразование значения привязки): `PropertyBinding` разделяет тип
значения источника и тип UI-свойства — `PropertyBinding<TSource, TSourceValue, TValue>`
(`TrueMoon.Argentis/Bindings/PropertyBinding.cs:7`, `:29-71`). Односторонняя привязка принимает
`Func<TSourceValue, TValue>`, двусторонняя — `ITwoWayValueConverter<TSourceValue, TValue>`
(`Bindings/ITwoWayValueConverter.cs`) с `Convert` и `TryConvertBack(value, out sourceValue, out error)`.
Чтение источника идёт через `_convert` (`:194-199`), обратная запись сравнивает значение контроля с
каноническим и пишет в источник только когда конвертер дал другое значение источника (`:202-243`).
Отказ обратного преобразования: черновик остаётся в контроле, источник не тронут, привязка ставит
`UiProperties.HasError` и `UiProperties.ErrorMessage`, снимая сначала с элемента его прежнее состояние
ошибки (`_priorHasError`/`_priorMessage`) и возвращая его при восстановлении; владение ошибкой
(`_conversionFailed`) живёт на привязке, поэтому переживает reconnect и смену контекста, а сообщение,
которое потребитель записал поверх отказа, остаётся нетронутым (`:23-27`, `:135-162`, вызов — `:226`).
Публичные перегрузки: `Bind`, `BindTwoWay` и `BindText` с преобразователем
(`ElementExtensions.cs:151-274`) и те же во Fluent-обёртках
(`Views/UiBuildExtensions.cs:178-254`); генератор `FluentTwoWayBinding` не менялся.
В инспекторе Editor presentation-строка убрана из ViewModel: `IEditorInspectorViewModel.SelectionText`
заменён на `InspectorSelection(EntityId?, IsSceneOpen)` (`Editing/IEditorInspectorViewModel.cs:135-136`),
реализация — `EditorInspectorViewModel.cs:228-229` с уведомлением `nameof(Selection)` (:324), подпись
строит `InspectorSelectionText.Describe` в привязке Fluent-дерева (`Editing/EditorInspectorView.cs:153`,
`Editing/InspectorSelection.cs`). Ветка без модели (`EditorInspectorView.cs:307-313`) остаётся со своим
текстом: привязки там нет.
Проверки (28.11.2026, Release/net11.0): `TrueMoon.Alloy.Tests` — 1323 пройдено, 0 не пройдено, из них
12 новых фактов `ConvertedBindingTests.cs` (проекция и уведомления, смена контекста, двусторонний ввод
через `TextBox`, отказ с сохранением черновика и `ErrorMessage`, снятие собственной ошибки, отказ при
чужой ошибке и её восстановление, смена контекста после отказа, сообщение потребителя поверх отказа не
переписывается, незаписываемый селектор, бросок конвертера). Фильтр
`FullyQualifiedName~Inspector` в `TrueMoon.Aether.Editor.Tests` — 255 пройдено, 0 не пройдено (+2 новых
факта `EditorInspectorViewTests`), полный прогон того же проекта — 1636 пройдено, 0 не пройдено;
`TrueMoon.Alloy.Hosting.Tests` — 216 пройдено, 0 не пройдено. Утверждений о стоимости срез не делает,
поэтому случай в `TrueMoon.Argentis.Benchmarks` не добавлялся.

27.11.2026 — [ED4i, панели Texture и Mesh](../engine/EDITOR_PLAN.md#ed4i-authoring-assets).
Панели проекта удерживают ввод при сворачивании, используют keyed `BindItems`
и принимают выбор только из текущей презентации. Общий admission не даёт
сменить проект, пока остался черновик любой панели. Маршрутизируемый ввод,
переключение сцены и точные ключи проверяются в `EditorProjectAssetsTests`.
Нативные кадры учитываются отдельно в [статусе ED4i](../engine/STATUS.md#ed4i-authoring-assets-status).

28.11.2026 — UIA4.5 (остаток: legacy-блок свойств Editor на условном слоте): вместо ручной замены панель
держит `ConditionalContent<PropertySetToken?>` (`TrueMoon.Aether.Editor.UI/EditorView.cs:185-186`,
`:281-321`), модель отдаёт токен из двух массивов ключей и значений — равный по содержимому токен сохраняет
установленные строки, изменённый пересобирает блок и освобождает прежний. `ImmutableArray<T>` сравнивается
по ссылке, поэтому равенство содержимого реализовано в самом токене (`Equals`/`GetHashCode`, `:296-310`), и
это ловит новая проверка стенда `fresh equal token keeps the block`. Замер (группа `conditional-slot`,
шесть свежих процессов): уведомление с тем же набором из 2496 строк — 40 016 байт и 3,1–4,3 µs вместо
1 865 456 байт и 2193–2240 µs ручной замены
([замер](PERFORMANCE_BASELINE.md#uia45-property-token-slot-2026-11-28)). Стенд `--verify` —
`VIEW_BASELINE_VERIFIED`; `TrueMoon.Alloy.Tests` 1311 и `TrueMoon.Alloy.Hosting.Tests` 216 без падений; в
`TrueMoon.Aether.Editor.Tests` — 1618 тестов, 1616 пройдено: падают оба варианта
`AetherEditorCompositionTests.ScenePlayback_DefaultCompositionEnablesRunForUnsavedDocumentWithoutCandidate`
(провайдеры DI). Тот же фильтр изолированно проходит, так что падение зависит от полного прогона; причина не
установлена — сравнение с чистым HEAD не выполнено, сборка checkout на другом томе падает на копировании
native-библиотек (MSB3021/MSB3027).

28.11.2026 — UIA4.4 (третья часть: объект структурного изменения и освобождение subtree): `TreeChange`
больше не создаётся под каждую правку дерева — три перегрузки `Acquire` берут объект из
`[ThreadStatic]`-стека, пустые слоты готовит `Rent`, в пул объёмом 16 записи `Dispose` возвращает только
разблокированное и пустое изменение (`TreeChange.cs:22-27`, `:31-105`, `:189-214`). Переведены все 14
точек создания (`Element.cs:477`, `:535`, `:584`, `:708`, `Layout/ContentControl.cs:22`,
`Layout/ElementCollection.cs:72`, `:107`, `:209-210`, `:226`, `:239`, `Views/View.cs:69`, `:79`,
`Windows/WindowFrame.cs:62`). Освобождение ребёнка без делегата — `change.RunDispose(child)`
(`TreeChange.cs:128-133`, `Element.cs:721`), ошибки колбэков собираются и всплывают одной
`AggregateException` по-прежнему. Освобождение сцены 12 481 узла стоит 0 байт на узел вместо 160:
`BuildAndDisposeScene` — 5 330 544 байта вместо 7 846 616, ровно столько же, сколько `BuildScene`
(−41 байта на узел, постоянные затраты узла 469 → 427), время не ухудшено —
[замер](PERFORMANCE_BASELINE.md#uia44-change-pool-and-dispose-2026-11-28) (группа `node-cost`, шесть
свежих процессов, 200 сэмплов). Проверка: `TrueMoon.Alloy.Tests` 1311, `TrueMoon.Alloy.Hosting.Tests` 216,
`TrueMoon.Aether.Editor.Tests` 1612 — без падений. Остаток UIA4.4 — `ElementScope` на каждый View и
обязательный слой `ContentControl`.

27.11.2026 — UIA4.5 в части одной условной ветки: добавлен
`TrueMoon.Argentis/Layout/ConditionalContent.cs` — условный слот одной ветки с typed `State`
(плюс `StateProperty` для привязки), фабрикой `TState → Element?`, сохранением установленной ветви при
равном запросу и освобождением снятой ветви самим слотом; пересборка стоит в очереди диспетчера текущего
attach и отбрасывается при отсоединении. Поповер выбора меша, материала и материала слота в инспекторе
Editor переведён на него (`Editing/EditorInspectorView.cs:555-625`,
`Editing/InspectorPropertyEditorFactory.cs:13-79`), образец `LoadStatusRegion` из `ManualTests/AlloyTest`
удалён, область состояний собрана тем же слотом. Стоимость закреплена новой группой `conditional-slot`
стенда View-слоя: повторный запрос равного состояния — 0 µs и 24 байта вместо 39 152 / 301 584 /
2 524 608 байт ручной замены ветки при 39 / 312 / 2496 строках
([замер](PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27)). Проверки: `TrueMoon.Alloy.Tests` —
1311 тестов без падений (условный слот — 26 методов / 33 случая), `TrueMoon.Aether.Editor.Tests` — 1612
без падений, плюс отдельный зелёный прогон фильтра `Inspector` — 246 без падений (в их числе четыре новых
теста проводки поповера); до правки последнего утверждения в тесте проводки тот же фильтр давал 245/246.
`--verify`
стенда — `VIEW_BASELINE_VERIFIED`; поставка `1.2611.27.5-alpha`.
Проводка поповера проверена на экране: `Inspector/InspectorRenderChoicesWiringTests.cs` (открытие, закрытие
со снятием и освобождением строк, пересборка после закрытия, закрытие на новом снимке ассетов, недоступная
строка) и `Inspector/EditorMaterialAuthoringTests.cs` (слоты материалов на проекте с опубликованными
ассетами). Равный запрос состояния этой проводкой не достигается: повторное нажатие на то же поле закрывает
список. Визуальное поведение поповера в окне остаётся зоной ручных проверок.

27.11.2026 — аудит View-слоя: только чтение исходников `Argentis`, `Alloy`,
`Alloy.Hosting`, `Argentis.Generator` и `Aether.Editor.UI`. Сборка, тесты и native
прогоны этого среза не выполнялись, код и версия не менялись. Подтверждённые
ограничения зафиксированы как [UIA4](PLAN.md#uia4-view-layer-audit): декларативная
привязка списков не дошла до прикладного кода — `BindItems` не вызывается в экранах
Editor и Player, строки инспектора ведутся словарями адресов с `Items.Move` и
`Dispose`; layout всегда выполняется от корня, кэша measure нет, `Text.Value`
инвалидирует layout, `ScrollViewer` меряет контент дважды и не виртуализует; `Element`
аллоцирует четыре коллекции на узел, `Get` при промахе проходит примерно 14 проверок,
`Invalidate` идёт к корню на каждый сеттер; генератор частей видит только `Content(...)`
в конструкторе и пропускает дочерние View-части; DI-конструктор выбирается по «самого
длинного», отсутствие `.View<TChild>()` видно только в рантайме; `ViewActivation<T>` —
статик с first-writer-wins; преобразователей значений в привязках нет, поэтому
ViewModel отдаёт готовые строки; `TreeView` живёт вне модели View с лимитом 4096;
reentrancy-замок вынуждает приложения строить собственную очередь (`_contextVersion`,
`Dispatch`, `BlockDynamicInput`). Стоимость измерена стендом
`Benchmarks/TrueMoon.Argentis.Benchmarks` и закреплена в
[baseline](PERFORMANCE_BASELINE.md#uia42-view-cost-2026-11-27).

В `1.2611.26.19-alpha` Topten.RichTextKit 0.6.175, SkiaSharp 4.157.0
и прежняя расширенная DLL. 44 теста RichText прошли в Release.
[Проверка зависимостей](../engine/HISTORY.md#model-ledger-atomic-replace-2026-11-26).

В `1.2611.26.17-alpha` `ScrollViewer.ScrollToEnd()` учитывает padding при
arrange, а `UiSession.ViewportChanged` сообщает принятый resize до layout.
26.11.2026: 66 адресных тестов в Debug.
[Контракты и результаты](HISTORY.md#scroll-to-end-and-viewport-2026-11-26).
Свежие пакеты Editor затем прошли обе оконные конфигурации. Физический
переход между DPI остаётся отдельной проверкой.
[Пакетный прогон](../engine/HISTORY.md#editor-package-view-acceptance-2026-11-26).
[Следующие шаги](PLAN.md#current-ui-queue).

Hosting проверяет запрет вложенных `Window` до native-окна и после подготовки
отложенного дерева перед attach. Стартовые `Title`/`ClientSize` берутся до attach;
chrome limits не зависят от отложенного стиля.
[Контракт UIA2](PLAN.md#uia2-window).

В `1.2611.26.13-alpha` наблюдатели могут обновлять дочернее дерево через
`UiSynchronization.AfterTreeChange`. `OwnDraft` удерживает ранние контролы
до передачи, `NamedOptional` генерирует nullable-части.
[Контракты и проверки](HISTORY.md#ui-tree-synchronization-and-drafts-2026-11-26).

В `1.2611.26.12-alpha` `ui.Adopt(control)` включает уже созданный
неприсоединённый контрол в отложенное Fluent-дерево с откатом при сбое.
[Контракт и проверки](HISTORY.md#ui-fluent-adopt-2026-11-26).

В `1.2611.26.11-alpha` `SetHeader` заменяет слот одной операцией дерева.
`ObserveState` объединяет уведомления стабильных моделей на срок attach;
`DelayedHoverHint` проверяет исходную цель после layout.
[Контракты и проверки](HISTORY.md#ui-title-slot-state-and-hints-2026-11-26).

В `1.2611.26.10-alpha` заголовок Editor использует локальные фабрики и
сгенерированную внутреннюю часть. Для объединения уведомлений от нескольких
моделей View захватывает диспетчер только текущего attach.
[Применение и проверки](../engine/HISTORY.md#editor-header-fluent-2026-11-26).

В `1.2611.26.9-alpha` `Named(...)` поддерживает внутренние типы контролов
без их раскрытия из сборки; `Text.FitSingleLine` убирает дублирование
сокращения заголовка и статусных сегментов.
[Контракты и проверки](HISTORY.md#ui-internal-parts-and-text-fit-2026-11-26).

В `1.2611.26.8-alpha` кнопка передаёт контекст в `Activate(IInputContext)`
и `.OnActivated(...)`, а `Content` принимает явную типизированную фабрику.
В статус-баре Aether обе возможности используются без временного хранения
контекста и регистрации внутренних контролов в хосте.
[Контракт и проверки](HISTORY.md#ui-routed-activation-and-local-factories-2026-11-26).

В `1.2611.26.5-alpha` `IInputContext` открыл текущий фокус
и попытку восстановления без исключения для недоступной цели. Меню и
инспектор проверяют путь от сфокусированного элемента к предку вместо
обхода поддерева. [Адресные проверки](HISTORY.md#ui-focus-context-2026-11-26).

В `1.2611.26.3-alpha` Hosting добавил `UseControlFactory`, сохраняя пользовательский
или штатный реестр для остальных ключей. [Player](../engine/HISTORY.md#player-viewport-hosting-2026-11-26).

В предыдущем `1.2611.25.20-alpha` типы Argentis распределены по отдельным
файлам без смены пространств имён. Растровый, OpenGL и Vulkan бэкенды Skia
принимают `EditorSubpixelPositioning` для обычного текста редакторов; штатный
режим прежний.

На `.20` адресный Debug-срез: 65 тестов Alloy и 65 тестов Hosting.
`AlloyVulkanTest --opengl-window` и `--window` прошли по 30 кадров, включая
resize и minimize/restore; слой Vulkan validation не включался.
`dotnet pack` собрал Argentis, Rendering.Skia и Editor.UI. Полная alpha-матрица
не проверялась.
[Очередь](PLAN.md#current-ui-queue).

В `1.2611.25.18-alpha` добавлен `.ViewWithArgs<TView, TArguments>()`
для динамических строк. Адресные проверки исходников и упаковка двух
изменённых проектов прошли; независимый пакетный потребитель не запускался.
[Результаты](HISTORY.md#uia1-view-with-args-2026-11-25).

26.11.2026 — [пакетная композиция UIA1](HISTORY.md#uia1-view-packages-2026-11-26)
прошла все шесть процессов на свежем наборе NuGet: дочерний View, типизированные
строки, стили, первый кадр и закрытие OpenGL на Cobalt и Microsoft DI.
[UIA1f.12](HISTORY.md#uia1f12-fluent-generation-2026-11-26) завершён:
генерация панели действий проиграла простому C# по объёму авторского кода,
`BindItems` и `ViewWithArgs` оставлены без изменений.
В `1.2611.26.1-alpha` пять кнопок `EditorHierarchyView` используют общий
типизированный метод; имена частей и действия остаются в дереве.
[Проверка изменения](HISTORY.md#hierarchy-action-icons-2026-11-26).

<a id="external-presenters"></a>
### UIA1h.5 — презентеры за пределами элементов

В `1.2611.25.7-alpha` штатные описания и реализация рисования принадлежат
общему рендереру Alloy, не контролам и не Skia. Прикладной экран подключает
собственные регистрации в точке создания сессии. Публичное свойство
`Element.Presentation` удалено без переходного API. [Граница и владение](PLAN.md#uia1h5-external-presenters) ·
[миграция пакетного потребителя](../../ManualTests/AlloyPackageConsumer/README.md).
Проверка Release: 884 адресных теста прошли; 864 кадра `TextBox`/`NumberBox`
совпали с предыдущей версией побайтно. Проверены независимый NuGet-потребитель
и показ в окне OpenGL. [Протокол и границы](HISTORY.md#external-presenters-acceptance).

25.11.2026 в [правилах построения UI](../../AGENTS.md#ui-composition-di)
закреплён обязательный DI для зависимых компонентов и их фабрик, включая
прикладные презентеры. Это правило разработки, не отчёт о миграции экранов.

### PA8c.1a — дробная прокрутка редактируемых полей

Для `TextBox` и `NumberBox.Editor` проверены пиксели и ввод в обеих темах
при логических масштабах 1×, 1,25× и 1,75×. На изолированной цифре `7`
дробное позиционирование точнее воспроизвело движение строки; каретка,
выделение, клик и отсечение прошли проверку на raster, OpenGL и Vulkan.
В локальном срезе `1.2611.25.8-alpha` Skia позволяет включить дробное позиционирование только
для текста полей. [Проверка изоляции и стоимости](HISTORY.md#pa8c1a-editor-scope-8):
576 сравнений без изменений пикселей соседней подписи, 3 072 кадра инспектора.
При прокрутке вырос шрифтовой кэш, но не кэш ресурсов GPU-контекста;
на Vulkan время `Render` выросло в обоих порядках замеров. Штатный режим прежний.
Открыта [проверка в окне Editor при смене DPI](PLAN.md#pa8c1a-positioning-rollout):
на стенде один активный монитор.

<a id="uia1-architecture"></a>
### Архитектурный блок UIA1g/h/i/j — `1.2611.25.6-alpha`

- Один `UiTreeRenderer` обслуживает Raster, OpenGL, Vulkan и тесты без окна.
  В этой версии `UiPresenters` разрешал точный тип, затем штатное описание на
  элементе. Этот путь заменён в [UIA1h.5](#external-presenters).
  Фабрики живут отдельно от созданных для сессии презентеров.
- Layout обновляется перед вводом без выдачи кадра. `TextBox` и `RichTextEditor`
  не меняют выделение, каретку и прокрутку при рисовании. Пустой после detach
  `OverlayHost` остаётся допустимым участником layout.
- `ElementScope` изолирует имена вложенных View; `EditorViewport` и `PlayerCanvas`
  отделяют успешное рисование от подтверждения показа хостом.
- Переезд в девять пространств имён — **breaking change**, без старых API и
  type forwarders. [Карта имён](PLAN.md#uia1i-argentis-structure),
  [пример миграции](../../ManualTests/AlloyPackageConsumer/README.md).
  Аудит удалил четыре файла-комментария; действующий legacy-путь и публичные
  типы с неизвестными внешними клиентами сохранены.

**Проверено локально:** 3 037 тестов Release без падений; пакетный экран в
изолированном NuGet-потребителе; ENG9b на CPU Skia; настоящие окна OpenGL/Vulkan,
resize и показ игровых кадров в Editor и Player. Отдельный legacy-сценарий
`Game.Logic --smoke` не прошёл до viewport (команда Build недоступна).
[Версии, команды, отчёты и границы проверки](HISTORY.md#uia1-architecture-2026-11-25).

25.11.2026 — `EditorHierarchyView` больше не хранит статические части дерева
в присваиваемых свойствах. Имена для вызовов из C# сохранены; уже собранным
потребителям нужна пересборка. [Шаг UIA1f.4e](PLAN.md#uia1f4e-generated-parts).

26.11.2026 — [первый профиль UIQA.3](HISTORY.md#uiqa3-visual-states-2026-11-26)
прошёл на инспекторе Transform: шесть растровых конфигураций и окно
Editor/OpenGL в обеих темах. Цели ввода адресованы по семантическим ID;
фокус и сообщение об ошибке проверены на PNG.

## Следующий конкретный шаг

Для редактируемых строк [UIA6](PLAN.md#uia6-runtime) остаётся обобщить восстановление фокуса после обновления дерева и выбор резервной цели при удалении поля. В Aether поведение для совпадающего ключа подтверждено на инспекторе Transform.
Ближайшая проверка на подходящем стенде — [PA8c.1a](PLAN.md#pa8c1a-positioning-rollout),
переход окна Editor между двумя мониторами с разным DPI. Отдельно действует
[матрица alpha](PLAN.md#воспроизводимый-итоговый-проход-alpha).

### Состояние View-слоя

Результаты закрытого объёма [UIA4.1–UIA4.10](HISTORY.md#uia4-completed),
[UIA4.11–UIA4.16](HISTORY.md#uia4-remaining-archived) и границы проверок собраны в истории.
Виртуализация плоских списков (`VirtualizingStack`, `BindVirtualizedItems`) проверена в движке,
но пока не имеет прикладного потребителя. Адресная сетка `Grid` прикладного потребителя имеет:
хедер Editor (`EditorHeaderView.cs:92-115`), рабочая область (`EditorView.cs:199-201`) и строка
свойства (`PropertyRow.cs:19-20`) — этапы B и E, закрытые 28.11.2026. Типизированные строки дерева
(UIA4.11) закрыты тем же итоговым срезом на `1.2611.28.14-alpha`
([запись](HISTORY.md#uia411-typed-tree-2026-11-28)); формулировка «UIA4.11 вне ближайшей очереди»
в этом разделе относилась к этапу до 28.11.2026 и снята 29.11.2026. Разбор стоимости массовой
смены значений оставил [кандидат для измерений](#uia41-keyed-rebind-allocation-2026-11-28),
а не принятый этап оптимизации.

[Миграция Aether View](../engine/PLAN.md#aether-view-authoring-migration)
проверена на свежих NuGet: оба хоста Editor и независимый Player на обоих
DI-провайдерах. [Проверка Player](../engine/HISTORY.md#player-package-view-acceptance-2026-11-26).

[Проверка замены свойства инспектора](HISTORY.md#inspector-property-replacement)
пройдена. Эксперимент с удержанием редактора нужен только при подтверждённой
частой совместимой замене. Для [PA8c.1a](PLAN.md#pa8c1a-positioning-rollout)
нужны два монитора с разными DPI; до этого режим остаётся явной настройкой.
[Alpha-приёмка](PLAN.md#воспроизводимый-итоговый-проход-alpha) остаётся отдельной.

## Датированные результаты и исходные проверки

27.11.2026 — UIA4.1 (движок): `CollectionBinding<TItem,TKey>` читает `IReadOnlyList` и опознаёт
строку по ключу (`rebind` для смены экземпляра при сохранённом ключе), `ElementCollection.Reconcile`
строит план в переиспользуемых буферах, `TreeChange` принимает длину буфера, контейнер допускает
несколько привязок, `RefreshItems` синхронизирует список без уведомлений. `BindItems` с ключом и
`RefreshItems` доступны и в цепочке `UiBuildExtensions`. Проверено: `TrueMoon.Alloy.Tests` — 1296
тестов без падений, из них 43 теста привязки детей (идентичность по ключу, повторное использование
строки при замене экземпляра, `RefreshItems` на `List<T>`, несколько привязок в одном контейнере);
стенд `--verify` (`VIEW_BASELINE_VERIFIED`) и прогон протокола — 30 процессов, 204 результата.
[Пара до/после](PERFORMANCE_BASELINE.md#uia41-collection-reconcile-2026-11-27).

27.11.2026 — UIA4.1 (приложение): списки добавления компонентов и скрытых вхождений инспектора
(`Editing/EditorInspectorView.cs`) переведены на `BindItems` со стабильным ключом: `_addButtons` и
`_restoreButtons` убраны, `AddButtons`/`RestoreButtons` стали проекциями по строкам привязки,
обработчики клика читают модель и запись строки на момент нажатия. Разделы компонентов и свойств
остаются на словарях адресов. Проверено `TrueMoon.Aether.Editor.Tests` — 1588 тестов без падений,
из них 235 инспекторских; сборка Release — без ошибок.

27.11.2026 — UIA4.1 (приложение, остаток): разделы компонентов и строки свойств инспектора
(`Editing/EditorInspectorView.cs`) переведены на привязку детей. Секция — ключ
`(ComponentId, поколение контекста)`, строка свойства — `(Key, запись свойства, поколение контекста)`
внутри второй привязки на теле секции; восемь словарей адресов (`_components`, `_properties`,
`_renderLists`, `_detailsButtons`, `_transforms`, `_transformDetails`, `_genericEditors`,
`_numericEditors`) убраны, публичные проекции (`Components`, `Properties`, `TransformEditors`,
`GenericEditors`, `DetailsButtons`, `AddButtons`, `RestoreButtons`) читают живое дерево привязки и
пусты после освобождения View. Поколение контекста отделено от `_contextVersion`: оно меняется только
при замене модели, поэтому detach/reattach сохраняет строки, их фокус и черновик, а замена модели
пересобирает секции вместе со специализированным редактором Transform. Обработчики Header/Remove/
Details читают запись строки на момент нажатия, поэтому `OnClick` не накапливает подписку.
Единственная правка контракта в тестах: освобождение редактора после `UiSession.Dispose()`
проверяется по захваченному до освобождения контролу, а не по словарю адресов. Проверено:
`TrueMoon.Aether.Editor.Tests` — 1588 тестов без падений (235 инспекторских), `TrueMoon.Alloy.Tests` —
1296, `TrueMoon.Alloy.Hosting.Tests` — 216; сборка Release без ошибок.

27.11.2026 — UIA4.2: точечная стоимость View-слоя измерена собственным стендом
`Benchmarks/TrueMoon.Argentis.Benchmarks` (BenchmarkDotNet 0.15.8 из CPM на `net11.0` падает на
`GetRuntimeVersion`), 24 свежих процесса и 162 результата, `NoOp`-пол 0 µs и 0 байт. Сборка сцены —
1394–1410 Б на узел и 16.3 мс на 12 481 узел; measure — 96 нс и 24 Б на узел; правка одного листа
стоит как полный обход — адресной инвалидации нет; одна вставка в привязанный список — 802 Б и
3.1 мкс на каждую строку; `Clear`+`Add` — 10.8 КБ и 11.7 мкс на строку; объявление `Bind` — 3.4 мкс
и 4.2 КБ. Проверено сборкой Release без ошибок, `--verify` (все сценарии на одном потоке,
`VIEW_BASELINE_VERIFIED`) и самим прогоном. [Протокол, таблицы и
кандидаты](PERFORMANCE_BASELINE.md#uia42-view-cost-2026-11-27).

27.11.2026 — UIA4.3 (первая половина): `Element.Measure`/`Element.Arrange` кэшируют результат по
ограничению размера и экземпляру `ITextLayoutService` (`TrueMoon.Argentis/Element.cs:33-37`, `:549-577`),
`Invalidate` с `Layout|Tree` снимает флаги только на изменённом узле и его предках
(`Element.cs:268-270`), `ScrollViewer` вторично меряет контент только когда содержимому нужны снятые
под скроллбар 10 единиц (`Layout/ScrollViewer.cs:86-97`). Повторный обход неизменного дерева — 0 µs и
0 байт; правка одного листа при 12 481 узле — 120–124 µs и 400 байт вместо 1820–1875 µs и 499 400
байт; уведомление одного свойства в списке 2496 строк — 132–214 µs и 872 байта вместо 950–1018 µs и
499 872 байта. Цена — 40 байта на узел на поля валидности; `ResetAllRows` не изменилась, а
`KeyedRebuildSameKeys` стала дороже (125 → 231 µs): `rebind` трогает каждую строку, и 2496 частичных
путей дороже сплошного обхода — это отдельный кандидат. Проверено: `TrueMoon.Alloy.Tests` — 1300
тестов без падений, из них 4 новых `LayoutInvalidationTests` (ноль обходов при покое и при
инвалидации корня, путь до корня с нетронутой соседней строкой, перемерка при смене размера вьюпорта,
раскладка контента при смене `Offset`); `TrueMoon.Aether.Editor.Tests` — 1588 и
`TrueMoon.Alloy.Hosting.Tests` — 216 тестов без падений. Пара
до/после — [PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md#uia43-addressable-layout-2026-11-27).
Viewport-виртуализация `ElementList` вынесена в UIA4.3.1.

27.11.2026 — UIA4.3.1 (viewport-виртуализация): `TrueMoon.Argentis/Layout/VirtualizingStack.cs` реализует и раскладывает
только строки окна видимости плюс `Buffer` с каждой стороны; узлов вне окна не существует, а полный extent
считается из измеренных высот строк и среднего по ним для нереализованных (`EstimatedRowHeight` до первой мерки).
Привязка окна — `Bindings/VirtualizingCollectionBinding.cs` с `Bindings/ItemsBindingConnection.cs`
(`ElementExtensions.BindVirtualizedItems`) поверх любого `IReadOnlyList` с явным `RefreshItems`: уведомление
источника только помечает окно устаревшим, реализация и переиспользование строк происходят на мерке. Строка,
вышедшая из окна, уходит в пул (до 128) и переиспользуется при `rebind`; без `rebind` она освобождается. При
уходе в пул с строки снимаются фокус и hover, а attachment сохраняется — повторное окно не платит за повторное
attach.

Заодно снят регресс правки UIA4.3 в `ScrollViewer`: запрос `ScrollToEnd` больше не потребляется в `MeasureCore`
для контента без окна — точная фиксация `Offset` идёт в `ArrangeCore` по фактическому вьюпорту, иначе `Offset`
отставал на строку там, где ограничения мерки и раскладки различаются (2250 вместо 2270). Для виртуализующего
контейнера окно в `MeasureCore` пересобирается по оценке offset, а точная фиксация остаётся за `ArrangeCore`
(`Layout/ScrollViewer.cs:91-131`).

Замер (стенд View baseline, новая группа `virtualized-binding`, 36 процессов, 252 результата): при 2496 строках
сборка сцены 746/729 µs и 996 400 байт против 19 589/17 831 µs и 20 209 624 байт у того же списка без
виртуализации; шаг прокрутки 56/54 µs и 106 856 байт против 401/391 µs и 199 792 байт; вставка и удаление строки
вне окна 8 µs и 448 байт против 1 730/1 669 µs и 668 080 байт. На малом списке (39 строк, всё в окне)
виртуализация не окупается: мутация источника 53 µs против 37 µs. Проверено: `TrueMoon.Alloy.Tests` — 1310
тестов без падений (десять новых `VirtualizingListTests`: окно и extent, прокрутка с переиспользованием пула,
освобождение строк без `rebind`, мутации источника внутри и вне окна, контейнер без
`ScrollViewer`, `ScrollToEnd`, размер `Buffer`, фокус ушедшей строки), `TrueMoon.Aether.Editor.Tests` — 1588,
`TrueMoon.Alloy.Hosting.Tests` — 216; `--verify` стенда — `VIEW_BASELINE_VERIFIED`. Пара до/после —
[PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md#uia431-viewport-virtualization-2026-11-27).

27.11.2026 — UIA4.4 (первая часть, стоимость состава узла): `Element` больше не аллоцирует четыре коллекции на
узел — первое локальное свойство держится в inline-слоте `_localKey`/`_localValue`, а `_values`,
`_subscriptions`, `_attachmentSubscriptions` и `_boundProperties` создаются по необходимости
(`TrueMoon.Argentis/Element.cs:13-17`). Пакетная вставка `WithChildren` → `ElementCollection.AddRange` проверяет
дубликаты индексным проходом по массиву вызывающего и блокируется через `TreeChange(Element owner, Element[]
children)`, который читает этот массив без копии `[owner, .. children]` (`Layout/ElementCollection.cs:54-83`,
`TreeChange.cs:45-63`); проверка черновика `ValidateChildChange(Element[], int, Element[]?, int)` и обходы
`ValidateScopeThemes`/`ValidateUnattachedSubtree` идут индексно (`Element.cs:403`, `:406-435`, `:427`), список
отложенных инвалидаций заводится ёмкостью по размеру изменения (`TreeChange.cs:12`, `:95-96`).

Попутно сняты два дефекта правок предыдущего среза, которые не были проверены тестами: `TreeChange` проверял
reentrancy, уже заняв первую блокировку, и снимал общий корень дважды — `Add`/`Remove` родительского элемента
бросал «cannot be reentrant» в конструкторе изменения, блокировка контейнера утекала, а накопленный дисбаланс
глубины глушил сам замок; теперь элементы проверяются до первой блокировки, `Lock` возвращает корень только когда
блокировал его отдельно (`TreeChange.cs:19`, `:31`, `:48-49`, `:65-78`). `ApplyThemeCore` перестал быть
двухфазным и при исключении из фабрики значения стиля оставлял поддереву половину новой темы — разрешение стилей
снова собирается в переиспользуемый `[ThreadStatic]` буфер с коммитом после успешного обхода
(`Element.cs:550-575`).

Замер (стенд View baseline, `TestResults/ViewBaseline/run-20261127-145820626`, 36 процессов, 252 результата,
файлы стенда совпадают с прогоном UIA4.3.1): сборка сцены 12 481 узел — 3 922/2 506 µs и 6 868 064 байта против
17 039/18 300 µs и 18 090 352 байт, то есть 550 байт на узел вместо 1449; `BuildAndDisposeScene` — 11 800 384
байта вместо 23 941 520; `ResetAllRows` −27 % байт; сборка виртуализованного списка 788 640 байт вместо
996 400; шаг прокрутки 87 376 вместо 106 856; `AttachAndFirstSync` при 512 привязках 2 220 112 байта вместо
2 668 312. Кривая пакетной вставки (временный зонд `GC.GetAllocatedBytesForCurrentThread`, удалён после
использования): 1 120 / 2 272 / 3 896 / 7 120 байта при N=1/4/8/16 — линейно. `KeyedRefreshUnchanged` и
`KeyedMoveFirstRowToEnd` не подтверждены: разброс между проходами больше эффекта правки, нужен повторный замер.
Проверено: `TrueMoon.Alloy.Tests` — 1311 тестов без падений (новый
`TreeAndPropertyTests.RepeatedChildEdits_KeepBlockingReentrantMutationFromNotifications`),
`TrueMoon.Aether.Editor.Tests` — 1588, `TrueMoon.Alloy.Hosting.Tests` — 216, `--verify` стенда —
`VIEW_BASELINE_VERIFIED`. [Пара до/после](PERFORMANCE_BASELINE.md#uia44-node-cost-2026-11-27).

27.11.2026 — UIA4.4 (вторая часть: отсоединение, освобождение и локальное хранилище): `Element.DetachCore`
собирает поддерево индексно в переиспользуемый `[ThreadStatic]`-буфер `_subtreeScratch` вместо
`Subtree().Where(…).ToArray()` (`Element.cs:494-504`, `:539-578`); буферы `TreeChange` — очередь уведомлений и
список отложенных инвалидаций — возвращаются в `[ThreadStatic]`-слоты только опустошёнными и с ограниченной
ёмкостью, иначе незакрытое изменение отдало бы чужие уведомления (`TreeChange.cs:19-21`, `:98-112`, `:146-158`).
Два локальных значения держатся в inline-слотах `_localKey`/`_localValue` и `_localKey2`/`_localValue2`,
словарь появляется на третьем, снятие первого сжимает второй (`Element.cs:13`, `:249-256`, `:257-277`); словарь
базы `PropertiesBase` тоже отложен (`PropertiesBase.cs:5`). Порядок уведомлений при отсоединении и вложенный
`Dispose` закреплены тестами `DetachAndDispose_ReportHostCallbackThenInputCancelThenAttachmentOrder` и
`NestedDisposeDuringNotification_KeepsOuterNotificationsQueued`.

Замер (стенд View baseline, `run-20261127-155252955` против `run-20261127-153454561`, 42 процесса, 276
результатов, `Harness.cs` и `Probe.cs` в обоих прогонах совпадают): сборка сцены 12 481 узел — 5 849 712 байт
вместо 6 868 064, то есть 469 байта на узел вместо 550; `BuildAndDisposeScene` — 7 846 616 байт вместо
11 800 384 и 3 873/3 476 µs вместо 6 330/2 715 µs, значит отсоединение с освобождением стоят 160 байт на узел
вместо 395. Хранилище: узел с одним локальным значением — 472 байта вместо 576, второе значение добавляет
24 байта, третье — 240 байт (появление словаря), второе и третье вместе — 264 байта, как и в
базе. Шаг прокрутки окна — 66 088 байт вместо 87 376 при 2496
строках и 66 088 вместо 89 928 при 312; `ResetAllRows` −16 %, `AttachAndFirstSync` −12 %, `CreateBindings` −9 %.
Остаток освобождения разложен временным зондом `GC.GetAllocatedBytesForCurrentThread`: объект `TreeChange` —
104 байта на узел, делегат `Action` на каждого ребёнка в `Dispose` — 56 байт, все зоны `DetachCore` — 0 байт
(зонд удалён после использования, в стенд не входил). Не подтверждены как ухудшение `MoveFirstRowToEnd` (312),
`NotifyOneRowName` (39), `LeafEditThenLayout` (12 481) и `KeyedRebuildSameKeys` (312): байты в этих случаях не
изменились, а разброс между проходами больше эффекта. Проверено: `TrueMoon.Alloy.Tests` — 1313 тестов без
падений, `TrueMoon.Aether.Editor.Tests` — 1588, `TrueMoon.Alloy.Hosting.Tests` — 216, `--verify` стенда —
`VIEW_BASELINE_VERIFIED` вместе с новой проверкой жизненного цикла узла; сборка `TrueMoon.Argentis` Release без
инкрементации — 284 предупреждения и 0 ошибок. Пара до/после — раздел
`uia44-detach-and-store-2026-11-27` в PERFORMANCE_BASELINE.md.

25.11.2026 — `1.2611.25.17-alpha`: [прямая инъекция дочерних View](PLAN.md#uia1-view-registration)
через сгенерированный вызов `IFactory<TChild>`. В Debug прошёл 61 тест активации
и интеграции Hosting, включая 12 новых случаев, и 90 тестов дерева, `Content`,
стилей и фабрик контролов. Проверены Cobalt и Microsoft DI, передача владения
при присоединении, cleanup до присоединения и диагностика циклов.
`AlloyTest --smoke` на OpenGL/Silk прошёл за 40 кадров. Пакеты не пересобирались.

25.11.2026 — `1.2611.25.16-alpha`: `TrueMoon.Argentis` включает анализатор
и подключает его напрямую и транзитивно. Из свежих локальных пакетов в Debug
собрались обе конфигурации `AlloyPackageConsumer` без ручного `Analyzer`.
Адресное окно OpenGL проверило генерацию части, роли и фабрики на Cobalt
и Microsoft DI. Прямая зависимость оставила один анализатор при ручном дубликате;
`EnableArgentisGenerator=false` убрал его и дал ожидаемую ошибку на сгенерированной
роли. Полная пакетная матрица не запускалась.

25.11.2026 — `1.2611.25.15-alpha`: [регистрация View через фабрику](PLAN.md#uia1-view-registration)
и [вывод ролей из inline `Content`](PLAN.md#uia1f4g-generated-roles). В Debug прошли
49 тестов регистрации/интеграции Hosting, 32 `ViewStyleTests` и 51 тест активации
и генерации Cobalt. `AlloyTest --smoke` открыл OpenGL/Silk через `.View<View1>()`
и проверил взаимодействия и освобождение окна за 40 кадров. `AlloyFactoryConsumer`
прошёл по шесть OpenGL-сценариев на Cobalt и Microsoft DI без регистрации View как
сервиса. Затронутые проекты собраны; `AlloyPackageConsumer` собран отдельно из
девяти локальных пакетов. Пакетный запуск и Vulkan runtime не проверялись.

25.11.2026 — `1.2611.25.14-alpha`: [генерация ролей View](PLAN.md#uia1f4g-generated-roles).
Объявление токена перенесено в стиль панели Editor; правила и область стиля
сохранены. В Debug прошли 31 тест `ViewStyleTests` и 27 тестов
`EditorHeaderViewTests`. Пакетные и нативные прогоны не выполнялись.

25.11.2026 — `1.2611.25.13-alpha`: [Hosting.Compatibility удалён](PLAN.md#uia1j-remove-hosting-compatibility).
Это breaking change для legacy-потребителей; явное подключение окна или внешнего
хоста не изменилось. [Миграция](../../TrueMoon.Alloy.Hosting/README.md#миграция-с-hostingcompatibility).
Debug: 60 адресных тестов Hosting прошли. В Release независимый
`AlloyFactoryConsumer` восстановил девять свежих пакетов без ProjectReference
и открыл/закрыл окно OpenGL на Cobalt и Microsoft DI; реестр сессий пуст.
В `Hosting.nuspec` нет прямых зависимостей от Core и RichTextKit.
<a id="ui-package-open-checks"></a>
В том срезе падали две проверки: `CoreBoundaryTests` (1/2) ожидал ссылку сборки
Argentis на `TrueMoon.Contracts`, а `AlloyPackageConsumer` на raster ожидал
нулевой радиус TextBox вместо значения темы 5. После обновления окна и генератора
эти случаи не перепроверялись; полная пакетная матрица и Vulkan также не запускались.
В адресной приёмке 26.11.2026 обе проверки прошли: allowlist внешних CLR-ссылок
Argentis сохранён, радиус текстовых редакторов сверяется со штатным значением 5.
[Протокол](HISTORY.md#uia1-view-packages-2026-11-26).

25.11.2026 — `1.2611.25.12-alpha`: оба `WithChildren` используют один пакетный
путь. Ошибка валидации не передаёт контейнеру ни одного ребёнка из группы;
обработчики подключения видят уже принятую группу в порядке отрисовки.
Ошибка обработчика не откатывает добавление. Проверка: адресные Debug-тесты
`ControlFactoryTests` и `EditorHierarchyViewTests`; пакетный и нативный прогоны
не входят в этот срез.

25.11.2026 — [внутренняя чистка UIA1j](PLAN.md#uia1j-unused-ui-code-audit),
`1.2611.25.11-alpha`: удалён незапускаемый прототип AlloyTest; Hosting и пробы
используют `GraphicsApi` без внутреннего bool-алиаса. Убраны недостижимая
проверка в Win32 и лишний массив в генераторе частей. Публичный API и выбор
backend не менялись.
Проверка ограничена Debug-сборкой AlloyTest, AlloyVulkanTest и TrueMoon.Alloy.Tests;
тесты, пакетные и нативные прогоны не входят в этот срез.

24.11.2026 — [UIA1f.11](PLAN.md#uia1f11-contextual-content) повторно прошёл
локальную регрессию на `1.2611.24.11-alpha`. Проверены первый attach и reattach,
смена модели и стиля, удержание фокуса и именованные части. Fluent-стеки
проверяют всех детей до принятия во владение. В Debug и Release прошли
по 1 242 теста Alloy, 171 Hosting и 1 548 Editor. Пример `truemoon-ui`
собран на актуальном `Content(...)`. На той версии пакет Argentis ещё не включал анализатор.
[Повторная проверка](HISTORY.md#uia1f11-recheck-2026-11-24).

25.11.2026 — для [UIA1h](PLAN.md#uia1h-control-presenters) согласованы одно дерево,
проход с презентерами до/после детей на UI-потоке и удаление `Draw`/`DrawCore`
без переходного API. По исходникам сверены backend, layout перед вводом,
состояние текстовых редакторов, квитанции viewport и общий цикл окон.
Начат UIA1h.1: в `RasterRenderingTests` зафиксирован CPU-эталон вложенных
панелей при масштабе 1 и 2 (групповая opacity, два clip, рамка, соседний узел).
До изменения API в Debug прошли 62 теста Raster/Shadow/Backdrop, 38 тестов
TextBoxViewport/RichTextEditor и 2 EditorViewportReceipt. Это исходный уровень,
не проверка ввода до кадра.

25.11.2026 — на `1.2611.25.1-alpha` обход поддерева перенесён в
[`UiTreeRenderer.Draw`](../../TrueMoon.Alloy/Runtime/UiTreeRenderer.cs).
Публичный `Element.Draw` удалён; Raster, OpenGL, Vulkan и тестовые контексты
вызывают один обход. После переноса в Debug прошли 1 244 теста Alloy и
2 `EditorViewportReceiptTests`; ожидания CPU-эталона не менялись. GPU-прогонов
не было.

25.11.2026 — на `1.2611.25.2-alpha` содержимое `IconButton` рисует
`IconButtonPresenter` по снимку
`IconButtonPaintState`. При создании `UiSession` можно заменить его фабрику;
реестр выбирает точный тип, переиспользует экземпляр и освобождает его
с сессией. [SessionPresenterTests](../../TrueMoon.Alloy.Tests/SessionPresenterTests.cs)
проверяют пиксели двух сессий, исключение наследников из подмены, lifetime,
клик и фокус. Прошли Debug: Alloy 1 247, Hosting 171, Editor 1 548.
GPU и независимый NuGet-потребитель не проверялись. Фон и оформление после
детей ещё общие, немигрированные контролы используют `DrawCore`.

25.11.2026 — первая партия [аудита DI](PLAN.md#uia1h-control-presenters),
`1.2611.25.3-alpha`: статический экземпляр `IconButtonPresenter.Default` удалён.
Hosting заимствует зарегистрированную в App фабрику; при её отсутствии используется
штатная. При прямом рисовании `UiPresenters.Create()` даёт вызывающей стороне
повторно используемый реестр; без него реестр живёт один обход. Унаследованная
штатная графика не использует пользовательскую регистрацию для базового типа.
Проверены изоляция сессий, повторный кадр, пиксели наследника и освобождение
после ошибки другой фабрики. В Debug прошли Alloy 1 250, Hosting 173, Editor
1 548. GPU и независимый пакетный потребитель в этой партии не проверялись.

25.11.2026 — вторая партия аудита DI, `1.2611.25.4-alpha`. Общим остался
только неизменяемый каталог штатных фабрик контролов. Без явной регистрации
прямая сессия создаёт свой реестр; Hosting заимствует реестр приложения.
Проверена изоляция регистрации `Text` между двумя App и прямой сессией.
Ошибка фабрики при attach освобождает черновые контролы и оставляет корень
вызывающему. Прямой конструктор не освобождает переданную поверхность при
неудаче; Hosted-путь освобождает созданную поверхность один раз и не включает
неудавшуюся сессию в реестр. В Debug прошли Alloy 1 251 и Hosting 175.

25.11.2026 — [партия 3](PLAN.md#ui-di-window-cleanup), управляемое воспроизведение:
на общем `UiOwnerLoop` после успешного present заём тестовой поверхности
блокирует `UiSession.Dispose`; соседняя сессия принимает клик и рисует кадр.
При явно сохранённом владельце возврат и повторное освобождение на том же
потоке завершаются без двойного `Dispose`. В этом управляемом профиле прошли
176 тестов Hosting в Debug.

В `1.2611.25.5-alpha` удержание зависимых ресурсов перенесено в
`HostedUiWindow`: если `Completion` завершился ошибкой и `CleanupPending` истинен,
`RetryCleanupAsync` позволяет вернуть кадр на потоке окна и продолжить освобождение.
`Completion` сохраняет исходную ошибку; уведомление о закрытии ждёт освобождения
зависимостей. В Debug прошли 26 тестов `HostedUiWindowCloseTests` и
`HostedUiSessionFactoryTests`. Нативный `AlloyVulkanTest --borrowed-window-close`
подтвердил отказ до возврата текстуры и успешную очистку после него: уведомление
одно, зарегистрированных сессий и оконных hooks не осталось. Запуск с
`--validation` остановился до создания устройства: слой `VK_LAYER_KHRONOS_validation`
недоступен.

25.11.2026 — откат частичного старта проверен на `1.2611.25.5-alpha`, без
изменения кода Hosting. В Debug прошли два адресных теста `HostedUiSessionFactoryTests`
на отказ фабрики и работу соседней сессии. Нативный профиль
[`--partial-window-startup`](../../ManualTests/AlloyVulkanTest/README.md#production-dispatcher-и-vulkan-resource-controls--2026-10-10)
прошёл для пар OpenGL/OpenGL и Vulkan/Vulkan без validation layer. Исключение
из `Content` при первом attach вернулось из `StartAsync` и `Completion`. Черновик,
заголовок, корень и HWND неудавшегося окна освобождены. Второе окно того же
диспетчера приняло адресный `WM_CHAR` и показало запрошенный кадр с изменённым
`TextBox`. После его закрытия зарегистрированных сессий и оконных hooks — 0.
Это не проверка физической клавиатуры или утечек памяти драйвера.

24.11.2026 — `Element.IsInputBlocked` временно исключает поддерево из
маршрутизации. На `1.2611.24.6-alpha` проверены отмена захвата, обход
Tab и допуск по семантическому ID после снятия блокировки.
[Контракт](UI_TESTING.md#ui-semantic-input).

24.11.2026 — ввод по ID из [UIQA.2](PLAN.md#uiqa-agent-checks) проверен на
`1.2611.24.2-alpha` в CPU raster. `UiSession` сверяет поколение снимка и живую
цель при маршрутизации. На обозревателе и инспекторе проверены отдельные
исходы для старого снимка, popup и отключённой команды.
[Контракт](UI_TESTING.md#ui-semantic-input) · [Проверки](HISTORY.md#uiqa2-semantic-input-2026-11-24).
На `1.2611.24.3-alpha` этот API использован в
[сценарии Editor](../engine/SCENARIO_TESTING.md#editor-scenario) для создания
объекта, Apply/Undo/Redo и повторного открытия сохранённой сцены.

24.11.2026 — [UIQA.1](PLAN.md#uiqa-agent-checks) проверен на `1.2611.24.1-alpha`
в CPU raster. Снимок обозревателя и инспектора после layout подтверждает
устойчивые ID, фокус и доступность команд. Следующий шаг — поиск цели и ввод
по ID в UIQA.2. [Контракт](UI_TESTING.md#ui-semantic-snapshot) ·
[Проверки](HISTORY.md#uiqa1-semantic-snapshot-2026-11-24).

23.11.2026 — [UIA1f](PLAN.md#uia1f-minimal-view-authoring) завершён в
`1.2611.23.11-alpha`. `BuildContent()`, именованные части и контекстные
привязки, команды и подписки проверены в обозревателе и диагностике.
Стили экранов описываются в типизированном `IViewStyle<TView>`. Генератор
выпускает типизированные Fluent-методы и доступ к частям.
[Сравнение стилей](HISTORY.md#uia1f4f-style-generation-study-2026-11-23) ·
[Итоговая регрессия](../engine/HISTORY.md#uia1f-delivery-2026-11-23).

22.11.2026 — запланирован [UIQA](PLAN.md#uiqa-agent-checks) для проверок UI агентами.
Первая зависимость Editor — семантический снимок после layout плюс поиск цели и
маршрутизируемый ввод. Общий сценарий и отчёт ведутся в
[ENG9b](../engine/PLAN.md#eng9b-scenario-testing). Текущая работа обновила планы.

**22.11.2026, `1.2611.22.6-alpha`.** `WindowTitleBar`, `MenuBar` и `StatusBar`
задают нулевой радиус кнопкам внутри панели, включая вложенные группы.
Явный стиль кнопки имеет приоритет. Прошли 1 229 Release-тестов Alloy и
оконная проверка Editor на OpenGL при 150% в Light и Dark.

**22.11.2026, `1.2611.22.5-alpha`.** Текстовые кнопки центрируют подпись
по обеим осям. Кнопки и флажки скруглены на 5 логических пикселей, включая
индикатор флажка. Прошли 1 229 Release-тестов Alloy. Raster-галерея Light и
Dark снята при 100%, 150% и 200%. Settings совпал по геометрии, состояниям
40 шагов и выборочным пикселям на raster, OpenGL и Vulkan при тех же масштабах.
Слой Vulkan Validation на этом компьютере был недоступен.

**22.11.2026, `1.2611.22.4-alpha`.** Skia измеряет видимые границы глифов
относительно начала строки. Editor использует их для центрирования заголовка.
Прошли 1 227 Release-тестов Alloy и оконная проверка Editor на OpenGL при 150%.

**22.11.2026, `1.2611.22.3-alpha`.** `IconButton.RevealOnInteraction` проявляет
стекло и контрастный глиф при наведении, фокусе и нажатии. В покое и при отключении
фон прозрачен. Прошли 1 227 Release-тестов Alloy, включая raster Light и Dark
при 150%. Состояния заголовка проверены в окне Editor на OpenGL при 150%.

**22.11.2026.** Кнопки управления окном в заголовке поверх содержимого занимают
всю его высоту. Заголовок с отдельной полосой сохраняет квадратные кнопки.
В `1.2611.22.2-alpha` прошли 1 225 Release-тестов Alloy. В окне Editor на OpenGL
при 150% проверены заголовок, наведение и акцентная рамка.

**Проверка `1.2611.21.12-alpha`.** С RichTextKit 0.6.174 прошли Release-тесты
Alloy, Hosting и Editor и три профиля типографики на raster, OpenGL и Vulkan.
Vulkan Validation 0/0. [Результаты](HISTORY.md#alloy-typography-delivery-2026-11-21).

**Ревизия 2026-11-21.** Коммит `20ed7f4` в `main` содержит матовый
стиль контролов, скруглённые поля с валидацией, цветную подложку и каталог
из 32 векторных знаков. Для `1.2611.21.7-alpha` прошли четыре графических
профиля и регрессии Alloy и Alloy.Hosting в Debug и Release. Полное
сравнение кадров всё ещё выявляет расхождения. Vulkan Validation 0/0.
[Проверки на точном составе поставки](HISTORY.md#alloy-main-glass-icons-2026-11-21).

В исторической поставке от 18.11 использовалась SkiaSharp 4.157.0.
Расширенная Windows x64 DLL проверена с Vulkan interop ABI v1.
Поставка от 18.11 прошла сборку решения, 2 919 тестов в каждой конфигурации
Debug/Release и 40 сценариев независимых потребителей.
[Приёмка и SHA](HISTORY.md#skiasharp-41570-2026-11-18).

Реальное окно Editor прошло переимпорт через панель статуса, Build через
меню и Replace через диалог с BuildId. Проверка использует маршрутизованный
ввод и кадры Vulkan. [Приёмка ARCH1f.5](../engine/HISTORY.md#arch1f5-editor-playing-texture-workflow-2026-11-20).

В профиле ED4i маршрутизованный ввод в окне Editor проверил два выбора
материала, два Apply, Undo, Redo и Save. Новый процесс Editor показал оба
сохранённых значения в инспекторе и те же пиксели viewport на Vulkan.
[Приёмка ED4i](../engine/HISTORY.md#ed4i-independent-slot-overrides-2026-11-20).

В профиле переноса материалов маршрутизованный ввод проверил обычный выбор
меша, отдельное действие переноса, Cancel, Apply, Undo и Redo. На Vulkan
совпали материалы и проверена смена геометрии при возврате исходного меша.
[Приёмка переноса](../engine/HISTORY.md#ed4i-material-transfer-2026-11-20).

Профиль проекции камеры проверил ввод чисел, диагностику пары плоскостей,
Apply, Undo, Redo и Save в окне Editor. После перезапуска восстановились
отображаемые значения и пиксели Vulkan.
[Приёмка камеры](../engine/HISTORY.md#ed4i-camera-projection-2026-11-20).


## Проверки от 20–21 ноября

Первый срез PA8c.0 воспроизвёл расхождение у подсказки нижнего RichText-поля.
В Light при 2× OpenGL и Vulkan отклоняются от raster на двух пикселях на 3/255.
Без теней оба сравнения проходят, непрозрачное меню сохраняет расхождение.
[Кадры и отчёты](HISTORY.md#pa8c0-shadow-overlap-2026-11-20).

Раздельные контроли в Debug и опубликованном Release дали 1/255 для
тени панели и 2/255 для тени подсказки на обеих координатах. За допуск
выходит их сочетание. [Матрица проверок](HISTORY.md#pa8c0-shadow-contributions-2026-11-20).

При 1,25× и 1,75× в Light мелкий текст совпал на raster, OpenGL и Vulkan.
Каретка имела одинаковые размеры, выделение на GPU было на один физический
пиксель шире. Оба GPU дали идентичные кадры. Все 24 сравнения кадров
в Debug и published Release прошли по допуску, Vulkan Validation 0/0.
[Кадры 1:1, фрагменты 4× и отчёты](HISTORY.md#pa8c0-fractional-typography-2026-11-20).

21.11.2026 — первый срез PA8c.1. При 1,25× и 1,75× непрозрачный кадр и кадр
после наложения промежуточной текстуры совпали на raster, OpenGL и Vulkan.
У панели с непрозрачностью 60% максимальная разница между raster и GPU —
1/255 на канал. Границы отпечатков шести образцов совпали во всех трёх
вариантах композиции. В Debug и published Release прошли по 18 сравнений
между бэкендами, Vulkan Validation 0/0.
[Матрица, кадры и отчёты](HISTORY.md#pa8c1-text-composition-2026-11-21).

21.11.2026 — второй срез PA8c.1. В 648 сравнениях между бэкендами максимум
2/255 на канал, Vulkan Validation 0/0. Grayscale, `Slight` и `Full` каждый
совпали со штатной отрисовкой. `None`, отключение сглаживания и запрос LCD
изменили покрытие. Флаг дробного позиционирования расширил диапазон смещений
центра покрытия при сдвиге начала строки на 0,5 px.
[Матрица режимов](HISTORY.md#pa8c1-text-rendering-modes-2026-11-21).

21.11.2026 — замер отдельных глифов PA8c.1. При сдвиге на 0,5 px
`Subpixel=false` даёт точный перенос на 1 px, `Subpixel=true` — сдвиг
центра покрытия на 0,367–0,616 px в измеренных образцах. Advances и позиции
в строке по метрикам Skia совпали. Отсечение по advance срезало часть
выступающего контура в обоих режимах. Raster, OpenGL и Vulkan совпали
попиксельно во всех 144 парах кадров в Debug и published Release.
[Отчёты и кадры](HISTORY.md#pa8c1-isolated-glyphs-2026-11-21).

21.11.2026 — дробная прокрутка `TextBox` в PA8c.1. На raster, OpenGL и Vulkan
при 1,25× и 1,75× с `Subpixel=true` покрытие последней буквы смещалось на
каждом шаге в четверть пикселя. При 1,75× штатный режим дал скачок на целый
пиксель между фазами 0,25 и 0,5 px. Оба режима сохранили координаты каретки,
результат клика и индекс выделения. В Debug и published Release прошли
по 48 сравнений бэкендов и восемь сверок со штатным raster, Vulkan Validation 0/0.
[Кадры и измерения](HISTORY.md#pa8c1-textbox-positioning-2026-11-21).

21.11.2026 — PA8c.1 повторён в Dark на трёх строках в обоих направлениях при
1,25× и 1,75× на raster, OpenGL и Vulkan. При шаге прокрутки 0,25 px покрытие
`W`, `Д` и `7` смещалось на 0,057–0,497 px с `Subpixel=true`. В штатном
режиме получены остановки и скачки на 1 px. Каретка, выделение и попадание
по клику согласованы. В каждой конфигурации прошли 288 сравнений бэкендов,
144 точных сравнения фаз в двух направлениях и 48 точных сверок со штатным
raster. Vulkan Validation 0/0.
[Результаты и кадры Dark](HISTORY.md#pa8c1-textbox-dark-bidirectional-2026-11-21).

21.11.2026 — та же матрица прошла на штатных Skia-поверхностях для обычной
и формируемой строки. По умолчанию обычный путь использует `Subpixel=false`,
RichTextKit использует `true`. Явное включение в обычном пути уменьшило
среднее абсолютное отклонение шага глифа от 0,25 px с 0,389 до 0,068 px.
Проверены каретка и выделение по пикселям, ввод и отсечение. В Debug и
published Release прошли по 864 сравнения между бэкендами, по 432 точных
сверки фаз при смене направления и по 288 точных сверок штатного режима
с соответствующим явным значением. Vulkan Validation 0/0. Версия `1.2611.21.3-alpha`.
[Сравнения и кадры штатного рендерера](HISTORY.md#pa8c1-textbox-renderer-positioning-2026-11-21).

21.11.2026 — замер стоимости PA8c.1 по PA8c.5 на 12 обычных `TextBox`.
В четырёх Release-прогонах с прокруткой кэш шрифтов Skia вырос с 10 142 до
30 649 байт при 1,25× и с 14 145 до 47 253 байт при 1,75×. Число записей
кэша равно двум в обоих режимах. На raster при 1,25× изменение медианного
времени Render между режимами составило от −10,1% до +22,3%, на Vulkan
при 1,75× от −0,1% до +1,7%. Отдельный этап завершения Vulkan при 1,75×
занимал на 2,0–3,5 мкс больше с `Subpixel=true`. Короткие Debug и Release
запуски дали Vulkan Validation 0/0.
[Условия, интервалы и сырые отчёты](HISTORY.md#pa8c1-textbox-positioning-cost-2026-11-21).

21.11.2026 — повтор PA8c.1/5 на штатном `EditorInspectorView` в Dark. При обоих
масштабах и сценариях GPU-кэш для `off` и `on` совпал во всех снятых фазах.
OpenGL использовал 6 ресурсов и 12 728 320 байт, Vulkan — 9 ресурсов и
12 793 856 байт. В трёх повторных запусках при прокрутке raster на 1,25×
медиана Render выросла на 0,2–0,6%, в первом — на 22,5%. Изменения на OpenGL
и Vulkan меняли знак. Четыре сравнения Release дали 98 304 измеренных кадра,
короткие Debug и Release — Vulkan Validation 0/0. Версия `1.2611.21.4-alpha`.
Следующий шаг — согласовать область возможного включения для обычных полей
и проверить кандидат на композиции окна Editor при смене масштаба.
[Замеры инспектора, кадры и отчёты](HISTORY.md#pa8c1-inspector-positioning-cost-2026-11-21).

21.11.2026 — UIA3d.4. Light/Dark используют тонированный фон и размытие для
штатных контролов с собственной заливкой. Внутри стеклянной панели дочерние
контролы тонируют её слой. У полей радиус 5, у видимой плашки ошибки предел
28×28. В Debug и published Release проверены размытие, границы, ввод и
подсказка при 1×, 1,25× и 1,75× на raster/OpenGL/Vulkan. По 18 кадров на
конфигурацию, Vulkan Validation 0/0. Попиксельный допуск превышен в худшей
паре на 1817 пикселях. [Кадры, тесты и карты различий](HISTORY.md#uia3d4-control-glass-2026-11-21).

21.11.2026 — [UIA3d.5](PLAN.md#uia3d5-window-underlay). Стандартная рамка и
пустой viewport Editor рисуют трёхцветную подложку под стеклом. В Debug и
published Release проверены Light/Dark, 1×, 1,25× и 1,75× на raster/OpenGL/Vulkan.
Цвет под стеклом, состояние покоя, отключение градиента и явный фон прошли.
Четыре сравнения при 1,25× вышли за попиксельный допуск на 1–12 пикселях в
области оконных кнопок. Регрессии Alloy, Hosting и Editor прошли.
Нативный Editor прошёл цикл Build → Play → Stop и проверку GPU-ресурсов.
[Кадры и результаты](HISTORY.md#uia3d5-window-underlay-2026-11-21).

[PA8c.1a](PLAN.md#pa8c1a-positioning-rollout) добавлен как отдельный шаг.
Первый кандидат — обычные TextBox и NumberBox, затем визуальное сравнение
подписей, меню, дерева и шрифтовых иконок в окне Editor.

[PA8c.2a](PLAN.md#pa8c2a-vector-icons) — семь векторных иконок по 16 логических
пикселей в заголовке Editor. Проверены Light, Dark, 1×, 1,25× и 1,75×,
raster/OpenGL/Vulkan и клавиатурная активация. В замере формы разница центров
не превышает 0,22 физического пикселя по каждой оси. Сохранены отдельные
пиксельные расхождения Open, Save и Play. `1.2611.21.2-alpha`.
[Кадры, сравнения и регрессии](HISTORY.md#pa8c2a-vector-icons-2026-11-21).

[PA8c.2b](PLAN.md#pa8c2b-vector-catalog) — 32 штатных векторных знака и
фирменный Аргентис. Light/Dark, 1×, 1,25×, 1,75× и 12/16/24 логических
пикселей проверены на raster, OpenGL и Vulkan. Vulkan Validation 0/0.
Полные сравнения вышли за допуск на 123 пикселях в худшей паре.
[Кадры и проверки](HISTORY.md#pa8c2b-vector-catalog-2026-11-21).

[PA8c.3c](PLAN.md#pa8c3c-emoji-fallback) проверен на Windows при 1,25× и 1,75×.
`TextBox.UseShapedText` показал ✅ и 👩‍💻 через Segoe UI Emoji на raster,
OpenGL и Vulkan. Смешанная строка и контроль совпали по высоте и базовой
линии. Каретка проходит 👩‍💻 одним шагом в обе стороны. `1.2611.21.1-alpha`,
Vulkan Validation 0/0. [Приёмка](HISTORY.md#pa8c3c-mixed-emoji-2026-11-21).

Physical input/DPI, K7 GDI soak, K8 device loss/VRAM и итоговая матрица
выпуска остаются открыты. K7 блокирует alpha в принятом scope.
[Границы и прежние проверки](HISTORY.md#alloy-status-before-review-2026-11-20).

<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
