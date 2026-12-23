# TrueMoon: общий статус

**Core и Aether, 18.12.2026.** В исходниках `1.2612.18.1-alpha` проверена
передача [слоёв настроек App](core/CONFIGURATION_GUIDE.md#layered-configuration)
в [профиль Forward локального Player](engine/PLAN.md#arch1f9-pipeline).
Область проверок Release указана в [Core](core/STATUS.md) и [Aether](engine/STATUS.md).
В `1.2612.18.2-alpha` дополнительно проверены [пакетный PlayerProbe и шесть
вариантов освещения](engine/HISTORY.md#arch1f9-outpost-2026-12-18).
К `1.2612.18.5-alpha` в Forward проверены [динамический свет и UV](engine/HISTORY.md#arch1f9-dynamic-2026-12-18),
а также [полные сутки с картами материалов](engine/HISTORY.md#arch1f10-surfaces-2026-12-18).

**UI, 14.12.2026.** Пакетная форма на `1.2612.14.4-alpha` подтвердила
привязку ключа изображения напрямую и через Hosting, включая смену модели
и повторное подключение контрола.
[Результаты](alloy/HISTORY.md#uia6-bind-image-key-2026-12-14).

**UI, 14.12.2026.** Варианты изображений по масштабу и теме прошли на
`1.2612.14.3-alpha` напрямую и через Hosting. Проверены резервные варианты,
повторное подключение и освобождение изображений одного окна при работе второго.
[Результаты](alloy/HISTORY.md#uia6-image-variants-2026-12-14).

**UI, 14.12.2026.** На `1.2612.14.2-alpha` пакетная форма напрямую и через
Hosting проверила язык новых окон и первого окна после перезапуска.
Открытые окна сохранили собственный язык.
[Результаты](alloy/HISTORY.md#uia6-language-preference-2026-12-14) · [Очередь UIA6](alloy/PLAN.md#uia6-open-work).

**UI, сверка 13.12.2026.** Первый срез `Resources` и локализация прошли на
пакетной форме напрямую и через Hosting на `1.2612.11.3-alpha` и
`1.2612.11.4-alpha` соответственно. На `1.2612.13.1-alpha` исходники Aether
подтвердили выбор языка из меню «Вид» и возврат фокуса в обеих раскладках.
[Статус UI](alloy/STATUS.md#current-ui-baseline) · [Очередь UIA6](alloy/PLAN.md#uia6-open-work).

**UI, 11.12.2026.** Хосты получили сессию через `IUiSessionFactory` на свежих
пакетах `1.2612.11.2-alpha`. Прошли независимая форма напрямую и через Hosting
и `WindowRoot` в обоих хостах Aether.
[Статус UI](alloy/STATUS.md#current-ui-baseline).

**UI, 10.12.2026.** Независимая форма прошла напрямую и через Hosting на
`1.2612.10.1-alpha`, включая привязку вложенного контекста. В Aether
декларативная привязка подключена к панели текстур. Приёмка UI общего назначения и проверка
модуля «Видео» при миграции Studio остаются открыты.
[Статус UI](alloy/STATUS.md#current-ui-baseline) · [Очередь UIA6](alloy/PLAN.md#uia6-open-work).

**UI, 29.11.2026.** [UIA5](alloy/PLAN.md#uia5-view-composition) завершён на
`1.2611.29.1-alpha`: интерфейсные View, динамический слот и миграция потребителей.
[Проверки поставки](alloy/HISTORY.md#uia55-acceptance) ·
[контракт и миграция](alloy/VIEW_COMPOSITION.md) · [варианты экранов Aether](engine/UI_PLAN.md).

**Kton / Aether, 27.11.2026.** Статический mesh и точный T3 приняты на
`1.2611.27.13-alpha` через headless ECS из закрытого NuGet feed. 88 трасс
совпали с ECS повтором и direct provider. Native Player, GPU и переход
движения Tales не входили в gate.
[Результаты и границы](physics/STATUS.md#phys6-t3-ecs-2026-11-27).

**Aether, 27.11.2026.** Локальная поставка `1.2611.27.3-alpha` продолжает
Player-сценарий с точного тика. Tales закрыла М6: после Ctrl+C итоговый слот
совпал с непрерывным прогоном. [Приёмка](engine/HISTORY.md#player-scenario-disk-resume-2026-11-27).

**Alloy / Argentis, 25.11.2026.** В `main` на `c595660` (`1.2611.25.17-alpha`)
удалён `Hosting.Compatibility`, генератор поставляется с Argentis, а конкретные
дочерние View внедряются через их фабрики. Адресная проверка исходников прошла.
[Результаты и границы](alloy/HISTORY.md#uia1-view-main-2026-11-25).

**UIA1f.11, 24.11.2026.** Editor и демонстрационные View переведены на
[новый контракт UI](alloy/PLAN.md#uia1f11-contextual-content). Локальная
регрессия `1.2611.24.11-alpha` повторно прошла в Debug и Release. В каждой
конфигурации прошёл 2 961 тест Alloy, Hosting и Editor. ENG9b подтвердил
сохранение состояния и геометрии в девяти контрольных точках Editor.
[Повторная проверка](alloy/HISTORY.md#uia1f11-recheck-2026-11-24).

**UIA1h.5, `1.2611.25.7-alpha`.** Рисование пользовательского контрола теперь
регистрируется снаружи в Alloy; `Element.Presentation` удалено. Обновлять
Argentis, Alloy и приложения с собственными контролами вместе.
[Контракт и миграция](alloy/PLAN.md#uia1h5-external-presenters).

**UI-архитектура, 25.11.2026.** В `1.2611.25.6-alpha` общий обход Alloy
заменил `DrawCore`, Editor и Player передают квитанции рисования отдельно
от показа хостом. Для потребителей Argentis это breaking change:
нужны новые импорты и пересборка. [Проверки и границы](alloy/STATUS.md#uia1-architecture),
[карта типов](alloy/PLAN.md#uia1i-argentis-structure).

**Ревизия 2026-11-21.** Основание `main` — `8a4e22c` на версии
`1.2611.21.9-alpha`. В этой версии проверен первый оконный сценарий игры.
NOM6.1 принят раньше, в чистой копии дерева `27129fe`.
[Проверки исправления](nom/HISTORY.md#nom6-1-verification-2026-11-21).

**Дополнение 23.11.2026.** Пилот [UIA1f](alloy/PLAN.md#uia1f-minimal-view-authoring)
завершён на обозревателе и консоли диагностики. Итоговая локальная проверка
версии `1.2611.23.11-alpha` приведена в
[профиле UIA1f](engine/HISTORY.md#uia1f-delivery-2026-11-23).

**Сценарные проверки 24.11.2026.** [ENG9b.1](engine/PLAN.md#eng9b1-player-scenario-capture)
завершён. Пакетный CLI сверяет именованные числовые наблюдения на контрольных
тиках и сохраняет соответствующие PNG. [UIQA.1](alloy/PLAN.md#uiqa-agent-checks)
добавил семантический снимок обозревателя и инспектора. В UIQA.2 на обоих
экранах проверена маршрутизация ввода по ID. [ENG9b.2](engine/PLAN.md#eng9b2-ui-scenarios)
проверил полный сценарий Editor от создания объекта до повторного открытия
сохранённой сцены. [Сравнение прогонов](engine/SCENARIO_TESTING.md#editor-scenario-comparison)
в ENG9b.3 сохраняет различия состояния, геометрии и PNG. Editor воспроизвёл
записанные действия в новой сессии. В
[ENG9b.4](engine/SCENARIO_TESTING.md#headless-player-scenario) оконный и
headless Player совпали по вводу и игровым наблюдениям на контрольных тиках.

## Состояние модулей

| Модуль | Что готово в проверенном профиле | Продолжение |
| --- | --- | --- |
| [Aether / Editor и Player](engine/STATUS.md) | ARCH1g.2a–p — точные сборки статических моделей, каталог и размещение. ED4i — независимые Apply слотов, перенос материалов и проекция камеры с Undo и восстановлением после перезапуска. ARCH1f.5 — импорт PNG, переимпорт, Build и Replace во время Playing. Миграция View прошла пакетную приёмку обоих хостов [Editor](engine/HISTORY.md#editor-package-view-acceptance-2026-11-26) и независимого [Player](engine/HISTORY.md#player-package-view-acceptance-2026-11-26). | [Расширение ED4i](engine/EDITOR_PLAN.md#ed4i-next) — отдельная очередь. |
| [Kton](physics/STATUS.md) | PHYS0–6 и PHYS8.1–3 проверены. В PHYS8.4 прошла автоматическая приёмка визуального consumer | [10 000 тел и воркеры](physics/PLAN.md#phys8). Ручной Win32 input/close открыт |
| [Kul](audio/STATUS.md) | AUD1 и ARCH1h.2a проверены на Windows x64. Принятый аудио backend и ECS bridge покрыты своими профилями | [AUD2–3](audio/PLAN.md#current-audio-queue) |
| [Nom](nom/STATUS.md) | NOM6.1 в `main`. Прошли чистая сборка, по 874 теста Nom в Debug/Release, backup/restore и пакетные проверки | [Приёмка NOM6.1](nom/PLAN.md#nom6-1-clean-checkout). VM-приёмка отложена |
| [Alloy / Argentis](alloy/STATUS.md#current-ui-baseline) | На `1.2612.13.2-alpha` композиция каталогов проверена в обоих пакетных хостах. Прошли 1453 теста Alloy и 149 тестов заголовка и композиции окна Aether в Release. | [Очередь UI](alloy/PLAN.md#current-ui-queue): локализация, приёмка общего UI, физический переход DPI на двух мониторах и итоговая alpha-приёмка. |
| [Core](core/STATUS.md), [Cobalt](cobalt/STATUS.md), [Enerit](enerit/STATUS.md), [Mithril](mithril/STATUS.md) | CORE7 и CORE8 завершены в своих профилях. Последняя общая launch-регрессия — ENG7b.3 от 16.11.2026. ENE6e прошёл отдельную приёмку для consumer со строгими XML docs | [Core](core/PLAN.md), [Cobalt](cobalt/PLAN.md), [Enerit](enerit/PLAN.md), [Mithril](mithril/PLAN.md) |

<a id="общие-проверки--датированные-сведения"></a>
## Датированные проверки

- **Alloy, 21.11, `1.2611.21.7-alpha`.** В чистой копии проверены четыре
  графических профиля. Vulkan Validation 0/0. В Debug и Release прошли
  1 225 Alloy и 171 Alloy.Hosting. По 1 522 теста Editor прошли после
  добавления локальных исходников Backup.
  [Проверки поставки](alloy/HISTORY.md#alloy-main-glass-icons-2026-11-21).
- **ARCH1f.5, 20.11, `1.2611.20.2-alpha`.** Шесть Vulkan-профилей, включая
  свежие пакеты, и по 1 513 тестов Editor в Debug и Release.
  [Приёмка](engine/HISTORY.md#arch1f5-editor-playing-texture-workflow-2026-11-20).
- **ENG7b.3, 16.11, `1.2611.16.1-alpha`.** Общая регрессия и приёмка запуска
  Editor/Player зафиксированы отдельно. [Матрица и границы](engine/LAUNCH_ACCEPTANCE.md).
- [Датированные сводки до ревизии](HISTORY.md#common-status-before-review-2026-11-20).

## Границы и ближайший шаг

[Видимость и слои MeshRenderer](engine/EDITOR_PLAN.md#ed4i-mesh-visibility)
проверены в `1.2611.21.9-alpha`. Следующие варианты собраны в
[очереди ED4i](engine/EDITOR_PLAN.md#ed4i-next).

[Авторские Texture и Mesh](engine/EDITOR_PLAN.md#ed4i-authoring-assets)
входят в Build и committed Edit Preview. Управляемые и нативные результаты
ведутся раздельно в [статусе ED4i](engine/STATUS.md#ed4i-authoring-assets-status).

Результаты относятся к проверенным Windows x64 профилям. K7, физический ввод
и DPI, device loss, другие OS/RID, performance/soak и итоговые
[критерии выпуска](PLAN.md#общие-критерии-выпуска) остаются открыты.
Причина исторического drain timeout ведётся в [ARCH2e.4b](engine/PLAN.md#arch2e4b-drain-diagnostics).

[Приёмка Player с импортированной PNG](engine/HISTORY.md#arch1f5-player-imported-png-2026-11-20) прошла в шести профилях.
[Первый оконный срез TrueMoon.Tales](engine/PLAN.md#eng7b4-tales-consumer)
прошёл из пакетов `1.2611.21.9-alpha`: World, игровое действие, кадры и закрытие.
[Ортографический маршрут TrueMoon.Tales](engine/PLAN.md#arch1f7-orthographic-camera)
проверен локально из пакетов `1.2611.21.10-alpha`: Vulkan показывает
четыре ориентира в прежнем масштабе после resize, ресурсные счётчики закрыты.
Приоритеты и независимые ветки собраны в [общей очереди](PLAN.md#current-roadmap).
