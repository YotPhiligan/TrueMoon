# Эксперимент внешнего Vulkan handoff

**2026-12-02 — SkiaSharp/native 4.159.0.** Подпись NuGet проверена,
commit пакета совпал с тегом `v4.159.0`. Windows x64 DLL собрана
с Vulkan GENERAL/HOST patch и подтверждена проверками ABI и композиции.
[Результаты](../../../docs/alloy/HISTORY.md#skiasharp-41590-2026-12-02).

**2026-11-28 — SkiaSharp/native 4.158.0.** Подпись NuGet-пакета проверена,
его commit совпадает с тегом `v4.158.0`. DLL собрана с Vulkan GENERAL/HOST
и ABI v1 с дескриптором 48 байт.
[Результаты](../../../docs/alloy/HISTORY.md#skiasharp-41580-2026-11-28).

**2026-11-18 — SkiaSharp/native 4.157.0.** Официальный тег и NuGet указывают
на commit `2a53a3c8641073bc914c63ee158bbf62b8a0bb92` с Skia gitlink
`51cb594d773b5383a45065ea3c8cbec398ad2c36`. DLL собрана с Vulkan GENERAL/HOST
и ABI v1/48 байт. [Команды и результаты](../../../docs/alloy/HISTORY.md#skiasharp-41570-2026-11-18).

**2026-11-15 — SkiaSharp/native4.156.1:** exact NuGet parent
`c8c35b59e8de5efbc2abf52fc26202ae1731e593` / Skia gitlink
`712ea097151d4951652dee046a8944376fd8df1b`. Extended source build, GENERAL/HOST patch,
ABI v1/48bytes и ownership сохранены. [Общий dependency refresh и результаты](../../../docs/core/HISTORY.md#dep1-2026-11-15).
Датированная4.156.0 приёмка ниже остаётся исторической.

**2026-11-12 — SkiaSharp/native4.156.0:** текущая Windows x64 DLL пересобрана из
NuGet source commit `c4ef20229bd56e41731aa94eebe8b082b8ef886c` / Skia gitlink
`d1717dc22ef2203b7fc9bf0e01078b37b1a4af6b`. GENERAL/HOST patch сохранён и проверен
для этого exact pin; ABI v1/48bytes, extension source и ownership не менялись.
Source Debug/published Release прошли ABI,18readbacks,36GPU-композиций,
3backend comparison и frosted-shadow matrix; core/sync validation0/0.
[Manifest и scope](../../../docs/alloy/SKIASHARP41560_RESULTS.json),
[история](../../../docs/alloy/HISTORY.md#skiasharp-41560-2026-11-12).

**2026-11-08 — UIA3d.1:** для pinned4.155.0 ApplyNativeInterop дополнительно
применяет [vulkan-general-host-stage.patch](vulkan-general-host-stage.patch) через
[ApplyVulkanGeneralStage.ps1](ApplyVulkanGeneralStage.ps1). GENERAL source access
содержит HOST_WRITE, поэтому source stage обязан включать HOST вместе с ALL_COMMANDS.
Исправление сохраняет access mask/другие layouts/ABI и устраняет frosted snapshot
VUID02819. CheckOnly проверяет forward/already-applied applicability, непредусмотренный
source отвергается. SourcePins неизменны; другие legacy versions не объявлены исправленными.
BuildNativeInterop -InstallToRenderer записывает DLL hash и sourcePatches id/hash
в build metadata. [Проверки и source pins](../../../docs/alloy/HISTORY.md#vulkan-backdrop-2026-11-08).

Предыдущая поставленная пара — **SkiaSharp/native4.155.0**, обновлена2026-11-07.
Source Debug/published Release прошли ABI,18readbacks и36внешних GPU-композиций
в каждом profile; core/synchronization validation0errors/0warnings, включая teardown.
ABI v1/48-byte descriptor и extension source не менялись.
[Результаты, команды и negative gates](../../../docs/alloy/HISTORY.md#skiasharp-41550-2026-11-07).
Датированные результаты4октября ниже остаются историческими.

Продолжение: `--interop-compose --validation` проверяет **36 GPU-композиций** независимыми Vulkan graphics pipelines на **18 leases** с возвратом shader-read layout; validation 0 ошибок/0 предупреждений. Readback выполняется только после композиции. Исходники shaders, инструкции пересборки SPIR-V и команды: [Shaders/README.md](../Shaders/README.md). Следующий графический шаг — оконный swapchain/resize/presentation.

DLL теперь хранится в `TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64`, копируется при build/publish и автоматически загружается AlloyVulkanTest на Windows x64. Постоянная инструкция хранения, использования и пересборки: [README renderer](../../../TrueMoon.Alloy.Rendering.Skia/README.md). Для обновления DLL после native source build добавьте `-InstallToRenderer`; скрипт проверит версию managed-пакета и обновит DLL/build.json. Явный `--native-skia` сохраняется для альтернативных сборок.

На 2026-10-04 native extension для тогдашнего SkiaSharp **4.153.1** собран и проверен: **18 внешних Vulkan чтений**, возврат состояния и повторная отрисовка; core/synchronization validation — **0 ошибок, 0 предупреждений**, включая teardown. Это эксперимент в ManualTests, а не публичный контракт renderer. Эта первичная проверка handoff была расширена GPU-композицией выше; оконный swapchain остаётся следующим шагом.

## Зафиксированные исходники

Скрипты читают [SourcePins.psd1](SourcePins.psd1) и отвергают неизвестные revisions. DLL должна совпадать с текущим managed-пакетом; официальный SkiaSharp version gate выполняется до проверки C ABI и создания Vulkan device.

| SkiaSharp | SkiaSharp commit | Skia commit |
| --- | --- | --- |
| 4.152.1 | 47f1630989b6d4d5c347b01dcfc10f0fb49cce74 | 723c5a03a7d18de5fb1a041e6cae2f09c4cb3c7e |
| 4.153.1 | 4783f51448f9b070dda4f87b83e941c9599e466e | 45afab4f1f0921f3feb97f58cf89b136fffa85e6 |
| 4.154.0 | 8771a4343c7ca2e5edf18f79a3b7b23c77fff60d | 993e88f35c9d107669824cf5575c002964e4b087 |
| 4.155.0 | d25e7fa628a2576e50ecc42004cc4fd03c6657f5 | c2d78902a56e24827a7273a4ed3461ce18780680 |
| 4.156.0 | c4ef20229bd56e41731aa94eebe8b082b8ef886c | d1717dc22ef2203b7fc9bf0e01078b37b1a4af6b |
| 4.156.1 | c8c35b59e8de5efbc2abf52fc26202ae1731e593 | 712ea097151d4951652dee046a8944376fd8df1b |
| 4.157.0 | 2a53a3c8641073bc914c63ee158bbf62b8a0bb92 | 51cb594d773b5383a45065ea3c8cbec398ad2c36 |
| 4.158.0 | c332e46b6d5e127cc78a03807bd96300c3b6344e | b4574ecb9b4292951c64ddce5619628fdaf0451d |
| 4.159.0 | ba5e49b756852a9038d9cec881b4f02f90a954f9 | b2cfee470d3dd16c94fdc84e68184795aead852e |

Предыдущий4.155.0 source commit взят из repository metadata официального NuGet;
проверен gitlink Skia. Release branch используется только для получения sources,
BuildNativeInterop отвергает отличающийся HEAD. Native154.0 отклонён managed155
с range[155.0,156.0), официальный155.0 без extension — ABI gate, оба exit2.

Прежние4.152.1/4.153.1 builds сохраняют дату4октября. В паре4.154.0 от28октября
прежний native153.x отклонён с кодом2, официальный native154.x без TrueMoon exports
также отклонён с кодом2. Расширенная154.x DLL проходит оба gates; проверки не обходятся.

## ABI и владение

[truemoon_vk_interop.inc](truemoon_vk_interop.inc) включается один раз в upstream src/c/sk_surface.cpp и собирается **в ту же libSkiaSharp**, которую использует SkiaSharp. Отдельная копия Skia не загружается.

- tm_skia_vk_interop_abi_version и tm_skia_vk_texture_info_size проверяют ABI v1 и 48-байтный descriptor.
- tm_skia_vk_surface_acquire использует SkSurfaces::GetBackendTexture / GrBackendTextures::GetVkImageInfo и создаёт backend descriptor с shared mutable state. Поддерживается непротектированная single-level/single-sample RGBA8888-текстура с transfer-source usage.
- tm_skia_vk_texture_return применяет MutableTextureStates::MakeVulkan через setMutableState. Vulkan barrier записывает хост.
- tm_skia_vk_texture_delete удаляет descriptor; VkImage остаётся собственностью surface, device — собственностью хоста.

Managed lease удерживает владельца и SafeHandle descriptor. Рисование, повторный acquire и Dispose surface при активном borrow запрещены; возврат явно принимает фактический layout. Контекст/surface живут до возврата текстуры.

## Последовательность

1. UI рисует в поверхность на устройстве хоста.
2. Native acquire экспортирует VkImage/state; managed вызывает Submit(true) и проверяемый DeviceWaitIdle.
3. Внешний consumer на той же graphics queue выполняет barrier в TransferSrcOptimal, CmdCopyImageToBuffer и barrier для host read assertion-buffer.
4. После завершения GPU-work lease возвращает фактические layout/queue family в shared mutable state Skia.
5. Следующий кадр рисуется в той же surface. Probe проверяет 2 контекста × 3 размера × 3 кадра, прозрачность, premultiplied panel, marker, текст, стабильность handle и borrow/return guards.

Операции идут последовательно на потоке создания. Разные очереди, ownership transfer и async semaphore handoff не поддерживаются. CPU readback в --interop нужен для assertions UI; режим --interop-compose отдельно проверяет внешнюю GPU-композицию.

## Сборка

Native producer использует upstream global.json (SDK10.0.401/latestPatch;
здесь10.0.404), managed TrueMoon consumers — общий SDK11/net11 profile. M156 и M157
используют VS2026 default MSVC v145+. Для M157 использованы 14.52.37025/Spectre.
Tool restore получает явный upstream nuget.config без inherited source mapping.
WindowsSdkVersion можно задать явно; иначе выбирается полный установленный SDK
с headers/libs/rc, а не отсутствующий upstream default28000. Выбранные MSVC/SDK
версии записываются в build metadata; compiler/SDK автоматически не устанавливаются.

Команды выполняются из src. TestResults игнорируется Git. Системный NuGet cache не подменяется.

Нужны Git, .NET 10, Python 3, Ninja, MSVC x64, Windows SDK и x64 Spectre libraries. Запуск7ноября использует existing Build Tools2026 18.11.3, MSVC14.51.36231/Spectre и SDK10.0.26100.0; compiler/SDK не устанавливались. Ninja1.13.2 извлечён локально из [официального release](https://github.com/ninja-build/ninja/releases/tag/v1.13.2); SHA-256 архива проверен: 07FC8261B42B20E71D1720B39068C2E14FFCEE6396B76FB7A795FB460B78DC65.

Пример использует реальный Python из LibreOffice; WindowsApps alias и launcher LibreOffice не подходят для дочерних процессов. При другом Python пути/переменные надо заменить.

```powershell
git -c core.longpaths=true clone --depth 1 --branch v4.159.0 https://github.com/mono/SkiaSharp.git TestResults/SkiaSharp41590-20261202/SkiaSharp
git -c core.longpaths=true -C TestResults/SkiaSharp41590-20261202/SkiaSharp checkout --detach ba5e49b756852a9038d9cec881b4f02f90a954f9
$env:PYTHONHOME = 'C:/Program Files/LibreOffice/program/python-core-3.13.18'
$env:PATH = 'C:/Program Files/LibreOffice/program;' + $env:PATH
pwsh -NoProfile -File ManualTests/AlloyVulkanTest/NativeInterop/BuildNativeInterop.ps1 `
  -SkiaSharpSourcePath TestResults/SkiaSharp41590-20261202/SkiaSharp `
  -VisualStudioPath 'C:/Program Files (x86)/Microsoft Visual Studio/18/BuildTools' `
  -PythonPath 'C:/Program Files/LibreOffice/program/python-core-3.13.18/bin/python.exe' `
  -NinjaPath TestResults/SkiaSharp41580-20261128/ninja/ninja.exe `
  -WindowsSdkVersion 10.0.26100.0 -CheckOnly
# Повторить без -CheckOnly для source build.
```

BuildNativeInterop.ps1 инициализирует shallow pinned Skia submodule и depot_tools только при его наличии в .gitmodules, проверяет gitlink, применяет extension и запускает upstream Cake libSkiaSharp с Vulkan, без Direct3D. Git core.longpaths и PATH настраиваются только для процесса и восстанавливаются; глобальные Git/Windows настройки не меняются. Legacy pins используют MSVC family prefix. Для M156–M159 проверяется VS default toolset/Spectre. ApplyNativeInterop.ps1 создаёт feature branch при detached HEAD/защищённой ветке и допускает повторное применение идентичного extension; отличающиеся файлы не перезаписывает. externals-download не вызывается.

Готовая DLL: TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.dll.

SHA-256 текущего артефакта — `9D6463E71AB7B3ABEF860EB5F79F6594EA07FB50B8D1ECBFA739703FCD276C23`.

## Запуск

Одна DLL передаётся resolver-ам обоих bindings до первого native-вызова; пакетная DLL не подменяется.

```powershell
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj '-bl:skia-probe-{}.binlog'
. ./ManualTests/BuildProfile.ps1
$profile = Get-TrueMoonBuildProfile -Workspace (Get-Location).Path
$probe = "ManualTests/AlloyVulkanTest/bin/Debug/$($profile.Framework)/AlloyVulkanTest.dll"
$native = 'TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.dll'
dotnet $probe --interop-check --native-skia $native
dotnet $probe --interop --native-skia $native

$env:VK_LAYER_PATH = (Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet $probe --interop --validation --native-skia $native
dotnet $probe --validation --native-skia $native
# Исходный smoke (теперь автоматически использует bundled DLL):
dotnet $probe
```

Для validation нужны VkLayer_khronos_validation.dll и его JSON manifest. В первоначальном запуске2026-10-04 они извлечены из подписанного LunarG Vulkan SDK1.4.363.0 (тогда Authenticode Valid). Run12ноября использует существующий layer/manifest из TestResults/EditorWindow-20261104/tools/validation; SDK installer и системный Vulkan registry не менялись. Можно указать Bin другого установленного SDK. VK_LAYER_PATH действует для процесса/дочерних процессов. --validation требует слой явно, включает synchronization validation, сохраняет callback delegate живым до DestroyInstance и проверяет счётчики после полного teardown. Отсутствие слоя возвращает код 2, без пропуска проверки.

## Фактические проверки 2026-10-04

| Проверка | Результат |
| --- | --- |
| Native source build 4.152.1 / 4.153.1 | Оба exit 0 |
| Managed build | 0 ошибок; финальный incremental: 7 предупреждений (restore/build зависимостей: 464) |
| ABI preflight 4.153.1 | exit 0 |
| Внешний Vulkan handoff | 18 чтений, exit 0; также повторён с validation |
| Interop core/synchronization validation | 0 ошибок / 0 предупреждений после teardown |
| Исходный smoke, штатная DLL | 12 GPU-композиций, exit 0 |
| Исходный smoke, patched DLL + validation | 12 композиций, exit 0; 0 ошибок / 0 предупреждений |
| Несовместимая native 4.152 / managed 4.153 | Явный preflight отказ, exit 2 |
| Отсутствующий validation layer | Явный отказ, exit 2 |

Логи находятся в TestResults/VulkanInterop: native-build-4.153.1.log, managed-build-validation.log, interop-validation.log, smoke-validation.log, default-smoke.log, missing-validation-layer.log. Native build имеет upstream warnings; нулевое число build warnings не утверждается. UI unit tests и всё решение в этот день не запускались; 29 тестов от 2026-09-27 — исторический результат.

На 2026-10-02 были готовы managed prototype и smoke, но native build был заблокирован отсутствием MSVC. Блокер снят текущей сборкой/запусками.

Внешний graphics pipeline уже реализован и проверен через --interop-compose. Следующий конкретный шаг — swapchain, оконный resize/presentation и длительные проверки.
