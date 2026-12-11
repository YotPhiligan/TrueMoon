# Подключение Alloy к TrueMoon App

Стандартное оформление — квадратные контролы с Dark/Light темами, semantic action
colors, focus/error/read-only states. [API, палитра и галерея](../docs/alloy/DEFAULT_STYLE.md).
При `Appearance.Decorated=false` и явно заданном `Chrome` host добавляет стандартный
WindowFrame с minimize/maximize/restore/close и resize grip. `TitleBarFactory`
имеет приоритет; `UseDefaultWindowFrame=false` отключает автоматическую композицию.
Обычные окна сохраняют системное оформление. Close кнопка использует cancellable
App close coordinator, включая asynchronous save/drain.

`TrueMoon.Argentis.Windows.Window` / `Window<TData>` можно передавать корнем через
`UsePresentation<TWindow>` с зарегистрированной `IFactory<TWindow>`. Компонент задаёт Title/ClientSize, содержимое,
bindings и scoped style; native/GPU ресурсы остаются у Hosting. Корневая фабрика
вызывается на UI owner **до** native/graphics allocation и не должна требовать
current graphics context. Задавайте стартовые `Title` и `ClientSize` в
конструкторе или аргументах фабрики: значения, доступные до attach, имеют
приоритет над параметрами хоста и определяют проверку `Chrome.MinimumSize` /
`MaximumSize`. Отложенные Content, привязки и стили не могут исправить стартовый
размер. Hosting проверяет дерево и после выполнения `Content(...)`, в том числе
в заголовке: `Window` допустим только как корень презентации, даже если хост
оборачивает его в `WindowFrame`. Native state возвращается отдельно через
`State`/`IsActive`/`ActualClientSize`, сохраняя запрошенный размер и дерево.
Closing компонента исполняется перед host callbacks через прежний async close
coordinator. Подробный контракт и ownership — в [package README](PACKAGE.md).

Проект предоставляет единый модуль регистрации UI. Настройка выполняется до `Build()` и не создаёт окно или GPU-контекст. Целевая платформа — `net11.0`; поставляемая native Skia для Vulkan/OpenGL/raster пока проверена на Windows x64.

## Подключение через NuGet

Для standalone App на Microsoft DI adapter достаточно PackageReference на `TrueMoon.Alloy.Hosting`, `TrueMoon` и `TrueMoon.Extensions.DependencyInjection` одной версии. Argentis/Alloy/renderer/platform приходят транзитивно; renderer buildTransitive hooks доставляют extended native Skia в `truemoon-native/win-x64/libSkiaSharp.dll` при build/publish. Ручное копирование DLL и ProjectReference потребителю не требуются. Для direct raster/OpenGL/Vulkan session без App достаточно `TrueMoon.Alloy.Rendering.Skia`; общий runtime/controls сами по себе не требуют Hosting.

Минимальная инструкция включена в [package README](PACKAGE.md). [Независимый consumer и локальный feed](../ManualTests/AlloyPackageConsumer/README.md) воспроизводят подготовку пакетов и запуск приложения без repository build/CPM settings. Это проверка поставки, а не объявление alpha готовой; K1–K9 и внешний NVIDIA K7 блокер сохраняются.

Для доставляемых шрифтов доступны `UseSkiaRaster(fonts)`, `UseSkiaOpenGL(fonts)` и `UseSkiaVulkan(fonts)`, где `fonts` — immutable `SkiaFontCatalog`. Каталог хранит snapshots; surface владеет native fonts. App доставляет font files и лицензии, Load выполняет native font validation до запуска UI. [Пример и правила fallback](../docs/alloy/GOLDEN_TESTS.md#шрифты-и-владение).

Для обычного View регистрируйте `app.Services(s => s.Singleton<IMyModel, MyModel>().View<MyView>())`
и подключайте `app.UsePresentation<MyView>(o => o.UseSkiaOpenGL().UseSilkWindow())`.
`View<MyView>()` регистрирует `IFactory<MyView>`, не сам View. Анализатор Argentis
генерирует вызов конструктора. Обычные зависимости разрешаются по объявленным
типам параметров; [вложенные View](#вложенные-view-из-di) — через свои фабрики.
Это одинаково работает на Cobalt и Microsoft DI. В NuGet-проектах анализатор
подключается автоматически через Hosting; см. [пакетный пример](PACKAGE.md).

RichTextEditor: multiline input, immutable rich-document binding, formatting,
undo/redo, read-only/word wrap и отдельная toolbar composition поверх
Topten.RichTextKit. [API и ограничения](../docs/alloy/RICH_TEXT_EDITOR.md),
[запускаемый пример](../ManualTests/RichTextEditorTest/README.md).

## Явная фабрика root

```csharp
context.Services(s => s.Singleton<MyModel>(_ => new MyModel()));
context.UsePresentation(
    resolver => new MyView(resolver.Resolve<MyModel>()),
    options => options.UseSkiaOpenGL().UseSilkWindow(w =>
    {
        w.GraphicsApi = UiWindowGraphicsApi.OpenGL;
        w.Title = "Editor";
    }));
```

Этот overload не регистрирует и не resolve-ит MyView как сервис. Root factory
вызывается на shared UI owner thread при startup, после готовности target. Cobalt
и Microsoft DI сохраняются; для полностью factory-based dependency graph не нужен
генератор View. Generic `UsePresentation<TView>` всегда получает корень через
`IFactory<TView>`; её можно зарегистрировать вручную вместо `.View<TView>()`.
Root/dependency factories не вызываются при регистрации UI. Снимок renderer
и window settings фиксируется при UsePresentation;
мутация переданных options после регистрации не меняет выбранную интеграцию.
Immutable appearance/chrome сохраняются, callback delegates и их captures не клонируются.

Factory возвращает новый detached root без Parent. Успешно возвращённый допустимый
root принадлежит окну; оно освобождает его при failed startup и закрытии. Null,
disposed, parented или already-attached root отвергается с InvalidOperationException;
чужое дерево не отсоединяется и не освобождается. Exception самой factory сохраняется
в startup/Completion; частично созданные объекты, которые factory не вернула,
освобождает factory. Application dependencies должны жить до window cleanup.

Чтобы переопределить создание контрола в `ui.Create<MyControl>()`,
зарегистрируйте `IFactory<MyControl>` в DI и добавьте
`.UseControlFactory<MyControl>()` к `UseAlloy` или `UsePresentation`.
Перегрузке с типизированным аргументом соответствуют
`IFactory<MyControl, TArguments>` и `.UseControlFactory<MyControl, TArguments>()`.
Фабрики приложения имеют приоритет по точной паре типов контрола и аргумента.
Следующим источником служит реестр сессии.

Если в штатном реестре фабрики нет, Hosted выбирает единственный публичный
конструктор с наибольшим количеством параметров. Явный аргумент занимает
единственный параметр точного типа `TArguments`, остальные параметры
получают сервисы из DI, значения по умолчанию или `null` для nullable-параметров.
Неоднозначный конструктор, отсутствующий обязательный сервис или сбой фабрики
прерывают построение. Прямой `UiSession` со штатным реестром использует
публичный конструктор без параметров или с точной сигнатурой из одного явного
аргумента. Для собственного `IUiControlFactories` приложение определяет
поведение при отсутствии фабрики. Дерево владеет созданным контролом, сервисы
живут по своим правилам DI.

Когда параметры конструктора имеют одинаковые типы, передавайте значения по
именам через `ui.Create<TControl>(UiArgument.Named("name", value), ...)`.
Имена учитывают регистр, порядок аргументов свободный. Для штатного Hosted и
прямой `UiSession` действует один порядок выбора конструктора и проверки
имён. Явный `null` занимает свой параметр и допускается для ссылочных типов
и `Nullable<T>`. Для остальных параметров Hosted использует DI и значения
по умолчанию, а прямая сессия использует значения по умолчанию.
Для своей фабрики этого вызова используйте ключ `IFactory<TControl, UiArgument[]>`.

| Renderer (`UiRendererKind`) | Session target | Standalone target/presenter |
| --- | --- | --- |
| Raster | RasterUiTarget | Не поддерживается; external host |
| OpenGL | OpenGLUiTarget | UiWindowGraphicsApi.OpenGL |
| Vulkan | VulkanUiTarget | UiWindowGraphicsApi.Vulkan |
| Custom | Контракт custom backend | UseRenderer остаётся external-only |

`AlloyOptions.Renderer` и `HostedUiSessionFactory.Renderer` описывают выбранную
built-in интеграцию. Nullable `SilkUiWindowOptions.GraphicsApi` по умолчанию выводится
из renderer в UsePresentation; direct HostedUiWindow по-прежнему выбирает Vulkan
при null. Явное несовпадение отвергается при регистрации, до создания services/window.
Неверный backend/target отвергается до native surface и attachment root.

Standalone проверяет `IUiWindowSessionFactory.SupportsWindowGraphics` перед
созданием native окна. HostedUiSessionFactory объявляет известные Skia пары;
raster/unknown custom backend standalone не поддерживает. Custom standalone factory
теперь должна реализовать этот metadata contract, чисто проверить API и создавать
соответствующую surface. Одного IUiSessionFactory недостаточно: StartAsync/Completion
fault до root/native allocation. External IUiSessionFactory и borrowed GPU ownership
не меняются. Это проверка declared compatibility, а не обнаружение возможностей
произвольного custom renderer через создание пробных native ресурсов.

[Запускаемый Cobalt/DI consumer](../ManualTests/AlloyFactoryConsumer/README.md)
показывает owner lifetime, snapshot, generic compatibility и root failures.

Воспроизводимый [INF7 runner](../ManualTests/AlloyFactoryConsumer/README.md#inf7-воспроизводимый-integration-runner)
объединяет real Hosting/UI suites, native source matrix и fresh NuGet consumer.
Профили Assembly/Source/Package/All, bounded owned processes, partial manifest и
read-only verifier не зависят от временных scripts в TestResults.

## Запросы кадров и polling

```csharp
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Hosting;

options.UseSkiaOpenGL().UseSilkWindow(w =>
{
    w.FrameMode = UiFrameMode.OnDemand;
    w.FramesPerSecond = 60;
});
window.RequestFrame(); // любой поток: redraw динамических pixels
session.RequestFrame(); // direct/external: redraw в следующем host-driven Update
```

Default `Automatic`: окно без FramePresented observers работает по запросу;
при наличии observers сохраняется прежний polling. `OnDemand` не включает polling
из-за observers. `Continuous` явно вызывает Update/present для polling/animations,
но чистое дерево не перерисовывается без invalidation/RequestFrame. Engine viewport
явно выбирает Continuous для receiver polling и запрашивает redraw после upload.

Frame rate1–240/default60 ограничивает scheduled attempts. Invalidation, Post/
InvokeAsync и coalesced RequestFrame будят shared owner; requests не занимают
command capacity. Native expose показывает сохранённый кадр без layout/draw.
Resize/DPI/restore и native refresh могут выполняться сразу, как и layout перед
input. Zero-size/minimized окно приостанавливает presentation; posted work всё
равно обрабатывается, redraw сохраняется до resume. Skipped output повторяется
не раньше следующего deadline. Request, пришедший во время draw, не теряется.

Live windows проверяют OS events с bounded wait до16ms: это не обещание нулевого
idle CPU/GPU usage. Shared wait выбирает ближайший deadline; готовая работа/close
будят owner. Direct `SilkWindowHost.Pump()`/`Run()` сохраняют periodic behavior;
новый `Pump(render: false)` оставляет native events/refresh, отключая только periodic
render callback. Direct Silk loop нельзя запускать на другом потоке одновременно
с shared Hosting owner.

`NeedsUpdate` включает pending commands/future frame requests. `NeedsRender`
описывает неприменённую visual invalidation текущего дерева/viewport. Output helpers
проверяют NeedsRender: завершённый кадр доступен при ещё ожидающей очереди;
после прямого изменения дерева экспорт требует Update. Queue при экспорте не
выполняется. [INF3 proof и ограничения](../docs/alloy/HISTORY.md#inf3-запросы-кадров-и-scheduling--2026-10-18).

## Диагностика сессии

Диагностика выключена по умолчанию. Для direct/external host включите её на owner:

```csharp
var diagnostics = session.EnableDiagnostics();
UiDiagnosticsSnapshot snapshot = diagnostics.Snapshot; // любой поток, в том числе после Dispose
```

Для standalone задайте `UseSilkWindow(w => w.EnableDiagnostics = true)`;
`HostedUiWindow.Diagnostics` появляется после создания session и сохраняется после
cleanup. `HostedUiWindow.Id`, `UiSession.Id` и snapshot SessionId/WindowId связывают
окно с сессией в пределах процесса. Повторный Enable возвращает первый collector.

Snapshot содержит current viewport и Active/Suspended/Faulted/Disposing/Disposed,
classification первого terminal graphics failure, queue depth/high-water и
accepted/started/completed/failed/canceled/rejected/discarded. InitialPending
отдельно учитывает backlog на момент включения; старые операции не реконструируются.
Owner-inline InvokeAsync не входит в queue counters. Pre-canceled requests не
учитываются как accepted/canceled, capacity/closed rejections учитываются явно.

Update, root measure, root arrange, surface render и host present имеют отдельные
attempt/completed/failed counters и total/last/max CPU wall timings. Clean/suspended
Update считается успешным Update, но не layout/render/present. Root measure может
использовать retained subtree caches. Update включает вложенные фазы: складывать
их duration нельзя. Present исключает Update и FramePresented observers; Vulkan
false result — skipped, exception — failed. GPU completion/timestamps не измеряются.

External host после своего output может вызвать
`diagnostics.RecordPresentation(elapsed, UiPresentationOutcome.Presented)` либо
Skipped/Failed. Это только observation: API не выполняет presentation и не меняет
lifetime. Существующие Vulkan presenter `Resources` counters остаются отдельным
источником GPU resource accounting.

Хранятся только фиксированные агрегаты, без frame history, callbacks, tree/device
или exception references. Snapshots — value copies; частые чтения тоже требуют
collector lock. Выключенный путь не читает Stopwatch и не создаёт collector;
идентификаторы и cached presentation delegate создаются при construction.
Overhead и границы фактических проверок: [INF5 history](../docs/alloy/HISTORY.md#inf5-минимальная-диагностика--2026-10-18).

## Асинхронное закрытие

`await window.RequestCloseAsync(token)` возвращает `false`, если пользователь
отменил закрытие, и `true` только после успешного owner-thread cleanup. Native
title bar/system close использует тот же путь с `UiCloseReason.Native`; API request
передаёт `Application`. Concurrent requests объединяются в одну попытку.

`window.Closing` принимает `Func<UiCloseReason, Task<bool>>`: обработчики вызываются
последовательно на owner thread, snapshot фиксируется при начале попытки. Каждый
может сохранить данные, остановить producers и дождаться controller/compiler/game
tasks. `false` прекращает user attempt; exception/canceled handler оставляет окно
открытым и faults request. Native error доступен через `window.CloseError`; новая
попытка сбрасывает его.

`Close()`, `StopAsync` и dispatcher/App Stop — forced shutdown. Они игнорируют veto,
но ждут handlers; upgrade уже начатой попытки не вызывает работающий handler повторно,
а следующие получают `Shutdown`. Ошибки сохраняются, остальные handlers всё равно
выполняются, затем выполняется cleanup и faults `Completion`. Даже failed cleanup
не даёт `IsClosed=true`. Старый constructor callback `closed` сохраняет роль lifetime
notification после попытки cleanup, в том числе при ошибке; это не success event.

`IsCloseRequested` означает pending attempt, `Completion` — окончание shutdown,
`IsClosed` — только его успешный результат. UI/session/native commands и другие окна
обслуживаются во время ожидания; после cleanup новые commands отвергаются. После
`await` handler продолжает без UI affinity: используйте `session.InvokeAsync` или
`PostWindow` для UI/native работы. Сначала остановите источники новой фоновой работы,
затем дождитесь уже принятых tasks. Handler не должен ждать собственные
RequestCloseAsync/Completion/StopAsync либо StopAsync своего dispatcher: эти tasks
зависят от его завершения. Синхронно блокировать owner thread нельзя.

Cancellation вызывающего кода отменяет только его ожидание, accepted attempt
продолжается; pre-canceled request не принимается. Never-started window закрывается
без handlers/native allocation. Принудительный shutdown не вводит timeout и не
обрывает чужие tasks: незавершённый handler сохраняет зависимые ресурсы живыми.
При terminal graphics/native failure UI commands могут быть недоступны; drain
не должен зависеть от успешного нового render. External HUD по-прежнему закрывает
свои UI sessions и borrowed graphics в собственном owner loop.

## Posted work и awaitable dispatch

`UiSession.Post(Action)` принимает FIFO команды с любого потока. По умолчанию
ожидают не более1024команд; один `Update()` начинает не более64callbacks, после
чего выполняет layout/render и оставляет `NeedsUpdate=true`, если очередь не пуста.
Overflow бросает `InvalidOperationException`, без удаления принятых команд.
Ошибка Post callback выходит из Update; оставшиеся команды можно выполнить позже.
Один медленный callback этим бюджетом не прерывается.

Для наблюдаемого результата используйте с worker:

```csharp
await session.InvokeAsync(() => label.Value = "Готово", cancellationToken);
```

Task сообщает completion, callback error, cancellation или rejection. Callback
синхронный; task continuations не получают UI affinity. На owner `InvokeAsync`
выполняется сразу, обходя FIFO/capacity/budget; это безопасно для ожидания собственного
вызова, но owner не должен блокироваться на task, ранее поставленном worker.
Отмена до начала работы освобождает capacity; начатый callback выполняется до конца.
Dispose закрывает очередь до owned cleanup и faults ожидающие tasks с
`ObjectDisposedException`; terminal rendering failure — с `InvalidOperationException`
и исходным `UiRenderingException` в `InnerException`. Неуспешные preflight guards
Dispose сохраняют очередь живой. Обычная ошибка InvokeAsync callback faults только
его task; terminal graphics error также останавливает session.

Прямые constructor/Create overloads принимают immutable `UiDispatchOptions` после
clipboard; `Capacity`/`ActionsPerUpdate` должны быть положительными. Прежние signatures
и defaults для Hosting factories сохранены. PropertyBinding объединяет пачку source
notifications в одно чтение последнего значения на attachment; CollectionBinding
сохраняет свою коалесценцию. Произвольные команды не объединяются.

## Миграция alpha API: PLAN 2.1a

Связка Silk/Vulkan renderer находится в сборке и namespace `TrueMoon.Alloy.Hosting`. Для convenience API добавьте ссылку на Hosting и `using TrueMoon.Alloy.Hosting;`:

| Прежний API в Rendering.Skia | API после 2.1a |
| --- | --- |
| `VulkanHostContext.FromSilkDevice(device)` | `SilkVulkanHost.CreateContext(device)` → `VulkanHostContext` |
| `new VulkanUiTarget(device)` с `VulkanDevice` | `SilkVulkanHost.CreateTarget(device)` → `VulkanUiTarget` |
| `new VulkanInteropSurface(device, context, size)` с `VulkanDevice` | `SilkVulkanHost.CreateSurface(device, context, size)` → `VulkanInteropSurface` |
| `TrueMoon.Alloy.Rendering.Skia.VulkanWindowPresenter` | `TrueMoon.Alloy.Hosting.VulkanWindowPresenter` |
| `TrueMoon.Alloy.Rendering.Skia.VulkanPresentationResources` | `TrueMoon.Alloy.Hosting.VulkanPresentationResources` |
| `VulkanUiTarget.Device` | Свойство удалено; descriptor доступен через `VulkanUiTarget.Host`, а Silk device хранит хост |

`device` в factories — `TrueMoon.Alloy.Platform.Silk.VulkanDevice`, `context` — `SkiaSharp.GRContext`, `size` — `SkiaSharp.SKSizeI`. Presenter и его resource counters перенесены из renderer в Hosting без изменения алгоритма retirement, `Present`/`PresentImage`, владения и синхронизации. Это изменение сборочной принадлежности и namespace alpha API, не обещание binary compatibility: обновите ссылки/imports/callers и пересоберите потребителей.

Raw `VulkanHostContext` constructors, `new VulkanUiTarget(host)` и `new VulkanInteropSurface(host, context, size)` остаются в Rendering.Skia. Прямые raw Vulkan/raster/OpenGL сессии через `IUiSessionFactory.ForBackend(...).Create(...)` не требуют Platform.Silk или Hosting; App/DI и оконные adapters опциональны. После 2.1b через Alloy также больше не приходят транзитивные TrueMoon.Core/Contracts, Silk.NET.Windowing или legacy Skia/Silk/Topten зависимости. `Silk.NET.Vulkan` остаётся backend-specific зависимостью renderer, а не оконным API.

## Миграция с Hosting.Compatibility

В `1.2611.25.13-alpha` удалены `TrueMoon.Alloy.Hosting.Compatibility`, старый
`VisualTree` и `UsePresentation<TView>()` без настроек. Это breaking change без
type forwarders. Уберите импорт Compatibility и пересоберите приложение на одной
версии пакетов Argentis/Alloy.

- Оконный корень должен наследовать Argentis `Element`. Для View используйте `.View<TView>()`; с явно зарегистрированной `IFactory<TView>` доступен тот же `UsePresentation<TView>(o => o.UseSkiaOpenGL().UseSilkWindow())`. Для явной фабрики без DI-регистрации используйте `UsePresentation(resolver => …, options => …)`. Настройте корень в фабрике, а параметры окна — через `UseSilkWindow`.
- Вместо `IViewManager`/`ViewHandle` используйте `HostedUiWindow` для окна, принадлежащего App. Если окном и кадрами владеет приложение, используйте `UseAlloy(...)` и `IUiSessionFactory`.
- Вместо `VisualTree` используйте дерево `Element`. Перенесите собственное рисование из `IContentPresenter` в `ConfigurePresenters` или DI-регистрацию `UsePresenterFactory<TControl, TState>` ([пример](../ManualTests/AlloyPackageConsumer/README.md#адресная-проверка-презентеров-uia1h)).

## Прозрачность standalone-окна

```csharp
options.UseSkiaVulkan().UseSilkWindow(window =>
{
    window.Appearance = new WindowAppearance
    {
        Transparency = WindowTransparencyMode.PerPixel,
        Decorated = false
    };
});
```

Настройки `WindowAppearance` находятся в независимом Alloy contract и фиксируются при создании окна. По умолчанию — `Opaque`, opacity1, стандартная рамка. `PerPixel` использует premultiplied alpha UI: непрозрачный фон view по-прежнему закрывает desktop; для прозрачных областей задайте соответствующую alpha в самом UI. Vulkan требует advertised PreMultiplied composite alpha; неподдержанный framebuffer/surface даёт NotSupportedException при StartAsync, без смены backend. OpenGL использует alpha framebuffer.

`Opacity` — отдельный режим, например `new WindowAppearance { Transparency = WindowTransparencyMode.Opacity, Opacity = .5f }`. `HostedUiWindow.SetOpacity(value)` ставит изменение в очередь owner thread; `SilkWindowHost.SetOpacity(value)` выполняется на owner thread напрямую. Значение должно быть конечным и в0–1. Другие режимы допускают только initial Opacity1 и запрещают SetOpacity. Общая opacity в этом adapter заявлена для Windows; это ограничение явно отражает `AppearanceCapabilities.WindowOpacity`.

`AppearanceCapabilities` сообщает native transparent framebuffer и поддержку uniform opacity. Это не доказательство Vulkan composition: `VulkanWindowPresenter.SupportsPerPixelTransparency` отдельно проверяет surface flag, а `HostedUiWindow.SupportsPerPixelTransparency` сочетает обе проверки после успешного запуска. При прямом использовании SilkWindowHost передавайте `host.Appearance.Transparency` в `new VulkanWindowPresenter(device, mode)`; no-argument presenter сохраняет прежнюю alpha precedence для существующих HUD/opaque callers. Uniform opacity применяет оконный host, а не GPU renderer.

Windows per-pixel adapter инициализирует DWM redirection surface через PatBlt(BLACKNESS) на creation/paint/size/show/DPI/composition событиях. WM_PAINT очищается до передачи сообщения GLFW, чтобы синхронный refresh мог уже представить корректный frame. Очистки на обычном presentation frame нет. Subclass и GC root снимаются до уничтожения HWND на owner thread; native ошибки сохраняются и сообщаются из managed loop. Управляемый click-through не включён: на проверенной Windows alpha0/128/255 области по WindowFromPoint принадлежат этому окну. Отключение рамки не создаёт собственного заголовка, resize regions или Snap — это следующие подэтапы4.9c/d. DPI/monitor transitions и другие GPU/Windows конфигурации требуют отдельного native прохода; [актуальные проверки](../docs/alloy/STATUS.md).

## HUD в игре

```csharp
using TrueMoon;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;

builder.Setup(app => app.UseAlloy(options => options
    .UseSkiaVulkan()
    .UseExternalHost()));

// После Build: на потоке игрового рендеринга.
var factory = (IUiSessionFactory)app.Services.GetService(typeof(IUiSessionFactory))!;
using var ui = factory.Create(hudRoot, SilkVulkanHost.CreateTarget(device),
    new UiViewport(framebufferWidth, framebufferHeight, dpiScale));

ui.HandleInput(input);                 // Координаты ввода — логические.
ui.Update();                           // Layout/рисование только при invalidation.
var lease = ui.AcquireVulkanTexture();
try
{
    // Использовать lease.Info.Image в Vulkan-композиции сцены/HUD.
    // Завершить GPU-команды и сохранить фактический конечный image layout.
}
finally
{
    lease.Return(finalImageLayout);
}
```

Игра владеет устройством, очередью, окном, swapchain и циклом кадров. Сессия владеет UI-деревом и своим Skia-контекстом/поверхностью. `VulkanUiTarget` принимает raw-handle `VulkanHostContext`; для `Platform.Silk.VulkanDevice` используется `SilkVulkanHost.CreateTarget(device)` из Hosting. Все обращения к очереди последовательны; текущая синхронизация использует ожидание GPU. Формат UI — RGBA, alpha premultiplied; внешний compositor должен использовать соответствующее blending.

`Resize`, `Update` и `Dispose` запрещены, пока image заимствован. Lease возвращают явно с фактическим layout; автоматического `Dispose` у него нет. UI-сессию создают и освобождают на одном потоке. До остановки App с другого потока игра должна освободить свои сессии на потоке рендеринга. При остановке на том же потоке registry освобождает оставшиеся сессии. Устройство освобождают после UI и compositor. `ui.Post(...)` позволяет передать изменение с другого потока для выполнения в следующем `Update`.

Подключение без App/DI также поддерживается:

```csharp
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;

using var ui = IUiSessionFactory.ForBackend(new SkiaVulkanRenderBackend())
    .Create(hudRoot, SilkVulkanHost.CreateTarget(device), new UiViewport(width, height, scale));
```

Фабрика возвращает `IUiSession`. Перегрузка `ForBackend` с `UiDispatchOptions`
принимает реестр контролов, настройку презентеров и часы. Если хост уже создал
поверхность, `IUiSessionFactory.Attach` передаёт владение ею и корнем сессии
после успешного подключения.

## Создание контролов и Fluent-разметка

### View, Data/ViewModel и отдельный стиль

Штатная схема2026-10-22: View<TData> описывает Fluent-композицию и bindings,
Data/ViewModel хранит данные/состояние/команды, IViewStyle<TView> объявляет оформление.
Обычным данным не нужен базовый ViewModel; для существующих Bind/BindTwoWay источник
реализует INotifyPropertyChanged. ViewModel не использует controls/theme/renderer.

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Styling;
using TrueMoon.Argentis.Views;

public sealed record ProfileData(string Caption);

public sealed class ProfileView : View<ProfileData>
{
    // Анализатор выводит ProfileViewRoles.Action (Button) из Content.
    public ProfileView(ProfileData data) =>
        Content(data, ui => ui.VStack(
            ui.Text(data.Caption).Named("CaptionLabel"),
            ui.Button("Действие").WithRole(ProfileViewRoles.Action)));
}

public sealed class ProfileViewStyle : IViewStyle<ProfileView>
{
    public void Configure(IViewStyleBuilder<ProfileView> styles)
    {
        styles.Root().Padding(12).Background(theme => theme.Surface);
        styles.Part(view => view.CaptionLabel).FontSize(18);
        styles.Role(ProfileViewRoles.Action).Tone(ControlTone.Accent);
    }
}
```

Регистрируйте `app.Services(s => s.Singleton<ProfileData>(_ => new("Профиль")).View<ProfileView, ProfileViewStyle>())`
и вызывайте `UsePresentation<ProfileView>`. Фабрика сначала получает
`IViewStyle<ProfileView>`, затем создаёт новый View и вызывает `ViewCreation.Prepare`
на owner thread. `.View<ProfileView>()` тоже применяет стиль, если тот отдельно
зарегистрирован; без стиля работает штатно. Вторая перегрузка добавляет singleton
стиля, только если регистрация ещё отсутствует. Ошибка зарегистрированного стиля
не игнорируется. Окно владеет созданным View, модель и стиль заимствуются.

#### Вложенные View из DI

Регистрируйте и родителя, и детей через `.View<…>()`. В сгенерированной
фабрике параметр конкретного типа `View` получает свежий экземпляр из
`IFactory<TChild>`. Так же работает явно зарегистрированная фабрика ребёнка.

```csharp
app.Services(s => s.View<SummaryView>().View<ActionsView>().View<DashboardView>());
app.UsePresentation<DashboardView>(o => o.UseSkiaOpenGL().UseSilkWindow());

internal sealed class DashboardView : View
{
    public DashboardView(SummaryView summary, ActionsView actions) =>
        Content(ui => ui.VStack(summary, actions));
}
```

Дети создаются на UI-потоке до конструктора родителя; их отложенный `Content`
по-прежнему строится при первом attach. При сбое освобождаются уже созданные
дети, ещё не принятые деревом. При успешной активации их держит родитель до
принятия деревом; после присоединения действуют обычные правила дерева. У
nullable-параметра отсутствие фабрики даёт `null`, но `Create()`, вернувший
`null`, и ошибка зарегистрированной фабрики — ошибки активации. Интерфейсы
и прочие зависимости разрешаются из DI как раньше. Для ленивого, повторного
или параметризованного создания внедряйте фабрику явно.

#### Динамические строки из фабрики

`.ViewWithArgs<TView, TArguments>()` регистрирует `IFactory<TView, TArguments>`.
Вызов `Create(item)` передаёт `item` в единственный параметр с точным типом
`TArguments` в самом длинном публичном конструкторе. Остальные зависимости
генератор получает обычным путём. Если подходящих параметров нет или их
несколько, компилятор выдаёт `ARG021`.

```csharp
app.Services(s => s
    .Singleton<Catalog>(_ => new() { Items = { new Product("Кофе", "CF-1", .25f, true) } })
    .ViewWithArgs<ProductRowView, Product>()
    .View<ProductsView>());
app.UsePresentation<ProductsView>(o => o.UseSkiaOpenGL().UseSilkWindow());

internal sealed class Catalog
{
    public ObservableCollection<Product> Items { get; } = [];
}

internal sealed class ProductsView : View<Catalog>
{
    public ProductsView(Catalog model, IFactory<ProductRowView, Product> rows) =>
        Content(model, ui => ui.VStack().BindItems(model.Items, rows.Create));
}

internal sealed class ProductRowView : View<Product>
{
    public ProductRowView(Product item) => Content(item, ui => ui.HStack(
        ui.Text(item.Name),
        ui.Text(item.Sku),
        ui.Create<Slider>().BindTwoWay(ProgressBar.ValueProperty, x => x.Level),
        ui.CheckBox("В продаже").BindTwoWay(CheckBox.IsCheckedProperty, x => x.Enabled)));
}

internal sealed class Product(string name, string sku, float level, bool enabled) : Bindable
{
    private float _level = level;
    private bool _enabled = enabled;
    public string Name { get; } = name;
    public string Sku { get; } = sku;
    public float Level { get => _level; set => SetProperty(ref _level, value); }
    public bool Enabled { get => _enabled; set => SetProperty(ref _enabled, value); }
}
```

`Product` не регистрируется в DI. Привязка сохраняет экземпляр строки при
перестановке и освобождает его при удалении. Если `IViewStyle<ProductRowView>`
зарегистрирован отдельно, фабрика его применит.

#### Приоритет стилей

WithViewStyle заменяет/снимает слой, не пересоздавая дерево. Приоритет:
local/binding → direct Style → view style → Theme → default. Последнее совпавшее
правило выигрывает внутри view layer. Theme-dependent Set выполняется до commit;
validation failure сохраняет прежние значения, observer failure приходит после
commit. Builders/rules заморожены после Configure; style services не хранят View.
Part выбирает стабильный живой элемент в пределах текущего View; вложенный View
включая его root является отдельной границей. Для новых строк/контролов используйте
typed Role; токены совпадают по reference identity, а не по диагностическому имени.
Adopt/orphan обновляют style layer. Focus/selection/scroll/data bindings сохраняются
при смене стиля/темы. Автоматический DataContext rebind/глобальный CSS cascade сюда
не входят.

### Конструкторы и фабрики контролов

Внутри `Content` используйте контекст из `TrueMoon.Argentis.Views`. Методы
`ui.Text`, `ui.Button` и `ui.VStack` создают контролы через реестр сессии.
`Apply` и `Cancel` ниже — методы самого View.

```csharp
Content(ui => ui.VStack(
    ui.Text("Настройки"),
    ui.Button("Применить").Width(160).OnClick(Apply),
    ui.Button("Отмена").OnClick(Cancel)).Padding(16));
```

Для своего контрола зарегистрируйте `IFactory<TControl>` либо
`IFactory<TControl, TArguments>` и используйте `ui.Create<TControl>()` либо
типизированную перегрузку с аргументом. Верните корень, созданный этим
контекстом, и включите в дерево все полученные от него элементы. Если дерево
уже создано отдельно через конструкторы, передайте его в `SetContent`.

[Пример формы AlloyTest](../ManualTests/AlloyTest/README.md) и
[карта импортов](../docs/alloy/PLAN.md#uia1i-argentis-structure).

## Тема, отступы и прокрутка

`UiSession.SetTheme` обновляет существующее дерево; новые дети наследуют текущую тему. Local typed value имеет приоритет над Style, Style — над Theme. Typography/Foreground и `UiProperties.Padding`/`Spacing` поддерживают этот порядок; `Clear` открывает следующий уровень.

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Styling;

ui.SetTheme(Theme.Light with
{
    ButtonPadding = new Thickness(8, 4, 8, 4),
    EditorPadding = new Thickness(4),
    StackSpacing = 6
});
var button = new Button("Действие"); // theme ButtonPadding
button.Style = new Style().With(UiProperties.Padding, new Thickness(10));
button.Padding = new Thickness(16);   // local overrides style
button.Clear(UiProperties.Padding);   // restores style padding
```

Button/TextBox используют свои theme tokens, CheckBox добавляет24px для индикатора. Остальные элементы по умолчанию имеют padding0; StackSpacing по умолчанию0. Исходные constructor layout defaults сохранены. Tokens валидируют конечные неотрицательные значения. Явные локальные `.Padding(...)`/`.Spacing` продолжают перекрывать тему.

`Element.ChildClipBounds` задаёт viewport детей для drawing и hit testing. ScrollViewer исключает padding, wheel bubbles при достижении границы, а `UiSession.Focus`/Tab раскрывает focused child через `BringIntoView(Rect)` от внутреннего viewport к внешнему. Rect передаётся в root coordinates после layout, Offset ограничивается текущим Extent. Прокрутка вертикальная, oversized rectangle выравнивается сверху. [AlloyTest](../ManualTests/AlloyTest/README.md) показывает тему/плотность, disabled fields, изображение и custom VolumeMeter.

## Собственный заголовок и оконные команды

Windows x64 custom frame включается отдельно от прозрачности:

```csharp
options.UseSilkWindow(window =>
{
    window.Appearance = new WindowAppearance { Decorated = false };
    window.Chrome = new WindowChromeOptions
    {
        NativeDrag = true, // явное включение системного перемещения
        NativeSnapLayouts = true, // Windows 11, собственная maximize/restore кнопка
        MinimumSize = new Size(480, 300),
        MaximumSize = new Size(1600, 1000)
    };
    window.TitleBarFactory = commands => new HStack
    {
        Height = 44, WindowRegion = WindowRegionRole.Caption
    }.WithChildren(
        new Text("Моё приложение").Width(240),
        new TextBox().Width(180),
        new Button("—").OnClick(commands.Minimize),
        new Button("□") { WindowRegion = WindowRegionRole.Maximize }.OnClick(() =>
        {
            if (commands.State == UiWindowState.Maximized) commands.Restore();
            else commands.Maximize();
        }),
        new Button("×").OnClick(commands.Close));
});
```

`TitleBarFactory` вызывается на owner thread с независимым `IWindowCommands`. Hosting оборачивает исходный view в `WindowFrame`: заголовок получает свою высоту, content — оставшуюся клиентскую область. Сессия владеет обоими элементами и освобождает их. Factory должна вернуть новый unowned live element; private allocations до исключения остаются ответственностью factory. После создания root сессии будет WindowFrame; исходный view находится в его Children. Для полностью собственного layout можно оставить factory пустой и задавать Caption/Client непосредственно в view.

`WindowRegion` наследуется дочерними элементами. Focusable controls остаются Client; исключение — явно заданная `WindowRegionRole.Maximize` на enabled maximize/restore кнопке. Disabled кнопка остаётся Client. `WindowRegionRole.Client` исключает весь subtree; такой ролью помечайте собственные интерактивные элементы, которые не принимают keyboard focus. Учитываются clipping, visibility и paint order. Геометрия копируется после UI update: native callback не вызывает UI/пользовательские delegates и не удерживает дерево. На прямом `IWindowChromeHost` после layout вызывайте `SetWindowRegions(WindowRegionMap.Create(root))`; при изменении размеров устаревшие native regions временно отключаются до новой геометрии.

`NativeDrag` по умолчанию false. `Resizable=false` отключает невидимые границы и maximize; otherwise доступны восемь resize codes. `ResizeBorder` задан в 96-DPI единицах и масштабируется по текущему DPI HWND. `MinimumSize`/`MaximumSize` заданы в логических координатах UI: native minimum округляется вверх, maximum вниз по GetDpiForWindow(HWND)/96. Native maximize учитывает текущий monitor work area и application maximum. Для custom frame используйте `SilkWindowHost.Resize`/`HostedUiWindow.Resize`: прямой GLFW Size setter предполагает стандартную рамку и не является этим контрактом.

На Windows Width/Height в UseSilkWindow и параметры Resize — логические 96-DPI размеры клиента. Например,600×400 при150% дают framebuffer900×600 и UiViewport.Scale=1.5. NativeWindow.Size/Position и Win32 client/screen coordinates — физические pixels; SilkWindowHost.Input уже нормализован, повторно делить его на Scale не нужно. Scale берётся из native HWND DPI даже при одинаковых framebuffer/client dimensions. При смене DPI сохраняется логический client size; Hosting обновляет layout до обработки input, custom frame отвергает старые regions. Создание и loop используют scoped per-monitor-v2 thread context с восстановлением caller context. Внешний HUD сам задаёт viewport/Scale и координаты input. [Контракт и границы проверок](../docs/alloy/PLAN.md#контракт-windows-dpi-49d--k3--уточнение-2026-10-09).

Через `HostedUiWindow.Minimize/Maximize/Restore/Resize/Close` команды ставятся на owner thread. `ChromeCapabilities` после startup сообщает поддержку adapter, отдельно от включённых опций и appearance/graphics capabilities. Без Chrome сохраняется прежний GLFW frame; unsupported platform/configuration сообщает исключение. HUD сохраняет оформление окна своего хоста. Windows subclass снимается до уничтожения HWND, callback errors переходят в managed loop/Completion.

`NativeSnapLayouts` default false, требует Resizable и Windows 11; unsupported configuration отклоняется до allocation. Maximize region получает HTMAXBUTTON; non-client hover/leave передаётся DWM. Windows сама показывает Snap UI согласно своим настройкам. `SnapLayouts` capability означает поддержку платформы, а не факт появления flyout при текущих пользовательских настройках. Argentis получает hover/press/release через очередь вне native callback; OnClick вызывается один раз, отпускание вне кнопки и отмена capture не активируют команду. Direct Silk hosts после `NativeWindow.DoEvents()` вызывают `DispatchPendingWindowInput()` до Update; Hosting делает это в своём цикле. Space/Enter остаются обычным routed UI input.

`SystemMenu` default true включает Alt+Space и caption right-click. Необязательный `IWindowSystemMenu.ShowSystemMenu(x,y)` открывает нативное меню в logical client coordinates на owner thread; `HostedUiWindow.ShowSystemMenu` ставит ту же операцию в очередь. Menu Move/Size/Minimize/Maximize/Restore учитывает состояние и Resizable. При SystemMenu=false сервис отклоняет вызов, обе жестовые точки входа подавляются. Double-click Caption отдаётся системной обработке maximize/restore.

Для Snap в узкие зоны выбирайте разумный minimum width и адаптивный title layout: [демонстрационный заголовок](../ManualTests/AlloyTest/CustomTitleBar.cs) сохраняет три кнопки и editor при minimum330. Адаптер снимает GLFW WS_POPUP, сохраняет resize/commands и использует HTCAPTION без WS_CAPTION; системное оформление не занимает client area. Реальные drag/resize, maximized drag restore, края/углы, Snap bar, hover и Win+Z проверяются отдельно от directed-message contract. Глобальная горячая клавиша может перехватить Alt+Space до получения сообщения окном, например PowerToys Run. Полная settings/DPI/monitor matrix остаётся открыта; фактические результаты — [STATUS](../docs/alloy/STATUS.md).

## Clipboard и ошибки ввода

Windows SilkWindowHost использует Win32 для чтения и записи текста на owner thread до Dispose. Get возвращает null без текстового формата. Set заменяет содержимое clipboard; draft HGLOBAL принадлежит адаптеру до успешной передачи Windows, после публикации не освобождается адаптером даже при Close failure. Ошибки доступа и cleanup сохраняются в [UiClipboardException](../TrueMoon.Alloy/Runtime/UiClipboardException.cs), с Read/Write и InnerException. Откат содержимого clipboard после отказа публикации не гарантируется.

При routed input `UiSession` сообщает `ClipboardFailed` на UI-потоке и оставляет окно/редактор доступными. Cut изменяет текст только после успешного Set. Хост может показать сообщение или записать диагностику без содержимого clipboard:

```csharp
session.ClipboardFailed += error =>
    ReportClipboardFailure(error.Operation, error.InnerException);
```

Без подписчика operational failure остаётся обработанным вводом. Подписчик сам отвечает за свой error handling; его исключения распространяются. Прямые `session.GetClipboardText()`/`SetClipboardText(...)` бросают UiClipboardException; programming errors провайдера не подавляются. Dispose снимает подписчиков ClipboardFailed. Контролируемый оконный recovery smoke и native OS smoke учитываются раздельно; команды, fixture и свежие результаты — в [AlloyTest](../ManualTests/AlloyTest/README.md) и [STATUS](../docs/alloy/STATUS.md).

## Односторонние привязки свойств

В Argentis доступны типизированный Bind для UiProperty и сокращение BindText для Text. Они работают с моделью, реализующей INotifyPropertyChanged, и сохраняют конкретный тип элемента в Fluent-цепочке:

```csharp
// model реализует INotifyPropertyChanged и имеет Name, Status, CanApply.
var title = new Text().BindText(model, x => x.Name).Width(200);
var status = new Text().Bind(Text.ValueProperty, model, x => x.Status);
var apply = new Button("Применить")
    .Bind(UiProperties.Enabled, model, x => x.CanApply)
    .OnClick(Apply);
```

Привязка читает начальное значение при attach; на уже attached элементе Bind синхронизирует сразу. До attach и после detach подписок на модель нет. Reattach читает актуальное значение и подключает одну новую subscription; Move внутри контейнера сохраняет её. Регистрация живёт до Dispose контрола, поэтому удалённый элемент можно переиспользовать.

Уведомления выбранного свойства, null или пустого имени ставят чтение в очередь следующего UiSession.Update. Getter выполняется на потоке-владельце и читает последнее состояние модели; обеспечьте безопасное чтение модели на этом потоке. Фоновые события, устаревшая очередь и уже захваченные source handlers после detach/transfer не меняют отсоединённый элемент. Одинаковое значение не вызывает повторный redraw.

Поддерживается прямое instance property, например `x => x.Name`, со стандартным приведением типа. Nested paths, поля и вычисляемые выражения отклоняются ArgumentException. Повторный Bind одного UiProperty отклоняется InvalidOperationException; Unbind/замена регистрации и автоматическое подключение DataContext пока не предусмотрены. Разные UiProperty можно привязывать независимо.

Направление Bind — source → control: даже Bind(TextBox.ValueProperty, ...) не записывает пользовательский ввод в модель. Для редактирования доступен BindTwoWay, для наблюдаемых коллекций — BindItems, описанные ниже. Getter/validation failure при событии передаётся из Update; после корректного нового уведомления привязка продолжает работу. Ошибки observers не откатывают уже записанное значение. [Контракт и критерии](../docs/alloy/PLAN.md#уточнение-односторонних-property-bindings--2026-10-06), [проверки и следующий шаг](../docs/alloy/STATUS.md).

## Двустороннее редактирование

BindTwoWay работает с тем же lifetime и dispatcher, но также записывает изменения attached UI property в модель. TextBox, CheckBox и Slider используют общий типизированный механизм:

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;

// model реализует INotifyPropertyChanged; свойства имеют public get/set.
var name = new TextBox()
    .BindTwoWay(TextBox.ValueProperty, model, x => x.Name);
var enabled = new CheckBox("Включено")
    .BindTwoWay(CheckBox.IsCheckedProperty, model, x => x.Enabled);
var volume = new Slider()
    .BindTwoWay(ProgressBar.ValueProperty, model, x => x.Volume);
```

Селектор выбирает прямое public instance property точно того же типа, что UiProperty: string для TextBox, bool для CheckBox и float для Slider. Read-only/private-set/init-only properties, conversions, nested paths, поля и computed expressions отклоняются ArgumentException. На одном UiProperty допускается одна registration любого направления; повторный Bind или BindTwoWay отклоняется InvalidOperationException. DataContext, Unbind и converters автоматически не подключаются.

При attach и reattach побеждает значение модели, без обратной записи. Пользовательское и программное изменение attached UI property записывается сразу на потоке-владельце, только если отличается от модели. После setter привязка перечитывает canonical value: normalization видна в контроле сразу, даже если setter не поднял PropertyChanged. Эхо собственного setter и reentrant UI events не вызывают повторной записи; остальные уведомления модели читаются в следующем Update. Getter/setter должны быть безопасны на UI-потоке; синхронизацию модели с background writers обеспечивает её владелец.

При setter/getter ошибке привязка пытается восстановить контрол из фактического состояния модели, затем передаёт исключение из Set/HandleInput. Частичное изменение модели не откатывается. Если восстановление тоже не удалось, ошибки объединяются в AggregateException и сохраняется последнее committed UI value там, где его невозможно заменить. Следующее корректное изменение допускает recovery. Direct UiSession caller обрабатывает исключение; standalone Hosting использует существующий callback error → Completion/StopAsync путь.

После property commit Element выполняет invariant hook, invalidation и всех PropertyChanged observers, даже если отдельный callback бросает исключение. Это уточнение alpha failure semantics: observer failure не означает откат или отсутствие записи модели. TextBox clamps selection/caret на границы графем canonical текста до observers и после normalized input; failed Slider drag освобождает capture. Detach удаляет source и UI subscriptions, detached local edit не пишет модель; Move сохраняет connection, stale callbacks после transfer пропускаются.

[Контракт BindTwoWay](../docs/alloy/PLAN.md#контракт-двусторонних-property-bindings-35b--2026-10-06), [проверки и ограничения](../docs/alloy/STATUS.md). Примеры выше используют конструкторы; доступные фабрики можно применять в тех же цепочках, как в форме AlloyTest.

## Привязки коллекций

`BindItems` заполняет первоначально пустой ElementList из ObservableCollection<TItem>,
ReadOnlyObservableCollection<TItem> или любого другого IReadOnlyList<TItem>, где TItem — reference type. Строку
опознаёт либо сам объект (сравнение по ссылке), либо стабильный ключ из `keySelector`. Возвращается конкретный тип
контейнера:

```csharp
using TrueMoon.Argentis;
using TrueMoon.Argentis.Editors;
using TrueMoon.Argentis.Layout;

var rows = new VStack().BindItems(model.Rows, row =>
    new HStack().WithChildren(
        new TextBox().BindTwoWay(TextBox.ValueProperty, row, x => x.Name),
        new Button("Удалить").OnClick(() => model.Rows.Remove(row))));
```

Ключ нужен там, где экземпляр строки живёт недолго, а состояние — список компонентов или скрытых вхождений элемента
сцены — должно пережить перезагрузку источника:

```csharp
var rows = new VStack().BindItems(
    model.Rows,                                  // List<TItem> без уведомлений
    row => row.Id,                               // стабильный ключ строки
    row => new PropertyEditorRow(row),
    (rowView, item) => rowView.RefreshFrom(item)); // смена экземпляра под прежним ключом

model.Rows.Clear();
model.Rows.AddRange(next);
rows.RefreshItems();                             // явная сверка состава
```

Ключевая привязка не требует `INotifyCollectionChanged`: источник перечитывается в `Update`, а состав после изменений
модели публикует `RefreshItems`.

Сравнение по ссылке: одному уникальному ненулевому объекту соответствует одна строка; разные объекты, равные по Equals
или имеющие одинаковый Id, создают разные строки. Сравнение по ключу: строку находит значение `keySelector`, повтор
ключа в снимке отклоняется до изменения дерева, поэтому ключ обязан быть уникальным в пределах списка. `Clear` с
последующим добавлением тех же ключей сохраняет строки, фокус, ввод и подписки: строка переживает замену экземпляра, а
`rebind` получает новый. Новый объект с прежним Id при сравнении по ссылке создаёт новую строку. Свойства item изменяют
обычные Bind/BindTwoWay, фабрика повторно для них не вызывается.

Source фиксирован до Dispose; замена model property с коллекцией не отслеживается автоматически. Источник с
`INotifyCollectionChanged` сам запрашивает сверку актуального состава при Update на Add/Remove/Replace/Move/Reset и
range notifications, промежуточные состояния могут объединяться; `IReadOnlyList` без уведомлений перечитывается явным
`rows.RefreshItems()` — например после исправления причины factory failure. После регистрации Items управляется только
binding: ручные Add/Remove/Clear/Move/index replacement запрещены даже при detach. Для статических соседей используйте
внешний контейнер. Detached контейнер прочитает актуальный состав при следующем attach. Unbind пока не предусмотрен. На
один контейнер допускается несколько привязок с разными коллекциями строк: reconcile каждой видит только свои строки,
поэтому соседние привязки и добавленные вручную дети не вытесняются.

Обработчики и привязки, захватившие экземпляр источника (`Bind(prop, row, x => x.Name)`, лямбда с `row`), продолжают
наблюдать именно его и после `rebind`. Внутри `rebind` обновляйте зависимости строки от экземпляра сами — значения
свойств, обработчики и `DataContext` строки.

До attach source не читается и factory не вызывается. Initial sync также выполняется в следующем Update до layout, а не внутри AttachmentChanged; пока контейнер detached, source subscription отсутствует и прежние строки остаются в контейнере. Reattach восстанавливает subscription каждой привязки и сверяет актуальную коллекцию. Captured dispatcher/active guard отбрасывают stale queued/in-flight events. Фоновые уведомления только ставят sync в очередь; snapshot/factory/tree mutations выполняются на UI owner thread. ObservableCollection не становится потокобезопасной: сериализацию изменений и безопасного перечисления обеспечивает её владелец. Обычно worker результат следует применять к модели через dispatcher.

Модель/коллекция остаются caller-owned. Factory возвращает новый live unowned subtree; accepted drafts до commit принадлежат binding, после — контейнеру. При удалении строки binding получает её ownership и вызывает Dispose. Это ответственность binding как caller существующего Remove, не изменение общих правил Remove/SetContent ниже. Detach контейнера сохраняет строки; Dispose освобождает текущих детей обычным путём. Ресурсы, выделенные factory до throw и не возвращённые binding, очищает factory; чужие owned nodes binding не освобождает.

Сначала snapshot проверяется и создаются все новые строки, затем один batch commit фиксирует порядок, parent/attachment и mapping до notifications. Factory/validation failure сохраняет прежнее дерево и очищает drafts best-effort; source не откатывается. Source mutation из factory отклоняет подготовку; source changes из observers ставят отдельную синхронизацию в очередь. Notification/attachment/cleanup failure после commit не откатывает дерево: остальные observers и освобождение удалённых строк продолжаются, ошибки передаются из Update (одиночная исходная либо AggregateException). Автоматически повторять mutation нельзя. Direct UiSession caller может исправить source/factory и вызвать RefreshItems; HostedUiWindow закрывается и сообщает ошибку через Completion/StopAsync по существующей callback boundary.

[Согласованный контракт 3.5c](../docs/alloy/PLAN.md#контракт-коллекционных-привязок-35c--согласован-2026-10-07-после-93a5cae), [реализация и проверки](../docs/alloy/STATUS.md), [стоимость ключей и reconcile](../docs/alloy/PERFORMANCE_BASELINE.md#uia41-collection-reconcile-2026-11-27), [динамический список AlloyTest](../ManualTests/AlloyTest/README.md).

## Владение динамическим деревом

Для условной области loading/error/ready служит `ConditionalContent<TState>` из `TrueMoon.Argentis.Layout`: `State` (или `StateProperty` в привязке) принимает typed snapshot, фабрика готовит новую ветвь до замены, а снятая ветвь освобождается самим слотом — вызывающий код не делает `SetContent(null)` и не следит за старой ветвью. Равный `State` оставляет установленную ветвь (фокус, черновик и выделение сохраняются), `null` снимает её, factory failure сохраняет прежнее содержимое; пересборка стоит в очереди диспетчера текущего attach. [Пример AlloyTest](../ManualTests/AlloyTest/README.md) связывает `ConditionalContent<LoadStatus>` с моделью и проверяет сохранение focus/selection/scroll соседнего списка. [Контракт и стоимость](../docs/alloy/PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27). Общий `BindContent` API не введён.

После успешного создания UiSession владеет корнем, оставшимися в нём детьми и render surface. Не отсоединяйте и не передавайте корень живой сессии вручную. Контейнер владеет добавленным ребёнком. `Remove`, `Clear`, замена элемента коллекции и `SetContent` **не вызывают Dispose** старого поддерева: вызывающий код получает владение и обязан переиспользовать или освободить его.

```csharp
var oldContent = content.Child;
content.SetContent(newContent);
oldContent?.Dispose(); // Или добавить oldContent в другой контейнер.

source.Items.Remove(subtree);
destination.Items.Add(subtree); // Между Remove и Add владеет вызывающий код.
```

Перед прямым Detach/Dispose ребёнка обязательно удалите его из контейнера. Контейнер/UiSession автоматически освобождают оставшихся детей. `Move` внутри одной коллекции сохраняет focus/capture и subscriptions. Remove/перенос отменяют transient input и ссылки прежней сессии; свойства, selection/scroll и экземпляры сохраняются. Замена соседней ветви сохраняет состояние неизменённых элементов. Перенос между UI-потоками выполняйте последовательно: Remove на прежнем потоке, затем Add на новом, пока поддерево detached.

`element.Own(resource)` сохраняет ресурс до Dispose, в том числе после Remove/переноса. `element.OwnAttachment(subscription)` принимает ресурс только у live attached element и освобождает при текущем detach. При повторном attach подключите новую подписку через AttachmentChanged. Bind/BindTwoWay делают это автоматически; collection bindings пока не реализованы.

Проверки ownership/cycle/disposed/index/thread отклоняют изменение до commit. Ошибки внешних notifications/cleanup передаются **после commit** и продолжения остальных уведомлений/освобождения. Не повторяйте Add/SetContent автоматически после callback exception: проверьте фактический Parent/Child. Одиночная ошибка сохраняет тип, несколько объединяются в AggregateException. Dispose элемента/сессии продолжает освобождение ресурсов и registry после ошибок; повторный вызов cleanup не повторяет.

Структурные изменения и закрытие сессии внутри tree notifications запрещены. Используйте `ui.Post(...)` для следующего Update. `element.Dispatch(...)` пропускает ранее queued action после конца attachment, даже при повторном добавлении в ту же сессию. На detached element Dispatch выполняется сразу; из detach notification откладывайте работу через `ui.Post`, не через Dispatch. При неуспешном создании UiSession все узлы и attachment subscriptions отсоединяются, владение корнем остаётся вызывающему коду.

[Правила и проверки](../docs/alloy/STATUS.md).

## Отказ графики и явное пересоздание 2.4/K8

`UiRenderingException(backend, operation, kind, cause)` сообщает подтверждённый terminal failure: `DeviceLost`, `ContextLost` или `BackendFailure`; cause сохраняется по identity. Обычная ошибка пользовательского DrawCore остаётся retryable: direct UiSession сохраняет invalidation и допускает следующий Update. Standalone при необработанном исключении закрывает окно и передаёт ошибку хосту.

UiSession.Update/Resize и GPU export helpers перехватывают typed rendering failure. Host, обнаруживший отказ собственного presentation/engine, вызывает `ui.ReportRenderingFailure(error)` на owner thread. Первый report сохраняет RenderingFailure/IsFaulted, отменяет focus/capture/hover и queued posts; RenderingFailed вызывается один раз для каждого observer. Ошибки cancellation/observers агрегируются с original failure, остальные observers вызываются. Повторный report возвращает false. Dispose внутри notification/Update запрещён; закрывать сессию следует после выхода из отказавшей операции.

После fault Update/Resize/input/Post/theme/export/presentation запрещены. VerifyAccess допускает owner-thread cleanup; IUiRenderSurface.VerifyAvailable проверяет thread/lifetime/borrowed access, GPU health проверяется отдельно. Dispose сохраняет cleanup errors, пытается освободить остальные доступные ресурсы и уведомляет registry даже при ошибках освобождения. UiCleanup.Complete сохраняет operation error первым и выполняет все переданные безопасные actions; AggregateException может быть вложенным.

Для обычного HUD сначала завершить host GPU работу и вернуть lease с actual layout, затем Dispose UI, затем закрыть host resources. Fault не передаёт владение borrowed image. При **подтверждённом DeviceLost**, после выхода из Render/notification на owner thread:

```csharp
UiCleanup.Complete(deviceLost,
    () => ui.ReportRenderingFailure(deviceLost),
    () => lease.AbandonAfterDeviceLoss(deviceLost),
    ui.Dispose);
// Complete после cleanup бросает original error либо AggregateException.
```

AbandonAfterDeviceLoss отвергает ContextLost/BackendFailure, чужой поток и неактивный lease. Он не ждёт GPU и не возвращает image state, освобождает UI export handle и abandons Skia context. При ContextLost живого Vulkan device обычный Return по-прежнему требует успешного host completion; state update abandoned context пропускается.

Device/instance/queue/loader/feature memory должны жить до освобождения всех UI contexts **даже после abandon**. Это требование [Skia GrDirectContext](https://api.skia.org/classGrDirectContext.html). Abandon(false) предотвращает backend вызовы при разрушении Skia resources. Если GL context невозможно сделать current или Vulkan completion не подтверждён, wrappers освобождаются через abandon; это не доказывает освобождение driver allocations. Host отвечает за окончательное retirement устройства. HostedUiWindow сохраняет Vulkan presenter/device, пока session удерживает lease или предыдущий этап cleanup не завершился. Неизвестный completion failure не объявляется DeviceLost автоматически.

Standalone ловит ошибки внутри native callbacks, освобождает дерево/renderer → presenter/device → input/window, вызывает close callback один раз и передаёт все причины через readiness (creation failure), Completion и StopAsync. OpenGL cleanup выполняется на owner thread с current context до уничтожения окна. Vulkan presenter сохраняет presentation error при Return failure и discards lease при подтверждённом DeviceLost. Registry shutdown request запрещает новые Create; preflight не позволяет уничтожать sessions с borrowed frame или с чужого потока. После допустимого preflight ошибка одной сессии не мешает cleanup остальных. Неосвобождённые sessions остаются в registry: после выхода из Update/tree mutation, возврата frame или перехода на owner thread повторите StopAsync/Dispose. Уже disposed sessions повторно не освобождаются; ошибки каждой попытки передаются caller. Reentrant cleanup возвращается к внешней попытке. Shutdown из callback создания session отклоняется до принятия запроса, сохраняя caller ownership root при failed Create. StopAsync выполняет синхронный cleanup; cancellation не прерывает его посередине.

Модель остаётся у caller. После освобождения старых controls/подписок создаётся новое дерево из прежней модели:

```csharp
// model сохраняется host; target описывает живое/пересозданное host устройство.
var replacement = IUiSessionFactory.ForBackend(backend).Create(new View1(model), target, viewport);
replacement.Update();
```

После настоящего device/context loss новый target предоставляет host. Controlled BackendFailure probe использует прежний здоровый device. Controls, focus/capture/selection/scroll принадлежат новой сессии. Pending bindings старого faulted UI отменяются: новое дерево читает актуальную модель, даже если старый editor не успел получить её последнее значение.

[RenderingFailureProbe](../ManualTests/AlloyVulkanTest/RenderingFailureProbe.cs), режим `--settings-failure --validation`, проверяет controlled terminal draw, external report и creation rollback на реальных GPU/окнах, preservation модели/causes, registry0 и explicit new sessions/windows. Реальный device/context loss не индуцируется; accepted DeviceLost abandonment и teardown настоящего lost device остаются отдельными проверками alpha. Native ABI/packages/assets не менялись.

## OpenGL HUD и окно

```csharp
using TrueMoon;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;

builder.Setup(app => app.UseAlloy(options => options.UseSkiaOpenGL().UseExternalHost()));

// Контекст игры жив и current на потоке рендеринга.
var target = new OpenGLUiTarget(engine.ResolveGlProcedure, engine.EnsureGlContextCurrent);
using var ui = factory.Create(hudRoot, target, viewport);
ui.Update();
// После сцены: borrowed RGBA8 FBO того же pixel size. Укажите фактические stencil/sample параметры.
ui.PresentOpenGL(engine.SceneFramebuffer, stencilBits: 0, sampleCount: 0, clear: false);
// Игра сама выполняет swap buffers и заново привязывает своё GL-состояние.
```

`factory` получают через `IUiSessionFactory` после Build, как в Vulkan-примере. Resolver имеет сигнатуру `nint ResolveGlProcedure(string name)`, callback — `void EnsureGlContextCurrent()`: делает этот живой контекст current или выбрасывает исключение до native GL calls. Без App используйте `IUiSessionFactory.ForBackend(new SkiaOpenGLRenderBackend()).Create(hudRoot, target, viewport)`.

UI owns Skia context и offscreen RGBA/Premul GPU surface; хост owns native GL context, окно, destination FBO/attachments и цикл кадров. `PresentOpenGL` композитит retained frame на GPU без CPU copy, origin destination — BottomLeft. `clear: false` сохраняет сцену под прозрачными областями. Default FBO 0, stencil8/sample0 подходят настроенному standalone Silk окну; пользовательский FBO должен быть complete RGBA8 с указанными actual stencil/sample counts и размером session viewport. Host descriptor не получает владение native resources.

Все GL/UI операции сериализуются на creator thread с тем же current context. Skia меняет GL state; renderer делает ResetContext перед своей работой, игра заново binds свой framebuffer/program/VAO/blend/scissor/viewport и прочее перед следующей собственной работой. Автоматического сохранения всего GL-state и texture-id lease/межконтекстного handoff нет. Закройте UI **до** уничтожения контекста. Zero viewport suspended; resize требует Update перед presentation. Device/context loss recovery остаётся отдельной задачей.

`ReadbackOpenGLImage()` — diagnostic/export copy в caller-owned immutable CPU SKImage. Dispose изображения обязан вызвать хост; оно не зависит от redraw/resize/session disposal. Это readback и не часть GPU presentation. Export/presentation запрещены до успешного Update или при pending changes.

Оконное подключение: `UsePresentation<MyView>(options => options.UseSkiaOpenGL().UseSilkWindow())`. Общие дерево/layout/input/invalidation сохраняются. Hosting явно swaps buffers, освобождает session в Closing до уничтожения GL-контекста Silk. Исключения из render/input/posted window commands перехватываются внутри callbacks, после безопасного закрытия передаются через `HostedUiWindow.Completion` и `StopAsync`; ошибки не уходят через native GLFW boundary.

SilkWindowHost сохраняет native window/context после возврата Run до Dispose на owner thread. Это позволяет сначала освободить renderer и input context с GLFW callbacks, затем окно. Внешний вызов NativeWindow.Reset/Dispose до host.Dispose нарушает этот порядок. [Оконный lifetime probe](../ManualTests/AlloyTest/WindowLifetimeProbe.cs) проверяет обычное/раннее закрытие и перехваченную render error на OpenGL/Vulkan.

Проверено desktop OpenGL 3.3 на Windows x64/NVIDIA с bundled Skia 4.153.1. GLES/ANGLE/другие драйверы этим результатом не подтверждены. [Автоматические GPU/оконные/error probes](../ManualTests/AlloyVulkanTest/README.md).

## Raster UI без окна и Vulkan

```csharp
using System.IO;
using TrueMoon;
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Hosting;
using TrueMoon.Alloy.Rendering.Skia;

builder.Setup(app => app.UseAlloy(options => options
    .UseSkiaRaster()
    .UseExternalHost()));

// На потоке-владельце UI после Build/Start:
var factory = (IUiSessionFactory)app.Services.GetService(typeof(IUiSessionFactory))!;
using var ui = factory.Create(hudRoot, new RasterUiTarget(), new UiViewport(640, 360, 1.5f));
ui.Update();
using var image = ui.SnapshotRasterImage();  // Caller-owned immutable CPU SKImage.
using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
using var output = File.Create("hud.png");
data.SaveTo(output);
```

Без App используйте `IUiSessionFactory.ForBackend(new SkiaRasterRenderBackend()).Create(hudRoot, new RasterUiTarget(), viewport)`. В обоих случаях используются те же Argentis-контролы, layout/input/focus и invalidation. Сессия владеет деревом и CPU surface; `RasterUiTarget` не содержит ресурсов хоста. Snapshot вызывают после `Update`, иначе pending changes не будут применены и метод выбросит исключение.

`SKImage` — immutable snapshot, которым владеет вызывающий код: его надо Dispose. Он остаётся читаемым после следующего render, resize или закрытия UI-сессии и не блокирует эти операции. Это CPU image, не Vulkan lease; `Return` ему не нужен. Snapshot может удерживать память предыдущего кадра, пока хост его использует. Zero-sized viewport приостанавливает рисование/export; восстановление размера требует нового `Update`. Размеры поверхности — physical pixels, ввод/layout — logical units через `UiViewport.Scale`.

Сессия и поверхность остаются привязанными к потоку создания; `Post` принимает изменения с других потоков. Raster использует native Skia, но не создаёт GPU device/окно и не вызывает Vulkan interop ABI. Bundled DLL по-прежнему Windows x64; Linux/macOS этим шагом не добавлены. `UsePresentation` поддерживает Vulkan и OpenGL/Silk; raster подключается через внешний host/direct session.

Пример: `--raster --raster-output <path.png>` в AlloyVulkanTest. `--backend-compare --validation` создаёт одно и то же представление на raster/OpenGL/Vulkan и сравнивает layout/input/выбранные RGBA pixels при scale 1/1.5/2. Это не полное pixel-exact сравнение glyph rasterization. [Проверки и команды](../ManualTests/AlloyVulkanTest/README.md).

## Устройство чужого движка

Silk-хост создавать не требуется. Передайте уже существующие dispatchable Vulkan handles как `nint`:

```csharp
using TrueMoon.Alloy.Runtime;
using TrueMoon.Alloy.Rendering.Skia;

var host = new VulkanHostContext(
    instance: engine.InstanceHandle,
    physicalDevice: engine.PhysicalDeviceHandle,
    device: engine.DeviceHandle,
    queue: engine.GraphicsQueueHandle,
    queueFamily: engine.GraphicsQueueFamily,
    apiVersion: engine.RequestedVulkanApiVersion,
    getProcedureAddress: engine.ResolveVulkanProcedure,
    waitIdle: engine.WaitDeviceIdleOrThrow,
    instanceExtensions: engine.EnabledInstanceExtensions,
    deviceExtensions: engine.EnabledDeviceExtensions,
    enabledFeatures2: engine.EnabledFeatures2Pointer);

using var ui = factory.Create(hudRoot, new VulkanUiTarget(host), viewport);
// Или IUiSessionFactory.ForBackend(new SkiaVulkanRenderBackend()).Create(hudRoot, new VulkanUiTarget(host), viewport).
```

`engine` обозначает адаптер конкретного движка. Сигнатура resolver — `nint ResolveVulkanProcedure(string name, nint instance, nint device)`: для ненулевого device используется его device loader, иначе instance/global loader. Версия — значение из `VkApplicationInfo.apiVersion`, минимум Vulkan 1.1. Передаются **включённые** extension names и feature values из создания устройства; supported properties не заменяют enabled capabilities. Списки extensions копируются и доступны только для чтения.

`enabledFeatures` — адрес `VkPhysicalDeviceFeatures`, `enabledFeatures2` — адрес `VkPhysicalDeviceFeatures2` с цепочкой pNext. Второй имеет приоритет; нулевые указатели означают, что Skia не получает optional features. Память features/chain, Vulkan handles, loader и объекты callbacks должны жить до закрытия всех UI-сессий. Не передавайте адрес структуры на стеке из метода, который возвращает живую сессию. Контракт соответствует [зафиксированному native Skia backend context](https://github.com/google/skia/blob/45afab4f1f0921f3feb97f58cf89b136fffa85e6/include/gpu/vk/VulkanBackendContext.h).

`waitIdle` проверяет, что device ещё жив, и завершает GPU-работу устройства через проверяемый `vkDeviceWaitIdle`; при ошибке выбрасывает исключение. UI вызывает его при handoff/return/disposal. Это последовательный режим одной unprotected graphics queue: игра сериализует свой submit и UI на потоке сессии. Другие queues, protected content и frames-in-flight требуют отдельного контракта и пока не поддерживаются.

`VulkanHostContext` не имеет `Dispose` и не уничтожает ресурсы движка. Закройте UI/lease и compositor перед освобождением feature memory, loader и device/instance. `VulkanUiTarget.Host` доступен для обоих путей и сохраняет identity переданного descriptor; свойства `VulkanUiTarget.Device` больше нет. При Silk convenience подключении ссылку на device хранит вызывающий хост. App-регистрация остаётся той же `UseAlloy(...UseExternalHost())`.

## Самостоятельное окно

```csharp
using TrueMoon;
using TrueMoon.Alloy.Hosting;

builder.Setup(app => app.UsePresentation(_ => new MyView(), options => options
    .UseSkiaVulkan()
    .UseSilkWindow(window =>
    {
        window.Width = 960;
        window.Height = 540;
        window.Title = "My UI";
    })));
```

`MyView` наследует `TrueMoon.Argentis.Element` (например, `Panel`). App запускает `HostedUiWindow` через app-scoped `HostedUiDispatcher`: все hosted Windows окна создают дерево и графику на одном process owner thread. Для OpenGL замените UseSkiaVulkan на UseSkiaOpenGL. Закрытие основного окна отменяет App lifetime. Остановка ждёт cleanup окон приложения; UI/GPU ресурсы освобождаются до уничтожения устройства или GL-контекста.

### Owner loop и lifecycle — 2026-10-10

`HostedUiDispatcher` задаёт область приложения; его `StopAsync` закрывает все ещё активные окна этой области, отклоняет новые starts и ждёт их Completion. Ошибки уже завершённых окон проверяются через их собственные Completion/StopAsync; ошибки окон, захваченных shutdown, сообщаются после ожидания всех. Отдельные scopes используют один Windows owner thread: закрытие или ошибка окна/приложения не останавливает соседнее приложение. Owner thread создаётся при первом принятом старте, остаётся background-потоком до выхода процесса и без окон ждёт событие. App stop освобождает окна/devices/UI, но не выполняет глобальную GLFW termination. Это Windows путь; portable main-thread GLFW scheduling для Linux/macOS не заявлен. Прямые Silk hosts нельзя одновременно запускать на другом потоке в том же процессе.

Для ручных standalone consumers прежний четырёхпараметровый constructor сохранён и использует process default scope. Дополнительная перегрузка принимает явный scope:

```csharp
await using var dispatcher = new HostedUiDispatcher();
var window = new HostedUiWindow(options, sessions, () => new MyView(), closed: null, dispatcher: dispatcher);
await window.StartAsync(token);
// Операции отправляются из любого потока через PostWindow/Resize/Minimize/... .
await dispatcher.StopAsync(token);
```

Start идемпотентен. Cancellation token отменяет только ожидание startup/shutdown; принятый start продолжает работу, начатый shutdown продолжает cleanup. Для закрытия используйте Close/StopAsync. Close до первого Start завершает Completion без allocation и отменяет readiness. Commands допускаются до startup, исполняются FIFO на owner thread ограниченными batches; после Close/cleanup отклоняются. Ошибка startup, command, input или frame завершает только своё окно и сохраняется перед cleanup errors. Completion сигнализируется после cleanup и close callback. В owner callbacks вызывайте Close: ожидание StopAsync/dispatcher shutdown внутри owner thread отвергается во избежание deadlock.

OpenGL context выбирается перед input/render/commands/cleanup, включая sibling callbacks из общего native event poll. SilkWindowHost.Pump обрабатывает одну итерацию с DPI scope; существующий DPI hook сохраняет guarded WM_PAINT refresh при native modal move/resize. Дерево и устройство каждого окна остаются отдельными; GPU handoff и Vulkan retirement сохраняют последовательный контракт. Внешний HUD/UiSession.Post этим scheduling изменением не затронут.

Общий loop функционально проверен; **K7 остаётся открытым**: full mixed soak сохраняет USER, но показывает GDI/native рост в Vulkan WSI-пути. Сведения и точный scope — [STATUS](../docs/alloy/STATUS.md), воспроизводимые controls — [manual README](../ManualTests/AlloyVulkanTest/README.md).

Vulkan presenter переносит UI-текстуру в swapchain через GPU blit и обрабатывает resize/out-of-date/suboptimal. OpenGL композитит GPU frame в default framebuffer и swaps buffers. Это самостоятельное окно UI; композиция игровой сцены остаётся задачей игрового хоста. `UseRenderer(factory)` предназначен для пользовательского backend в режиме внешнего хоста.

## Пересборка native и проверки

Native DLL доставляется транзитивной ссылкой на Rendering.Skia. Публичный `SkiaNativeLibrary.Initialize(path?)` следует вызвать до первого native обращения при выборе своего файла; renderer сам инициализирует bundled DLL. Одна DLL используется обоими bindings до завершения процесса. [Хранение и пересборка native](../TrueMoon.Alloy.Rendering.Skia/README.md).

В `ManualTests/AlloyVulkanTest` доступны `--raw-host`, `--raw-hud-window`, `--runtime`, `--window`, `--interop-compose`, автоматический `--hud-window` и интерактивный `--hud-demo`. В последнем UseAlloy управляет retained HUD, а игровой хост рисует сцену, композитит UI и вызывает `VulkanWindowPresenter.PresentImage` для своей scene texture. UI lease возвращается до presentation; scene texture также остаётся собственностью хоста. [Команды и проверки raw handles/оконного HUD](../ManualTests/AlloyVulkanTest/README.md).

Автоматические оконные сценарии закрываются после проверок. Validation требует доступного `VK_LAYER_KHRONOS_validation`; в локальном окружении путь задаётся через `VK_LAYER_PATH`. Статус фактических запусков: [STATUS.md](../docs/alloy/STATUS.md).
