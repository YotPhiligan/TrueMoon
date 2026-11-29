# ARCH1f.4: required mesh surface и Playing fence

Первый текстурный профиль описан в разделе [ARCH1f.5](#base-color-texture).

Нормативный профиль — [opaque-unlit/1](RENDERING_CONTRACTS.md), владельцы ресурсов —
[f.2](RENDER_RESOURCES.md), detached snapshots и submissions — [f.3](RENDER_SNAPSHOTS.md).
Подробная задача и очередь остаются в [PLAN](PLAN.md#arch1f-rendering).

## Подключение

В child/Player composition root вызвать `UseAetherSurfaceRendering(...)` после
`UseAether(...)` и до разрешения `AetherRuntimeHost`. Example `AetherRuntimeHost`
включает этот lazy модуль. App startup не создаёт World, Vulkan instance/device,
geometry или native shaders. Сервисы создаются DI/IFactory, ресурсы поверхности —
через типизированный factory argument; контейнер не используется на кадр/объект.

`UseConfiguredAetherSurfaceRendering` использует существующую точную schema
`AetherConfigurationSchemas.RenderResources`: источники и приоритеты собираются
общим configuration profile в composition root. Новых env/args/JSON правил нет.
Callbacks сохраняются и копируют проверенные limits до lazy resolution.

Выбранная game session явно реализует
`TrueMoon.Aether.Rendering.Snapshots.IRenderSnapshotGameSession` и возвращает
`RenderSceneSource`: borrowed World, immutable manifest, SceneId/source revision,
explicit camera и её revision. Game владеет World; surface view не освобождает его.
Это runtime API с World, **не** будущий neutral Mod SDK/Abstractions контракт.
Typed builtin/in-memory content фиксируется внутри выбранной game assembly;
родитель не загружает её CLR types и не передаёт mesh bytes через control/scene wire.

Каждый surface generation получает один resource host/device/binding/view.
World access, fixed ticks, commands, content reload и extraction сериализованы
async semaphore; обычный monitor не удерживается через await. Нельзя менять
World/SceneId/source revision внутри текущего view: сначала detach. Новый content
digest использует существующий atomic `RenderWorldBinding.ReloadAsync`, обновляющий
exact keys. Кадр не получает incomplete binding или fallback geometry.

## Рендеринг и ownership

Resource backend заимствует **тот же** VkDevice/graphics queue, который экспортирует
reusable surface. Собственные command pool/upload buffers освобождаются до borrowed
device. Native queue/resource/surface операции используют общий synchronization
gate. Отдельный standalone upload backend из f.2 остаётся доступным.

`mesh.vert` читает position float3 stride12; UInt32 index buffer начинается после
vertex bytes. Draw использует exact slot FirstIndex/IndexCount, baseVertex0 и
`world * viewProjection`. `mesh.frag` получает material-sRGB→linear × instance-tint,
затем кодирует sRGB один раз в RGBA8 UNORM. RH/+Y/-Z, Vulkan depth[0,1], один Y flip,
depth Less/write, cull none, sample1, без blending. Pipeline создаётся один раз на
использованный surface slot; tint/material не создают новые pipelines.

Paused frame повторно использует одно current envelope. Перед допуском нового
submission собираются подтверждённые завершённые uses, поэтому paused presentation
не исчерпывает лимит3. Bounded mailbox/bytes/counts f.3 и geometry/staging budgets f.2
сохраняются. Snapshot reservation передаётся owner до native work; ошибка/отмена
не разрешает ранний release. Cleanup подтверждает pending native fence, затем
освобождает submission/snapshot → binding → upload/backend → surface/device.

Stop/runtime failure сначала отменяет и drains producer, затем mesh view. Если
retirement не завершён, runtime **удерживает World/protocol и collectible game
loader** для retry. App остаётся fallback owner. Native diagnostics содержат
bounded последние16 `MeshResources` observations; validation/errors/messages берутся
у shared surface device. Borrowed backend сообщает0 created devices и не имеет
собственного validation messenger.

## Готовность

Hello сообщает `RenderViewVersion=1` только у mesh capability. Существующие control3,
frame2, primitive payload и headless behavior сохраняются; добавлена явная операция
`PresentRenderView` с fixed132byte little-endian mesh-view/1 stamp. Metadata содержит
View/World/Scene, source/tick/publication, binding/camera/surface и manifest hash.
CPU codec отвергает mesh metadata; GPU frame не смешивает mesh/preview/primitive/CPU
payloads. Matching host/game artifacts необходимо пересобрать.

CPU activation и upload/actual GPU completion не открывают Playing. Required view
готов только после **фактической презентации** соответствующего кадра. Стандартный
`FrameSession.Start/Resize` ждёт first actual ticket и подтверждает stamp. Для
последующих reload/camera frames UI вызывает `await Frames.PresentedAsync(ticket)`
после draw/present. EditorSession ведёт максимум один такой RPC и drains его при Stop.
Custom host использует `Supervisor.AcknowledgeRenderViewAsync(stamp)` после реального
показа своего кадра. Старые/чужие/будущие stamps не открывают fence. Если source успел
смениться, пока GPU-кадр летел к UI, acknowledgement возвращает false и следующий
current ticket может повторить попытку. `RenderViewPresentationAccepted` отделён
от общей RenderViewReady: устаревшая попытка не становится принятой из-за другого
уже показанного current кадра.

Detach/resize/suspend и изменённые content/camera закрывают readiness и приостанавливают
Playing. После новой actual presentation возобновляется прежний Playing; явный Pause
снимает automatic resume. Parent supervisor допускает только capability-specific
Playing→Paused с RenderViewReady=false; headless validation mode/tick остаётся строгой.

## Приёмка и границы

Воспроизводимый runner: [Verify.ps1](../../ManualTests/RenderSurface/Verify.ps1).
Он использует общий SDK/TFM/LangVersion/Features snapshot и CPM isolation через
`BuildProfile.ps1`, source Debug, FDD published Release, затем15 freshly built packages,
offline feed/private empty cache и три независимых package-only projects. Native
consumer запускается из unrelated working directory, проверяет exact installed/output
Aether DLL, core/synchronization validation и реальные RGBA pixels. Readback кадра
рисуется Skia на owner thread; acknowledgement следует только за DrawCore и
`HostedUiWindow.FramePresented`, а не за readback/GL fence.

| Требование | Проверяемое свидетельство |
| --- | --- |
| Production не равен presentation; invalid/stale/generation stamps | `RenderViewReadinessTests`, `RenderSnapshotStampTests` |
| Legacy headless независим; mesh Playing закрыт до fence | `RequiredMeshProtocolTests.Playing_RequiresActualCurrentPresentation_AndResizePausesUntilNewFence`, `HeadlessLegacyPlayIsIndependent_MeshProfileRejectsCpuSurfaceAndForeignPayloadKinds` |
| First ticket/поздняя camera/resize/отсутствующий stamp | `RequiredMeshPresentationTests` |
| Content change между capture/GPU completion/presentation | `RequiredMeshProtocolTests.ContentChangeDuringGpuFlight_OldActualPresentationCannotResumePlaying_AndCurrentFrameCanRetry` |
| Snapshot identity/exclusive payload, paused use сверх3frames | `GpuSnapshotFrameTests` |
| Lazy both-DI, shared geometry, borrowed World и reload | `RuntimeMeshRenderHostTests.AppRegistration_IsLazy_ReloadSharesGeometry_AndDetachReleasesBeforeBorrowedWorld` |
| Failed creation/cleanup retry/cancel late upload/World retention | Остальные `RuntimeMeshRenderHostTests`, включая `RuntimeCleanupFailure_KeepsBorrowedWorldAndProtocolUntilMeshRetirementRetry` |
| Shared mesh/material, red linear.5→sRGB188, сосед white255, reset, shared gray128, delete, geometry revision | Native proof captures `initial/tint/reset/material-reload/delete/mesh-reload` с pixel counts и PNG |
| Resize/suspend/resume/Stop/new game generation | Native `resize/resume`,0 live slots/handles/uploads и balanced buffers/memories/devices |
| Required-view failure после actual upload | `FailedMeshGame`, отдельный третий child,0validation errors/warnings, retained primary error и released owners |
| Replace без logical content checkpoint | `replace-rejected`: Unsupported capture до StopOld, прежние identity/view/image живы |

Полная logical material/content checkpoint/Replace migration остаётся **ARCH1f.6**;
этот этап проверяет корректный отказ и retirement, не обещает восстановление таких
ревизий. Textures/lighting/import/audio, device loss, physical multi-adapter matrix,
performance/long-run release acceptance и neutral Abstractions/Mod SDK сюда не входят.
Датированные результаты и manifest фиксируются в STATUS/HISTORY после запуска.

<a id="base-color-texture"></a>
## ARCH1f.5. Build → Runtime → Vulkan с базовой текстурой

Профиль `-BaseColorTexture` создаёт две сборки обычным `GameBuildCompiler.BuildAsync`.
Обе содержат один меш, один материал, одну текстуру 2×2 и sampler
`NearestClamp`. У текстуры один логический ID и две ревизии. Сборки
запускаются в порядке A → B → A. Probe проверяет точный Build ID дочернего
процесса, digest переданного в кадр манифеста и ревизию фактического Vulkan upload.
Шесть точек readback проверяют четыре texels и выбор крайних texels при UV
вне [0,1]. Оба кадра A сравниваются побайтно по SHA256. Probe также проверяет
показ каждого кадра, Vulkan core/sync validation и освобождение image, sampler,
буферов, памяти, surface и процесса в каждом поколении.

```powershell
pwsh -File ManualTests/RenderSurface/Verify.ps1 -BaseColorTexture -ValidationDirectory <layer-dir> -EvidenceDirectory <fresh-dir>
```

Runner покрывает source Debug, published Release и изолированный Release из
свежих пакетов. Контракт доступен в [RENDERING_CONTRACTS](RENDERING_CONTRACTS.md#base-color-texture).
Доставка этого сценария начинается с типизированных RGBA8-данных и UV0.

<a id="base-color-samplers"></a>
## ARCH1f.5. LinearClamp и NearestRepeat на одном меше

`EngineSessionProbe --sampler-surface-proof` выполняет Build A → B → A,
оставляя один индексированный меш и одну sRGB RGBA8 текстуру 2×2. В A все
слоты используют `NearestClamp`. В B три слота одновременно используют
`NearestClamp`, `LinearClamp` и `NearestRepeat`. Девять точек кадра
проверяют смесь двух texels в linear RGB и обращение за границу по U и V.

Aether Runtime рисует этот меш через Vulkan. Проба также рисует ту же
геометрию и текстуру своим OpenGL-шейдером в отдельном FBO и сравнивает точки
readback. Штатная интеграция OpenGL принимает готовый кадр Aether. OpenGL
рисование меша в этом профиле принадлежит проверочной программе.
Проверяются Vulkan validation, завершение показа и освобождение ресурсов
во всех трёх поколениях.

```powershell
$env:TRUEMOON_GPU_VALIDATION = '1'
$env:VK_LAYER_PATH = '<каталог Vulkan validation layer>'
dotnet $probe --sampler-surface-proof $runtime $textureProject $output
```

`$probe` и `$runtime` — DLL из одной сборки. `$textureProject` — проект
`TextureGame.csproj` для `TexturedMeshGame` с ссылками через свойства
`AetherAbstractionsPath`, `AetherRuntimePath` и `TrueMoonContractsPath`, как
в `Verify.ps1` профиля базовой текстуры. `$output` — новый каталог отчёта.
В него записываются PNG Vulkan и OpenGL и `verification.json`.
[Результаты первого прогона](HISTORY.md#arch1f5-base-color-samplers-2026-11-28).

<a id="base-color-mips"></a>
## ARCH1f.5. Mip-цепочка на одном меше

`EngineSessionProbe --mip-sampler-proof` использует один индексированный меш,
одну текстуру 64×64 с красно-зелёными полосами и две дистанции 2 и 10.
В A оба слота используют `LinearClamp`. В B один слот переключается
на `LinearClampMip`. Рядом полосы видны в обоих слотах. Вдали сохраняется
контраст по LOD 0, а mip-выборка даёт `BCBC00FF` по всей проверенной полосе.
Возврат к A восстанавливает исходный кадр.

Меш рисуется штатным Vulkan Runtime и отдельным OpenGL-проходом в FBO.
OpenGL генерирует собственные уровни через `glGenerateMipmap`. Отчёт сравнивает
цвета обоих API и показывает фактические байты выделения и освобождения в
Vulkan. Отдельная Vulkan-проверка удерживает исходный image при добавлении
mip и повторяет добавление с лимитом на байт ниже необходимого.

```powershell
$env:TRUEMOON_GPU_VALIDATION = '1'
$env:VK_LAYER_PATH = '<каталог Vulkan validation layer>'
dotnet $probe --mip-sampler-proof $runtime $textureProject $output
```

Аргументы такие же, как у профиля сэмплеров. Для `$textureProject` нужна
текущая версия `TexturedMeshGame.cs` с переключением дистанции после шага.
В отчёте `verification.json` сохраняются расстояния, выборки, статистика
бюджета и очистки. PNG обоих API записываются для каждого прохода.

<a id="imported-base-color-texture"></a>
## ARCH1f.5. Внешняя PNG из glTF

Сценарий `-ImportedBaseColorTexture` получает тот же профиль из `.gltf`
с внешними BIN и PNG. Worker декодирует PNG из захваченных байтов и
переводит UV0 в соглашение Runtime. Ledger сохраняет постоянный ID
текстуры, а материал получает точный ключ после назначения ID проекта.
Мост Nom удерживает исходную и новую ревизии в отдельных снимках.
Probe проверяет, что меняется только PNG, исходный импорт становится
устаревшим, а реимпорт восстанавливает актуальность с тем же ID.
Проверки точного GPU upload, пикселей и A → B → A те же, что у первого среза.

```powershell
pwsh -File ManualTests/RenderSurface/Verify.ps1 -ImportedBaseColorTexture -ValidationDirectory <layer-dir> -EvidenceDirectory <fresh-dir>
```

[Ограничения импорта](MODEL_IMPORT_WORKER.md) · [Контракт Runtime](RENDERING_CONTRACTS.md#base-color-texture)
