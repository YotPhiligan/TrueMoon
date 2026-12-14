# Alloy / Argentis: история работ и проверок

<a id="uia6-bind-image-key-2026-12-14"></a>
## 2026-12-14 UTC — привязка ключа изображения

`ui.Image().BindImageKey(data => data.PreviewKey, fallback: fallbackKey)`
обновляет источник существующего `Image` по свойству текущей модели.
Пустой ключ, отсутствующая модель или ресурс без подходящего варианта
используют резервный ключ. При повторном подключении привязка сначала читает
ключ из актуальной модели, затем разрешает изображение для темы и масштаба
окна. [API](../../TrueMoon.Alloy.Hosting/PACKAGE.md#icons-and-images-from-resources).

Свежие пакеты `1.2612.14.4-alpha` прошли профиль `SessionFormOnly` с одним
`Form.dll` напрямую на Skia Raster и через Hosting/OpenGL. В обоих хостах
проверены по пикселям смена ключа и `DataContext`, выбор варианта по теме и
логическому масштабу, резервный ключ и восстановление после отсоединения.
Контрол сохранил идентичность. Подписки на старую модель снялись, а
отложенные уведомления прежней модели и отсоединённого контрола не дошли
до каталога.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-BindImageKey-1.2612.14.4-Verified/summary.json).

В Release прошли 1453 теста Alloy и 247 тестов Hosting.
[TRX Alloy](../../TestResults/UIA6-BindImageKey-1.2612.14.4/alloy-release.trx) ·
[TRX Hosting](../../TestResults/UIA6-BindImageKey-1.2612.14.4/hosting-release.trx).

Перед отправкой, 14.12.2026 UTC, оба среза повторно проверены на
`1.2612.14.4-alpha`. Один `Form.dll` прошёл `SessionFormOnly` напрямую на
Raster и через Hosting/OpenGL. В обоих хостах подтверждены выбор варианта,
fallback, освобождение ресурсов окна, смена ключа и модели и повторное
подключение. В Release прошли 1453 теста Alloy и 247 тестов Hosting.
[Отчёт повторной проверки](../../TestResults/AlloyPackages/UIA6-ImageResources-1.2612.14.4-Delivery/summary.json) ·
[TRX Alloy](../../TestResults/UIA6-ImageResources-1.2612.14.4-Delivery/alloy-release.trx) ·
[TRX Hosting](../../TestResults/UIA6-ImageResources-1.2612.14.4-Delivery/hosting-release.trx).

<a id="uia6-image-variants-2026-12-14"></a>
## 2026-12-14 UTC — варианты изображений по масштабу и теме

`AddImageVariant` добавляет к ключу плотность пикселей и необязательный
идентификатор темы. `ui.Image` сначала перебирает варианты текущей темы,
затем нейтральные. В каждой группе приоритет у минимальной достаточной
плотности, а при её отсутствии — у наибольшей доступной. Непригодный вариант
пропускается. Если варианты закончились, применяется резервный ключ или
рамка заглушки. Логический размер равен размеру исходника в пикселях,
делённому на его плотность. [API](../../TrueMoon.Alloy.Hosting/PACKAGE.md#icons-and-images-from-resources).

Свежие пакеты `1.2612.14.3-alpha` прошли профиль `SessionFormOnly` с одним
`Form.dll` напрямую на Skia Raster и через Hosting/OpenGL. В обоих хостах
проверены пиксели после изменения темы и логического масштаба, неизменный
размер изображения, повреждённый вариант, переход на резервный ключ и
повторное подключение контрола. После закрытия первого окна освобождены
все проверенные декодированные варианты, включая ранее выбранные. Второе
окно сохранило свой источник и отрисовало следующий кадр. После закрытия
второго окна освобождён и его вариант.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-ImageVariants-1.2612.14.3/summary.json).

В Release прошли 1453 теста Alloy и 247 тестов Hosting.
[TRX Alloy](../../TestResults/UIA6-ImageVariants-1.2612.14.3/alloy-release.trx) ·
[TRX Hosting](../../TestResults/UIA6-ImageVariants-1.2612.14.3/hosting-release.trx).

<a id="uia6-language-preference-2026-12-14"></a>
## 2026-12-14 UTC — язык новых окон из настроек приложения

`UseUiLanguagePreference` подключает `Alloy:Language` из общего профиля
конфигурации. Хост задаёт writable JSON source. Выбор языка успешно завершает
запись перед обновлением текущего окна. Новый `UiLanguage` берёт предпочтение
при создании, а каждое открытое окно хранит свой текущий язык.
Hosting заимствует предпочтение из DI, прямой хост передаёт его в ресурсы.
[Подключение](../../TrueMoon.Alloy.Hosting/PACKAGE.md#window-localization).

Свежие пакеты `1.2612.14.2-alpha` прошли `SessionFormOnly` с одним `Form.dll`
на Skia Raster и через Hosting/OpenGL. В каждом пути переключение языка
сохранило язык второго окна и задало язык третьего. Повторный выбор уже
активного в окне языка изменил предпочтение для следующего окна. Отдельный
процесс использовал сохранённый `ru-RU` на первом показе формы, а файл
сохранил прежний хеш.
[Отчёт](../../TestResults/AlloyPackages/UIA6-LanguagePreference-1.2612.14.2-Verified/summary.json).

В Release прошли 1453 теста Alloy, 247 тестов Hosting и 84 теста
заголовка и композиции окна Aether. `AetherEditorHost` собран в Release.
[TRX Alloy](../../TestResults/UIA6-LanguagePreference-1.2612.14.2/alloy-release.trx) ·
[TRX Hosting](../../TestResults/UIA6-LanguagePreference-1.2612.14.2/hosting-release.trx) ·
[TRX Aether](../../TestResults/UIA6-LanguagePreference-1.2612.14.2/editor-header-release.trx) ·
[Сборка хоста](../../TestResults/UIA6-LanguagePreference-1.2612.14.2/aether-host.binlog).

<a id="uia6-named-messages-2026-12-14"></a>
## 2026-12-14 UTC — именованные аргументы локализации

JSON-объект с полем `template` задаёт сообщение с именованными аргументами.
`BindMessage` получает значения из свойства текущей ViewModel и обновляет
текст при изменении свойства или языка окна. Переводы одного ключа используют
одинаковый набор имён и могут менять их порядок. Ошибка синтаксиса указывает
ключ, культуру и позицию, а несовпадение имён показывает ожидаемый и фактический
наборы. [Публичный пример](../../TrueMoon.Alloy.Hosting/PACKAGE.md#window-localization).

На `1.2612.14.1-alpha` один пакетный `Form.dll` прошёл `SessionFormOnly`
на Skia Raster и через Hosting/OpenGL. Фраза с одним именем документа
показала оба порядка аргументов, сохранила редактор, черновик и фокус,
обновилась после изменения имени и использовала английский шаблон при fallback.
В обоих путях диагностика указала незакрытый аргумент и несовпадающие имена.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-NamedMessages-1.2612.14.1/summary.json).

В Release прошли 1453 теста Alloy, 247 тестов Hosting и 84 теста
`EditorHeaderViewTests` и `EditorWindowCompositionTests` без пропусков.
[TRX Alloy](../../TestResults/UIA6-NamedMessages-1.2612.14.1/alloy-release.trx) ·
[TRX Hosting](../../TestResults/UIA6-NamedMessages-1.2612.14.1/hosting-release.trx) ·
[TRX Aether](../../TestResults/UIA6-NamedMessages-1.2612.14.1/editor-header-release.trx).

<a id="uia6-composed-localization-2026-12-13"></a>
## 2026-12-13 UTC — композиция каталогов локализации

`UiLocalizationCatalog.Compose` объединяет именованные каталоги Argentis и
приложения в один неизменяемый каталог. Приложение явно выбирает культуру по
умолчанию. Дублирование ключа в одной культуре отклоняется при конфигурации.
Диагностика указывает культуру, ключ и оба источника. Для одного ключа в
разных культурах сохраняется единый вид сообщения.

На `1.2612.13.2-alpha` профиль `SessionFormOnly` прошёл с одним `Form.dll`
на Skia Raster и через Hosting/OpenGL. В каждом хосте проверены конфликт,
переход к родительской культуре и резервному языку для общего и прикладного
текста, а также изоляция двух окон с сохранением фокуса и черновика.
В Release прошли 1453 теста Alloy.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-LocalizationCatalogs-1.2612.13.2/summary.json) ·
[TRX Alloy](../../TestResults/UIA6-LocalizationCatalogs-1.2612.13.2/alloy-release.trx) ·
[Заголовок Aether](../engine/HISTORY.md#editor-header-composed-localization-2026-12-13).

<a id="uia6-localized-menu-2026-12-11"></a>
## 2026-12-11 UTC — живые переводы меню и Fluent-привязок

`MenuGroup.LabelKey` и `MenuAction.TextKey` обновляют подписи открытого меню
с сохранением контролов и команд. `BindLocalizedText` и
`BindOptionalLocalizedText` следуют за текущей моделью и языком окна. Проверено
на меню «Файл» и подсказках сохранения Aether.
На `1.2612.11.5-alpha` прошли 1453 Release-теста Alloy и 247 тестов Hosting.
[TRX Alloy](../../TestResults/UIA6-EditorHeaderLocalization-1.2612.11.5/Alloy/release.trx) ·
[TRX Hosting](../../TestResults/UIA6-EditorHeaderLocalization-1.2612.11.5/Alloy.Hosting/release.trx) ·
[Проверки заголовка Aether](../engine/HISTORY.md#editor-header-localization-2026-12-11).

<a id="uia6-localization-2026-12-11"></a>
## 2026-12-11 UTC — первый срез локализации окна

Argentis разрешает типизированный `UiTextKey` из неизменяемых JSON-каталогов.
Каталоги добавляются через `UseResources` и `UseLocalization`. `WithLanguage`
переключает язык текущей сессии из Fluent-композиции. Подпись, подсказка,
доступное имя и количественный текст обновляются в существующих контролах.
Поиск идёт по культуре окна, её родителям и каталогу по умолчанию. Отсутствующий
во всей цепочке ключ виден в заглушке и диагностике сессии. Язык найденной
фразы определяет форму количества, а культура окна форматирует число.
[Публичный API](../../TrueMoon.Alloy.Hosting/PACKAGE.md#window-localization) ·
[Дальнейшие задачи](PLAN.md#uia6-localization).

Свежие пакеты `1.2612.11.4-alpha` прошли профиль `SessionFormOnly` с одним
`Form.dll` напрямую на Skia Raster и через Hosting/OpenGL. В каждом хосте два
окна одновременно подтвердили смену языка `en → ru-RU → en` в одном окне,
обновление подписи, подсказки и доступного имени, резервный английский перевод
и заглушку, количественные формы для целых и дробных чисел, сохранение
редактора, фокуса, выделения и черновика. Отсоединённая кнопка не получала
переводы, а при подключении отобразила текущий язык.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-Localization-1.2612.11.4-Verified/summary.json).

В Release прошли 1453 теста Alloy и 247 тестов Hosting, без пропусков.
[TRX Alloy](../../TestResults/UIA6-Localization-1.2612.11.4/Alloy/release.trx) ·
[TRX Hosting](../../TestResults/UIA6-Localization-1.2612.11.4/Alloy.Hosting/release.trx).

<a id="uia6-resources-2026-12-11"></a>
## 2026-12-11 UTC — первый срез Resources

Argentis предоставляет `UiIconKey`, `UiImageKey` и Fluent-методы `ui.Icon` и
`ui.Image`. Каталог содержит штатные символы, монохромные векторные контуры
и закодированные изображения. Hosting принимает каталог через `UseResources`,
прямой хост — через `IUiSessionFactory.ForBackendWithResources`. При подключении
контрола сессия разрешает ключ и запоминает результат. При отсутствии или
некорректных данных сессия регистрирует причину один раз на ключ и тип ресурса,
а контрол использует резервный символ, резервное изображение или рамку.
[Публичный API](../../TrueMoon.Alloy.Hosting/PACKAGE.md#icons-and-images-from-resources).

Свежие пакеты `1.2612.11.3-alpha` прошли профиль `SessionFormOnly`. Один
`Form.dll` использован напрямую на Skia Raster и через Hosting/OpenGL.
В обоих путях проверены два одновременно открытых окна, общий декодированный
источник для одинаковых ключей в одном окне и отдельные источники между окнами.
Закрытие первого окна очистило ссылку контрола и освободило его изображение,
а следующий кадр второго окна показал векторный контур, изображение, резервное
изображение и рамку заглушки. Закрытие второго окна освободило его источник.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-Resources-1.2612.11.3-Final/summary.json).

В Release прошли 1453 теста Alloy и 247 тестов Hosting, без пропусков.
[TRX Alloy](../../TestResults/UIA6-Resources-1.2612.11.3/Alloy-Verified/release.trx) ·
[TRX Hosting](../../TestResults/UIA6-Resources-1.2612.11.3/Alloy.Hosting-Verified/release.trx) ·
[Проверка BrandIcon в Aether](../engine/HISTORY.md#editor-brand-resource-2026-12-11).

<a id="uia6-internal-session-2026-12-11"></a>
## 2026-12-11 UTC — хосты используют IUiSession

`UiSession` стала внутренней реализацией Alloy. Прямые хосты и пробы
используют `IUiSessionFactory.ForBackend(...).Create(...)`. Хост, который уже
создал поверхность, передаёт её через `IUiSessionFactory.Attach`.
Контракт сохраняет настройки очереди, часы, реестр контролов и настройку
презентеров. Корень и готовая поверхность переходят во владение сессии
при успешном подключении. Если поверхность создала фабрика, она освобождает
её при ошибке создания сессии.

Независимая форма на `1.2612.11.2-alpha` прошла напрямую на Skia Raster и через
Hosting/OpenGL. В обоих процессах использован один `Form.dll`. Probe проверил,
что тип `UiSession` присутствует в Alloy и недоступен как публичный контракт.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-SessionContract-1.2612.11.2/summary.json).

Решение собрано в Release. Сценарий `WindowRoot` прошёл в обоих пакетных хостах
Aether, включая закрытие сессий и освобождение GPU-ресурсов.
[Сборка](../../TestResults/UIA6-SessionContract-1.2612.11.2/solution-build.log) ·
[Приёмка Aether](../engine/HISTORY.md#editor-package-session-interface-2026-12-11).

В Release прошли 1453 теста Alloy, 247 Hosting, 1842 Editor и 33 Player.
Падений и пропусков нет. Отдельно собраны `KtonVisual` и `AlloyFactoryConsumer`.
[TRX](../../TestResults/UIA6-SessionContract-1.2612.11.2/Tests) ·
[KtonVisual](../../TestResults/UIA6-SessionContract-1.2612.11.2/KtonVisual.log) ·
[AlloyFactoryConsumer](../../TestResults/UIA6-SessionContract-1.2612.11.2/AlloyFactoryConsumer.log).

<a id="uia6-nested-texture-context"></a>
## 2026-12-10 UTC — декларативный контекст вложенной модели

`BindContext` связывает контекст поддерева с прямым свойством текущей ViewModel.
Поле и список используют существующие двусторонние и ключевые привязки. На срок
подключения отслеживаются как замена родителя, так и уведомления о смене
свойства. Для `blockInputUntilUpdated: true` рантайм блокирует ввод до применения
актуального контекста, сохраняя фокус на сохранённом контроле.

На `1.2612.10.1-alpha` независимая форма прошла напрямую на Skia Raster и через
Hosting/OpenGL. В обоих хостах один `Form.dll` сохранил строку, редактор и фокус
при смене моделей, поглотил старый клик и клавиатурный ввод и направил новый
ввод в новый черновик. Проверены пустой контекст, снятие подписок при замене
или отсоединении с ожидающей работой и восстановление при повторном подключении.
[Отчёт пакетной формы](../../TestResults/AlloyPackages/UIA6-NestedTextureContext-1.2612.10.1/summary.json) ·
[Инспектор Aether](../engine/HISTORY.md#editor-texture-fluent-context-2026-12-10).

В Release прошли 1453 теста Alloy и 247 тестов Hosting, без падений и пропусков.
[TRX Alloy](../../TestResults/UIA6-NestedTextureContext-1.2612.10.1/Release/TrueMoon.Alloy.Tests.trx) ·
[TRX Hosting](../../TestResults/UIA6-NestedTextureContext-1.2612.10.1/Release/TrueMoon.Alloy.Hosting.Tests.trx).

<a id="uia6-text-history-key"></a>
## 2026-12-08 UTC — сброс истории ввода по ключу

`WithHistoryResetOnChange` подписывает `TextBox` и `RichTextEditor` на
текущий контекст и свойства, от которых зависит ключ правки. Смена экземпляра
модели или ключа очищает обе ветви локальной истории. При равном ключе в той же
модели история сохраняется. Сброс сохраняет текст, документ rich text,
выделение и фокус.

Имя и RGB материала используют эту привязку с `SelectedMaterialId`.
Проверки Aether охватывают одинаковый черновик при смене модели и перестановку
строк в том же каталоге. [Результаты Aether](../engine/HISTORY.md#editor-material-history-key-2026-12-08).

В Release на `1.2612.8.1-alpha` прошли 1453 теста Alloy.
`TextHistoryResetsOnKeyChangeWithinTheSameContext` проверяет сохранение
истории при равном ключе и её сброс при смене ключа в той же модели.
[TRX Alloy](../../TestResults/UIA6-MaterialHistoryKey-1.2612.8.1-final/Alloy/alloy-release.trx).

<a id="uia6-bind-items-input"></a>
## 2026-12-06 UTC — защита ввода при обновлении BindItems

Fluent-привязка `BindItems` принимает `blockInputUntilUpdated: true` для
списков из текущего `DataContext`. Пока представление отстаёт от источника,
Argentis блокирует маршрутизацию в этот список и поглощает клик в его области.
Совпадающий ключ сохраняет строку и фокус. После отсоединения отложенное
обновление теряет силу, а повторное подключение применяет актуальный список.

Девять пакетов `1.2612.6.6-alpha` прошли профиль `-SessionFormOnly`.
Одна сборка формы прошла `VerifyBlockedItems` напрямую на Skia Raster и через
Hosting в окне OpenGL. Сценарий проверяет несколько замен модели до обновления,
клик и Enter по старой строке, сохранение экземпляра и фокуса, действие в новой
модели и отсоединение с ожидающим обновлением. Оба процесса подтвердили
актуальный текст и однократное действие после переподключения.
[Пакетный отчёт](../../TestResults/AlloyPackages/UIA6-BindItemsInput-1.2612.6.6/summary.json).

В Release прошли 1452 теста Alloy, 247 Hosting и 1825 Editor.
[Alloy TRX](../../TestResults/UIA6-BindItemsInput-1.2612.6.6/Alloy/alloy-release.trx) ·
[Hosting TRX](../../TestResults/UIA6-BindItemsInput-1.2612.6.6/Hosting/hosting-release.trx) ·
[Интеграция Aether](../engine/HISTORY.md#editor-component-choices-bind-items-2026-12-06).

<a id="skia-41590-check-coverage-delivery-2026-12-05"></a>
## 2026-12-05 UTC — проверка поставки SkiaSharp и сглаживания галочек

На `1.2612.5.5-alpha` согласованы SkiaSharp `4.159.0`, его управляемые
зависимости и расширенная Windows x64 DLL. SHA-256 DLL совпал с записью
сборки. В Release прошли 1438 тестов Alloy и 1807 тестов Editor.

Vulkan interop подтвердил 36 внешних композиций на 18 заимствованных
изображениях. SettingsSquare прошёл 90 сравнений между текущими Raster,
OpenGL и Vulkan на масштабах 1.0, 1.5 и 2.0. В обеих проверках Vulkan
Validation сообщил 0 ошибок и 0 предупреждений, включая освобождение ресурсов.
Штатный golden-прогон остановился до сравнения изображений, поскольку
manifest закрепляет SHA-256 прежней DLL. Все 31 файл эталона сохранены.

[TRX Alloy](../../TestResults/AlloySkiaDelivery-1.2612.5.5/alloy-release.trx) ·
[TRX Editor](../../TestResults/AlloySkiaDelivery-1.2612.5.5/editor-release.trx) ·
[Vulkan interop](../../TestResults/AlloySkiaDelivery-1.2612.5.5/interop-compose.log) ·
[Сравнение бэкендов](../../TestResults/AlloySkiaDelivery-1.2612.5.5/CurrentBackends/report.json) ·
[Штатный golden-прогон](../../TestResults/AlloySkiaDelivery-1.2612.5.5/stored-golden.log).

<a id="ui-dependency-refresh-2026-12-05"></a>
## 2026-12-05 UTC — обновление зависимостей UI и проверок

На `1.2612.5.1-alpha` обновлены `Topten.RichTextKit` до `0.7.177`,
`xunit.runner.visualstudio` до `4.0.2` и `Microsoft.Extensions.TimeProvider.Testing`
в независимой форме до `11.0.1`. По каталогу NuGet актуальная стабильная
версия SkiaSharp — `4.159.0` и она используется в обеих сборках формы.

Прошли 1438 Release-тестов Alloy и пакетный `SessionForm` напрямую и через
Hosting. Графы обоих потребителей подтвердили RichTextKit `0.7.177` и
FakeTimeProvider `11.0.1`. [TRX](../../TestResults/InspectorGeneratedRoles-1.2612.5.1/alloy-release.trx) ·
[Пакетный отчёт](../../TestResults/AlloyPackages/InspectorDependencyRefresh-1.2612.5.1/summary.json).

Для слияния в `main` обновления проверены на отдельном снимке
`1.2612.5.4-alpha` со SkiaSharp `4.158.0` из `main`. Прошли 1807 Release-тестов
Editor, 1438 тестов Alloy и пакетная форма напрямую и через Hosting.
[TRX Editor](../../TestResults/InspectorMain-1.2612.5.4/Final/editor-release.trx) ·
[TRX Alloy](../../TestResults/InspectorMain-1.2612.5.4/Final/alloy-release.trx) ·
[Пакетный отчёт](../../TestResults/InspectorMain-1.2612.5.4/snapshot/TestResults/AlloyPackages/MainDependencyRefresh-1.2612.5.4-final/summary.json).

<a id="uia6-semantic-id-from-key-2026-12-04"></a>
## 04.12.2026 UTC — Общий API адресов SemanticId

`UiSemanticId.Create(prefix, key)` используется в Editor, его тестах и
smoke. Допустимые адреса до 128 символов сохраняют формат `prefix.key`.
Для других ключей используется прежний формат `prefix-encoded.<SHA-256>`
с хешем байтов UTF-16. При повторяющихся именах полей Editor включает в
ключ номер вхождения.

На `1.2612.4.47-alpha` прошли 1438 Release-тестов Alloy и 1805 Release-тестов
редактора. Сверены адрес на пределе длины, прежние хеши кириллических и длинных
ключей, разные адреса для повторяющихся имён и выбор сущностей по таким
адресам. Штатный оконный `--smoke` прошёл с нулевыми счётчиками ресурсов.
[TRX Alloy](../../TestResults/UiSemanticId-1.2612.4.47/Test/TrueMoon.Alloy.Tests.trx) · [TRX редактора](../../TestResults/UiSemanticId-1.2612.4.47/Test/editor-release-final.trx) · [Отчёт smoke](../../TestResults/UiSemanticId-1.2612.4.47/Smoke/report.json).

<a id="uia6-reveal-panel"></a>
## 04.12.2026 UTC — Раскрытие контейнера в Argentis

`RevealPanel` ведёт прозрачность и сдвиг через `UiTransition`. При закрытии слой остаётся видимым и перекрывает указатель до конца затухания. Ввод в содержимое блокируется сразу, а сессия снимает фокус и захват при следующей маршрутизации или обновлении. Привязанное состояние доступности дочерних контролов сохраняется. Закрытие завершает восстановление фокуса для поля, а временная блокировка при обновлении дерева по-прежнему позволяет дождаться замены поля.

`BindIsOpen` задаёт начальное состояние до подключения и следит за заменой модели. Пустой контекст закрывает контейнер. `RevealBinding_InitializesBeforeAttachmentAndFollowsTheCurrentContext` проверяет штатный контейнер в компоновке с текущим `DataContext`, включая `ReduceMotion`. На `1.2612.4.25-alpha` прошли 354 целевых Release-теста Alloy. [TRX Alloy](../../TestResults/ArgentisRevealPanel-1.2612.4.25/Alloy/alloy-release.trx) · [Aether](../engine/HISTORY.md#editor-argentis-reveal-panel-2026-12-04).

В изолированной копии для публикации на `1.2612.4.26-alpha` прошли 354 целевых Release-теста Alloy. [TRX Alloy](../../TestResults/ArgentisRevealPanel-Publish-1.2612.4.26/Alloy/alloy-release.trx).

<a id="uia6-fluent-overlay-interface"></a>
## 04.12.2026 UTC — Интерфейс popup и освобождение отсоединённого слоя

`MenuBar` и `MenuBarArguments` заимствуют `IOverlayHost`. Меню подписывается на закрытие popup и состояние подключения хоста, обновляет якорь и освобождает владельца через интерфейс. Сессия освобождает popup отсоединённого слоя на следующем обновлении или при закрытии сессии. Переиспользуемый слой остаётся собственностью дерева.

В `ContextualMenuFindsNearestOverlayAgainAfterMovingAndAllowsExplicitOverride` проверены автоматический поиск нового хоста и явная маршрутизация через отдельную реализацию `IOverlayHost`. В Release прошли 138 целевых тестов Alloy на `1.2612.4.21-alpha`. Независимая форма находит слой для меню по дереву и обращается к нему через `IOverlayHost`. Она прошла напрямую через Skia и в Hosting/OpenGL на девяти свежих пакетах. [TRX Alloy](../../TestResults/FluentEditorOverlay-1.2612.4.21/Alloy/alloy-release.trx) · [Пакетная форма](../../TestResults/AlloyPackages/FluentEditorOverlay-1.2612.4.21-final/summary.json) · [Aether](../engine/HISTORY.md#editor-fluent-overlay-host-2026-12-04).

В изолированной копии для публикации на `1.2612.4.23-alpha` прошли 138 целевых Release-тестов Alloy. Независимая форма из девяти свежих пакетов повторно прошла напрямую через Skia и в Hosting/OpenGL. [TRX Alloy](../../TestResults/FluentEditorOverlay-Publish-1.2612.4.23/Alloy/alloy-release.trx) · [Пакетная форма](../../TestResults/FluentEditorOverlay-Publish-1.2612.4.23/SessionForm/summary.json).

<a id="uia6-input-block"></a>
## 04.12.2026 UTC — Блокировка ввода под интерактивным слоем

`WithInputBlock(target)` исключает поддерево из маршрутизации своей сессии, пока слой виден. Для `OverlayHost` учитываются интерактивные popup. Параметр `whileDismissalIsActive` связывает блокировку встроенной панели с её `WithDismissal`. Владелец фокуса и захвата получает один вызов отмены. Снимок семантики отражает недоступность цели, пока она заблокирована.

На девяти свежих пакетах `1.2612.4.18-alpha` одна независимая форма прошла напрямую через Skia и в двух окнах Hosting/OpenGL. `VerifyInputBlock` проверил число отмен и завершений захвата, внешний клик по цели при открытом popup и встроенной панели, работу жеста при видимой подсказке и доступность жеста во втором окне. Первый запуск Hosting истёк после этапа успешного сохранения, до проверки блокировки. Повторный запуск прошёл целиком. [Отчёт обоих хостов](../../TestResults/AlloyPackages/UIA6-InputBlock-1.2612.4.18-retry/summary.json).

В Release прошли 138 целевых тестов Alloy для ввода, семантики, подсказок и оконных слоёв. [TRX Alloy](../../TestResults/UIA6-InputBlock-1.2612.4.18/Alloy/alloy-release.trx) · [Проверки Aether](../engine/HISTORY.md#editor-viewport-input-block-2026-12-04).

Перед публикацией в изолированной копии с изменениями этой задачи снова собраны девять пакетов `1.2612.4.19-alpha`. Та же независимая форма прошла напрямую через Skia и в двух окнах Hosting/OpenGL. Прошли также 138 целевых Release-тестов Alloy. [Отчёт пакетной формы](../../TestResults/UIA6-InputBlock-Publish-1.2612.4.19/SessionForm/summary.json) · [TRX Alloy](../../TestResults/UIA6-InputBlock-Publish-1.2612.4.19/Alloy/alloy-release.trx).

<a id="uia1f4a-local-fluent-setters"></a>
## 03.12.2026 UTC — Fluent-сеттеры локальных контролов

При включённом `ArgentisGenerateLocalFluentSetters` генератор применяет правила `UiProperty<T>` к исходникам проекта. Допускаются публичные и внутренние контролы без параметров типа, объявленные на верхнем уровне. Расширения для контрола и его типизированной Fluent-цепочки генерируются с доступом `internal` в пространстве имён контрола. Сборка Argentis по-прежнему генерирует прежний публичный API. У обычных потребителей пакета локальная генерация выключена.

Два сценария Roslyn проверяют одну и ту же сборку-потребителя со ссылкой на Argentis. При включённой настройке оба вызова `.IsOpen(false)` компилируются. При выключенной настройке исходник сеттера отсутствует. Прикладная проверка записана в [истории редактора](../engine/HISTORY.md#editor-local-fluent-setters-2026-12-03).

В изолированной копии коммита на `1.2612.3.25-alpha` прошли 64 теста генератора в Release/net11.0. Провели `RunPackageSmoke.ps1 -ViewCompositionOnly` со свежими девятью пакетами. Прошли все 6 независимых Debug-сценариев с Raster и OpenGL, Cobalt и Microsoft DI. Отчёты `argentis-generator.trx` и `package-summary.json` сохранены в `TestResults/FluentSetterDelivery-20261203/verified/`.

<a id="uia1f4a-automatic-fluent-setters"></a>
## 03.12.2026 UTC — Автоматические Fluent-сеттеры из UiProperty

`FluentSetterGenerator` находит тонкие публичные CLR-обёртки одного `UiProperty<T>` в исходниках Argentis. Он генерирует C#-расширение для контрола и его типизированной цепочки с моделью. Рукописные расширения и служебные свойства указаны в одном списке исключений. `AccessibleName`, `MinWidth` и `ReorderEnabled` сохраняют свои объявления в `ElementExtensions`. В заголовке Aether часть `BrandIcon` получает размер знака, доступное имя и роль `Caption` через эти Fluent-сеттеры.

В Release на SDK 11.0.100 прошли 62 теста `TrueMoon.Argentis.Generator.Tests` и 85 тестов `TrueMoon.Aether.Editor.Tests` с фильтром `FullyQualifiedName~EditorHeader|FullyQualifiedName~EditorOverlayHeader`. Профиль `RunPackageSmoke.ps1 -ViewCompositionOnly` на свежих девяти пакетах прошёл 6/6 сценариев в Debug на Raster и OpenGL с Cobalt и Microsoft DI. Пакетный View проверяет размер иконки и её области, доступное имя, роль окна и доступность прежних Fluent-методов.

Проверки прошли сначала на `1.2612.3.20-alpha`, затем на общей версии `1.2612.3.21-alpha`. Отчёты итогового прогона находятся в `TestResults/FluentSetter-20261203-final/` и `TestResults/AlloyPackages/fluent-setters-20261203-final/summary.json`.

<a id="settings-square-checkmark-coverage"></a>
## 02.12.2026 UTC — Общее сглаживание галочек в Skia

На `1.2612.2.23-alpha` Skia вычисляет покрытие прежнего векторного контура `UiSymbol.Check` на растровой поверхности с учётом дробной позиции в физических пикселях. Raster, OpenGL и Vulkan используют полученную альфа-маску в исходном размере с цветом контрола. GPU загружает покрытие без дополнительной интерполяции. Ресурсы поверхности переиспользуют до 16 масок по контуру, масштабу и дробной позиции. Контуры размером более 128 физических пикселей с учётом полей и трансформации с поворотом или наклоном сохраняют обычную векторную отрисовку.

Release, SkiaSharp `4.159.0`, Windows x64. SettingsSquare между текущими бэкендами прошёл 30/30 на каждом масштабе 1.0, 1.5 и 2.0. На 1.0 до правки проходило 12/30. В областях двух галочек начального тёмного кадра при трёх масштабах у каждого бэкенда совпали все каналы RGBA. От 28 до 59 пикселей на галочку имели промежуточное покрытие. Все 30 растровых PNG совпали побайтно с растровыми кадрами до правки, а Vulkan validation завершился с 0 ошибками и 0 предупреждениями. В Release прошли 1429 тестов Alloy.

Обычный запуск со штатным manifest останавливается на проверке SHA-256 нативной DLL, поскольку в нём закреплена прежняя сборка. Сохранённые PNG отдельно сравнили с кадрами до и после правки через тот же `PixelDifference` и прежние правила для Raster/GPU. В обеих сериях прошло 0/90 сравнений с историческими PNG. Например, на начальном тёмном кадре на масштабе 1.0 остались те же 877 растровых пикселей за допуском в строках 700–749 списка. SHA-256 всех 31 файлов эталона сохранены.

Артефакты лежат в `TestResults/SettingsSquare-CheckCoverage/`. В `capture/report.json` записана матрица текущих бэкендов, в `check-coverage-summary.json` — сверка пикселей галочек и SHA-256, в `before-pixels.json` и `after-pixels.json` — сравнения с историческими PNG. Отчёт тестов — `tests/alloy-release.trx`.

<a id="settings-square-checkmark-aa"></a>
## 02.12.2026 — Причина расхождений Raster и GPU в SettingsSquare

Повторили Release-прогон на SkiaSharp `4.158.0` и `4.159.0` с соответствующими расширенными Windows x64 DLL. Все 90 PNG побайтно совпали между версиями. В обеих прошли 72 из 90 сравнений при неизменных допусках. Те же 18 отказов при масштабе 1.0 затронули Raster ↔ OpenGL и Raster ↔ Vulkan. OpenGL ↔ Vulkan прошёл во всех 30 парах. Код завершения обоих прогонов `-532462766` соответствует отказу golden gate. Журналы сообщили 0 ошибок и 0 предупреждений Vulkan validation, включая teardown. SHA-256 всех 31 файла штатного SettingsSquare, включая manifest, совпал до и после проверки.

В отдельной копии Release probe на `4.158.0` контрольный запуск воспроизвёл те же кадры и метрики. Позволили пропустить только одну операцию рисования за запуск, сохранив раскладку, сценарий, readback и правила сравнения.

| Диагностический вариант | Прошло |
| --- | ---: |
| Обычная отрисовка | 72/90 |
| Пропущен обычный текст | 72/90 |
| Пропущен только векторный штрих `UiSymbol.Check` | 90/90 |
| Сглаживание отключено только у `UiSymbol.Check` | 90/90 |

Все отказы вызваны разным покрытием края одного и того же векторного штриха на CPU Raster и GPU. Это галочки «Ввод включён» и «Получать уведомления». [Контур](../../TrueMoon.Argentis/Painting/UiSymbols.cs) имеет ширину 2.8 единицы из 24 и рисуется в области 10×10, то есть около 1.17 физического пикселя на масштабе 1.0. На точке `(378,103)` канала R GPU даёт 255 при максимуме 223 в окрестности 3×3 растра. Разница 32 превышает допуск 24. На точке `(44,234)` сравнение в обратную сторону даёт 232 для растра при максимуме 197 в окрестности GPU. Отключение сглаживания было диагностической проверкой. В рабочий рендерер и golden policy изменений не внесено.

SHA-256 кадров, координаты, RGB и сравнение соседств сохранены в `TestResults/SettingsSquare-SkiaA-B-20261202/comparison.json`. Там же исходник диагностической копии, скрипт `Inspect-Captures.ps1`, PNG, исходные отчёты и журналы каждого запуска.

<a id="skiasharp-testing-settings-square"></a>
## 02.12.2026 — SkiaSharp.Testing на SettingsSquare

На `1.2612.2.22-alpha` Release probe снял 90 кадров SettingsSquare. Для каждого из десяти состояний и трёх масштабов сравнили пары Raster/OpenGL, Raster/Vulkan и OpenGL/Vulkan. Прогон с `--record-golden` использовал пустой локальный каталог кандидатов. В штатной проверке прошло 72 из 90 пар. На масштабе 1.0 в 18 парах Raster/GPU осталось по 1–5 пикселей вне пространственного допуска. Все 30 пар OpenGL/Vulkan прошли. Vulkan validation в журнале сообщил 0 ошибок и 0 предупреждений, включая teardown. Сводный флаг validation в отчёте равен `false`, потому что golden gate завершился ошибкой. [Разбор пикселей за допуском](#settings-square-checkmark-aa).

Оба сравнивателя получили одни и те же PNG как premultiplied RGBA8888. При допуске 2 по всем каналам без масок совпали решения, количество пикселей за допуском, максимальная разница и нормализованная средняя абсолютная ошибка. Повторный запуск штатного `PixelDifference` по PNG воспроизвёл весь набор метрик исходного прогона для каждой пары. Строгий режим и маска допуска 24 на краях эталона с отдельной проверкой alpha отклонили все 60 пар Raster/GPU. Это включает 42 пары, принятые штатным симметричным допуском.

Контрольные изменения внесены в копию начального растра при масштабе 1.0. Оба строгих сравнения приняли дельту 2 и обнаружили дельту 3 на одном пикселе. Оба обнаружили перекраску 576 пикселей поля, перекраску 25 пикселей рамки, изменение alpha у 144 пикселей и стирание отметки checkbox. `IgnoreMask` скрыл перекраску поля целиком, включая вклад в исходную среднюю ошибку. Маска краёв и штатный пространственный допуск пропустили перекраску рамки. Глобальный допуск 24 также пропустил изменение alpha. Стирание отметки и сравнение состояния Error с начальным кадром обнаружили все проверенные допуски без исключения пикселей.

Исходник локального прогона, SHA-256 кадров, координаты несовпадений, метрики, PNG и журнал находятся в `TestResults/SkiaSharpTesting-SettingsSquare-20261202/`. Для повторного сравнения сохранённых кадров запустить из `src`:

```powershell
$evidence = 'TestResults/SkiaSharpTesting-SettingsSquare-20261202'
dotnet run --project "$evidence/Comparison.csproj" --configuration Release -- $evidence
```

Пакет подключён только к локальному проекту сравнения. Политика допуска, зависимости Alloy и эталоны репозитория не менялись. [Описание API SkiaSharp.Testing](https://github.com/mono/SkiaSharp/pull/5293).

<a id="skiasharp-41590-2026-12-02"></a>
## 02.12.2026 — SkiaSharp 4.159.0 и Windows x64 DLL

На `1.2612.2.22-alpha` обновлены пакет SkiaSharp и расширенная `libSkiaSharp.dll`. Подпись NuGet проверена, commit из nuspec совпадает с тегом `ba5e49b756852a9038d9cec881b4f02f90a954f9`. Skia gitlink — `b2cfee470d3dd16c94fdc84e68184795aead852e`. Сборка прошла все 1481 цели с MSVC 14.52.37025, Windows SDK 10.0.26100.0 и Ninja 1.13.2. SHA-256 DLL совпал с [манифестом](../../TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.build.json) и опубликованным локальным Release probe. [Официальный релиз](https://github.com/mono/SkiaSharp/releases/tag/v4.159.0).

Рендерер явно выбирает `SkiaSharp.HarfBuzz` и `SkiaSharp.NativeAssets.Linux` версии `4.159.0`, поскольку RichTextKit 0.6.175 транзитивно запрашивает `4.153.1`. Linux native assets HarfBuzzSharp согласованы с `15.0.0.100` из нового пакета привязок. Нативные проверки выполнены на Windows x64, Linux проверен по графу пакетов.

Release probe проверил Vulkan ABI v1, 18 внешних чтений VkImage и 36 GPU-композиций. Сравнение Raster, OpenGL и Vulkan прошло на трёх viewport. Профиль `--control-glass` сохранил 18 снимков и 12 сравнений. Vulkan validation во всех проверках дал 0 ошибок и 0 предупреждений, включая освобождение ресурсов. Журналы и снимки находятся в `TestResults/SkiaSharp41590-20261202/`.

Для Alloy применимы исправления выборки на краях текстур Ganesh, глифов, ключей кеша фильтров и завершения submission callbacks при teardown. `SkiaSharp.Testing` даёт маски, допуски и изображения различий, поэтому его можно оценить рядом с текущим `PixelDifference` на golden-кадрах. `SKMesh` подходит для отдельных GPU-оверлеев. Для общих контролов потребуется совместимое поведение Raster, где этот API не рисует. [Описание изменений m159](https://mono.github.io/SkiaSharp/docs/releases/4.159.0.html).

На итоговом графе в Release прошли 1429 тестов Alloy, 247 Hosting, 1760 Editor, 33 Player и 16 тестов импорта моделей Aether. Отчёты сохранены в `TestResults/SkiaSharp41590-20261202/final-tests/`. Предварительный полный прогон Aether остановлен до завершения при согласовании зависимостей рендерера.

Девять пакетов `1.2612.2.22-alpha` прошли 36 Hosted-прогонов и четыре прямых прогона независимых потребителей. Ожидаемый отказ сборки без анализатора подтвердился. DLL в пакете рендерера совпала по SHA-256 с DLL в репозитории. Граф опубликованного локально probe подтвердил SkiaSharp `4.159.0` и HarfBuzzSharp `15.0.0.100`. Повтор ABI, Vulkan interop, композиции и `--control-glass` на итоговом графе прошёл. Сводка пакетов и локальный feed находятся в `TestResults/AlloyPackages/SkiaSharp41590-20261202/`.

<a id="uia6-inline-dismissal"></a>
## UIA6. Закрытие встроенной панели — 02.12.2026

На `1.2612.2.21-alpha` `WithDismissal` задаёт действие закрытия и необязательные предикаты актуальности и доступности. Сессия обрабатывает Escape и нажатие снаружи для активной панели. Нажатие снаружи не передаётся фоновому контролу. Вложенный модальный диалог получает Escape первым и сохраняет панель открытой при внешнем клике. [Проверки компактной панели Aether](../engine/HISTORY.md#editor-document-tools-dismissal).

В Release прошли 1429 тестов Alloy и 247 Hosting. Отчёты `alloy-release.trx` и `hosting-release.trx` сохранены в `TestResults/UIA6-CompactDocumentDismissal-1.2612.2.21/`.

<a id="uia6-tree-context-menu"></a>
## UIA6. Контекстное меню дерева — 02.12.2026

На `1.2612.2.20-alpha` `WithContextMenu` принимает фабрику действий с ID выбранной строки и необязательный ключ актуальности. Правый клик выбирает строку с учётом клипа предков. Shift+F10 открывает меню выбранной строки. Меню использует внешний overlay текущего окна. Смена выбора, модели или ключа закрывает меню и блокирует команды старого контекста. По Escape фокус возвращается в дерево. [Проверки иерархии](../engine/HISTORY.md#editor-hierarchy-context-menu).

В Release прошли 1429 тестов Alloy и 247 Hosting. Отчёты `alloy-release.trx` и `hosting-release.trx` сохранены в `TestResults/UIA6-TreeContextMenu-1.2612.2.20/`.

<a id="uia6-modeless-popup"></a>
## UIA6. Немодальный popup — 02.12.2026

На `1.2612.2.19-alpha` кнопка объявляет фабрику в `WithPopup` и при необходимости резервную цель. Popup задаёт предпочтительные начальные цели через `WithPopupFocus`. Хост владеет созданным деревом, обновляет положение по якорю, закрывает popup по Escape и возвращает фокус. Tab закрывает popup и продолжает обычную навигацию. При скрытии якоря используется резервная цель, а при отсоединении якоря popup освобождается без перевода фокуса. Открытая View с совпадающим типом контекста следует за текущей моделью.

`VerifyModelessPopup` прошёл с одной сборкой формы из девяти свежих пакетов напрямую через Skia и в окне Hosting/OpenGL. В обоих процессах проверены начальный фокус, Escape, Tab, скрытие кнопки и её отсоединение, а также освобождение каждого закрытого дерева. Отчёт `summary.json` и журналы `run-direct.stdout.log` и `run-hosted.stdout.log` сохранены в `TestResults/AlloyPackages/UIA6-ModelessPopup-1.2612.2.19-verify/`.

В промежуточном повторе Hosting остановился по тайм-ауту между проверкой диалога и завершением более раннего сценария анимации меню. Следующий полный прогон на том же коде прошёл в обоих хостах.

В Release на `net11.0` прошли 1429 тестов Alloy и 247 Hosting. Отчёты `alloy-release.trx` и `hosting-release.trx` сохранены в `TestResults/UIA6-ModelessPopup-Aether-1.2612.2.19/`. [Интеграция Aether](../engine/HISTORY.md#editor-status-modeless-popup).

<a id="uia6-delivery-1-2612-2-18"></a>
## UIA6. Проверка перед публикацией изменений — 02.12.2026

На `1.2612.2.18-alpha` последовательно прошли полные наборы Release на `net11.0`: 1429 тестов Alloy, 247 Hosting и 1755 Editor. В набор Editor входят [проверки семантического ввода в меню заголовка](../engine/HISTORY.md#editor-semantic-header-menu) и [проверка сохранения после замены модели](../engine/HISTORY.md#editor-semantic-header-save).

Отчёты `alloy-release.trx`, `hosting-release.trx` и `editor-release.trx` сохранены в `TestResults/UIA6-Delivery-1.2612.2.18/`.

<a id="uia6-window-refresh-queue"></a>
## UIA6. Очередь обновлений окна Argentis — 02.12.2026

На `1.2612.2.14-alpha` `CreateRefreshQueue` создаёт заимствующую элемент окна очередь `IUiRefreshQueue`. Она принимает запросы с любого потока и держит последнее ожидающее действие. При повторном подключении использует новый диспетчер, при освобождении удаляет подписку и отбрасывает работу.

Фабрика заголовка Aether получает элемент окна и передаёт модели `Post` от Argentis. Штатный хост передаёт строку заголовка, которая остаётся в дереве при снятии View. Тесты подтвердили обновление `Caption` и доступности сохранения без View, сохранение ожидающего обновления через detach/attach, сохранение контролов после возврата заголовка, снятие подписок модели и очистку очереди при отказе фабрики. Тесты Alloy подтвердили одну запись в очередь ёмкостью один, доставку последнего действия в новую сессию и освобождение подписки очереди при живом элементе.

В Release прошли 1429 тестов Alloy, 247 Hosting и 1752 Editor. Проект `ManualTests/AlloyVulkanTest` собран в Release. Отчёты `alloy-release.trx`, `hosting-release.trx`, `editor-release.trx` и лог сборки сохранены в `TestResults/UIA6-WindowRefreshQueue-1.2612.2.14/`.

<a id="uia6-contextual-overlay-host"></a>
## UIA6. Контекстный overlay-хост меню — 02.12.2026

На `1.2612.2.13-alpha` `ui.MenuBar().BindGroups(...)` строит группы до первого обновления, а Argentis при подключении выбирает ближайший `OverlayHost`. Для заголовка рамки доступен хост на пути единственного содержимого `WindowFrame.Content`. При отсоединении меню снимает подписку и скрывает старый popup, который освобождается при ближайшем проходе хоста. Явная перегрузка `MenuBar(overlays, groups)` осталась доступна. Подключённый специализированный контрол может получить заимствованный `IOverlayHost` через `OverlayHost.FindFor(owner)`.

`ContextualMenuFindsNearestOverlayAgainAfterMovingAndAllowsExplicitOverride` проверил два вложенных слоя, повторное подключение в той же сессии, освобождение предыдущего popup, ручной выбор внешнего слоя и возврат фокуса. `HostedMenuBindsGroupsAndFindsTheOverlayThroughWindowContent` открыл меню из заголовка до первого `Update` и подтвердил закрытие по Escape. В Aether штатная фабрика окна включает контекстный режим заголовка, а существующий overlay остаётся источником диспетчера уведомлений модели. Тесты редактора покрыли два независимых окна, использование слоя из содержимого окна и сочетания сохранения.

Промежуточные прогоны выявили сворачивание при закрытии соседнего popup и отсутствие начальных групп до первого обновления. Подписку перевели на срок подключения меню, а начальный снимок применили при сборке. Итоговый Release прошёл на 1427 тестах Alloy, 247 тестах Hosting и 1752 тестах Editor. Отчёты `alloy-verified.trx`, `hosting-verified.trx` и `editor-verified.trx` сохранены в `TestResults/UIA6-ContextualOverlayHost-1.2612.2.13/`.

<a id="uia6-window-input-menus"></a>
## UIA6. Закрытие меню при оконной команде — 02.12.2026

На `1.2612.2.12-alpha` перегрузка `OnWindowInput` принимает предварительный обработчик и селектор отложенного действия `afterClosingMenus`. Рантайм закрывает открытые и сворачивает раскрытые меню текущей сессии перед действием. Popup восстанавливает фокус по своим правилам. Фокус с заголовка раскрытого меню без popup возвращается на кнопку «Меню».

`WindowInputDismissesMenusBeforeTheSelectedActionInThatWindowOnly` проверил порядок закрытия, обработанный preview, отсутствие совпадения и изоляцию двух сессий. В Aether оконный `Ctrl+S` срабатывает один раз без фокуса, после закрытия popup и после сворачивания меню, раскрытого через F10. Сохранение из диалога и ввод при переименовании прошли в полном наборе.

В Release прошли 120 целевых тестов Alloy, все 1426 тестов Alloy и все 1752 теста редактора. Отчёты `alloy-focused.trx`, `alloy-release.trx` и `editor-release.trx` сохранены в `TestResults/UIA6-WindowInputMenus-1.2612.2.12/`.

<a id="uia6-standard-text-caption"></a>
## UIA6. Многоточие и вертикальное центрирование Text — 02.12.2026

На `1.2612.2.10-alpha` однострочный `Text` сокращает отображаемое значение через `Ellipsis()` и центрирует строку через `CenterTextVertically()`. Центр вычисляется по замеру `Hg` в текущем шрифте. Aether использует штатный презентер и сохраняет тип части `Caption` как `Text`, полный текст, подсказку и доступное имя.

`SingleLineEllipsisAndVerticalCenteringUsePaddedBoundsIndependently` проверил четыре комбинации настроек. Тесты `CaptionEllipsis` проверили ширины 6, 7, 21 и 28, целостность суррогатной пары, полный текст подсказки и положение базовой линии при смене строки. В Release прошли 80 тестов заголовка, 1425 тестов Alloy и 1751 тест редактора. В первом полном прогоне редактора упал `ProjectStartup_CopiesOptionsAndUsesSharedDocumentSaveAndClosePolicy` на проверке состояния документа перед сохранением. Оба варианта прошли при отдельном повторе, затем прошёл полный повтор. Отчёты `header.trx`, `alloy.trx`, `startup-retry.trx` и `editor-final.trx` лежат в `TestResults/UIA6-StandardTextCaption-1.2612.2.10/`.

<a id="uia6-passive-icon"></a>
## UIA6. Пассивный контрол Icon — 02.12.2026

На `1.2612.2.9-alpha` `ui.Icon(UiSymbol)` создаёт пассивный контрол через фабрику сессии. Штатный презентер вписывает и центрирует знак в доступной области. Aether использует его для знака TrueMoon вместо специализированного элемента и презентера. Публичный тип части `BrandIcon` остаётся `Element`.

`PassiveIconUsesStockGlyphAndLeavesItsOuterAreaTransparent` проверил растровый результат Skia и прохождение ввода. `BrandIcon_PrecedesMenuAndKeepsCaptionRegionAcrossThemes` проверил область 28×32, знак размером 20, доступное имя и нативную роль Caption при смене темы. В Release прошли 79 тестов заголовка и 1421 тест Alloy. Отчёты `header.trx` и `alloy-final.trx` лежат в `TestResults/UIA6-PassiveIcon-1.2612.2.9/`.

<a id="uia6-gestures"></a>
## UIA6. Общие сочетания клавиш Argentis — 02.12.2026

На `1.2612.2.7-alpha` `Gestures` предоставляет стандартные значения `UiKeyGesture` для истории, буфера обмена, выделения и сохранения. `TextBox`, `RichTextEditor` и заголовок Aether используют эти значения. Применение черновика и закрытие документа остаются в `EditorGestures`.

`UndoAndRedoAliasesUseLocalEditorHistory` подтвердил в обоих текстовых редакторах Ctrl+Z и все варианты Redo — Ctrl+Y, Ctrl+Shift+Y и Ctrl+Shift+Z. `ClipboardGesturesAcceptAdditionalShiftInBothEditors` подтвердил выделение, копирование, вырезание и вставку с дополнительным Shift. Сочетания проверены через маршрутизацию ввода в сессии Skia. В Aether прошли проверки истории заголовка, оконного сохранения и применения черновика. Полные прогоны Release прошли для Alloy (1420) и редактора (1749). Отчёты `alloy-final.trx` и `editor.trx` лежат в `TestResults/UIA6-Gestures-1.2612.2.7/`.

<a id="uia6-title-bar-activity"></a>
## UIA6. Активность оконного заголовка от меню — 02.12.2026

На `1.2612.2.6-alpha` меню объявляет `WithTitleBarActivity()`. `WindowTitleBar` учитывает раскрытое меню или его открытый popup вместе с фокусом и указателем. Из заголовка Aether удалена ручная реализация `KeepsTitleBarActive`.

`FluentMenuControlsOverlayTitleActivityWhilePopupHasFocus` проверил раскрытие с декларацией, исходное поведение меню без декларации и отсутствие ожидающих кадров после закрытия и перевода фокуса в рабочую область. `FileMenuKeepsFrostedHeaderActiveUntilItClosesAndFocusLeaves` проверил тот же цикл в Aether, открытие запроса файла и сохранение геометрии рабочей области. В Release прошли 1416 тестов Alloy и 1749 тестов редактора. Отчёты `alloy.trx` и `editor.trx` лежат в `TestResults/UIA6-TitleBarActivity-1.2612.2.6/`.

<a id="uia6-header-bindings"></a>
## UIA6. Fluent-привязки заголовка — 02.12.2026

На `1.2612.2.4-alpha` односторонний Fluent `Bind` принимает явный `fallback` для присоединённого контрола с пустым `DataContext`. Заголовок использует эту возможность для текста, доступных имён и подсказок. Иконки и команды привязаны к действиям текущей модели.

`FluentBindingAppliesExplicitFallbackOnNullAndFencesQueuedUpdates` проверил исходный пустой контекст, подстановку строки и явного null, отключение старого источника и отбрасывание его ожидающего уведомления. `ReplacingDataContextSwitchesMenuCommandsAndShortcutsAndReleasesSubscriptions` проверил замену иконки, текста, доступных имён и подсказок на тех же контролах, очистку при пустом контексте и освобождение подписок. В Release прошли 77 тестов заголовка и 1414 тестов Alloy. Отчёты `header.trx` и `alloy.trx` лежат в `TestResults/UIA6-HeaderBindings-1.2612.2.4/`.

<a id="uia6-fluent-input"></a>
## UIA6. Декларации оконного и локального ввода — 02.12.2026

На `1.2612.2.2-alpha` `OnWindowInput` подключает обработчик к фазе предварительного ввода сессии, в том числе без фокуса. `OnInput` подключает обработчик к обычному маршруту после штатного обработчика контрола. Типизированные обработчики читают актуальный `DataContext` при каждом событии.

`FluentInputUsesCurrentContextAndOnlyRoutesWithinItsAttachedWindow` проверил две сессии, смену контекста, обработку текста полем и отсоединение с повторным присоединением. `WindowInputCannotConsumeFocusLossOrModalEscape` проверил приоритет отмены диалога и очистку фокуса. В Aether `WindowSaveShortcutWritesOnceWithoutFocusOrWithAnOpenHeaderMenu` проверил одну запись и закрытие меню, а `InlineNameDraft_ConsumesGlobalDocumentAndHistoryShortcutsUntilCommitted` — черновик, фокус и сохранение после переименования. Проверка подстановки панели документов в Cobalt и Microsoft DI теперь посылает ввод через сессию.

В Release прошли 1413 тестов Alloy и 1747 тестов редактора. Отчёты `alloy.trx` и `editor-final.trx` лежат в `TestResults/UIA6-InputRouting-1.2612.2.2/`.

<a id="uia6-menu-theme"></a>
## UIA6. Штатное действие меню для переключения темы — 02.12.2026

На `1.2612.2.1-alpha` пункт `MenuAction.ToggleTheme` использует менеджер тем сессии, в которой открыто меню. При активации меню закрывается, фокус возвращается, затем менеджер применяет палитру. Из заголовка Aether удалена ручная подписка на запрос модели.

В `SharedThemeActionSwitchesOnlyTheWindowWhoseMenuWasActivated` два заголовка использовали общую модель. Клик в первом окне изменил только его тему, а второе сохранило открытое меню, фокус и прежнюю палитру. Enter во втором окне переключил его тему. Вызов команды удалённой строки не изменил тему. В Release прошли 69 тестов заголовка и 1411 тестов Alloy. Отчёты `header.trx` и `alloy.trx` сохранены в `TestResults/UIA6-MenuTheme-1.2612.2.1/`.

<a id="uia6-deferred-focus"></a>
## UIA6. Фокус на поле после раскладки — 01.12.2026

На `1.2612.1.16-alpha` View вызывает `RequestFocusAfterLayout`, указывает поле и при необходимости действие после успешного перехода. Сессия учитывает привязки и геометрию, а также проверяет доступность цели и область модального диалога. Новый запрос заменяет предыдущий. Смена модели, отсоединение владельца или поля и ручная навигация отменяют ожидающий запрос.

Пакетная форма получила новое имя через привязку, выделила его целиком после раскладки и заменила первым вводом. Возврат прежней модели и ручной переход в список документов проверены напрямую на Skia и через Hosting/OpenGL. Оба журнала содержат `DEFERRED_FOCUS_SELECTION_AND_CANCEL_PASSED`. Отчёт и журналы лежат в `TestResults/AlloyPackages/UIA6-DeferredFocus-1.2612.1.16-final/`.

В Aether проверены фокус и выделение редактируемого имени материала, фокус заголовка для материала только для чтения, F2 и контекстное меню иерархии. Тест сравнил координаты поля в момент получения фокуса с раскладкой строки. Отдельно проверены ввод сразу после F2, отсоединение с повторным присоединением до кадра, смена модели и потеря фокуса окна. В Alloy проверены замена запроса, Tab, отсоединение одной цели и смена контекста в обработчике получения фокуса. Полные прогоны Release прошли для Alloy (1411) и редактора (1744). Отчёты `alloy.trx` и `editor.trx` лежат в `TestResults/UIA6-DeferredFocus-1.2612.1.16/`.

Перед отправкой изменений на `1.2612.1.16-alpha` пакетная форма повторно прошла оба сценария напрямую и через Hosting/OpenGL. В каждом журнале есть `SCROLL_FOLLOW_START_END_PAUSE_IDLE_PASSED` и `DEFERRED_FOCUS_SELECTION_AND_CANCEL_PASSED`. Отчёт и журналы сохранены в `TestResults/AlloyPackages/UIA6-ScrollFocus-1.2612.1.16-delivery/`.

<a id="uia6-scroll-follow"></a>
## UIA6. Автопрокрутка при изменении содержимого и высоты панели — 01.12.2026

На `1.2612.1.15-alpha` режим `ScrollViewer.Follow` выбирает начало, конец или сохранение текущего смещения. Контрол вычисляет позицию при раскладке. Между изменениями размеров пользователь может прокрутить список вручную. Одноразовый запрос `ScrollToEnd()` сохранён.

Одна пакетная сборка формы прошла прямой Skia и Hosting/OpenGL. В каждом режиме сценарий сдвинул список на 40, добавил строку, затем снова задал ручное смещение и уменьшил высоту панели со 120 до 80 при прежнем размере окна. После добавления и после изменения высоты проверены смещение, отсутствие ожидающей работы и два холостых обновления без отрисовок и показов. Оба журнала содержат `SCROLL_FOLLOW_START_END_PAUSE_IDLE_PASSED`. Отчёт и журналы находятся в `TestResults/AlloyPackages/UIA6-ScrollFollow-1.2612.1.15-release/`. В первом Hosted-прогоне после успешной проверки прокрутки истёк тайм-аут общего сценария. После переноса проверки в конец последовательности два полных прогона завершились успешно.

В Aether тест `FollowTracksNewRowsAndPanelHeightWithoutIdleFrames` проверил структурированный журнал, RAW stdout и паузу с добавлением настоящих строк модели и уменьшением высоты панели при постоянном viewport. В Alloy тест `FollowingAnEdgeRealizesItsRowsAndSettlesAfterPanelResize` проверил реализацию видимых строк виртуализированного списка у обоих краёв. В Release прошли 1407 тестов Alloy и 1738 тестов редактора. После итоговой пакетной проверки отдельно прошли все 12 тестов View диагностики. Отчёты находятся в `TestResults/UIA6-ScrollFollow-1.2612.1.15/`.

<a id="uia6-material-field-history"></a>
## UIA6. История ввода полей материала — 01.12.2026

На `1.2612.1.14-alpha` однострочные редакторы R, G и B хранят до 100 шагов ввода средствами Argentis. В тесте `FocusRoutesUndoAndRedoBetweenMaterialDraftAndScene` открыта сцена с одной правкой. В поле Ctrl+Z восстановил исходное значение канала, повторный Ctrl+Z при пустой истории сохранил состояние сцены, Ctrl+Y вернул черновик. После перехода фокуса на заголовок материалов те же клавиши отменили и вернули изменение свойства сцены, сохранив черновик цвета.

Тест перепривязки проверил сохранение фокуса и сброс истории при замене модели с тем же Id материала и тем же текстом поля. Отдельно проверены восстановление выделения, повтор через Ctrl+Shift+Z, новая правка после отмены, режим чтения и ограничение длины истории. В Release прошли 1735 тестов редактора и 1406 тестов Alloy без пропусков. Отчёты сохранены в `TestResults/UIA6-MaterialHistory-1.2612.1.14/`.

<a id="uia6-inspector-focus-shortcuts"></a>
## UIA6. Горячие клавиши инспектора Aether — 01.12.2026

На `1.2612.1.13-alpha` инспектор объявляет Ctrl+Enter и Escape на корневом ScrollViewer. Оболочка по-прежнему передаёт инспектору команды истории сцены. Предварительный обработчик ввода инспектора обслуживает редактирование полей материала.

Тест с маршрутизацией через `UiSession` воспроизвёл прежний перехват Ctrl+Enter при фокусе в соседнем текстовом поле. После исправления обе клавиши на соседнем поле остаются необработанными и черновик сохраняется. Внутри инспектора полный цикл нажатия и отпускания применяет черновик один раз, а затем однократно отменяет следующую правку. Проверены также сочетания с модификаторами. При перетаскивании связанных осей Transform Escape снимает захват, восстанавливает значения и состояние сброса к началу жеста. Последующее отпускание клавиши и указателя оставляет историю документа пустой.

В Release прошли все 302 теста выборки инспектора и полный набор из 1733 тестов редактора без пропусков. Отчёты `inspector.trx` и `editor.trx` находятся в `TestResults/UIA6-InspectorShortcuts-1.2612.1.13/`.

<a id="uia6-focus-shortcut"></a>
## UIA6. Горячая клавиша области фокуса — 01.12.2026

На `1.2612.1.12-alpha` декларация `WithFocusShortcut` связывает `UiKeyGesture` с командой или селектором команды текущего `DataContext`. После предварительной обработки ввода сессия проверяет область фокуса от ближайшего элемента к предкам. Доступная команда получает совпавший KeyDown один раз. Вложенная область может использовать своё сочетание, модальный диалог ограничивает поиск.

В `EditorHeaderView` корень разметки объявляет Ctrl+Enter и Ctrl+Shift+Enter для применения черновика. Тест `ApplyShortcutExecutesOnceInsideHeaderAndLeavesOutsideButtonItsEnter` проверил полный цикл нажатия и отпускания для обоих вариантов. На кнопке меню команда заголовка выполнилась один раз. При вводе на кнопке за пределами заголовка сработала эта кнопка, а число вызовов команды заголовка сохранилось. В Release прошли 52 теста заголовка, полный набор из 1729 тестов редактора и 1404 теста Alloy. Отчёты находятся в `TestResults/UIA6-FocusShortcut-1.2612.1.12/`.

Пакетная форма объявляет Ctrl+S для редактора имени. При фокусе на Close оба хоста пропустили событие, запись файла не запускалась. В редакторе имени то же сочетание запустило одну запись, после которой хост прочитал сохранённое имя. Прямой Skia и Hosting/OpenGL загрузили один `Form.dll` и записали `FOCUS_SCOPED_SAVE_SHORTCUT_PASSED`. Отчёт и журналы — в `TestResults/AlloyPackages/UIA6-FocusShortcut-1.2612.1.12/`.

<a id="uia6-package-focus-recovery"></a>
## UIA6. Восстановление фокуса на пакетной форме — 01.12.2026

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` заново собрал девять пакетов `1.2612.1.11-alpha`. Прямой растровый хост Skia и оконный хост Hosting/OpenGL загрузили один `Form.dll` с SHA-256 `239F5CA6A4BFF3CFC2D3BFB522CEE4D41F9E289D543EE9E7D69875D602A4476B`.

На форме документов щелчок устанавливает фокус в поле имени. Смена ревизии в модели пересоздаёт `TextBox` с прежним `SemanticId` — `document.name`. В обоих процессах проверены освобождение первого редактора, фокус и исходный черновик в новом экземпляре. Следом сценарий отправил Ctrl+A и текст `Edited after rebuild` через `IUiSession.HandleInput`. Новый редактор и модель получили этот текст без повторного выбора поля.

При удалении поля второй редактор освобождён, именованная часть исчезла, фокус получила объявленная кнопка Close. Клавиша Enter открыла диалог с фокусом на Cancel и сохранила введённый черновик. Оба журнала содержат `FOCUS_RECOVERY_REPLACEMENT_INPUT_AND_FALLBACK_PASSED`. Отчёт и журналы сохранены в `TestResults/AlloyPackages/UIA6-FocusRecovery-1.2612.1.11-form/`.

<a id="uia6-tree-focus"></a>
## UIA6. Восстановление фокуса после обновления дерева — 01.12.2026

На `1.2612.1.11-alpha` контейнер объявляет `WithFocusRecovery(() => fallback)`. Сессия запоминает `SemanticId` активного поля в этой области. На независимом дереве проверена замена контрола новым экземпляром с тем же ключом и ввод текста в него. После удаления поля фокус перешёл на резервную кнопку. Проверены отмена возврата при потере фокуса окна, явный выбор другой кнопки и отсоединение с повторным подключением области.

В инспекторе Transform поле X сохранило экземпляр и фокус при замене модели, показало новый черновик и приняло ввод. При удалении компонента из модели клавиша Enter открыла список добавления с кнопки «Добавить компонент». Для панелей материалов, текстур и мешей проверены совпадение Id ассета и поля, переход к заголовку при смене ассета и выбор строки после перестановки каталога.

В Release прошли 1402 теста Alloy и 1727 тестов редактора без пропусков. Оконный профиль `AetherEditorHost --smoke-inspector` на отдельной копии сцены проверил перепривязку X и последующий переход к сущности без этого Transform. Снимки `inspector-transform-rebound.png` и `inspector-transform-removed.png`, отчёты `inspector.json` и `report.json` находятся в `TestResults/UIA6-TreeFocus-1.2612.1.11/native-final/`. После закрытия окна счётчики UI-сессий, mappings и GPU-ресурсов вернулись к нулю.

<a id="uia6-transform-rebind"></a>
## UIA6. Замена модели в инспекторе Transform — 01.12.2026

На исходной Release-сборке `1.2612.1.10-alpha` проверен компактный Transform в `EditorInspectorView`. Тест `DataContextReplacement_RebindsFocusedTransformAndKeepsNamedActions` меняет модель при фокусе в поле с тем же Id компонента и ключом `x`. Сразу после замены число подписчиков старого поля возвращается к уровню до подключения View. Проверены уведомление в очереди до замены и новое изменение старого поля после замены. Редактор показывает черновик новой модели `27`. Пока дерево обновляется, ввод временно заблокирован. После обновления тот же экземпляр поля получает ввод `53` без повторной фокусировки. Apply записывает X в документ новой модели, значение в прежнем документе остаётся прежним. Отсоединение View освобождает подписки на новое поле.

Оконный профиль `AetherEditorHost --smoke-inspector` на отдельной копии сцены проверил ту же последовательность через routed input. В PNG видны значение `53`, каретка и рамка фокуса в «Позиция · X». Старый черновик сохранил контрольное значение `101`. Отчёт подтвердил завершение дочернего Preview и освобождение UI-сессии, mappings и GPU-ресурсов. Результаты находятся в `TestResults/UIA6-TransformRebind-1.2612.1.10/native/`.

Для этого среза изменились тест и оконный сценарий. При совпадении ключа панель сохраняет `InspectorFieldBinding` и передаёт ему новое поле, а контекстные привязки Argentis переключают подписки. Возврат фокуса после разблокировки пока выполняет `EditorInspectorView.AdvanceFrame`, используя сохранённый редактор. В Release прошли три направленные проверки и все 1726 тестов редактора без пропусков. Итоговые отчёты — `tests/focused-final.trx` и `tests/editor-release-final.trx` в той же папке прогона UIA6.

<a id="uia6-document-list"></a>
## UIA6. Выбор документа и сохранение черновика — 01.12.2026

Плоский список документов использует штатный `TreeView` Argentis. Имя файла служит постоянным ключом и подписью строки. Выбор строки меняет `DataContext` формы. Поле имени, меню, кнопки и статус сохранения получают выбранную модель, в которой остаётся введённый текст.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` заново собрал девять пакетов `1.2612.1.10-alpha`. Прямой растровый хост Skia и оконный хост OpenGL через Hosting прошли один сценарий с вводом через `IUiSession.HandleInput`. Пока шла запись первого документа, щелчок по строке `second.txt` переключил существующий редактор и команды на второй. После ввода разных черновиков возврат указателем к `first.txt` показал `First unsaved draft`, переход клавишей ↓ к `second.txt` — `Second unsaved draft`. Проверены выделенная строка, модель и текст поля. Число попыток записи осталось прежним, на диске прочитаны ранее сохранённые `Old submitted` и `New submitted`.

Оба хоста загрузили форму с SHA-256 `F076D7BD2F3CC674E243D9A006E9CC86A0FF5D93A6E7365D61488DBB57BF32E1`. Отчёт, журналы и файлы документов находятся в `TestResults/AlloyPackages/UIA6-DocumentList-1.2612.1.10-final/`.

<a id="uia6-tooltip-deadline"></a>
## UIA6. Задержка Tooltip на независимой форме — 01.12.2026

В поставке `1.2612.1.10-alpha` прямой хост передаёт часы сессии через `IUiSessionFactory.ForBackend(backend, timeProvider)`, а приложение с Hosting — через `UseSessionClock(timeProvider)`. Форма объявляет `Tooltip` у кнопки Save. Задержку задаёт тема, таймером владеет рантайм Argentis.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` заново собрал девять пакетов и одну сборку формы. После одного наведения сценарий зафиксировал счётчики кадра наведения. На отметках 187,5 и 374,9999 мс в обоих хостах пиксели под кнопкой совпали с исходными, счётчик отрисовок не вырос. В окне OpenGL также не было повторных показов кадра. На 375 мс часы сработали без нового ввода. Прямой хост получил один сигнал и отрисовал подсказку один раз, оконный хост в режиме `OnDemand` отрисовал и показал один кадр с подсказкой. После ухода указателя в обоих хостах восстановились исходные пиксели.

В конфигурации Release прошли 1398 тестов Alloy и 246 тестов Hosting, без пропусков. Отчёт, журналы обоих процессов и результаты тестов сохранены в `TestResults/AlloyPackages/UIA6-TooltipDeadline-1.2612.1.10-final/`. Оба хоста загрузили форму с SHA-256 `21934C667A2D27A74F9A8A370370660BEBD2B94A04D23AB34EF2ED3A143959E6`.

<a id="uia6-two-forms"></a>
## UIA6. Две одновременно открытые формы — 01.12.2026

На девяти пакетах `1.2612.1.9-alpha` профиль `RunPackageSmoke.ps1 -SessionFormOnly` проверил два экземпляра одной сборки `DocumentForm`. Напрямую использованы две растровые сессии Skia. Через Hosting открыты два окна OpenGL на общем UI-потоке приложения. Перед началом взаимодействия каждое окно представило первый кадр.

Формы зарегистрировали светлую и тёмную палитры под одним именем `document`. Клавиши F10 и ↓ открыли два меню. В каждой сессии фокус принадлежал пункту собственного popup. Escape в первой форме освободил её popup и вернул фокус кнопке меню. Пункт второй формы остался в фокусе того же открытого popup после Escape и после закрытия первого окна.

Перед закрытием в первой сессии проверены ожидающее сворачивание меню после ухода указателя и принятый в очередь UI-вызов. После закрытия меню освободилось и перестало запрашивать кадры. Очередь опустела, счётчик отброшенной работы увеличился, тело вызова не выполнилось. Число подписок на уведомления первой модели упало до нуля, у второй осталось прежним. Изменение второй модели отобразилось в следующем кадре, а ввод `Still editing` обновил только её документ.

Сводка с хешами сборок и журналы обоих процессов — `TestResults/AlloyPackages/UIA6-TwoForms-1.2612.1.9-verified/`. Клавиатурный и указательный ввод подан через `IUiSession.HandleInput`.

<a id="uia6-async-save"></a>
## UIA6. Асинхронное сохранение независимой формы — 01.12.2026

Модель документа фиксирует имя при запуске команды и передаёт записи токен отмены. Пока идёт сохранение, кнопка и пункт меню блокируют повторную запись. Результат публикуется в исходной модели на UI-потоке. После смены `DataContext` форма показывает статус и команды нового документа.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` собрал девять пакетов `1.2612.1.9-alpha`. Прямой растровый хост Skia и оконный хост OpenGL через Hosting прошли один сценарий с routed input. SHA-256 сборки формы в обоих процессах — `5774521A113B6C1D57C23BF0BDFF6BAC28A5E87762ED486BBB9C21107205AA5F`.

- После успешной записи сценарий прочитал `Chapter` с диска. При заданной сценарием ошибке `IOException` форма показала причину. При отмене кнопкой операция получила сигнал через токен. В обоих случаях сохранились файл `Chapter` и черновик `First draft`, а команда сохранения снова стала доступна.
- Новая модель начала запись до завершения старой. Когда старый файл получил `Old submitted`, новая форма осталась в состоянии сохранения. Затем новый файл получил `New submitted`, а в том же редакторе остался более поздний ввод `New draft` с фокусом.

Отчёт, журналы обоих процессов и файлы документов находятся в `TestResults/AlloyPackages/UIA6-AsyncSave-1.2612.1.9/`.

<a id="uia6-motion"></a>
## UIA6. Переходы и уменьшенное движение — 01.12.2026

На `1.2612.1.9-alpha` контрол задаёт цель и длительность `UiTransition`. Сессия отсчитывает время с момента смены цели, обновляет видимый контрол и прекращает запрашивать кадры по достижении цели. Разворот начинается с показанного значения. При отсоединении контрола сессия освобождает переход. Настройка `Theme.ReduceMotion` сразу завершает активные переходы и применяется к новым. Переключение светлой и тёмной палитры сохраняет эту настройку.

Девять свежих пакетов прошли `RunPackageSmoke.ps1 -SessionFormOnly`. Прямой растровый хост Skia и окно OpenGL через Hosting загрузили одну сборку формы с SHA-256 `E701AE9C2AE76D4DF679033A3F3DBCBC55575ED3EFBE8B8DC328AB59EFFBAB50`. После одного наведения оба хоста измерили промежуточную и конечную ширину меню. В режиме уменьшенного движения проверили конечное значение до следующего кадра, геометрию в следующем кадре и сохранение клавиатурного фокуса. Отчёт и журналы обоих процессов находятся в `TestResults/AlloyPackages/UIA6-Motion-1.2612.1.9-final/`.

Тест с управляемыми часами проверил старт после простоя, разворот, смену настройки во время движения и отсоединение. В меню отдельно проверены задержка после ухода указателя и фокус строки при открытии нажатием. На заголовке Aether в середине обычного раскрытия изменялась ширина подписи, кнопки симуляции оставались на месте. После включения уменьшенного движения раскрытие завершилось в том же вызове, Escape вернул исходную геометрию и фокус на «Меню».

Оконный профиль Aether `--smoke-navigation` на отдельной копии двухкубовой сцены прошёл с направленным вводом. `header.json` подтвердил `ReducedMotionDisclosure`, `report.json` — завершение дочернего процесса и нулевые счётчики сессий, mappings и GPU. Результаты находятся в `TestResults/uia6-motion-1.2612.1.9/native/`.

Сборка решения Release прошла. В полном прогоне прошли 60 тестов генератора Argentis, 1398 Alloy, 246 Hosting и 1726 Aether Editor. В первом целевом прогоне проявились два расхождения — учёт времени от получения фокуса строкой состояния и граница задержки после ухода указателя. Итоговый прогон проверил обе поправки.

<a id="uia6-theme-manager"></a>
## UIA6. Менеджер тем сессии — 01.12.2026

На `1.2612.1.8-alpha` хост получает `IUiThemeManager` через `IUiSession.Themes`.
У каждой сессии свой каталог с темами `dark` и `light`. Хост может зарегистрировать
именную тему и выбрать её на UI-потоке. Источником текущего значения служит тема
корня, в том числе после прямого `SetTheme`. Рантайм применяет палитру и стили
к существующему дереву и передаёт их при добавлении дочерних контролов.
При отсоединении элемент освобождает ссылку на менеджер. Тест с двумя сессиями
проверил раздельные каталоги, перенос кнопки и отсутствие лишнего кадра при
повторном выборе уже применённой темы.

Девять свежих NuGet-пакетов прошли `RunPackageSmoke.ps1 -SessionFormOnly`.
Прямой растровый хост и окно OpenGL через Hosting загрузили одну сборку формы
с SHA-256 `7BF9A9016824A01A75A787ADCC3F08C58125582F5702F3AAB359B31DD2E57893`.
Оба выбрали тему `paper` при выделенном последнем символе черновика `Unsaved`.
После кадра изменились пиксели поля и цвет текста, сохранились экземпляр
редактора, фокус, выделение и каретка. Сохранённое имя осталось `Chapter`.
Отчёт и журналы процессов находятся в `TestResults/AlloyPackages/UIA6-Themes-1.2612.1.8/`.

В заголовке Aether команда меню переключает палитру через менеджер окна.
Тест использовал тёмную тему с поверхностью светлого цвета и зарегистрированную
светлую тему с другим акцентом. Команда выбрала нужную палитру по идентификатору,
обновила знак заголовка и сохранила типографику, дерево и фокус на «Меню».
В оконном профиле `--smoke-navigation` команда дважды переключила тему.
В `TestResults/uia6-themes-1.2612.1.8/native/` отчёт `header.json` подтверждает
сохранение заголовка, `report.json` — освобождение сессии, mappings и GPU-ресурсов.

Решение собрано в Release. Прошли все четыре набора тестов — генератор Argentis (60),
Alloy (1396), Hosting (246) и Aether Editor (1725).

<a id="uia6-dialog-focus"></a>
## UIA6. Фокус в диалоге документов — 01.12.2026

На `1.2612.1.6-alpha` контейнер диалога объявляет `WithDialogFocus`. Когда диалог появляется, сессия переводит фокус на указанную кнопку. Tab и Shift+Tab обходят доступных потомков, Escape вызывает объявленное действие отмены. При закрытии сессия восстанавливает прежнюю доступную цель или использует резервную. Явный перевод фокуса до применения закрытия сохраняется. Вложенные диалоги возвращают фокус в порядке закрытия.

Форма собрана один раз из девяти свежих NuGet-пакетов. В прямом растровом хосте и в окне OpenGL через Hosting прошёл один сценарий с клавиатуры. После изменения документа Tab перевёл фокус на Close, пробел открыл диалог на Cancel. Проверены цикл в обе стороны, Escape, возврат на Close, сохранность черновика и ранее записанного имени. Совпадающий SHA-256 формы и логи обоих процессов находятся в `TestResults/AlloyPackages/UIA6-DialogFocus-1.2612.1.6-keyboard/`.

В Aether решение о несохранённом документе объявляет начальную «Отмена», а запрос пути — `WithFocusOnShow` на редактируемом поле. Из View удалены собственные флаги открытия и сохранённая цель фокуса, из хоста — покадровый вызов синхронизации. Старые публичные методы оставлены как устаревшие для совместимости.

В оконном профиле `--smoke-documents` направленный Ctrl+W с кнопки «Меню» открыл диалог. Tab перешёл с «Отмена» в поле пути, Shift+Tab вернулся обратно, Escape восстановил фокус на «Меню» и сохранил тот же несохранённый документ. В первом запуске проверка обратилась к именованной части из фонового потока. После переноса чтения на UI-поток профиль прошёл на отдельной копии сцены. Снимок, `documents.json` и итоговый `report.json` находятся в `TestResults/uia6-dialog-focus-1.2612.1.6/keyboard-native/`. После закрытия счётчики UI, GPU и mappings равны нулю.

Сборка решения Release прошла. Генератор Argentis — 60 тестов, Alloy — 1395, Hosting — 246, Aether Editor — 1724. В первом полном запуске редактора упал `DismissedError_DoesNotHideARepeatedFailureFromANewAcceptedAttempt`. Изолированный повтор и следующий полный запуск редактора прошли на том же коде модели документов.

<a id="uia6-inspector-tooltip"></a>
## UIA6. Подсказки инспектора Aether — 01.12.2026

На `1.2612.1.5-alpha` кнопки инспектора объявляют `Tooltip` и `DisabledTooltip`. Кнопки сброса сохраняют название поля, пояснение о наследуемом значении и отметку о недоступности. При переименовании компонента текст следует за именем действия. Из View удалены поиск иконки и хоста, отсчёт задержки по кадрам, подписки на предков и создание popup. Оформление берётся из темы штатной подсказки.

Выбор сущности привязан к наследуемому `UiProperties.TooltipContext`. Когда меняется значение, сессия снимает ожидающую или открытую подсказку даже у кнопки, которая осталась на месте. Направленный ввод в `NumericDragSuppressesTooltipUntilReleaseOrEscapeAndFreshHover` проверил, что начало захвата снимает видимую подсказку. Движение над кнопкой и выдержка дольше задержки не возвращают её. После отпускания или Escape новое наведение снова выдерживает полную задержку.

Сборка решения Release и четыре тестовых проекта прошли. Генератор Argentis — 60, Alloy — 1392, Hosting — 246, Aether Editor — 1724. Оконный профиль `AetherEditorHost --smoke-inspector` на отдельной копии сцены также прошёл. В `TestResults/uia6-inspector-tooltip-1.2612.1.5/final-native/inspector-tooltip.png` видны сочетание Ctrl+Enter и пояснение «сейчас недоступно». Итоговый `report.json` подтвердил освобождение UI-сессии, mappings, GPU-ресурсов и завершение дочернего процесса.

Независимая форма из девяти свежих NuGet-пакетов прошла показ и отмену подсказки напрямую на CPU и через Hosting в окне OpenGL. Оба хоста загрузили одну сборку формы. Сводка прогона — `TestResults/AlloyPackages/UIA6-Inspector-Tooltip-1.2612.1.5/summary.json`.

<a id="uia6-aether-tooltip"></a>
## UIA6. Подсказки заголовка и строки состояния Aether — 01.12.2026

В `1.2612.1.4-alpha` свойство контрола, ключ привязки и Fluent-метод называются `Tooltip`. Кнопки команд заголовка задают также `DisabledTooltip`. Сессия учитывает доступность команды и её родителей, в том числе при неподвижном указателе. Подпись заголовка показывает полный путь, кнопка «Отмена» в строке состояния — назначение действия. Обе View используют штатную подсказку Argentis. Удалены их регистрации в `OverlayHost`, класс подсказки заголовка и его стиль.

Сборка решения Release прошла. Генератор Argentis — 60 тестов, Alloy — 1390, Hosting — 246, Aether Editor — 1721. Направленный ввод проверил сохранение фокуса на кнопке «Меню» при показе подсказки, приоритет открытого меню и панели сведений, а также обновление пояснения при смене доступности команды. Растровые тесты в светлой и тёмной темах сравнили кадр без тени с прежней реализацией попиксельно, с тенью — проверили область её действия. Отдельно проверены перенос длинного Unicode-текста и непрозрачный фон.

Свежие девять пакетов прошли проверку одной сборкой независимой формы напрямую на CPU и через Hosting в окне OpenGL. Оба режима подтвердили показ и отмену при уходе и отсоединении. Сводка — `TestResults/AlloyPackages/UIA6-Aether-Tooltip-1.2612.1.4/summary.json`. Отдельно старая сборка формы с вызовом `TooltipText` из поставки `1.2612.1.3-alpha` прошла прямой сценарий на новых пакетах.

В первом оконном прогоне Aether после смены темы сценарий не дождался панели Edit Preview. Сценарий теперь дожидается наведения на кнопку после раскладки перед нажатием. Повторный `--smoke-navigation` прошёл. В `TestResults/uia6-aether-tooltip-1.2612.1.4-native-2/` сохранены `header-tooltip.png`, отчёты заголовка, строки состояния и навигации. Итоговый `report.json` подтверждает освобождение сессии, mappings и GPU-ресурсов.

<a id="uia6-pointer-tooltip"></a>
## UIA6. Штатная подсказка для TooltipText — 01.12.2026

В `1.2612.1.3-alpha` кнопке независимой формы достаточно
`.TooltipText("Save the document name")`. Рантайм отсчитывает
`Theme.TooltipDelay` с наведения и будит хост по сроку. После раскладки он
повторно проверяет цель и рисует текст над деревом. Клавиатурный фокус остаётся
у редактора. Существующие регистрации оформления в `OverlayHost` имеют
приоритет в своей области.

В `PointerTooltipTests` управляемые часы проверяют один сигнал в срок,
отсутствие лишней отрисовки до срока, уход на соседнюю область и отсоединение
цели до и после показа. Повторное подключение контрола требует нового наведения.
Открытие меню вытесняет подсказку. Закрытие сессии освобождает таймер.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` собирает девять пакетов и одну
сборку формы. Прямой хост использует растровую поверхность Skia и сигнал
обновления сессии. Hosting использует окно OpenGL в режиме `OnDemand`.
Оба прогона направляют ввод в сессию, проверяют фокус и сравнивают пиксели
под кнопкой до показа, при открытой подсказке, после ухода и после отсоединения.
Сохранение документа и закрытие дерева входят в тот же сценарий.
Локальный отчёт — `TestResults/AlloyPackages/UIA6-Tooltip-proof-1.2612.1.3/summary.json`.
Оба процесса загрузили форму с SHA-256 `F8A991EF94D597C5F11F7B63034DAB00F254C885B0CBBCB98ADCF7274334EF6A`.
Сборка решения в Release прошла. В Alloy прошли 1389 тестов, в Hosting — 246,
в Aether Editor — 1720.

<a id="uia6-aether-width-input"></a>
## UIA6. Заголовок и viewport Aether — 01.12.2026

На `1.2612.1.2-alpha` заголовок объявляет файловую группу через
`WhenWidthAtLeast(this, 368, CreateFileActions, () => this.Menu.MoreButton)`.
Argentis применяет правило после раскладки и возвращает фокус при удалении
активной ветки. Генератор сохраняет типы необязательных именованных кнопок.
Контроллер viewport наблюдает `IUiViewportGeometry` на время подключения.
Маршрутизатор передаёт `IInputContext` для фокуса и захвата указателя.

Release, сборка решения и четыре тестовых проекта прошли. Генератор Argentis —
60 тестов, Alloy — 1383, Hosting — 246, Aether Editor — 1720. Проверены порог
ширины, первая раскладка после пустого viewport, сохранение фокуса вне исчезающей
группы и возврат на «Меню» внутри группы. Изменение геометрии и открытие popup
прерывают активный жест. Повторная передача источника сохраняет одну подписку,
отсоединение снимает её, после подключения к другому источнику его события снова
меняют видимость viewport.

Оконный профиль `AetherEditorHost --smoke-navigation` на двухкубовой сцене
`ManualTests/AetherPackageConsumer/Viewport/Transform.aetherscene` прошёл
с направленным вводом через UI. При логической ширине заголовка 350 и масштабе
1,5 отчёт `header.json` подтвердил возврат фокуса. Escape восстановил позу
камеры. Все шесть GPU-снимков прошли проверку цвета выбранного куба.
`navigation.json` подтвердил сохранение документа, истории и черновика.
В `report.json` после закрытия счётчики UI, GPU и mappings равны нулю,
единственный дочерний процесс завершён. Локальные отчёты и PNG находятся в
`TestResults/uia6-viewport-navigation-1.2612.1.2/native-4/`.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` заново собрал девять пакетов
`1.2612.1.2-alpha`. Та же независимая форма прошла сценарий напрямую и через
Hosting. Сводка прогона — `TestResults/AlloyPackages/UIA6-Aether-1.2612.1.2/summary.json`.

<a id="uia6-session-form"></a>
## UIA6. Контракт сессии и независимая форма — 01.12.2026

На `1.2612.1.1-alpha` фабрика, типизированная регистрация DI, оконный цикл
и расширения вывода Skia принимают или возвращают `IUiSession`. Владельцем
прямой сессии остаётся вызывающий хост, оконной — `HostedUiWindow`. Конкретная
`UiSession` пока публична для существующих точек создания.

Профиль `RunPackageSmoke.ps1 -SessionFormOnly` собрал девять локальных пакетов.
У сборки формы одна прямая ссылка на пакет Argentis, в восстановленном графе
также присутствует Contracts. Оба хоста загрузили один `Form.dll` с SHA-256
`0EE7A126F13037D8A3F084323AD7361236B3B1E305DFA2988E90B563E8E49012`.
Прямой растровый хост получил сессию через `IUiSessionFactory.ForBackend`,
окно OpenGL — через фабрику Hosting. Сценарий щёлкнул в поле, проверил фокус,
заменил «Untitled» на «Chapter» с клавиатуры и нажал «Save». Оба процесса
проверили значение модели и освобождение сессии и формы. Локальный отчёт —
`TestResults/AlloyPackages/run-20261201-084411-193/summary.json`.

Release-сборка решения успешна. Прошли 1383 теста Alloy, 246 Hosting, 1718
Aether Editor и 33 Player. Дополнительно профиль `-ViewCompositionOnly` прошёл
шесть пакетных запусков с Cobalt и Microsoft DI на растре и OpenGL
(`TestResults/AlloyPackages/run-20261201-084050-004/summary.json`).
Декларативная раскладка заголовка Aether, узкие контракты viewport и расширенные
сценарии PA1 остаются в [плане UIA6](PLAN.md#uia6-runtime).

<a id="uia51-view-inventory"></a>
## UIA5.1 — инвентаризация перед миграцией

Исходники TrueMoon: `48ae9500ebe6c7b8c93b6560272ea9ac2e7c1276`,
`1.2611.28.16-alpha`. Прикладной внешний вид и сценарии не меняются в UIA5.

| Потребитель и типы | Состояние и владение | Контроль при миграции |
| --- | --- | --- |
| Editor.UI: `EditorMainWindow`, `EditorView` | Окно получает типизированные аргументы; `EditorView` заимствует `IEditorViewModel` (Tooling или runtime) и стиль. Его ранние `Canvas`/`Overlays` принадлежат черновику, затем дереву; viewport controller принадлежит View. Стандартный и встраиваемый пути используют разные точки активации. | `EditorMainWindowTests`, `EditorViewFactoryTests`, `EditorScreenTests`; не менять ранние ссылки, правила закрытия и геометрию. |
| Editor.UI: `EditorHierarchyView`, `EditorInspectorView`, `EditorTransformView`, `EditorDocumentView`, `EditorDiagnosticsView` | Фабрики создают принадлежащие дереву панели; Tooling владеет моделями и общим документом. Transform — альтернативная ветвь Inspector API. `EditorView` читает caption и обращается к модели диагностики; списки и подписки панелей живут в собственных областях. | `EditorHierarchyShellTests`, `EditorHierarchyViewTests`, `EditorInspectorViewTests`, `DocumentViewTests`, `EditorDiagnosticsViewTests`; сохранить поиск, фокус, черновики, историю и идентификаторы. |
| Editor.UI: `EditorHeaderView`, `EditorStatusBarView`, `EditorStatusPopupView`, детали подсказки и строки инспектора | Header принадлежит рамке и получает аргументы окна, модель заголовка и общие команды; статус заимствует App-модель, popup получает её же и размещается в `OverlayHost`. Подсказка содержит текст; `MaterialActionRow`, `MeshActionRow`, `TextureActionRow` хранят ввод и оформление строки, а не самостоятельные экранные модели. | `EditorHeaderViewTests`, `EditorStatusBarViewTests`, inspector asset tests; сохранить место popup, фокус, подписки и область стилей. |
| Player: `PlayerView`, `PlayerViewModel` | App создаёт свежий корень и владеет `PlayerInput`; viewport привязан на время attach. Пассивный HUD рисуется `PlayerCanvas` из `GameHudSnapshot`; headless не создаёт UI. | `PlayerCompositionTests`, `PlayerCanvasReceiptTests`, `PlayerInputTests` и пакетный оконный/headless сценарий. |
| `AlloyPackageConsumer`, `AlloyFactoryConsumer`, `AetherPackageConsumer` | Сгенерированные и явные фабрики; в первом — `ConsumerView`, `ConsumerChild`, `ConsumerRow` и заимствованные данные, в Aether отдельно packaged Editor GUI. | Raster/OpenGL `view-composition`, оба DI, фабрика с аргументом, стили/части и отдельный Editor package workflow. |
| `AlloyTest`, `AlloyVulkanTest`, `EngineSessionProbe`, `KtonVisual`, `RichTextEditorTest`, Argentis benchmarks | Демо `View1`/`SettingsModel`, `SplitViewDemoView` и хостовые экраны; остальные View включают пробники графического lifecycle, экспериментальный rich text и `BenchView`. У пробников контрольный код владеет графом; benchmark измеряет scoped parts, а не DI. | Переносить активные composition roots; сохранять обычные данные и преднамеренно отказные пробники. |
| Alloy/Hosting/Argentis.Generator tests | Контекст и подписки (`DeferredContentTests`), scopes/стили (`ViewPartScopeTests`, `ViewStyleTests`), `Window<TData>`, сгенерированные/явные фабрики и ошибки графа (`NestedViewRegistrationTests`, `ViewWithArgsRegistrationTests`, `RegistrationGraphTests`). Отказные snippets остаются отрицательными примерами. | Проверять штатную композицию и обычные данные отдельно; покрыть закрытие, сбой создания и границы имён. |
| Tales Game, зависимость `1.2611.27.3-alpha` | Нет собственных Argentis View/Window. Release использует Aether Player, Debug — пакетный Aether Editor; `IGameHudSource` остаётся игровым контрактом данных. | Обновить согласованный набор пакетов и проверить оба хоста и одинаковые короткие сценарии в окне и headless. |
| Tales Studio, зависимость `1.2611.22.7-alpha` | `StudioWorkspaceWindow`, `ProjectPickerView`, `ProjectPreviewView`/`ProjectViewModel`, `SceneView`/`SceneViewModel`, `StudioTitleBar`. Есть standalone и workspace через два App; заголовок заимствует сцену и её overlay. Перед остановкой project App снять сцену и header. Picker хранит прикладное состояние во View; Scene напрямую обновляет header и заголовок окна. | `StudioServicesTests`, `ProjectWindowTests`, `ProjectPickerTests`, `ContextMenuTests`, `RasterProjectWindowTests`; сохранять рабочий HTTP-режим и отдельный preview. |
| Tales Editor, настроенная зависимость `1.2611.23.13-alpha` | В `src/` нет `.csproj` и `.cs`; мигрировать существующий View или проверять приложение пока нельзя. | Не считать пустое решение приёмкой. |

Повторяемая исходная проверка Editor, Release/net11.0, из `src`:

```sh
dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~EditorSemanticSnapshotTests|FullyQualifiedName~EditorHierarchyShellTests|FullyQualifiedName~EditorSceneScenarioTests|FullyQualifiedName~EditorHeaderViewTests' --logger 'trx;LogFileName=uia5-before.trx' --results-directory TestResults/UIA5.1 -v q
```

TRX: 52 выполнено, 52 прошло, 0 ошибок, 0 пропусков. Покрыты семантические
ID и фокус, доступность команд и узкая раскладка хедера, иерархия и история,
сохранение с повторным открытием и сравнение контрольных точек сценария.
Свежие native, package и внешние consumer-прогоны в исходную проверку не входили.

<a id="uia52-view-activation"></a>
## UIA5.2 — контракты, активация, владение

Интерфейсный View остаётся штатным `View : Element`: его дерево, область
имён и стиль не получают дополнительной обёртки. `ui.View<T>()` возвращает
контракт и корень; `ui.Content(model)` выбирает точный объявленный контракт
модели и заимствует переданный экземпляр. Каталог связывает фабрики при
создании службы сессий, не отдавая UI доступ к общему resolver.
Модель по умолчанию из `With<TModelContract, TModelImplementation>()` —
singleton под одним ключом App DI; дерево не освобождает модель.

Генератор различает реализацию, стиль, модель, фабрику с её аргументом и
прямой сервис. `ARG027` не принимает фабрику вместо прямой регистрации;
`ARG028` диагностирует конфликты видимых соответствий и несовместимый аргумент.
Каталог проверяет соответствия, не видимые в одной compilation.

`InjectView<T>(instance)` явно передаёт экземпляр одному родителю: DI
заимствует его, а родитель принимает через `ui.AdoptView`. До завершения
конструктора внедрённый View нельзя вставить в дерево. При отказе конструктора
активация освобождает его, не оставляя экземпляр в частично созданном родителе.

Release/net11.0, `1.2611.29.1-alpha`, адресные прогоны (`dotnet test … -c Release
--no-restore --filter …`):

- Hosting, классы `InterfaceViewCompositionTests`, `NestedViewRegistrationTests`,
  `ViewWithArgsRegistrationTests`, `ViewRegistrationTests`: 38 прошло, 0 ошибок/пропусков.
- Argentis.Generator, классы `InterfaceRegistrationTests`, `RegistrationGraphTests`,
  `ViewConstructorTests`: 23 прошло, 0 ошибок/пропусков.

В исходных тестах проверены обе DI, две живые raster-сессии и подмена реализации,
стык аргумента со стилем и моделью, освобождение черновика при отказе родителя.
Это не native, consumer или выпускная приёмка.

<a id="uia53-slot-and-hierarchy"></a>
## UIA5.3 — динамический слот и обозреватель

Слот наблюдает выбранное свойство и смену контекста на срок attachment.
На той же ссылке сохраняет View; при новой ссылке, `null` или отказе
освобождает снятую ветвь. Отказ фабрики, подготовки или attach даёт
локальное сообщение и `Trace` с исходной ошибкой. Соседний фокус не
трогается; фокус из снятой ветви переходит к доступной цели.

`EditorView` создаёт `IEditorHierarchyView` через каталог сессии. Родителю
нужны caption и фокус переименования; внутренние части остаются у панели.
Сценарий Runtime Editor без зарегистрированной иерархии сохраняет свой
обозреватель. Пилот проверяет две реализации на одной модели и закрытие
двух независимых сессий на Cobalt/Microsoft DI.

Release/net11.0, `1.2611.29.1-alpha`, `TestResults/UIA5.3`:
44 Hosting (слот, интерфейсная композиция и жизненный цикл фабрики),
67 Alloy (участники кадра, условный контент и владение), 171 Editor
(пилот, инспектор, окно, хедер и семантический сценарий), без ошибок
и пропусков. ENG9b CPU Raster повторил девять контрольных точек с теми же
состоянием, геометрией и пикселями; использовались явные часы сессии.

В Aether изменение выбора инспектора и документной команды не меняет
экземпляр модели. Замена View уронила бы черновик или фокус. Popup статуса
остаётся аргументной фабрикой overlay. Поэтому проверка смены модели
выполнена в рабочем `AlloyPackageConsumer`, а статические панели Aether
используют интерфейсный каталог без пересоздания.

<a id="uia54-consumer-migration"></a>
## UIA5.4 — миграция потребителей

- Editor: фабрики окна, корня, обозревателя, инспектора, документов,
  Transform, диагностики, хедера и статуса используют интерфейсные ключи.
  Общие действия проходят через модель; именованные части остаются
  у конкретной реализации. Ранние Canvas и Overlays, аргументы окна,
  жизненный цикл standalone/runtime/embedded и фокус сохраняются.
- Player и собственные демо переведены на интерфейсы. Player по-прежнему
  передаёт ввод канве и рисует пассивный HUD из снимка; headless не создаёт
  View. Статические GPU-пробы, примитивы и строки с обычными `TData`,
  отказные фикстуры и benchmark не требуют новых моделей.
- Studio: список проектов, просмотр, редактор, общий workspace и title bar
  создаются фабриками по контракту. Заголовок, тема, отметка черновика и
  доступность действий исходят из модели и команд, не из соседнего View.
- Game и Studio используют тот же локальный набор пакетов с проверенными
  SHA-256. Game не имеет собственных View, Tales.Editor не содержит
  приложения. [Карта изменений API и пример](VIEW_COMPOSITION.md#миграция-потребителей).

<a id="uia55-acceptance"></a>
## UIA5.5 — проверка поставки 1.2611.29.1-alpha

29.11.2026, Windows x64, SDK 11.0.100, net11.0. Сборки и проверка
велись на рабочем наборе исходников; версия закреплена до упаковки.
19 framework-архивов в одном локальном feed, версии и SHA-256 —
в `src/TestResults/UIA5.5-acceptance/delivery.json`. Внешней публикации нет.

| Область | Подтверждённый результат |
| --- | --- |
| Исходники | 23 Generator, 44 Hosting, 67 Alloy, 260 Editor и 27 Player в адресных Release-прогонах. Примеры и изменённые пробники собраны. Settings и SplitView прошли OpenGL, RichTextEditor и KtonVisual — CPU raster. |
| Независимый Alloy | На точных архивах прошли 6 запусков с Raster/OpenGL, Cobalt и Microsoft DI (со штатным Cobalt analyzer и без него). Проверены смена модели в слоте, освобождение, части и стили. Некорректный граф из отдельного package-only проекта отклонён `ARG028`. |
| Исходный Editor | ENG9b: семантический ввод по ID, Transform, история, Save/Open; совпадают девять контрольных точек. Нативные smoke обозревателя и документов прошли. Хедер шириной 350 DIP открывает меню мышью и клавиатурой, показывает подсказку и возвращает фокус. |
| Независимый Aether | 8 запусков чистого package-only Editor/Runtime с Cobalt и Microsoft DI, включая опубликованный Release; файлы проекта не ссылаются на исходники фреймворка. |
| Пакетный Editor GUI | Опубликованный Release `WindowRoot` прошёл в Standard/Cobalt и Embedded/Microsoft DI. Проверены работа с документом и сущностями, старт и замена runtime, переиспользование Build, закрытие окна. После обоих прогонов осталось 0 UI-сессий, GPU-ресурсов и GPU-дескрипторов. Отчёты `editor-gui-standard-final/verification.json` и `editor-gui-embedded/verification.json`. |
| Tales Game | Release Player/Build и Debug Editor собраны с точным набором. Одинаковые HUD и ввод на тиках 1 и 3 в окне и headless, два PNG только в окне и штатное освобождение поверхности. |
| Tales Studio | Импорт 12 проверенных архивов; 98 адресных Release-тестов без ошибок и пропусков. Workspace и отдельное окно, raster/таймлайн, реальные IPC и HTTP. Нативный HTTP-хост подтвердил present и закрытие 11 окон. |

Артефакты: `src/TestResults/UIA5.2`, `UIA5.3`, `UIA5.5-acceptance`,
`AlloyPackages/UIA5-final`; Studio — `src/.local/uia5.5-acceptance/`.
Нативные маршруты проверяют поведение через штатную доставку `UiInput`;
физический ввод, переход между мониторами с разным DPI и полная alpha-матрица
K1–K9 остаются самостоятельной приёмкой.

### Закрытые пункты UIA5

- 29.11.2026 — [UIA5.1](#uia51-view-inventory): карта потребителей, 52 исходные проверки Editor.
- 29.11.2026 — [UIA5.2](#uia52-view-activation): интерфейсная композиция,
  фабрики и граф; 38 Hosting и 23 Generator в Release.
- 29.11.2026 — [UIA5.3](#uia53-slot-and-hierarchy): слот, обозреватель и
  сценарий CPU Raster; 44 Hosting, 67 Alloy, 171 Editor в Release.
- 29.11.2026 — [UIA5.4](#uia54-consumer-migration): потребители и пакетные
  ключи переведены, Game и Studio закрепили один набор.
- 29.11.2026 — [UIA5.5](#uia55-acceptance): точный пакетный набор,
  оба нативных Editor-хоста, HUD игры и сценарии Studio прошли.

<a id="editor-header-model-2026-11-28"></a>
## 28.11.2026 — модель хедера Editor и фабрика MenuBar

В `1.2611.28.16-alpha` хедер получает свою `EditorHeaderViewModel` из фабрики
App DI. Модель собирает заголовок, упорядоченные пункты меню и общие команды
кнопок, меню и горячих клавиш. View управляет раскладкой, фокусом и привязками.
`ui.MenuBar(overlays, groups)` разрешает типизированную фабрику через реестр
контролов сессии. Переопределение фабрики проверено в двух окнах с Cobalt
и Microsoft DI.

В Release прошли 1675 тестов Editor, 1374 Alloy, 225 Alloy.Hosting и 46
Argentis.Generator. Windows/OpenGL `--smoke-documents` проверил раскрытие
меню при ширине хедера 350 логических пикселей, сохранение положения кнопок
симуляции, открытие меню симуляции с клавиатуры, восстановление фокуса и
сохранение по Ctrl+S. Отчёт закрытия зафиксировал нулевое число дочерних
процессов, UI-сессий и GPU-ресурсов. Локальные JSON и PNG сохранены в
`TestResults/EditorHeaderModel-20261128/native`.

Пакетный профиль `view-composition` прошёл все шесть прогонов на Raster и
OpenGL. Отчёт — `TestResults/AlloyPackages/EditorHeaderModel-20261128/summary.json`.

<a id="skiasharp-41580-2026-11-28"></a>
## 28.11.2026 — SkiaSharp 4.158.0 и расширенная Windows x64 DLL

Версия TrueMoon — `1.2611.28.15-alpha`. NuGet-подпись официального пакета
SkiaSharp проверена. Commit из nuspec совпал с тегом
`c332e46b6d5e127cc78a03807bd96300c3b6344e`, Skia gitlink —
`b4574ecb9b4292951c64ddce5619628fdaf0451d`. SHA-256 пакета —
`ED624B090FC072E019B21AB96B8160F20F87BF9C4C0C873FF24A7A1FEEC7B2B4`.
[Релиз SkiaSharp](https://github.com/mono/SkiaSharp/releases/tag/v4.158.0).

`BuildNativeInterop.ps1` собрал 1479 целей с MSVC 14.52.37025, SDK
10.0.26100.0, Ninja 1.13.2 и Vulkan GENERAL/HOST patch. Итоговая DLL —
9 228 800 байт, ABI v1 с дескриптором 48 байт. SHA-256 —
`7314B70A78FC532BC99416CF3A881CACFBA3856A90463A49FD50D044ACC487A3`.
Официальная Windows native-зависимость разрешается в `4.158.0`.
[Манифест DLL](../../TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.build.json).

- Debug из исходников и опубликованный Release подтвердили ABI,
  18 внешних чтений Vulkan, 36 GPU-композиций и совпадение контрольных
  точек Raster/OpenGL/Vulkan на трёх viewport. Vulkan validation — 0/0,
  включая teardown. M157 отклонена по версии, штатная M158 — по отсутствию
  экспортов TrueMoon. Оба ожидаемых отказа вернули код 2.
- Первое сравнение Raster остановилось на той же проверке в M157 и M158.
  Тема по умолчанию сделала кнопку полупрозрачной. `RasterProbe` теперь явно
  задаёт непрозрачную кнопку и сохраняет проверку альфа-каналов 0, 128 и 255.
- Строгий `--validation-shadows` на первой сцене в обеих версиях дал
  одинаковые 7 пикселей за допуском в OpenGL, первая точка (495, 93).
  PNG этой сцены для Raster и OpenGL совпали между версиями по SHA-256.
  Профиль `--control-glass` выполнил проверки реального
  размытия, геометрии, ввода и освобождения ресурсов. Каждый прогон сохранил
  18 кадров и 12 сравнений с отмеченными пиксельными отличиями и Vulkan 0/0.
- Из девяти свежих локальных пакетов прошли 36 запусков hosted-потребителей
  и четыре запуска прямого потребителя. Матрица охватывает Raster, OpenGL,
  Vulkan, Cobalt и Microsoft DI, build и publish. SHA-256 DLL внутри
  `.nupkg` совпал с DLL в репозитории.
- `AetherEditorHost --smoke-documents` прошёл в Windows/OpenGL на чистой
  копии проекта, включая узкое меню, сохранение, повторное открытие и
  завершение с нулём активных сессий, дочерних процессов и GPU-ресурсов.
- Сборки `TrueMoon.slnx` Debug и Release прошли. В каждой конфигурации
  прошли 3353 теста по пяти наборам: Alloy 1374, Alloy.Hosting 225,
  Argentis.Generator 46, Editor 1675 и Player 33. Первый Debug-прогон
  Editor дал таймаут сценария повторного открытия сцены. Повтор всего
  набора Editor Debug прошёл.
- Дополнительный Aether Release завершил 3760 тестов, два сценария
  `RepositoryGameProject_FreezesAncestorPropsAndContractReferences` не нашли
  `ManualTests/Game.Logic` из-за фиксированного относительного пути в тесте.
  Повтор этих двух сценариев из каталога стандартной глубины прошёл
  на тех же собранных файлах. Первичный и повторный TRX сохранены.

Нативные журналы и PNG сохранены в `TestResults/SkiaSharp41580-20261128`,
пакеты и сводка — в `TestResults/AlloyPackages/SkiaSharp41580-20261128`.

<a id="uia411-typed-tree-2026-11-28"></a>
## 28.11.2026 — UIA4.11. Типизированные строки дерева

`1.2611.28.14-alpha`. `TreeView.SetItems(source, describe)` принимает типизированный
источник. `TreeRowDetail` хранит числовое поле, а презентер рисует его справа при
достаточной ширине. Иерархия показывает число непосредственных детей в текущем
снимке фильтра. Поле переименования использует границы подписи. Клик по счётчику
по-прежнему выбирает строку.

Снят фиксированный предел 4096. Проверка ссылок на родителей проходит линейно
с одним переиспользуемым путём и без рекурсии. Проверены 8192 плоские строки и
цепочка из 6000 строк с раскрытием по ID. Ошибка источника и некорректный снимок
сохраняют прежнее дерево. `TreeView` удерживает снимок и измеряет раскрытые строки.

Нативный `AetherEditorHost --smoke-hierarchy` в Windows/OpenGL прошёл на синтетической
сцене с тремя объектами. Перетаскивание, Undo/Redo, раскрытие, смена темы, сохранение и
повторное открытие сохранили выбор и геометрию. Счётчик появился при переносе, исчез
после Undo и восстановился после Redo. Edit Preview показал кадр и освободил дочерний
процесс и GPU-ресурсы. Первый smoke обнаружил обращение тестового хоста к именованным
частям вне UI-потока, повтор прошёл после переноса чтения в `UiSession.InvokeAsync`.
Отчёт и PNG в `TestResults/UIA4-20261128-final/native-hierarchy-owner`.

Итоговый Release/net11.0 на `1.2611.28.14-alpha`: 1374 теста Alloy, 225 Alloy.Hosting,
46 генератора Argentis и 1675 Editor. Пакетный `view-composition` прошёл шесть запусков
на Raster и OpenGL с Cobalt, Microsoft DI и потребителем без Cobalt.
TRX — `TestResults/UIA4-20261128-final`. Сводка независимых потребителей —
`TestResults/AlloyPackages/UIA4-20261128-final/summary.json`.

<a id="uia41-editor-keyed-lists-2026-11-28"></a>
## 28.11.2026 — UIA4.1. Списки каталога, переимпорта и слотов

`1.2611.28.13-alpha`, Release/net11.0. `EditorStatusPopupView` и инспектор
заполняют стабильные списки новыми снимками, затем вызывают `RefreshItems()`.
Ключи каталога — `(OpeningId, SourceId)`, переимпорта — `(OpeningId, SourceId, Name)`,
материала — `slot.Id` в пределах поля. Обработчик принимает данные текущей строки
или открывает выбор из актуального снимка рендера.

Прошла 41 адресная проверка. Маршрутизируемый клавиатурный ввод подтвердил
переупорядочивание с сохранением экземпляра и фокуса, чтение новой записи,
освобождение удалённой строки и скрытие пустого списка. Переход к единственному
материалу сохранил semantic ID в общей кнопке. Каталог также применяет текущую
запись после reattach. TRX — `TestResults/UIA4-20261128-keyed/editor-keyed-final.trx`.

<a id="uia415-affordances-2026-11-28"></a>
## 28.11.2026 — UIA4.15 G. Подсказки и команды

`1.2611.28.12-alpha`, Release/net11.0. Подсказка открывается наведением.
`TooltipText` задаётся отдельно от доступного имени, задержка при наведении
берётся из текущей темы (`Theme.TooltipDelay`, по умолчанию 500 мс).
`OverlayHost` владеет показом и закрывает подсказку при изменении геометрии цели,
открытии меню или detach. `UiKeyGesture` задаёт нормализованное сочетание и
его подпись. Кнопка хедера и меню используют один экземпляр команды. Глобальный
ввод команд документа использует его при наличии хедера. Статусная кнопка
«Отмена» объявляет собственное действие для текущей операции.

Прошли 1372 теста Alloy и 1673 теста Editor. Проверки подтвердили отдельный текст
подсказки, задержку 125 мс из темы, hover отключённой кнопки без смены фокуса,
отмену при открытом меню и сужении окна, а также подсказку с длинным путём.
`AetherEditorHost --smoke-documents` прошёл в Windows/OpenGL, включая узкое меню,
команды документа и освобождение ресурсов. Отчёты — `TestResults/UIA4-20261128-G`.

<a id="uia414f2-text-wrap-2026-11-28"></a>
## 28.11.2026 — UIA4.14 F.2. Перенос текста

`1.2611.28.11-alpha`, Release/net11.0. Прошли 1372 теста Alloy и 1672 теста Editor.
Обычный `Text` принял перенос подсказки. На длинном Unicode-тексте с CRLF, пустой
строкой и суррогатными парами совпали состав строк, границы и все пиксели кадра
CPU Skia. Проверки Light/Dark для оформления сохранились. Пакетный `view-composition`
прошёл с локальными пакетами точной версии. Артефакты — `TestResults/UIA4-20261128-F2`
и `TestResults/AlloyPackages/UIA4-20261128-F2-exact`.

<a id="uia416-layout-migration-2026-11-28"></a>
## 28.11.2026 — UIA4.16 E. Раскладки Editor

`1.2611.28.9-alpha`, Release/net11.0. Порядок адресных прогонов: строка свойства (2),
консоль (9), контейнеры viewport и inspector (48), заголовки компонентов (32),
строки Transform (79), иерархия с переименованием (50), области главного окна (55).
Сохранены геометрия колонок, маршрут фокуса и привязка поля имени к строке дерева.
`EditorLayout` сохраняет сцену под островами в overlay-режиме и общий бюджет боковых
панелей через один расчёт для measure и arrange.

Итоговый Editor Release: 1671/1671. В Windows/OpenGL прошёл
`AetherEditorHost --smoke-documents` на чистой копии сцены: открытие, фокус и выбор
объекта, SaveAs, конфликт, восстановление, смена темы, resize, повторное открытие
и завершение с нулём активных сессий, дочерних процессов и GPU-ресурсов.
Первый запуск на копии с результатами предыдущей приёмки остановился из-за
существующего файла SaveAs. TRX и чистый нативный отчёт в `TestResults/UIA4-20261128-E`.

<a id="uia413c-header-hint-style-2026-11-28"></a>
## 28.11.2026 — UIA4.13 C. Оформление подсказки хедера Editor

`1.2611.28.7-alpha`, Release/net11.0. Подсказка в `OverlayHost` получает
свой `IViewStyle<EditorHeaderHintView>`. Стиль применяет текущие
`Theme.MenuBackdrop`, `Theme.Surface` и `Theme.MenuShadow`.
Отступы, граница, скругление и раскладка текста сохранены.

`HeaderHint_UsesThemeShadowAndKeepsLegacyPixelsOutsideItsFootprint` проверил
Light и Dark на CPU Skia с фиксированным Noto Sans. С отключённой тенью
весь кадр совпал с эталонным `Border` прежнего оформления. Тень затемняет
пиксели под подсказкой, а изменения ограничены её областью рисования.
`HeaderHint_UsesOpaqueThemeSurfaceWhenBackdropIsDisabled` проверил
непрозрачную подложку при `MenuBackdrop = null`. До правки все три случая
воспроизвели отсутствие тени. После правки прошли 3 адресных и 1669 тестов
полного набора Editor, 0 ошибок и пропусков.

Windows/OpenGL `AetherEditorHost --smoke-documents` подтвердил подсказку,
раскрытие меню на штатном и узком окне и освобождение ресурсов.
CPU PNG, TRX и нативные отчёты сохранены в `TestResults/EditorHeaderStyle-20261128`.

<a id="uia413b-header-fixes-2026-11-28"></a>
## 28.11.2026 — UIA4.13 B. Регрессии хедера Editor

`1.2611.28.6-alpha`, Release/net11.0. `NarrowExpandedMenu_KeepsSimulationButtonsInPlaceAndStopReachable`
проверяет ширины 367, 368 и 480, включая маршрутизацию клика Stop в режиме Playing.
`TitleBarReflowWithoutViewportChange_UpdatesFileGroupAndHandsOffFocus` проверяет переход
373 → 361 → 373 с постоянным viewport, освобождение файловой кнопки и фокус меню.
`FileBranch_UsesSessionFactoriesOnAttachAndEveryRecreation` проверяет фабрики стека
и кнопок до сужения и после расширения. Тесты генератора сравнивают явное и сокращённое
создание слота и проверяют `NamedOptional` внутри `BuildSubtree`.

TRX: Editor — 1666, Argentis Generator — 46, Alloy — 1359, Hosting — 225.
Во всех четырёх наборах 0 failed и 0 skipped.

`AetherEditorHost --smoke-documents` прошёл в Windows x64/OpenGL при масштабе 1,5.
Тестовое окно уменьшено до framebuffer 708×1200, ширина хедера 350 логических единиц.
Кнопки симуляции сохранили позиции 261, 293 и 325 и ширину 32. Файловое меню открыто
мышью, группа «Симуляция» — с клавиатуры, Escape вернул фокус кнопке раскрытия.
После восстановления исходного размера вернулась файловая ветвь. Закрытие
освободило сессию и все заявленные ресурсы. Отчёт и PNG находятся в
`TestResults/EditorHeaderFix-20261128/native-final`.

<a id="closed-plan-items"></a>
## Закрытые пункты плана

Указатель фиксирует проверенный объём и ведёт к подробностям. Архивация плана не означает
повторного прогона или приёмки текущей версии.

| Закрыто | ID | Результат и проверенный объём |
|---|---|---|
| 11.12.2026 | UIA6 Resources | Типизированные ключи, `ui.Icon` и `ui.Image`, заглушки и владение декодированными ресурсами. Пакетная форма прошла в обоих хостах, `BrandIcon` использует штатный ключ. [Проверки](#uia6-resources-2026-12-11). |
| 11.12.2026 | UIA6 Локализация формы | `UiTextKey`, каталоги `en`/`ru`, Fluent-переключение, резервный перевод и количественные формы. В обоих пакетных хостах проверены два окна, сохранение редактора, фокуса, выделения и черновика. [Проверки](#uia6-localization-2026-12-11). |
| 11.12.2026 | UIA6 Локализация заголовка | Меню «Файл», сохранение и подсказки. В обеих раскладках проверены смена языка при открытом popup, однократное сохранение и возврат фокуса после сохранения и Escape. [Проверки Aether](../engine/HISTORY.md#editor-header-localization-2026-12-11). |
| 13.12.2026 | UIA6 Выбор языка | В меню «Вид» доступны русский и английский через `MenuAction.SelectLanguage`. В обеих раскладках проверены закрытие меню, возврат фокуса и изоляция другого окна. [Проверки Aether](../engine/HISTORY.md#editor-view-menu-language-2026-12-13). |
| 13.12.2026 | UIA6 Композиция каталогов | Конфликт, резервные переводы и изоляция окон прошли в обоих пакетных хостах. Заголовок Aether использует общий каталог. [Проверки](#uia6-composed-localization-2026-12-13). |
| 27.11.2026 | UIA4.1 | Keyed `BindItems` и первые четыре группы строк инспектора. [Замеры и прикладные проверки](#uia4-completed). |
| 27.11.2026 | UIA4.2 | Воспроизводимая [база стоимости View-слоя](PERFORMANCE_BASELINE.md#uia42-view-cost-2026-11-27). |
| 27.11.2026 | UIA4.3 | Кэш measure/arrange и адресная инвалидация; [контроль повторного layout и правки листа](PERFORMANCE_BASELINE.md#uia43-addressable-layout-2026-11-27). |
| 27.11.2026 | UIA4.3.1 | [Viewport-виртуализация плоских списков](PERFORMANCE_BASELINE.md#uia431-viewport-virtualization-2026-11-27) проверена в движке; потребителя приложения нет. |
| 28.11.2026 | UIA4.4 | Стоимость узла, освобождения и области View уменьшена; [срезы и замеры](#uia4-completed). |
| 28.11.2026 | UIA4.5 | Условный слот, поповеры и legacy-блок свойств; [границы и замеры](#uia4-conditional-and-converters). |
| 28.11.2026 | UIA4.6 | Типизированные преобразования привязок; [ввод и ошибки](STATUS.md#uia46-binding-converter), без замера стоимости. |
| 28.11.2026 | UIA4.7 | [Генерация именованных частей](STATUS.md#uia47-generated-view-parts-2026-11-28) и переход инспектора на неё. |
| 28.11.2026 | UIA4.8 | [Явный выбор DI-конструктора и проверка графа регистраций](STATUS.md#uia48-view-registration-contract-2026-11-28). |
| 28.11.2026 | UIA4.9 | [Реестр вкладов активации](STATUS.md#uia49-view-activation-registry); выбор вклада и пакетный потребитель. |
| 28.11.2026 | UIA4.10 | [Отложенная синхронизация дерева](STATUS.md#uia410-deferred-tree-sync-2026-11-28) и миграция инспектора. |
| 28.11.2026 | UIA4.1, прикладной срез | [Три списка Editor](#uia41-editor-keyed-lists-2026-11-28) переведены на keyed `BindItems`. |
| 28.11.2026 | UIA4.11 | [Типизированные строки TreeView](#uia411-typed-tree-2026-11-28), снят предел 4096. |
| 28.11.2026 | UIA4.12 | [Grid и общие размеры](#uia4-remaining-archived), включая пакетную приёмку и замеры. |
| 28.11.2026 | UIA4.13 | [Хедер и оформление подсказки](#uia4-remaining-archived), включая узкое окно. |
| 28.11.2026 | UIA4.14 | [Эллипсис и перенос](#uia4-remaining-archived), включая сравнение CPU-пикселей. |
| 28.11.2026 | UIA4.15 | [Подсказки из темы и общие команды](#uia415-affordances-2026-11-28). |
| 28.11.2026 | UIA4.16 | [Семь раскладок Editor](#uia416-layout-migration-2026-11-28). |


<a id="uia4-remaining-archived"></a>
## UIA4.11–UIA4.16 — архив критериев и этапов

Закрыто 28.11.2026. Исходный порядок, критерии и ограничения приведены ниже.
Результаты отдельных срезов:

| ID | Проверенный результат |
| --- | --- |
| UIA4.11 | [Типизированные строки и проверка иерархии](#uia411-typed-tree-2026-11-28). |
| UIA4.12 | [Grid, A](PERFORMANCE_BASELINE.md#uia412a-grid-layout-2026-11-28) и [общие размеры, D](PERFORMANCE_BASELINE.md#uia412d-shared-size-2026-11-28). |
| UIA4.13 | [Хедер, B](#uia413b-header-fixes-2026-11-28) и [оформление подсказки, C](#uia413c-header-hint-style-2026-11-28). |
| UIA4.14 | [Эллипсис, F.1](PERFORMANCE_BASELINE.md#uia414f1-text-fit-2026-11-28) и [перенос, F.2](#uia414f2-text-wrap-2026-11-28). |
| UIA4.15 | [Подсказки и команды, G](#uia415-affordances-2026-11-28). |
| UIA4.16 | [Семь раскладок Editor, E](#uia416-layout-migration-2026-11-28). |

### Исходная постановка аудита 27–28.11.2026

| ID | Подтверждённое ограничение (исходники) | Задача | Когда задача закончена |
|---|---|---|---|
| UIA4.11 | `TreeView` — нарисованный контрол со строковыми ключами вне модели View: `TreeItem(Id, ParentId, Text, Icon)` (`TreeItem.cs:8`), `SetItems` с лимитом 4096 и обходом предков на каждый вызов (`TreeView.cs:71-108`), фиксированный `RowHeight`; состояние сущности кодируется текстом подписи | Отдельно после UIA4.1 и UIA4.3: типизированное содержимое строки дерева без потери текущего маршрута ввода и Undo иерархии | Иерархия Editor показывает хотя бы одно поле помимо текста и иконки; лимит 4096 снят или задокументирован как контракт с измеренной причиной |
| UIA4.12 | Этап A закрыт 28.11.2026: `Grid` с дорожками `Auto`/`Star`/`Pixel`, `Min`/`Max`, spans, `.Cell` и attached-размещением (`Argentis/Layout/Grid.cs`, `GridTrack.cs`, `GridLength.cs`). Хедер Editor переведён на этапе B. | Перевод следующих экранов — [этап E](#uia412-chrome-layout-plan); `SharedSizeGroup` — отдельно, этап D. | Контракт размеров и отказ до изменения дерева проверены (`GridLayoutTests`); стационарный проход сетки не добавляет аллокаций — 0 байт против 120…44 272 байт у ручной формы ([замер](PERFORMANCE_BASELINE.md#uia412a-grid-layout-2026-11-28)). |
| UIA4.13 | Этап B закрыт 28.11.2026. Файловая ветвь использует фабрики сессии, а меню и подпись занимают остаток ширины после размещения правых кнопок. [Проверки](HISTORY.md#uia413b-header-fixes-2026-11-28). Оформление подсказки остаётся в её контролах. | [Этап C](#uia412-chrome-layout-plan): явный стиль поддерева подсказки в `OverlayHost`. | Подсказка и её тень проверены в Light и Dark без правки контролов подсказки. |
| UIA4.14 | `Text.FitSingleLine` переизмеряет и собирает каждый префикс; `HeaderHintText` вручную переносит текст (`Text.cs:36-41`, `EditorHeaderView.cs:419-450`). | [Этапы F.1 и F.2](#uia412-chrome-layout-plan): сначала удешевить эллипсис без смены семантики, отдельно ввести перенос `Text` и измерение диапазона. | F.1: совпадение с линейным оракулом и меньше измерений на контрольных длинных строках. F.2: контракт переноса и пиксели подсказки подтверждены отдельно. |
| UIA4.15 | Аффордансы собраны в экране вручную: hover-машинерия `DelayedHoverHint` + `PreviewInput`/`AdvanceFrame`/`NeedsFrame` с задержкой литералом `TimeSpan.FromMilliseconds(500)` (`EditorHeaderView.cs:300-330`, `:70`, `:309`), текст подсказки берётся из `AccessibleName` (`:328`); акселератор существует как часть строки подписи (`:160-163`, `:227-230`) и второй раз — в ручной цепи `Ctrl` внутри `HandleInput` (`:278-299`); доступность каждой команды — `switch` по enum в конструкторе (`:96-118`) | Отдельное обсуждение контракта: подсказка как возможность контрола с токеном задержки и отдельным `TooltipText`, бинды клавиш объявляются рядом с командой и разбираются одним входным проходом, доступность перестаёт быть `switch` | Контракт согласован и записан; хедер, меню и статус-бар берут подпись, акселератор и доступность из одного источника |
| UIA4.16 | Позиционные layout'ы остаются за пределами хедера (инвентарь — переопределения `MeasureCore` и `ArrangeCore` в `TrueMoon.Aether.Editor.UI`): `EditorView.cs:348-390` — два `MeasureCore`/`ArrangeCore` на `Children[0]`…`Children[3]` с литералами `6`, `280`, `60` и кастомом `(Text)Children[3]`; `Editing/EditorInspectorView.cs:936-947` — заголовок и два действия по индексам, литерал `3`; `Editing/TransformEditor.cs:43-52` — мера и раскладка по `Children[0]`/`Children[1]`; `Diagnostics/EditorDiagnosticsView.cs:314-341` — `ConsoleLayout` с полем-индексом `_headers`, `Children[i]`, `Children[^2]`, `Children[^1]`, литералами `4`, `8` и статической `IFactory<ConsoleLayout>` (`:24`); `PropertyRow.cs:17-20` — две колонки строки свойства: фиксированная мера `260`×`36` и `Math.Min(116, area.Width * .45f)`, раскладка по `Children[0]`/`Children[1]`; `Hierarchy/EditorHierarchyView.cs:208-228` — раскладка поля переименования поверх строки и фиксированный `Math.Min(240, …)`. Кроме того `EditorLayout.cs:51-84` раскладывает регионы окна именованными полями, но с той же ручной арифметикой и литералами `1100`×`680`, `640`, `44` | Перевод этих экранов на `Grid`/`HStack` после UIA4.12/UIA4.13, по одному экрану за прогон; `PropertyRow` — первый кандидат, это примитив строки инспектора | У каждого экрана свой тест хит-теста и фокуса проходит без изменения контракта; в экране не осталось `Children[k]` для размещения |

<a id="uia412-chrome-layout-plan"></a>
**UIA4.12…UIA4.16 — контракт и этапы, уточнённые по ревью 28.11.2026.**
Работа этапа A закрыта 28.11.2026; этапы B…F запланированы. Основание этапов — чтение исходников
Argentis и Editor; это не отчёт о реализации или приёмке этапов B…F.

- Размеры колонок и строк: типизированный `GridLength` (`Auto`, `Star(share)`, `Pixel`) и
  строковая перегрузка `"1*, Auto, 96"` с диагностикой, в которой названы спецификация и позиция.
- Размещение: и fluent `.Cell(row, column, child)` / `.Cell(row, column, rowSpan, columnSpan, child)`,
  и публичные attached-свойства `Grid.RowProperty`, `ColumnProperty`, `RowSpanProperty`,
  `ColumnSpanProperty`, `RowSpacingProperty`, `ColumnSpacingProperty` по механике `StackBase.FillProperty` (`StackBase.cs:10`), которую родитель
  читает через `child.Get(...)`. Оба способа входят в этап A. `.Cell` задаёт локальное значение в тех же
  свойствах; стили и привязки строк используют обычный приоритет свойств ([правила View](../../AGENTS.md)).
- Колонки и строки имеют `Min`/`Max`. Контракт зафиксирован до этапа A и реализован в нём: `Star` при
  бесконечном ограничении оси (`ScrollViewer`) остаётся на `Minimum` дорожки, при нехватке оси `Star`
  сначала опускается до `Minimum`, а `Auto` и `Pixel` не сжимаются — контент выходит за сетку;
  span доращивает `Auto`-дорожки внутри своего диапазона, порядок — колонки, затем строки.
  Деление остатка поровну в `StackBase.Share` не задаёт этот контракт.
- `SharedSizeGroup` и `SharedSizeScope` входят только в этап D. Группа разрешается по ближайшему предку
  с таким scope; согласование — один повторный measure затронутых `Auto`-строк и колонок, без итераций
  до сходимости. Отсутствующий scope и одна группа на двух осях дают диагностику, без тихого отката.
  До D `Grid` поставляется без общих размеров; граница фиксируется в `TrueMoon.Argentis/PACKAGE.md`.
- Режим хедера определяет View по фактической логической ширине области хедера, а не по
  ширине всего viewport. Переключение `ConditionalContent` выполняется вне `MeasureCore`/`ArrangeCore`,
  в очереди текущего attach (UIA4.5).
- `Margin`, `Padding`, `Min`/`Max`, `Width`/`Height`, `HorizontalAlignment`/`VerticalAlignment`
  повторно не реализуются: их обрабатывает `Element.Measure`/`Arrange` (`Element.cs:644-664`),
  `Grid` выдаёт только прямоугольники ячеек.

Этапы, каждый — отдельный прогон и запись в статусе:

- **A. Базовый `Grid` в движке.** Закрыт 28.11.2026 (`1.2611.28.2-alpha`): типизированные и
  строковые определения, `.Cell`, attached-свойства и spans; групп размеров нет. `GridLayoutTests`
  (22 теста) проверяют граничные контракты, изменение размещения у присоединённого ребёнка и отказ
  до мутации дерева; `GridCellTests` (2 теста генератора) — `Named` и выводимую роль внутри
  `.Cell(...)`, генератор менять не пришлось. Пакетный профиль `view-composition` подтверждает
  публичный API: потребитель собирает `Grid` через `ui.Grid().WithRows/WithColumns/Cell`, проверяет
  дорожки, attached-размещение, `Pixel`/`Star`-колонки и span по `Bounds`. Группа `layout-grid`
  (8/64/512 ячеек) сравнивает `BuildScene`, `MeasureRepeat`, `ArrangeAfterLeafEdit` и `StarRemeasure`
  с ручным layout той же сцены — [первый замер](PERFORMANCE_BASELINE.md#uia412a-grid-layout-2026-11-28).
  `Grid` поставляется без приложения-потребителя: перевод экрана решается по числам этой пары.
- **B. Миграция `EditorHeaderView` после A.** Закрыта 28.11.2026 на `1.2611.28.6-alpha`.
  `Grid` резервирует ширину для файловых кнопок и группы симуляции. Меню и подпись делят
  остаток. Порог 368 проверяется по ширине хедера после layout, включая изменение
  геометрии родителя при прежнем viewport. При сужении `ConditionalContent` освобождает
  файловую ветвь, а её фокус уходит в `Menu.MoreButton`. При расширении `BuildSubtree`
  создаёт ветвь через фабрики сессии. Генератор читает `new(...)` и `NamedOptional`
  внутри фабрики. UiSession и Windows/OpenGL smoke подтвердили геометрию и меню
  на узком окне. [Результаты](HISTORY.md#uia413b-header-fixes-2026-11-28).
- **C. Оформление хедера и подсказки** (UIA4.13). Стили хедера — в `EditorHeaderViewStyle`; для
  подсказки — явный стиль её поддерева, поскольку родитель в дереве — `OverlayHost`, а не хедер.
  Использовать существующие значения Theme там, где они есть. Добавить `Theme.MenuShadow` и
  проверить CPU raster в Light/Dark: видимая тень, подложка и границы подсказки, без
  непредусмотренных изменений остальных пикселей. Замер аллокаций не заменяет визуальную проверку.
- **D. Только общие размеры дорожек.** Тесты согласования, изоляции соседних scope и отказов:
  группа без scope и группа на двух осях. `SharedGroupResolve` сравнивает тот же layout с группами
  и без них; если добавка превышает 5 % времени measure при 512 ячейках, до публикации зафиксировать
  решение об ограничении в плане и `PACKAGE.md`.
- **E. остальные позиционные layout'ы** (UIA4.16) — `PropertyRow.cs:17-20`,
  `Diagnostics/EditorDiagnosticsView.cs:314-341`, `EditorView.cs:348-390`,
  `Editing/EditorInspectorView.cs:936-947`, `Editing/TransformEditor.cs:43-52`,
  `Hierarchy/EditorHierarchyView.cs:208-228`, затем регионы окна `EditorLayout.cs:51-84` — по экрану
  за прогон. Вне кандидатов: `EditorIsland.cs:59-62` (сдвиг открытой панели) и
  `EditorViewport.cs:82-83` (фиксированные границы изображения) — намеренные layout'ы, не сетка.
- **F.1. Эллипсис** (UIA4.14). Снизить число измерений и аллокаций без смены правила «самый длинный
  помещающийся префикс». Сравнить с текущим линейным оракулом на Unicode и немонотонном поставщике
  метрик; `ITextLayoutService` не обещает монотонной ширины `префикс + …`, поэтому бинарный поиск
  сам по себе контракту не соответствует. Замер до/после — строки 60–120 символов; существующие
  оракулы хедера и статус-бара не ослаблять.
- **F.2. Перенос `Text`** (UIA4.14) — отдельный срез после F.1. Уточнить перенос по строкам и границам
  текстовых элементов, измерение и рисование одной раскладки. Range-перегрузка `ITextLayoutService`
  с default-реализацией сохраняет поддержку существующих провайдеров. Сверить строки, меру
  и пиксели прежней подсказки до замены `HeaderHintText` на `Text`.
- **G. Аффордансы и команды** (UIA4.15) — после B и C; сначала согласование контракта, затем код.

F.1 и F.2 выполняются после B и C. Версия поднимается по общей схеме; публичные изменения A, D
и F.2 требуют записи в `TrueMoon.Argentis/PACKAGE.md` и соответствующей пакетной приёмки.

**Вне области UIA4:** reference identity действующего `BindItems` как совместимый путь, отложенный
`Content` при первом attach (принято в [UIA1f.11](PLAN.md#uia1f11-contextual-content)), сам reentrancy-замок,
accessibility/IME и multi-monitor DPI — у них свои маршруты плана.

#### Исходные критерии прикладного среза UIA4.1

В инспекторе четыре группы строк уже на keyed `BindItems`; кнопки слотов материалов в
`EditorInspectorView.RefreshSlotPickers` и списки каталога и переимпорта в `EditorStatusPopupView`
всё ещё ведутся вручную. Перевести оба списка popup, затем кнопки слотов на существующий API;
от `Grid` и `BindVirtualizedItems` работа не зависит.

- В popup `ProjectModels` и `ModelReimports` заменяются целыми снимками. Каждая привязка получает
  стабильный список View; по уведомлению обновляется его содержимое, затем вызывается
  `RefreshItems()`. Привязка к однократно прочитанному снимку останется на старом экземпляре.
- Сохранить идентичность каталога `(OpeningId, SourceId)`, переимпорта `(OpeningId, SourceId, Name)`
  и слота `slot.Id` в пределах строки свойства. `rebind` обновляет данные живой строки; обработчики
  читают их при клике, а не захватывают первоначальную запись.
- Приёмка через маршрутизируемый ввод: с новым снимком и теми же ключами сохранить экземпляр и
  фокус доступной строки, привести порядок к порядку источника и выполнять действие над актуальной
  записью. Проверить удаление строк и пустое состояние. Сравнить один и тот же сценарий в popup
  и инспекторе; до этого `BindItems` не расширять.

<a id="uia4-completed"></a>
### UIA4.1–UIA4.10 — архив аудита View-слоя, 27–28.11.2026

Ниже сохранены исходные ограничения, решения, критерии и результаты из плана.
[Открытые пункты UIA4](PLAN.md#uia4-view-layer-audit) остаются в плане.

Основание — чтение исходников `TrueMoon.Argentis` (Element, Views, Bindings, Layout,
Styling), `TrueMoon.Alloy/Runtime`, `TrueMoon.Alloy.Hosting`, `TrueMoon.Argentis.Generator`
и потребителя `TrueMoon.Aether.Editor.UI`. Это статический разбор: сборка, тесты и нативные
прогоны этого среза не выполнялись, код и версия не менялись. Строки соответствуют рабочей
копии 27.11.2026. Ни один пункт не вводит публичный API до согласования контракта; стоимость
подтверждается прогоном по [PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md), а не оценкой.

| ID | Подтверждённое ограничение (исходники) | Задача | Когда задача закончена |
|---|---|---|---|
| UIA4.1 | `BindItems` не вызывается ни в одном прикладном экране (`TrueMoon.Aether.Editor.UI`, `TrueMoon.Aether.Player`); `Editing/EditorInspectorView.cs:283-346,587-593` ведёт строки 12 словарями адресов, ручными `Items.Move` и `Dispose`. Причины в движке: одна привязка на контейнер (`Layout/ElementCollection.cs:10-16`), идентичность строки = ссылка на item (`Bindings/CollectionBinding.cs:12,74-82`), `Changed` игнорирует аргументы и делает полный снимок с пятью коллекциями на каждое изменение (`Bindings/CollectionBinding.cs:67-116,148-153`), источник только `ObservableCollection`/`ReadOnlyObservableCollection` (`Views/UiBuildExtensions.cs:238-251`) | Привязка детей со стабильным ключом, источником `IReadOnlyList` и явным refresh, инкрементальный reconcile с переупорядочиванием и несколько привязок на контейнер. Совместить с пунктом 1 [повторного использования UI](PLAN.md#ui-reuse-study); вывод «адресного обновления достаточно» пересматривается явно | Один экран Editor переведён с ручных словарей; при изменении одной строки создаётся одна строка, фокус, ввод и прокрутка сохранены; аллокации и время кадра сравнены с той же сценой до правки |
| UIA4.2 | Точечной стоимости View-слоя нет: есть только K9 Settings (195 элементов, property-edit `MeasureCore` 278–483 µs, 120 КБ/кадр в Update, «dirty-subtree layout не объявляется») и ни одного измерения `Get`/`Set`/`Invalidate`, привязок и пересборки списков; `Benchmarks/` содержит только Cobalt и Enerit | Измерить фазы `Get`/`Set`/`Invalidate`, `PropertyBinding` (Expression и `Compile` на каждую привязку, `Bindings/PropertyBinding.cs:32`), `CollectionBinding.Synchronize` и аллокации на узел (`Element.cs:13-16`) на масштабируемой сцене; закрепить бюджеты в PERFORMANCE_BASELINE | Сцены и команды воспроизведения опубликованы, пара до/после имеет совпадающие scene/harness fingerprints; по каждой цифре назван следующий кандидат на оптимизацию |
| UIA4.3 | Layout всегда полный обход. Снято 27.11.2026 в части кэша: `UiSession.cs:375-379` вызывает `Root.Measure`/`Root.Arrange`, `PrepareInputLayout` повторяет обход на вводе; кэша валидности measure у `Element` не было — теперь `_measureValid`/`_arrangeValid` по ограничению размера и экземпляру `ITextLayoutService` (`Element.cs:33-37`, `:549-576`); `Text.ValueProperty` помечен `Invalidation.Layout` (`Text.cs:9`); `Invalidate` поднимается к корню, но снимает кэш только на этом пути (`Element.cs:268-270`); `ScrollViewer` вторично меряет контент только когда ему нужны снятые под скроллбар единицы (`Layout/ScrollViewer.cs:86-97`) | Адресная инвалидация поддерева и кэш measure/arrange — сделано 27.11.2026; viewport-виртуализация `ElementList` вынесена в UIA4.3.1 (пункт 2 [повторного использования UI](PLAN.md#ui-reuse-study), PA10) | Выполнено 27.11.2026: при изменении одного свойства `MeasureCore`/`ArrangeCore` неизменённые поддеревья не обходятся (`TrueMoon.Alloy.Tests/LayoutInvalidationTests.cs`), `Update` без изменений сохраняет 0 measure/arrange, CPU и аллокации зафиксированы парой до/после |
| UIA4.3.1 | Снято 27.11.2026. Виртуализации списков не было: `ElementList` (`Layout/ElementList.cs`) меряет и раскладывает всех детей, `ScrollViewer` строит контент целиком (`Layout/ScrollViewer.cs:91-119`). Теперь `Layout/VirtualizingStack.cs` реализует только окно видимости плюс `Buffer` с каждой стороны (`BufferProperty`, `EstimatedRowHeightProperty`, `WindowStart`/`WindowLength`); узлов вне окна не существует, а extent строится из измеренных высот строк и среднего по ним для нереализованных. Ключевая привязка окна — `Bindings/VirtualizingCollectionBinding.cs` поверх `IReadOnlyList` (`ElementExtensions.BindVirtualizedItems`), уведомление источника только помечает окно устаревшим; вышедшая из окна строка уходит в пул и переиспользуется, фокус и hover с неё снимаются (`Recycle`). Без предка `ScrollViewer` окно не определено — реализуются все строки; строки не используют `StackBase.FillProperty` | Viewport-виртуализация `ElementList` по образцу отрисованных строк `TreeView`: узлы за пределами окна не участвуют в measure/arrange и отрисовке, прокрутка и клавиатурный маршрут не меняются | Выполнено 27.11.2026: сборка сцены 2496 строк — 746/729 µs и 996 400 байт против 19 589/17 831 µs и 20 209 624 байт у того же списка без виртуализации; шаг прокрутки — 56/54 µs и 106 856 байт против 401/391 µs и 199 792 байт; вставка и удаление строки вне окна — 8 µs и 448 байт против 1 730/1 669 µs и 668 080 байт. Окно с буфером, переиспользование пула, extent, `ScrollToEnd` и фокус закреплены десятью тестами `VirtualizingListTests`; пара до/после — [PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md#uia431-viewport-virtualization-2026-11-27) |
| UIA4.4 | Снято 27.11.2026 в части состава узла, пакетной вставки и освобождения: четыре коллекции на узел аллоцировались eagerly (`Element.cs:14-17`) — первые два локальных значения живут в inline-слотах `_localKey`/`_localValue` и `_localKey2`/`_localValue2` (`:257-277`), словарь и остальные коллекции заведены по необходимости, отложен и словарь базы (`PropertiesBase.cs:5`); пакетная вставка не раскрывает детей в `[owner, .. children]` — блокировка поверх массива вызывающего (`Layout/ElementCollection.cs:55-80`, `TreeChange.cs:52-69`), набор проверки дубликатов переиспользуется (`ElementCollection.cs:62`); `DetachCore` больше не собирает поддерево LINQ-ом, обход индексный в `[ThreadStatic]`-буфер (`Element.cs:494-504`, `:539-578`), очередь уведомлений и список инвалидаций `TreeChange` переиспользуемые (`TreeChange.cs:19-21`, `:98-112`, `:146-158`). Освобождение закрыто 28.11.2026 полностью: сам объект `TreeChange` арендуется из `[ThreadStatic]`-стека и возвращается в пул разблокированным и пустым (`TreeChange.cs:22-27`, `:31-105`, `:189-214`), освобождение ребёнка идёт без делегата `Action` — `RunDispose` (`TreeChange.cs:128-133`, `Element.cs:721`). Закрыто числом без правки: `Get<T>` при промахе — две стилевые цепочки и примерно 14 `ReferenceEquals` с виртуальными `Theme*` (`Element.cs:212-237`) стоят 0 µs и 0 байт на чтение. Закрыто 28.11.2026 четвёртой частью: отдельный объект `ElementScope` на каждый View удалён — имена частей, их индекс при `TreeChange` и разрешение стиля выполняет сам `View` (`Views/View.cs:161-240`), а `View` больше не наследует `ContentControl`: слот контента (`Child`, `Children`, `SetContent`) объявлен прямо в нём (`Views/View.cs:17-51`) | После UIA4.2 сократить постоянные затраты узла и цену освобождения: отложенные коллекции, inline-слоты значений и переиспользуемые буферы — сделано 27.11.2026; компактное хранилище измерено и сокращено, кэш вычисленного значения в пределах кадра не вводился. Приоритет local → Style → стиль View → Theme → default и контракт `Get/Set/Clear` не меняются | Часть закрыта: 469 байт на узел вместо 550 и 160 байт на отсоединение с освобождением вместо 395 — [пара до/после](PERFORMANCE_BASELINE.md#uia44-detach-and-store-2026-11-27); второе значение стоит 24 байта, третье — 240 (словарь), `Get` закрыт нулём стенда. Третья часть 28.11.2026: освобождение subtree — 0 байт на узел вместо 160, постоянные затраты узла 469 → 427 байта — [замер](PERFORMANCE_BASELINE.md#uia44-change-pool-and-dispose-2026-11-28). Четвёртая часть 28.11.2026: узел View дешевле на 32 байта (−79 872 байта при 2496 строках), проход по готовой сцене — те же байты, охранная `node-cost` совпала побайтово — [замер](PERFORMANCE_BASELINE.md#uia44-view-scope-2026-11-28); строка закрыта |
| UIA4.5 | Снято 27.11.2026 в части одной условной ветки, остаток закрыт 28.11.2026. Контент объявляется один раз навсегда (`Views/View.cs:53-60` и флаг `_contentPreparationStarted`), поэтому условные поддеревья делались через `IsVisible` и ручной `SetContent(null)`+`Dispose` (`Editing/EditorInspectorView.cs:560-571` до переноса, `EditorView.cs:287`). Теперь есть `Layout/ConditionalContent.cs`: typed `State` (и `StateProperty` для привязки), фабрика `TState → Element?`, равный запросу состояние оставляет установленную ветвь, `null` снимает её, снятая ветвь освобождается самим слотом, пересборка идёт через очередь диспетчера текущего attach (`ConditionalContent.cs:13-102`); legacy-блок свойств Editor тоже переведён на слот (`EditorView.cs:185-186`, `:281-321`) | Декларативный условный слот (состояние → фабрика или снятие) с сохранением экземпляра при совместимом состоянии; пересечься с пунктом 1 [повторного использования UI](PLAN.md#ui-reuse-study) | Выполнено для одной ветки: поповер мешей, материалов и слотов инспектора и область состояний AlloyTest обходятся без ручного `SetContent(null)`/`Dispose`, снятая ветвь освобождается слотом, повторное открытие после закрытия пересобирает строки — равный запрос этой проводкой не достигается ([замер](PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27), 26 методов / 33 случая в `ConditionalContentTests`, проводка поповера — `InspectorRenderChoicesWiringTests`). Остаток закрыт 28.11.2026: панель блока свойств держит `ConditionalContent<PropertySetToken?>`, модель отдаёт токен ключей и значений — уведомление с тем же набором из 2496 строк стоит 40 016 байт и 3,1–4,3 µs вместо 1 865 456 байт и 2193–2240 µs ручной замены ([замер](PERFORMANCE_BASELINE.md#uia45-property-token-slot-2026-11-28)); остались несколько именованных секций в одном слоте и условные части генератора (UIA4.7) |
| UIA4.6 | Снято 28.11.2026. Преобразования значений в привязках не было: converter и формат в Argentis отсутствовали, поэтому ViewModel отдавал готовые строки (`SelectionText`, `SourceText`, `DiagnosticsText` в `Editing/IEditorInspectorViewModel.cs`), то есть знал о представлении — вопреки разделу «View, данные и оформление» в [`../../AGENTS.md`](../../AGENTS.md). Теперь `PropertyBinding<TSource, TSourceValue, TValue>` разделяет тип значения источника и тип UI-свойства (`Bindings/PropertyBinding.cs:7`, `:29-71`): односторонняя привязка принимает `Func<TSourceValue, TValue>`, двусторонняя — `ITwoWayValueConverter<TSourceValue, TValue>` (`Bindings/ITwoWayValueConverter.cs`) с `Convert`/`TryConvertBack`. Отказ обратного преобразования оставляет черновик в контроле, не пишет источник и выставляет `UiProperties.HasError`/`UiProperties.ErrorMessage`; владение этим состоянием записывается на привязку (снимок прежнего состояния элемента), поэтому восстановление возвращает именно его, переживает reconnect и смену контекста, а сообщение потребителя, записанное поверх отказа, не переписывается (`:23-27`, `:135-162`). Публичные перегрузки `Bind`/`BindTwoWay`/`BindText` с преобразователем — `ElementExtensions.cs:151-274`, `Views/UiBuildExtensions.cs:178-254`; зависимости конвертера — только его конструктор, service locator не появляется | Типизированное преобразование значения привязки с двусторонним направлением; доступ к зависимостям — только через конструктор, без service locator | Выполнено 28.11.2026: presentation-строка инспектора убрана из ViewModel — `SelectionText` заменён на `InspectorSelection(EntityId?, IsSceneOpen)` (`Editing/IEditorInspectorViewModel.cs:135-136`), подпись строит `InspectorSelectionText.Describe` в привязке (`Editing/EditorInspectorView.cs:153`); `BindTwoWay` с преобразователем проверен на вводе (`ConvertedBindingTests.ConvertedTwoWay_RoutedInput_WritesTypedValue`) и на ошибках (`ConvertedTwoWay_InvalidInput_KeepsDraftAndReportsError`, `ConvertedTwoWay_ValidInputAfterFailure_ClearsOwnError`, `ConvertedTwoWay_SourceChangeDuringInvalidDraft_ReprojectsAndClearsError`, `ConvertedTwoWay_RejectThenRecovery_RestoresConsumerErrorState`, `ConvertedTwoWay_ContextReplacementAfterReject_ClearsOwnError`, `ConvertedTwoWay_ConsumerMessageDuringFailure_IsNeverRewritten`) — [запись в статусе](STATUS.md#uia46-binding-converter) |
| UIA4.7 | Снято 28.11.2026. Генератор частей видел только вызов с именем `Content` (`ViewPartsGenerator.cs:45-51`) и только в конструкторе (`:42-43,76-109`): `DeclareContent(...)`, фабрика-метод и `SetContent` в `OnContentPrepared` не давали ни частей, ни диагностики. Дочерние View-части были исключены (`:176`), вложенные, generic и file-local View вне поддержки (`:121-125`). Следствие в приложении — дубль доступа: `NamedControls _parts = null!` и 13 пробросов (`Editing/EditorInspectorView.cs:58,95-119,183-184`), что прямо запрещено правилами View. Теперь `ReadContentFactories` (`ViewPartsGenerator.cs:95-146`) признаёт инлайн-`Content` в конструкторе, `DeclareContent`, метод владельца в один шаг и `SetContent` в `OnContentPrepared`; нераспознанная форма даёт ARG022 (`:27`), ручной `GetRequiredPart`/`TryGetPart` вместо сгенерированного свойства — предупреждение ARG023 (`:31`, поиск `:301-303`); дочерние View-части генерируются как типизированные свойства, `ElementScope` индексирует имя корня дочерней области (`ElementScope.cs:31-36`). В `EditorInspectorView` ручной `NamedControls` удалён, экран и внешние потребители обращаются через сгенерированные свойства ([запись в статусе](STATUS.md#uia47-generated-view-parts-2026-11-28)) | Признать все точки объявления контента, генерировать типизированные дочерние View-части, выдавать диагностику когда `Content` найден, но частей нет, и объяснять причину для неподдерживаемой формы | Тесты генератора покрывают `DeclareContent`, фабрику-метод, дочернюю View-часть и случай «есть контент, нет ни одной именованной части»; в `EditorInspectorView` ручной `NamedControls` с `null!` заменён сгенерированным доступом |
| UIA4.8 | Снято 28.11.2026. DI-конструктор выбирался эвристикой «самый длинный публичный» с ошибкой при ничьей (`ViewRegistrationGenerator.cs:63-66`); вызов дочерней фабрики генерировался (`:116-122`), но отсутствие `.View<TChild>()` было видно только при создании окна. Теперь выбор конструктора явный: единственный самый длинный или помеченный `[ViewConstructor]` (`Alloy.Hosting/ViewConstructorAttribute.cs`, отбор `CodeGeneration/ConstructorActivation.cs:36-61`), ничья без отметки — ARG024 (`ViewRegistrationGenerator.cs:25`); сборка проверяет замкнутость графа — каждый параметр-View дочерней фабрики и каждый сервис-параметр имеет регистрацию в той же сборке, иначе ARG025/ARG026 (`:29-33`, отчёт `:234-238`); активация генерируется через `ViewConstructor.Construct` с трекингом неотданных детей (`ViewConstructorAttribute.cs:41-58`) ([запись в статусе](STATUS.md#uia48-view-registration-contract-2026-11-28)) | Явный выбор конструктора атрибутом и проверка на сборке, что каждый параметр-View и сервис имеет регистрацию | Неполный граф View даёт диагностику сборки вместо рантайм-исключения; лишняя публичная перегрузка не меняет активацию незаметно |
| UIA4.9 | `ViewActivation<T>` — изменяемое статическое поле на закрытый generic с first-writer-wins (`Alloy.Hosting/Generation/ViewActivation.cs:11-20` до правки): вторая регистрация в процессе (другая сборка, второй App, тестовый контейнер) игнорируется без предупреждения, переопределения нет. Снято 28.11.2026: делегаты лежат в реестре `Alloy.Hosting/Generation/ViewActivations.cs` (ключ — закрытый тип View плюс тип аргумента, внутри ключа — имя вклада), вклад по умолчанию вносит сборка, в которой вызван `Register`, `Register(create, contribution)` публикует вклад под явным именем, а регистрация контейнера выбирает его перегрузкой с именем | Перенести делегаты активации в реестр контейнера или App; переходный вариант — ошибка при повторной регистрации и явное переопределение | Выполнено 28.11.2026: один закрытый тип `ContributionView` внесён сгенерированным вкладом сборки `TrueMoon.Alloy.Hosting.Tests` и явными вкладами `"A"` и `"B"`; App A зарегистрирован `.View<ContributionView>("A")` и оба его `Create()` дают `Contribution == "A"`, App B зарегистрирован `("B")` и даёт `Contribution == "B"`, экземпляры разные; то же для `ViewWithArgs` (`ArgRowView`/`RowArgument`, `"A"`+`1` против `"B"`+`2`). Регистрация без имени вклада бросает `InvalidOperationException` со списком `A`, `B`, `TrueMoon.Alloy.Hosting.Tests`, неизвестное имя — с тем же списком; единственный вклад по-прежнему активируется `.View<TView>()` без ключа, генератор не менялся — это проверено и на пакетном потребителе: `ManualTests/AlloyPackageConsumer` (`RunPackageSmoke.ps1 -ViewCompositionOnly`, девять пакетов, шесть процессов приложения) эмитит пять `ViewActivation<…>.Register(…)` без ключа. 8 фактов `ViewActivationContributionTests` — [запись в статусе](STATUS.md#uia49-view-activation-registry) |
| UIA4.10 | Снято 28.11.2026. `VerifyTreeAccess` запрещал структурные правки во время уведомлений (`Element.cs:372-377`, `TreeChange.cs:12-26`), поэтому каждый динамический экран строил свою очередь: `_contextVersion`, `_pendingUpdate`, `Dispatch`, `BlockDynamicInput` (`Editing/EditorInspectorView.cs:215-272` до правки). Окно держит `DeferredTreeSync<TRequest>` (`DeferredTreeSync.cs:18`): запросы сворачиваются в один проход, постановка идёт через attach-`Element.Dispatch` (`Element.cs:321-329`), а смена attach и отказ постановки (`UiDispatcher`: переполнение ёмкости, закрытая сессия) закрывают окно и снимают блокировку ввода | Отложенная очередь структурных изменений в движке, привязанная к текущему attach (по образцу `UiSynchronization.AfterTreeChange`), с коалесингом и блокировкой ввода на время синхронизации | Выполнено 28.11.2026: ручная очередь и `BlockDynamicInput` убраны в Editor (`Editing/EditorInspectorView.cs:75,148,211-212,217-224,243`); девять фактов `DeferredTreeSyncTests` и два `InspectorDeferredTreeSyncTests` — один проход на N уведомлений, закрытие окна при detach, при броске синхронизации и при отказе постановки, блокированный ввод на время окна и снова маршрутизируемый после отказа; пара до/после и отпечатки — в [базе](PERFORMANCE_BASELINE.md#uia410-deferred-tree-sync-2026-11-27) |

#### Итоги и замеры

**Порядок.** UIA4.2 закрыта 27.11.2026: пара до/после есть в
[PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md#uia42-view-cost-2026-11-27) — 1394–1410 Б на узел при
сборке, 96 нс и 24 Б на узел при measure, 802 Б и 3.1 мкс на каждую строку списка за одну вставку,
3.4 мкс и 4.2 КБ на объявление привязки. UIA4.1 закрыта со стороны движка 27.11.2026:
[привязка детей со стабильным ключом, источником `IReadOnlyList`, явным `refresh` и инкрементальным
reconcile](PERFORMANCE_BASELINE.md#uia41-collection-reconcile-2026-11-27) даёт 466 Б на строку вместо
802 за одну вставку, 8 Б вместо 164 на `RefreshItems` и 125 µs/290 КБ вместо 27.2 ms/26.3 МБ на
перезагрузку списка с сохранением строк; в инспекторе переведены добавление и скрытые вхождения.
Следом на ключевые привязки переведены секции компонентов и строки свойств инспектора
(секция — `(ComponentId, поколение контекста)`, строка — `(Key, запись свойства, поколение контекста)`
внутри тела секции), восемь словарей адресов убраны, перепривязка обработчиков не нужна — строка
читает свою запись на момент нажатия, поэтому `ElementExtensions.OnClick` не накапливает подписку.
Первая половина UIA4.3 закрыта 27.11.2026: [кэш валидности measure/arrange, адресная инвалидация и
отказ от лишнего второго мерящего вызова `ScrollViewer`](PERFORMANCE_BASELINE.md#uia43-addressable-layout-2026-11-27)
— повторный обход 12 481 узла стоит 0 µs и 0 байт вместо 1.8 мс и 499 КБ, правка одного листа —
120 µs и 400 байт вместо 1.8 мс и 499 КБ. `NotifyOneRowName` при 2496 строках — 132–214 µs и 872 байта
вместо 950–1018 µs и 499 872 байт. Закрыта и viewport-виртуализация `ElementList` (UIA4.3.1): `VirtualizingStack`
держит только окно видимости плюс буфер — сборка списка 2496 строк стоит 746/729 µs и 996 400 байт вместо
19 589/17 831 µs и 20 209 624 байт, шаг прокрутки — 56/54 µs вместо 401/391 µs, мутация источника вне окна —
8 µs и 448 байт вместо 1 730/1 669 µs и 668 080 байт
([замер](PERFORMANCE_BASELINE.md#uia44-node-cost-2026-11-27)). Вторая часть UIA4.4 закрыта 27.11.2026 тем же
стендом ([замер](PERFORMANCE_BASELINE.md#uia44-detach-and-store-2026-11-27)): постоянные затраты узла
550 → 469 байт, отсоединение и освобождение — 160 байт на узел вместо 395 (−59 %), второе локальное значение
стоит 24 байта, шаг прокрутки окна — 66 088 байта вместо 87 376, хранилище одного значения — 472 байта вместо
576. Третья часть закрыта 28.11.2026: объект `TreeChange` арендуется из `[ThreadStatic]`-стека, а
освобождение ребёнка идёт без делегата — освобождение subtree стоит 0 байт на узел вместо 160,
постоянные затраты узла 469 → 427 байта
([замер](PERFORMANCE_BASELINE.md#uia44-change-pool-and-dispose-2026-11-28)). Четвёртая часть UIA4.4 закрыта
28.11.2026: отдельный объект `ElementScope` удалён, индекс частей и стиль разрешаются на самом `View`
(`Views/View.cs:161-240`), `View` больше не наследует `ContentControl` и держит слот контента сам
(`Views/View.cs:17-51`) — узел View дешевле на 32 байта, `node-cost` совпал побайтово
([замер](PERFORMANCE_BASELINE.md#uia44-view-scope-2026-11-28)); UIA4.4 закрыта полностью. Пункт `Get<T>` при промахе закрыт
числом (0 µs и 0 байт на чтение, код не менялся); UIA4.5 закрыта 27.11–28.11.2026, UIA4.6 закрыта
28.11.2026 типизированным преобразованием значения привязки; UIA4.7 закрыта 28.11.2026 признанием всех
точек объявления контента, дочерних View-частей и кат-овером инспектора на сгенерированные свойства
([запись в статусе](STATUS.md#uia47-generated-view-parts-2026-11-28)); UIA4.10 закрыта 28.11.2026
очередью `DeferredTreeSync` ([запись в статусе](STATUS.md#uia410-deferred-tree-sync-2026-11-28)); UIA4.8
закрыта 28.11.2026 атрибутом `[ViewConstructor]` и проверкой замкнутости графа регистраций на сборке
([запись в статусе](STATUS.md#uia48-view-registration-contract-2026-11-28)); UIA4.9 закрыта 28.11.2026: делегаты
активации лежат в реестре вкладов, два контейнера выбирают свой вклад одного закрытого типа именем вклада,
а второй молчаливый вклад вместо этого даёт диагностику со списком вкладов
([запись в статусе](STATUS.md#uia49-view-activation-registry)); UIA4.11 вне ближайшей очереди.

<a id="uia4-conditional-and-converters"></a>
#### Условный слот и преобразования привязок

UIA4.5 закрыта 27.11.2026 в части одной условной ветки, остаток закрыт 28.11.2026: `Layout/ConditionalContent.cs` принимает typed
`State`, оставляет установленную ветвь при равном запросе и сам освобождает снятую. Поповер выбора мешей,
материалов и слотов инспектора и область состояний AlloyTest переведены на него; ручной
`SetContent(null)`+`Dispose` в `EditorView.cs` убран 28.11.2026: legacy-блок свойств Editor ведёт
`ConditionalContent<PropertySetToken?>` с токеном набора свойств ([замер](PERFORMANCE_BASELINE.md#uia45-property-token-slot-2026-11-28)). В поповере равный запрос не
возникает: повторное нажатие на то же поле закрывает список и сбрасывает состояние, как и новый снимок
ассетов, поэтому повторное открытие собирает строки заново — экономия примитива достижима только там,
где состояние переустанавливают равным.
[Замер](PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27): повторный запрос равного состояния —
0 µs и 24 байта вместо 39 152 / 301 584 / 2 524 608 байт и 77–3 310 µs ручной замены ветки при
39 / 312 / 2496 строках; пересборка новой ветки через слот стоит на 432 байта дороже ручной замены
(+80 304 байта при 2496 строках).

UIA4.6 закрыта 28.11.2026: `PropertyBinding` разделяет тип значения источника и тип UI-свойства,
односторонняя привязка принимает `Func<TSourceValue, TValue>`, двусторонняя —
`ITwoWayValueConverter<TSourceValue, TValue>`; отказ обратного преобразования оставляет черновик в
контроле и выставляет `UiProperties.HasError`/`UiProperties.ErrorMessage`; владение этим состоянием
принадлежит привязке, поэтому при восстановлении возвращается прежнее состояние элемента, а сообщение
потребителя, записанное поверх отказа, не переписывается. Presentation-строка инспектора убрана:
`SelectionText` → `InspectorSelection`, подпись строит `InspectorSelectionText.Describe` в дереве View.
Проверки — 12 фактов `ConvertedBindingTests` (движок)
и 2 факта `EditorInspectorViewTests` (инспектор Editor); замера стоимости нет — срез утверждений о
стоимости не делает. [Запись в статусе](STATUS.md#uia46-binding-converter).

<a id="uia45-alloytest-migration"></a>
#### Перевод примера AlloyTest на условный слот

Уточнение 27.11.2026 (UIA4.5): виджет `LoadStatusRegion` из примера удалён, область состояний AlloyTest
собрана общим `TrueMoon.Argentis.Layout.ConditionalContent<LoadStatus>` (`ManualTests/AlloyTest/View1.cs:15,52-59`),
проверки перенесены в `TrueMoon.Alloy.Tests/ConditionalContentTests.cs`. Правила прежней
[реализации примера](PLAN.md#реализация-условных-областей-35d--завершение-51b--2026-10-07) — подготовить ветвь
до замены, сохранить прежнюю при ошибке фабрики, очистить принятый draft, `AggregateException` на
несколько ошибок и неизменный snapshot без пересборки — теперь принадлежат движковому слоту, а не примеру:
[контракт и стоимость](PERFORMANCE_BASELINE.md#uia45-conditional-slot-2026-11-27).

<a id="scroll-to-end-and-viewport-2026-11-26"></a>
## 2026-11-26 — прокрутка до конца и наблюдение resize

`1.2611.26.17-alpha`. `ScrollViewer.ScrollToEnd()` применяет одноразовый запрос
при arrange по новому extent и видимой области внутри padding. Установка
`Offset` или `CancelScrollToEnd()` отменяет ожидающий запрос; уже применённое
смещение отмена не меняет. `UiSession.ViewportChanged` сообщает изменившийся
viewport после успешного resize, на owner thread и до нового layout.

Debug, .NET 11: 66/66 адресных тестов Alloy. Проверены один layout, padding,
отмена, отсутствие повторного уведомления и отсутствие события при сбое
resize. [TRX](../../TestResults/EditorDiagnosticsInteraction-26-17/Alloy.trx).

## 2026-11-26 — проверка дерева и стартовых свойств Window

`1.2611.26.15-alpha`. В `HostedUiWindow` исходный `Window` остаётся единственным допустимым оконным
компонентом, в том числе внутри `WindowFrame` самого хоста. Повторная проверка
идёт после выполнения отложенного `Content(...)` основной области и заголовка,
до attach-уведомлений и регистрации сессии. При отказе хост сохраняет порядок
disconnect → освобождение дерева → освобождение нативных ресурсов.
`Title`/`ClientSize` для старта и chrome limits читаются до attach; отложенный
стиль участвует только в дальнейшем обновлении. [Контракт UIA2](PLAN.md#uia2-window).

Debug, .NET 11: 69/69 адресных тестов `WindowComponentBindingTests` и
`HostedUiSessionFactoryTests`. Проверены отказ до attach и регистрации,
освобождение тестовой поверхности, допустимый корень внутри рамки и
`MinimumSize` до отложенного стиля. Нативное окно в этом прогоне не проверялось.
[TRX](../../TestResults/WindowStartupValidation-26-15/hosting-window-startup.trx).

<a id="ui-tree-synchronization-and-drafts-2026-11-26"></a>
## 2026-11-26 — синхронизация дерева, владение черновиком и опциональные части

`1.2611.26.13-alpha`. `UiSynchronization.AfterTreeChange` ставит начальную
синхронизацию в очередь текущего attach, в том числе при смене `DataContext`.
Задача старого attach или контекста отбрасывается. `ObserveState` объединяет
начальную синхронизацию с уведомлениями; поведение старых перегрузок не изменилось.

`View.OwnDraft(...)` удерживает ранний контрол до явного `ui.Adopt(...)`
или принятия в свой слот контента. Чужой сборщик его не забирает. Генератор
выпускает nullable-свойство для `NamedOptional(...)`, а `Named(...)`
по-прежнему требует живую именованную часть.

Debug: 110/110 адресных тестов Alloy и 28/28 тестов регистрации View в Hosting.
Проверены смена контекста, detach/reattach, откат частично переданных черновиков,
доступ к существующей части и снятие опциональной части из дерева.
Отчёты: `TestResults/EditorViewContracts-26-13/`.

<a id="ui-fluent-adopt-2026-11-26"></a>
## 2026-11-26 — передача заранее созданного контрола Fluent-сборке

`1.2611.26.12-alpha`. `ui.Adopt(control)` принимает живой неприсоединённый
контрол в текущий контекст `Content`. Полученный `UiControl` поддерживает те
же Fluent-операции и область имён, что продукт `ui.Create`. При ошибке
сборки принятые черновики очищаются; контрол с другим владельцем отклоняется
без изменения его дерева. До вызова `Adopt` отвечает прежний владелец.

Debug: 67/67 тестов `ViewStyleTests` и `OwnershipTests`, включая принятие
корня и дочернего контрола и откат без освобождения чужого дерева.
[Применение в Editor](../engine/HISTORY.md#editor-root-fluent-2026-11-26).

<a id="ui-title-slot-state-and-hints-2026-11-26"></a>
## 2026-11-26 — замена заголовка, наблюдение за состоянием и подсказки

`1.2611.26.11-alpha`. `WindowTitleBar.SetHeader` сохраняет прежнее дерево
при ошибке подготовки нового блока. Исключения attach/detach-наблюдателей
передаются после изменения дерева; `HeaderContent` отражает уже принятое
состояние, а снятый блок остаётся у вызывающего кода.

`ObserveState(Refresh, model, otherModel)` читает состояние при attach и
ставит не больше одного ожидающего callback для всех источников. Detach
снимает подписку и отсекает старую работу. `ObservePropertyChanged`
по-прежнему доставляет отдельные уведомления.

`DelayedHoverHint` объединяет таймер и проверку исходной цели. Если
`IInputContext.HasPendingLayout` установлен, подсказка ждёт актуальной
геометрии. Текст, оформление и владение popup остаются у View.

- Debug, Windows x64, SDK 11: 180/180 адресных тестов Alloy. Проверены
  отказ deferred-стиля без смены заголовка, исключение наблюдателя после
  замены/очистки слота, пакет двух источников в одном `Update`, смена
  сессии и восстановление подписки после отказа очереди.

[Потребители и окно Editor](../engine/HISTORY.md#editor-header-contracts-2026-11-26).

<a id="ui-internal-parts-and-text-fit-2026-11-26"></a>
## 2026-11-26 — внутренние именованные части и подгонка текста

`1.2611.26.9-alpha`. `Named(...)` выводит доступность свойства-расширения
из доступности View и типа контрола, включая все содержащие типы.
Явные атрибуты для `internal`-частей не нужны; публичные контракты
частей статус-бара сохранены.

`Text.FitSingleLine` используется заголовком и статусными сегментами
Editor. При сжатии отображается самый длинный подходящий префикс с
`…` либо только `…`; если знак не помещается, строка пуста.
Измерение использует тот же шрифт, что и отрисовка, и не разрывает
суррогатные пары.

Debug, Windows x64, SDK 11: 69/69 адресных тестов Alloy
(`DeferredContentTests`, `ViewStyleTests`, `ControlFactoryTests`).
Новый сценарий компилирует публичные и внутренние части одним анализатором,
проверяет типизированный стиль, состояние и идентичность при reattach.

[Статус-бар и оконная приёмка](../engine/HISTORY.md#editor-status-bar-coherence-2026-11-26).

<a id="ui-routed-activation-and-local-factories-2026-11-26"></a>
## 2026-11-26 — контекст активации и локальные фабрики контролов

В `1.2611.26.8-alpha` `Button.Activate(IInputContext)` заменяет прежнюю
сигнатуру. `.OnActivated((button, input) => ...)` получает контекст
текущего ввода; `.OnClick(...)` и `IUiCommand` от сессии не зависят.
`ui.Create(factory)` и `ui.Create(factory, arguments)` используют
обычный путь владения черновиками `Content`, заимствуют фабрику и
не меняют реестр сессии.

Debug, Windows x64, SDK 11: 155/155 адресных тестов Alloy. Проверены
мышь, клавиатура и семантический ввод, доставка одной активации с текущим
контекстом, подавление после отмены/отключения и независимость локальных
фабрик от реестра. Неудачная сборка освобождает свой черновик и не
забирает чужой контрол.

[Применение в статус-баре](../engine/HISTORY.md#editor-status-bar-migration-2026-11-26).

<a id="ui-focus-context-2026-11-26"></a>
## 2026-11-26 — текущий фокус и безопасная попытка восстановления

В `1.2611.26.5-alpha` `IInputContext.FocusedElement` возвращает текущего
допустимого владельца фокуса на потоке сессии. `TryFocus` использует тот же
путь, что и `Focus`, включая прокрутку к контролу; для недоступной цели
возвращает `false`, не отбирая фокус. Ошибки потока и сессии не подавляются.
Сторонние реализации `IInputContext` должны реализовать оба новых члена.

Debug, Windows x64, SDK 11: 137/137 адресных тестов Alloy (`ControlInteractionTests`,
`MenuInteractionTests`, `MenuPopupTests`, `SplitViewTests`, `OverlayHostTests`).
В `TryFocus_UnavailableTargetsDoNotStealFocusAndReenabledTargetsReceiveKeyboardInput`
проверены скрытая, отключённая, заблокированная, чужая и неприсоединённая
цели, затем принятие доступной цели и доставка клавиатурного события.
Пакетная и release-матрицы не запускались.

<a id="hierarchy-action-icons-2026-11-26"></a>
## UIA1f.12 — локальное упрощение панели иерархии, 26.11.2026

В `1.2611.26.1-alpha` общий приватный метод `CreateActionIcon` использован
для пяти кнопок `EditorHierarchyView`: создание иконки, роль, снятие локальных
размеров и префикс семантического ID. Имена частей, команды, callback и порядок
остались в Fluent-дереве. Генераторы, API и динамические списки не менялись.
Debug, Windows x64, SDK 11: фильтр `EditorHierarchyViewTests|EntityOperationsTests`
в `TrueMoon.Aether.Editor.Tests` — 32 прошли, 0 падений, 0 пропусков.
Это проверка рефакторинга на исходниках, не приёмка пакетов `.26`.

<a id="uia1-view-packages-2026-11-26"></a>
## UIA1 — пакетная композиция View, 26.11.2026

Основание `2f31e60`, версия исходников `1.2611.25.20-alpha`, Windows x64,
SDK `11.0.100`. Собраны девять локальных `.nupkg` версии
`1.2611.25.20-alpha.ui.20261126080219791`. Независимая Debug-сборка получила
один Argentis analyzer транзитивно, без `Analyzer` в проекте или `ProjectReference`.

| Конфигурация consumer | Raster | OpenGL |
|---|---:|---:|
| Cobalt с анализатором Cobalt | 6 кадров | 20 кадров |
| Microsoft DI с анализатором Cobalt | 6 кадров | 20 кадров |
| Microsoft DI без анализатора Cobalt | 6 кадров | 20 кадров |

Во всех случаях оконный корень или raster root создан через фабрику. На первом
кадре: прямой дочерний View создан своей фабрикой, строка получила конкретный
объект коллекции, зависимость из DI и отдельно зарегистрированный стиль.
Перемещение сохранило экземпляр строки и живую привязку, удаление освободило
строку. После закрытия — 0 сессий, 0 подписок, singleton модели освобождён один раз.
Положительная проверка стандартного радиуса TextBox/RichTextEditor теперь
ожидает 5. `CoreBoundaryTests` сохраняет allowlist ссылок CLR, но не требует
наличия ссылки на `TrueMoon.Contracts`: пакетная зависимость и CLR-ссылка
не одно и то же. Debug-прогон `TrueMoon.Alloy.Tests` прошёл: 1 266 тестов.

Команда: [`RunPackageSmoke.ps1 -ViewCompositionOnly`](../../ManualTests/AlloyPackageConsumer/README.md#адресная-проверка-композиции-view-uia1).
Локальный протокол: `src/TestResults/AlloyPackages/run-20261126-080219-766/summary.json`.
Vulkan, publish, direct renderer и полный alpha-проход не запускались.

<a id="uia1f12-fluent-generation-2026-11-26"></a>
## UIA1f.12 — исследование генерации для Fluent UI, 26.11.2026

В `EditorHierarchyView` пять кнопок повторяют `IconButton`, общую настройку
роли/размера и префикс `editor.hierarchy.`. Отличаются иконка, текст, имя,
семантический суффикс и действие. Первые четыре используют команды, пятая —
`OnClick(RequestContext)`. Их нельзя заменять соглашением по имени: например,
`CubeButton`, `editor.hierarchy.create-cube` и `create.cube` — разные контракты.
Поиск, редактирование, порядок дерева и выбор команд оставлены явно.

```csharp
// Текущий Fluent
ui.IconButton(UiSymbol.Add, "Создать объект · Insert").Named("CreateButton")
    .Configure(ConfigureActionIcon).SemanticId("editor.hierarchy.create")
    .WithCommand(_entityCommands["create.empty"])

// Достаточное упрощение: MakeAction вызывает IconButton,
// применяет ConfigureActionIcon и добавляет префикс к ID.
MakeAction(ui, UiSymbol.Add, "Создать объект · Insert", "create")
    .Named("CreateButton").WithCommand(_entityCommands["create.empty"])

// Вариант прототипа: дерево плюс отдельная типизированная декларация
CreateAction(ui).Named("CreateButton").WithCommand(_entityCommands["create.empty"])

[HierarchyAction(UiSymbol.Add, "Создать объект · Insert", "create")]
private static partial UiControl<IconButton, IEditorHierarchyViewModel>
    CreateAction(IUiBuildContext<IEditorHierarchyViewModel> ui);
```

| Вариант на тех же пяти кнопках | Строк в дереве | Всего авторских строк |
|---|---:|---:|
| Текущий Fluent | 5 | 5 |
| Типизированный C#-метод | 5 | 7 |
| Генерация реализаций `partial`-методов | 5 | 17 |

Подсчёт — один вызов на строку, одинаковые layout и тела действий исключены.
Для генерации ещё 7 общих строк объявления атрибута; реализация генератора
не включена. C#-метод убирает две цепочки и полный префикс из каждого вызова,
не разносит индивидуальные метаданные по файлу. Генератор делает сами вызовы
короче, но переносит метаданные в пять дополнительных деклараций.

| Кандидат | Решение |
|---|---|
| Повтор общих параметров иконок | Типизированный C#-метод по необходимости. Оставлять `.Named(...)` и действие в `Content`, чтобы Argentis видел вызов и его тип. |
| Имена, роли и семантические ID | Сохранить существующие генераторы частей и ролей. Не выводить семантический ID из имени части, роли, иконки или ключа команды. |
| Динамический список (`ProductsView`, `ProductRowView`) | Оставить `BindItems(items, rows.Create)` и `ViewWithArgs`. Четыре поля показывают полезный контракт: две текстовые проекции, двусторонние число и флаг. Фабрика и DI уже генерируются; `item`, поля и режимы привязки остаются явными. |
| Fluent-обёртки для свойств | Переиспользовать `FluentTwoWayBinding` там, где тип свойства и направление объявлены явно. Никакого автоматического связывания по имени свойства модели. |

Ограниченный прототип `HierarchyActionGenerator` разработан вне поставляемого
кода. Его вывод подан во вторую компиляцию NuGet-потребителя рядом с пакетным
Argentis. Пять вызовов в Roslyn разрешаются в авторские `partial`-объявления
и сгенерированные тела; переходы в конкретной IDE не проверялись. Дублированный
суффикс вызвал `UISTUDY01` на декларации. На пяти действиях, 30 тёплых итераций
`GeneratorDriver`: без правок `Cached` (медиана 0,058 мс), на изменении соседнего
файла `Cached` (0,101 мс), на изменении метаданных `Modified` (0,142 мс).
Это время драйвера, а не замер сборки всего редактора.

В Debug на Cobalt/Raster и Microsoft DI/OpenGL проверены имена, порядок, ID,
размеры от роли, маршрутизация команды и callback, замена контекста и живое
обновление текста. В том же дереве проверено освобождение дочернего View,
строк списка и подписок при закрытии. Исходники эксперимента, сравнение,
binlogs, вывод Roslyn и runtime JSON: `src/TestResults/AlloyFluentStudy`
(локально, не в Git). **Новый генератор не включён в Argentis**; публичный API
и версия не изменились, `EditorHierarchyView` не мигрировал.

<a id="uiqa4-extreme-states-2026-11-29"></a>
## UIQA.4 — экстремальные состояния в узкой панели инспектора, 29.11.2026

База `8534579`, версия `1.2611.29.1-alpha`, исходники, Windows x64, SDK 11.0.100,
`net11.0`, Debug. [Команды](../engine/SCENARIO_TESTING.md#editor-extreme-states).
В `NarrowPanel_KeepsLongCyrillicDiagnosticReadableAndKeyboardApplyAddressable`
проверены Light 1×, Light 1,25× и Dark 1× на 168×620 логических единицах — узкая
панель, в которой подпись свойства стоит над редактором. Семь контрольных точек
на профиль: обычное значение, длинная кириллическая диагностика, отклонение
Ctrl+Enter, выделение текста, отмена Esc, исправленный черновик, подтверждение с
клавиатуры.

После layout семантический снимок даёт поле целиком внутри панели
(`VisibleBounds` равно `Bounds`) и `Ready` у Apply только без ошибки. Диагностика
«Расстояние выходит за пределы числового диапазона проекции» не шире панели и не
перекрывает поле; её чернила выше одной строки измерения — перенос мягкий, а не
обрезка. Подпись поля сохраняет чернила `Foreground` рядом с полем и при ошибке.
Полоса фокуса содержит `Focus` и не содержит `Error`; маркер валидации содержит
`Error` и не содержит `Focus`; выделение черновика добавляет `Accent` в теле поля
и меняет пиксели поля. Отклонённый Ctrl+Enter не меняет снимок документа, не
добавляет запись в журнал отмены, оставляет ошибку, диагностику и фокус на поле.
Esc из того же поля снимает черновик: значение возвращается к записанному в
документе, ошибка и диагностика исчезают, снимок документа и `UndoCount` не
меняются, контур фокуса остаётся на поле. После исправления черновика диагностика
снимается, Apply становится `Ready`, Ctrl+Enter коммитит значение и увеличивает
`UndoCount` на единицу.

Весь ввод идёт по семантическим ID. Скалярные поля инспектора получают
`editor.inspector.field.<componentId:N>.<key>` в `InspectorPropertyEditorFactory`;
тестовая камера адресует `…far`. Инспектор перехватывает Ctrl+Enter и Esc в
наблюдателе превью, поэтому `HandleSemanticInput` возвращает `Intercepted` при
`Handled=true` для `editor.inspector` и для самого поля; пробник `UiQaProbe.Shortcut` требует
именно этого, обычный `UiQaProbe.Route` остаётся строгим (`Routed`). Общие хелперы
UIQA (`Target`, `Click`, `Type`, `SelectAll`, `Ink`, `BlendedInk`, `Different`,
`Snapshot`, `WriteReport`) вынесены в `ManualTests/AetherEditorHost/UiQaProbe.cs`;
профиль UIQA.3 переведён на них без изменения проверок.

Прошли 10 тестов пары UIQA: `EditorExtremeStatesTests` (три профиля и геометрия
стандартной ширины 224×480, где подпись стоит слева от редактора) и
`EditorVisualStatesTests` — `Counters` в TRX: total 10, passed 10, failed 0; в
трёх профилях экстремальных состояний по семь кадров, `Passed=true`. Отдельно
namespace `TrueMoon.Aether.Editor.Tests.Inspector`: 267 пройдено, 1 не пройдено,
0 пропущено.
Не пройден `EditorInspectorShellTests.NullInspectorFactory_CleansPreviouslyCreatedDocumentViewWithoutTakingBorrowedOwners`
— ожидание прежнего текста отказа фабрики (`The UI factory for … must return a live,
unowned control.`), тогда как после UIA5 `EditorView` создаёт панель через
`ui.AdoptView` (`EditorView.cs:161`) и отказ даёт `A view factory must return a View
element…`. К UIQA.4 отношения не имеет: правка инспектора касается ID скалярных
полей, а вывод следует из кода HEAD; на отдельной сборке HEAD не сверялось — сборка
в отдельном checkout упала на копировании native DLL на тома O:.

Локальные отчёты и PNG: `src/TestResults/UIQA4-20261129-172457` (не в Git), три
профиля по шесть кадров, в каждом отчёте тема, backend, масштаб, состояния
именованных целей и SHA-256 кадров.

После переноса probe-хелперов нативный `AetherEditorHost --uiqa-visual` повторён
29.11.2026 в настоящем окне Editor/OpenGL: Light и Dark по пять кадров OpenGL,
`report.json` с `Passed=true`, `Reaped=true`, нулями в UI-сессиях, отображениях,
GPU-ресурсах, дескрипторах и дочерних элементах, `ViewDisposed=true`;
`project-cleanup.json` подтверждает закрытие проекта. Отчёты:
`src/TestResults/UIQA4-esc-173523/native` (не в Git).

Пакетный потребитель проверен свежим прогоном в профиле `SourceDebug`
(`VerifyGui.ps1 -RunProfile SourceDebug -HostKind Standard`): случай `WindowRoot`
прошёл — `SourceDebug-Standard-WindowRoot passed` (окно Editor из приложения
потребителя, заморозка подготовки сцены и нулевой дренаж). Случай `Workflow` того
же профиля падает на HEAD: `EditorPreview.Queue`
(`TrueMoon.Aether.Tooling/Preview/EditorPreview.cs:96`) требует снимка записанных
ассетов — `Committed asset capture required.` — после document-aware Replace
(`AetherPackageConsumer/Gui/Workflow.cs:147`). Сбой получен и без правки инспектора:
в том прогоне `FrameworkChangesSincePackage` пуст, то есть исходники совпадали с
входами пакета `1.2611.29.1-alpha`. Профиль `PackageRelease` не прогонялся
(`VerifyGui.ps1` требует свежие пакеты при расхождении исходников), поэтому статус
`Workflow` в поставке не проверен и приёмку поставки не блокирует.
Отчёты: `src/TestResults/UIQA4-consumer-windowroot-174302` (пройден) и
`src/TestResults/UIQA4-consumer-head-174036` (тот же отказ), не в Git.

Это raster-профиль: нативные `AetherEditorHost` и `AetherPackageConsumer`
повторяют UIQA.3, но не UIQA.4. Кадров новых ID в поставке нет — `1.2611.29.1-alpha`
собран до правки, отдельная сборка alpha остаётся частью матрицы выпуска. OS
accessibility, IME и физический ввод ведутся в PA7.

<a id="uiqa3-visual-states-2026-11-26"></a>
## UIQA.3 — визуальные состояния инспектора Transform, 26.11.2026

База `2f31e60`, версия `1.2611.25.20-alpha`, исходники, Windows x64,
SDK 11.0.100, `net11.0`, Debug, `runtime-async=on`. [Команды](../engine/SCENARIO_TESTING.md#editor-visual-states).
В `Transform_ClipsDraftWrapsErrorsAndMovesVisibleFocus` проверены все шесть
комбинаций Light/Dark и raster-масштабов 1×, 1,25×, 1,75× на 224×480
логических единицах. При длинном вводе X прокрутился, пиксели его левого
отступа и соседнего Y не изменились. Tab перенёс фокус X → Y, контур
появился на новом поле. Некорректный Y дал однопараграфную диагностику
с мягким переносом. Apply отказал во вводе, Cancel снял ошибку без изменения
документа. Вместе с `EditorSemanticInputTests` прошли 9 тестов, 0 падений
и 0 пропусков; числа подтверждены TRX.

В настоящем окне Editor/OpenGL (1920×1200 px, scale 1,5) в обеих темах
повторены фокус, Tab, ввод, окрашенный контур и диагностика, недоступный
Apply и Cancel. App, сессия и проект закрылись; ресурсов, отображений
и дочерних процессов не осталось. Сверены размер и SHA-256 всех
36 raster и 10 OpenGL PNG. В raster используется Noto Sans, в окне —
штатная цепочка системных шрифтов Editor с тем же Noto fallback.

- SHA-256 Noto Sans: `b85c38ecea8a7cfb39c24e395a4007474fa5a4fc864f6ee33309eb4948d232d5`.
- SHA-256 native Skia: `1d664ec789d08d769ca3edc00ffb4bbffb36879e5678eae32f7626efcb038d39`.
- Локальный отчёт и PNG: `src/TestResults/UIQA3-20261126-074659` (не в Git).

Это один профиль Transform, не сравнение эталонов, не приёмка Vulkan,
IME, OS accessibility, физического ввода или переноса окна между мониторами.
Поставляемый runtime-код и версия не менялись.

<a id="inspector-property-replacement"></a>
## UIA1f — замена свойства инспектора по тому же адресу, 26.11.2026

`2f31e60`, `1.2611.25.20-alpha`, Windows x64, .NET 11, Debug. Проекция тестовой
модели меняет один объект `InspectorProperty`, сохраняя `(ComponentId, key)`.
В `ReplacingPropertyAtSameAddress_RoutesInputToNewSourceAndPreservesNeighbor`
растровая `UiSession` проверяет замену числового редактора на числовой и на
`CheckBox`. В обоих случаях старая строка освобождается, ввод меняет только
новый объект, а соседний Transform сохраняет строку, фокус, выделение и черновик.
История документа не меняется. Это проверка базового поведения, не сравнение
производительности и не проверка миграции схемы документа.

Прошли 18 тестов, 0 падений, 0 пропусков. Команда из `src`:
`dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj -p:NuGetAudit=false --filter "FullyQualifiedName~InspectorReorderTests|FullyQualifiedName~GenericInspectorEditorsTests" --verbosity quiet`.
Код поставляемых сборок и версия не менялись.

<a id="uia1-view-with-args-2026-11-25"></a>
## UIA1 — сгенерированные фабрики строк, 25.11.2026

Локальный срез `1.2611.25.18-alpha`, Windows x64 / .NET 11, Debug. Команды из
`src`: `dotnet test <проект> -p:NuGetAudit=false --filter "<фильтр>" -v:q`.

| Проект | `FullyQualifiedName` содержит | Прошло |
| --- | --- | ---: |
| `TrueMoon.Alloy.Hosting.Tests` | `ViewRegistrationTests`, `ViewWithArgsRegistrationTests` или `AlloyIntegrationTests` | 65 |
| `TrueMoon.Alloy.Tests` | `CollectionBindingTests` | 41 |

В растровой `UiSession` на Cobalt и Microsoft DI проверены значения четырёх
полей строки, двусторонние привязки, стиль, сохранение строки при перестановке
и её освобождение при замене или удалении. При сбое конструктора освобождается
дочерний View из фабрики, но не переданный вызывающим аргумент. Временный
проект с `dotnet build` получил `ARG021` для нуля и двух точных совпадений.

`dotnet pack -c Debug --no-build --no-restore` создал пакеты `TrueMoon.Argentis`
и `TrueMoon.Alloy.Hosting`; в первом подтверждён `TrueMoon.Argentis.Generator.dll`.
Независимый consumer и полная пакетная матрица не запускались.

<a id="uia1-view-main-2026-11-25"></a>
## UIA1 — проверка исходников перед публикацией `c595660`, 25.11.2026

Версия `1.2611.25.17-alpha`, Windows x64 / .NET 11, Debug. Перед публикацией
проверяемый срез изолировали от соседних локальных изменений. Команды из `src`:
`dotnet test <проект> -p:NuGetAudit=false --filter "<фильтр>" -v:q`.

| Проект | `FullyQualifiedName` содержит | Прошло |
| --- | --- | ---: |
| `TrueMoon.Alloy.Hosting.Tests` | `ViewRegistrationTests` или `AlloyIntegrationTests` | 61 |
| `TrueMoon.Alloy.Tests` | `.OwnershipTests.`, `DeferredContentTests`, `ViewStyleTests` или `ControlFactoryTests` | 90 |
| `TrueMoon.Aether.Editor.Tests` | `EditorHeaderViewTests` или `EditorHierarchyViewTests` | 42 |
| `TrueMoon.Cobalt.Generator.Tests` | `ConstructorTests` или `GeneratedSourceTests` | 51 |

Падений и пропусков нет. `dotnet run --project ManualTests/AlloyTest/AlloyTest.csproj -p:NuGetAudit=false -- --smoke`
прошёл на OpenGL/Silk за 40 кадров. Это проверка исходников и штатного окна;
новых проверок NuGet, Vulkan и полной матрицы выпуска на `.17` не было.
[Контракт](PLAN.md#uia1-view-registration) · [Открытая приёмка](PLAN.md#uia1-view-package-acceptance)

<a id="inspector-section-move"></a>
## UIA1f — удержание редактора при перестановке секций, 25.11.2026

`EditorInspectorView` уже находит существующие секции по `ComponentId`. Раньше
при смене порядка `Reorder` удалял секцию из родителя и вставлял тот же объект
заново. В `1.2611.25.10-alpha` для смены позиции используется `ElementCollection.Move`.
Правила привязки к модели и освобождение действительно удалённых строк не менялись.

[Сценарий](../../TrueMoon.Aether.Editor.Tests/Inspector/InspectorReorderTests.cs)
использует реальный инспектор и модель документа. Тестовая проекция меняет только
видимость, порядок и заголовок соседней секции. В `Transform.x` через `UiSession`
введено `42` и выделена последняя цифра. После вставки, перестановки, обновления
и удаления соседа фокус в семантическом снимке по-прежнему на `Transform.x`;
следующий ввод превращает черновик в `43`, история документа не меняется.

Короткий замер: Windows x64, Release, CPU Skia, 336×600, по одному процессу
на версию; 8 перестановок прогрева, затем 32 измеряемые. Флаг
`TRUEMOON_EDITOR_REORDER_PROFILE=1`, фильтр `FullyQualifiedName~InspectorReorderTests`,
логгер `console;verbosity=detailed`. В обычном тесте только две перестановки.

| Наблюдение | `.9` Remove/Insert | `.10` Move |
|---|---:|---:|
| Живые строки свойств при перестановках | 14 | 14 |
| Строки, сменившие экземпляр при перестановках | 0 | 0 |
| Уведомления attach/detach активного поля за 40 перестановок | 40 | 0 |
| Управляемые выделения памяти потока UI, Б/кадр | 155 936 | 27 528 |
| p95 Update, мс | 23,77 | 27,84 |
| p95 Measure + Arrange, мс | 0,45 | 0,56 |
| p95 Render, мс | 22,91 | 27,12 |

На `.9` проверка непрерывного подключения не прошла. На `.10` прошли профиль
и 55 адресных тестов Editor. Аллокации снизились; ускорения кадра в этих
выборках нет. Это проверка совместимых секций одного источника, не доказательство
безопасности повторной привязки к другой модели или другому типу контрола.
Для перестановок оставляем адресную реализацию; общего пула или Fluent API не требуется.

<a id="pa8c1a-editor-scope-8"></a>
## PA8c.1a — отдельное позиционирование текста полей, `1.2611.25.8-alpha`

`EditorSubpixelPositioning` задаётся при создании Skia backend; `null` оставляет
прежнее поведение. Обычный `TextBox` и редактор `NumberBox` измеряют и рисуют
строку в одном режиме. Подписи и RichTextKit не переключаются.

В [пиксельной матрице](../../TestResults/PA8c1a-fields-25-8/parity) проверены
864 кадра: Light/Dark, два поля, raster/OpenGL/Vulkan, 1×/1,25×/1,75×,
прокрутка в обе стороны. Проверки каретки, выделения, клика и отсечения прошли.
В 576 сравнениях подпись вне поля осталась попиксельно равной штатной. Контроль
на той же поверхности и с тем же шрифтом различает глобальное переключение:
176–797 изменённых пикселей в области подписи. Vulkan validation: 0 ошибок и
0 предупреждений. В выбранных тестах Alloy прошли 105 из 105.

Короткий Release-профиль настоящего `EditorInspectorView` (`Transform.x`):
[off-first](../../TestResults/PA8c1a-fields-25-8/off-first/report.json) и
[on-first](../../TestResults/PA8c1a-fields-25-8/on-first/report.json), Dark,
3 072 измеренных кадра без validation. Итоговый RGBA совпал между процессами
для всех 24 комбинаций. При `off` все 12 комбинаций совпали и с предыдущим
замером всей поверхности; при `on` — ни одна. Изменение времени CPU в `Render`,
проценты, **off-first / on-first**; сравниваются средние двух медиан режима.

| Backend | Неподвижно 1,25× | Неподвижно 1,75× | Прокрутка 1,25× | Прокрутка 1,75× |
|---|---:|---:|---:|---:|
| Raster | +0,1 / +1,7 | −2,2 / −4,6 | +0,1 / +1,6 | +0,7 / −3,1 |
| OpenGL | +11,6 / −1,5 | −6,0 / −1,1 | −3,5 / −20,8 | −16,0 / +2,1 |
| Vulkan | −10,9 / +4,0 | +0,1 / +2,8 | +6,2 / +13,0 | +8,5 / +16,5 |

При прокрутке шрифтовой кэш с включённым режимом вырос на всех backend:
28 629 → 32 570 Б на 1,25× и 38 194 → 44 203 Б на 1,75×. Кэш ресурсов
GPU-контекста после серии не вырос между режимами; от конца прогрева до конца
измерений число ресурсов и байты не менялись в 64 GPU-сериях. Это не замер
всей видеопамяти. На Vulkan прокрутка дороже в обоих порядках; единого
выигрыша нет. Режим по умолчанию не изменён. На стенде один активный монитор;
переход окна Editor между физическими DPI не проверен.

<a id="pa8c1a-inspector-cost-7"></a>
## PA8c.1a — повторный замер инспектора на `1.2611.25.7-alpha`

Windows x64, база `7e3d236`, RTX 5070 Ti, OpenGL 621.40. Исходный профиль
останавливался до измерений: фабрика возвращала ещё не подключённый
`EditorInspectorView`, у которого не было строки `Transform.x`. Исправлен
стенд, не контрол: после первого `UiSession.Update` он получает настоящий
редактор свойства. Поиск поля и первый layout не входят в замер.

Использован [профиль опубликованного Release](../../ManualTests/AlloyVulkanTest/README.md#editor-inspector-positioning-performance).
Сцена Dark, логические 1,25× и 1,75×, неподвижная перерисовка и прокрутка.
`off/on` меняет обычный текст **всей поверхности**; RichTextKit сохраняет
штатный режим. Это не замер переключателя только для `TextBox`.
[Короткая проверка](../../TestResults/PA8c1a-inspector-7e3d236-short/validation/report.json):
48 серий, 1 536 кадров, Vulkan validation 0 ошибок / 0 предупреждений.

Основной профиль (512 кадров на серию) не завершился за 900 с; частичные
серии в сравнение не вошли. Для воспроизводимой быстрой оценки добавлен
`--short-timing`: 16 кадров прогрева и минимум 50 мс, 32 измеряемых кадра.
Это та же сцена и четыре серии на сочетание backend/масштаба/сценария.
В первом процессе порядок `off–on–on–off`, во втором — `on–off–off–on`;
слой Vulkan validation выключен в обоих. Покадровые измерения и отдельные таймеры
Render, завершения GPU и возврата Vulkan-текстуры доступны в отчётах
[off-first](../../TestResults/PA8c1a-inspector-7e3d236-short/off-first/report.json)
и [on-first](../../TestResults/PA8c1a-inspector-7e3d236-short/on-first/report.json).

В двух процессах измерены 3 072 кадра. Итоговый RGBA совпал по SHA-256
между ними и контрольным процессом для каждой из 24 комбинаций.
Ниже изменение CPU wall time вызова Render при включении, в процентах;
в каждой ячейке результаты **off-first / on-first**, не доверительный интервал.
Внутри каждого процесса сравнивается среднее двух медиан каждого режима.

| Backend | Неподвижно 1,25× | Неподвижно 1,75× | Прокрутка 1,25× | Прокрутка 1,75× |
|---|---:|---:|---:|---:|
| Raster | +0,8 / +11,4 | +1,2 / +0,4 | −0,2 / −0,4 | −3,2 / −0,3 |
| OpenGL | −2,3 / +16,7 | −2,7 / −6,7 | −4,5 / +0,2 | −8,4 / −1,5 |
| Vulkan | −15,9 / +8,5 | +3,0 / −1,9 | +4,9 / −6,3 | −6,4 / −24,5 |

При прокрутке шрифтовой кэш Skia после серии вырос с 28 629 до 33 970 Б
на 1,25× и с 38 194 до 47 081 Б на 1,75×; результат повторился в обоих
порядках на всех backend. Расход кэша ресурсов GPU-контекста после серии
не различался между режимами; от конца прогрева до конца выборки число
ресурсов и байты не изменились во всех 64 GPU-сериях. Это не измерение VRAM.
Тайминги чувствительны к порядку; устойчивого выигрыша для всех режимов нет.

ОС перечислила один активный монитор: 3840×2160, эффективный DPI 144×144.
Переход окна Editor между разными DPI не проверен; системные настройки не менялись.

<a id="external-presenters-acceptance"></a>
## UIA1h.5 — внешний каталог презентеров, `1.2611.25.7-alpha`

Windows x64, .NET 11, Release. Проверялся [перенос штатного и прикладного рисования](PLAN.md#uia1h5-external-presenters), а не полная матрица выпуска.

| Адресные проверки `dotnet test` | Прошло |
|---|---:|
| Alloy: регистрация, рендер, поля ввода, меню и оформление | 449 |
| Hosting: DI и время жизни сессий | 28 |
| Editor: контролы, инспектор, viewport | 404 |
| Editor: отдельный `SceneRoundTrip_ReplaysSemanticInputAndRestoresTheSavedTransform` | 1 |
| Player: квитанции `PlayerCanvas` | 2 |

Падений и пропусков не было. [TRX, журналы сборок и рендеринга](../../TestResults/UIA1h5-external/).
Собраны `AlloyTest`, `EngineSessionProbe`, `KtonVisual/Probe`, `AetherPackageConsumer/Gui` и `Examples/AetherEditor`.

- `AlloyVulkanTest --typography-editable-fields --validation`: 864 исходных PNG
  двух полей на raster/OpenGL/Vulkan совпали побайтно с [профилем до переноса](#pa8c1a-editable-fields).
  Vulkan validation: 0 ошибок, 0 предупреждений. Сравнение охватывает эти поля, не весь UI.
- `AlloyVulkanTest --opengl-window`: 30 кадров настоящего окна, resize до 960×540
  пикселей при масштабе 1,5, minimize/restore; проверка ошибок GL прошла.
- `pwsh -NoProfile -File ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 -PresentersOnly -PackageVersion 1.2611.25.7-alpha`:
  четыре пакета собраны в локальный feed, независимый CPU-потребитель прошёл
  restore/build/run, включая отказ без обязательной регистрации, подмену двух
  презентеров, клик и изоляцию соседней сессии.
  [Отчёт пакетного экрана](../../TestResults/AlloyPackages/UIA1h5-external/direct-Release-build-presenters.json).
  Публикации в NuGet не было.

<a id="pa8c1a-editable-fields"></a>
## PA8c.1a — прокрутка обычного и вложенного редактора

Windows x64, Release `1.2611.25.6-alpha+81fc62f`, RTX 5070 Ti.
Из `src`: `dotnet run -c Release --project ManualTests/AlloyVulkanTest -- --typography-editable-fields --font-output TestResults/PA8c1a-editable-20261125 --validation`
(нужен новый каталог вывода и доступный слой Vulkan validation).
Четыре `report.json` в `{Light,Dark}/{TextBox,NumberBox}` содержат параметры
сборки, SHA-256 native Skia, координаты и ссылки на PNG.

864 кадра: два поля × две темы × три логических масштаба (1×, 1,25×, 1,75×)
× три backend × три режима × восемь шагов. Во всех четырёх отчётах `Passed=true`.
Клик на последней цифре и выделение проверены по readback; End восстанавливал
кадр, обратный ход совпадал с прямым, `default` совпадал с `off` побитово.
Между backend применялся допуск существующего профиля, не побитовое равенство.
Vulkan validation: 0 ошибок, 0 предупреждений.

Средняя абсолютная ошибка движения центра последней цифры `7` относительно
заданного смещения, в физических пикселях. Для каждого поля — 54 ненулевых
смещения на тему и режим; на этом черновике результаты двух полей совпали.

| Тема | Штатный (`off`) | `on` |
|---|---:|---:|
| Light | 0,417 | 0,012 |
| Dark | 0,417 | 0,030 |

Это проверка рисования и ввода, не производительности. Она не измеряет
остальной текст, смену DPI физического окна Editor или расход кэша и не
меняет настройки приложений.

<a id="uia1-architecture-2026-11-25"></a>
## UIA1g/h/i/j — проверка `1.2611.25.6-alpha`, 25.11.2026

Профиль: Windows x64, `net11.0`, локальная сборка, без публикации пакетов.
Проверяли [контракты архитектурного блока](PLAN.md#uia1h-control-presenters);
это не повтор всей release-матрицы TrueMoon.

| Release, `dotnet test` | Прошло |
|---|---:|
| `TrueMoon.Alloy.Tests` | 1260 |
| `TrueMoon.Alloy.Hosting.Tests` | 178 |
| `TrueMoon.Aether.Editor.Tests`, включая ENG9b | 1551 |
| `TrueMoon.Aether.Player.Tests` | 21 |
| `TrueMoon.Aether.Tests`, фильтр `GameInputTests` | 27 |

[Финальные TRX и журналы](../../TestResults/UIA1h-25-6/).
В ENG9b две независимые записи совпали во всех девяти контрольных точках;
изменение ширины экрана и координаты объекта дало ожидаемые отличия
в геометрии, состоянии документа и пикселях.
Release-сборки прошли для `AlloyTest`, `AlloyVulkanTest`, `RichTextEditorTest`,
`AlloyFactoryConsumer`, `EngineSessionProbe`, `KtonVisual/Probe` и `Examples/AetherEditor`.

**Пакеты.** Из `src`: `pwsh -NoProfile -File ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 -PresentersOnly -PackageVersion 1.2611.25.6-alpha`.
Свежие пакеты Contracts/Argentis/Alloy/Rendering.Skia проверены отдельным потребителем:
две замены изменили ожидаемые пиксели, сохранили фокус, захват и по одному клику;
соседняя сессия после закрытия первой продолжила рисовать штатный символ.
[Отчёт пакетного экрана](../../TestResults/PresenterSandbox-20261125-125636/src/TestResults/AlloyPackages/run-20261125-125647-444/direct-Release-build-presenters.json).

**Нативные профили.** Release `AlloyVulkanTest --opengl-window` и
`--window --validation`: по 30 показанных кадров, resize до 640×360 логических
единиц (960×540 пикселей при DPI 150%), minimize/restore. GL без ошибок;
Vulkan — две генерации swapchain, 0 ошибок и 0 предупреждений, включая disposal.
Слой Khronos 1.4.363 использовался только процессами проверки.

Отдельные Debug-профили проверили именно прикладные viewport, а не только
окно с тестовой кнопкой. [Editor `--smoke-camera`](../../TestResults/UIA1h-Native-25-6/editor-evidence.json):
4 PNG после `FramePresented`, совпадение ticket, камера, новая геометрия,
resize render surface и suspend/resume. [PlayerProbe](../../TestResults/UIA1h-Native-25-6/player-evidence.json):
5 PNG после показа, resize окна и restore, освобождены 3/3 поверхности и 9/9
слотов. В обоих профилях — игровой Vulkan и OpenGL-хост, validation 0/0.
Удержание одного ticket для повторного показа не считалось новым кадром.

**Граница проверки:** дополнительный legacy-профиль `Game.Logic.csproj --smoke`
не дошёл до viewport: `EditorCommand.Build` не стал доступен до тайм-аута.
Успешный `--smoke-camera` не заменяет проверку сборки и перезапуска игры этим
legacy-маршрутом. Обновления бинарных пакетов у внешних потребителей и публикации
в NuGet не выполнялись.

<a id="skiasharp-41560-2026-11-12"></a>
## SkiaSharp/native4.156.0 — 2026-11-12

Managed4.156.0 уже выбран пользователем; Directory.Packages.props сохранён
byte-for-byte вместе с другими его dependency updates. Старая native155.0 DLL
воспроизвела официальный отказ exit2/range[156.0,157.0). Stock native156.0 без
TrueMoon exports также exit2. Gates не обходились, package cache DLL не подменялась.

Official NuGet nuspec фиксирует SkiaSharp c4ef20229bd56e41731aa94eebe8b082b8ef886c,
checkout подтверждает Skia gitlink d1717dc22ef2203b7fc9bf0e01078b37b1a4af6b.
Новый exact pin добавлен; GENERAL source-stage HOST patch сохранён и включается
явным флагом только у проверенных4.155.0/4.156.0 pins. Forward/already-applied
проверки сохранены; unknown source отклоняется до изменения файлов. Старые pins
не удалены. Extension .h/.inc и C# API не менялись, ABI1/descriptor48bytes прежние.

M156 recipe перешёл к VS default MSVC v145+ и Windows SDK default28000. Build helper
проверяет фактический default toolset/Spectre и выбирает полный установленный SDK
(опциональный WindowsSdkVersion), передавая его явно. Tool restore использует
upstream nuget.config без inherited TrueMoon source mapping. Выбранные MSVC/SDK
версии записываются в build metadata. Глобальные Git/Windows/NuGet settings не менялись.

Native source build:1475Ninja steps,104.27seconds/exit0. Existing VS2026 18.11.3,
MSVC14.51.36231/Spectre, SDK10.0.26100.0, Python3.13.17 и Ninja1.13.2; compiler/SDK
не устанавливались. Cake producer использует upstream SDK10.0.404, managed
consumers — общий SDK11.0.100/net11/runtime-async=on/xUnit2 VSTest. Upstream GN/CL/
link warnings сохранены; нулевое число native warnings не заявляется.

DLL9075712bytes/SHA256:
70DE4E07A42556E65293AFBB7A7A217D31890E7AC7F3628129C608438D54220A.
dumpbin подтвердил5TrueMoon exports; source output, renderer asset, source Debug,
published Release и nupkg/consumer outputs имеют одинаковые bytes. Build.json
содержит revisions, DLL hash, patch hash58F1F52F... и toolchain versions.

Source Debug/published Release каждый выполнил5режимов: official compatibility/
ABI,18external readbacks,36GPU compositions/18leases,3backend comparison и
frosted-shadow/typography matrix18captures/12comparisons. Actual Gaussian blur
witness, retained input/layout/idle/cleanup assertions сохранены. Core/sync Vulkan
validation0errors/0warnings, включая teardown. Это synthetic100/150/200% и
sequential same-queue profile, не physical-DPI/swapchain/device-loss acceptance.

Alloy1224, Hosting171, Editor1496 каждый Debug/Release, failed/skipped0.
Solution non-incremental Debug0errors/1556warnings. Новых unit tests и полного
Aether runtime/Player regression этим срезом не заявляется.

Fresh NuGet delivery:10local packages,36App+4direct cases, Debug/Release ×
build/publish ×raster/OpenGL/Vulkan ×Cobalt/MS DI (включая DI-only graph).
Native/font/runtime/analyzer hashes,0ProjectReference, exact package graphs,
retained behavior и cleanup проверены. Omitted-analyzer compile control exit1/
CS0246 ожидаем. Финальные435producer source hashes не изменились во время proof;
version0.3.0.1-alpha.ui.20261112185201005. External NuGet publication не выполнялась.

Диагностика попыток сохранена: initial clone checkout восстановлен только в новом
isolated repo с process-local longpaths; native attempt1 остановился на inherited
NuGet mapping, attempt2 — на отсутствующем SDK28000. Оба recipe blockers исправлены
до successful source build. Первый local GPU runner имел ошибку absolute-path join
до published cases; итоговый свежий10-case проход успешен. Первый package run
скомпилировал consumer, но устаревшая проверка generated hint filenames остановила
runner. Проверка теперь использует актуальные hashed names, требует ровно один
resolver, exact type/lifetime и прежний analyzer identity/hash. Production Cobalt
не менялся. Intermediate pass сохранён; финальный frozen run повторён после
завершения renderer rebuild instructions. Failed attempts не являются passes.

Точные команды, TRX/profile/package/source SHA и raw paths:
[SKIASHARP41560_RESULTS.json](SKIASHARP41560_RESULTS.json).
[Native recipe](../../ManualTests/AlloyVulkanTest/NativeInterop/README.md),
[delivery guide](../../TrueMoon.Alloy.Rendering.Skia/README.md).
Raw checkouts/logs/feeds остаются локальными ignored artifacts; versioned запись
не зависит только от их retention. PA8c.0, physical input/DPI, K7 GDI soak,
K8/device-loss/VRAM, other OS/RID/AOT и wider release gates остаются открыты.

<a id="alloy-status-before-skia41560-2026-11-12"></a>
### Предыдущий Alloy STATUS целиком

<!-- ENG7b.1–2 consumer update, 2026-11-12 -->
**Aether Player consumer:** standalone local window/typed View/input через прежний
Alloy.Hosting/Skia OpenGL; UI library API не менялся.6native source/published/fresh
package profiles на Cobalt/MS DI,по5captures,0остаточных UI/GPU owners.
[Engine evidence/ограничения](../engine/HISTORY.md#eng7b12-2026-11-12).
Это consumer proof; UI release/device-loss/performance gates не закрывает.
# Alloy / Argentis: состояние и точка продолжения

**2026-11-11 — CORE8.5: свежая согласованная .NET 11 поставка проверена.**
SDK 11.0.100 / net11.0 / runtime-async=on. Полные suites повторно прошли в каждой
конфигурации Debug/Release: Alloy 1224, Hosting 171; Failed 0, Skipped 0.
Runtime/API/dependencies в CORE8.5 не менялись; обновлены runners и документация.
[Поставка, команды и границы](../core/HISTORY.md#core85-delivery-2026-11-11),
[переход](../core/DOTNET11_MIGRATION.md).

Свежие runtime/native Skia/targets и два actual package viewport profiles (Debug build / Release publish) прошли pixels/validation/child/resource cleanup. Physical input/DPI/OS capture, PA8c.0, K7/device loss/VRAM и release matrix остаются открытыми.

Сквозной CORE8 завершён; далее функциональная очередь владельца модуля.
[Предыдущий STATUS](HISTORY.md#alloy-status-before-core85-2026-11-11).

<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>

---

<a id="core85-2026-11-11"></a>
## CORE8.5: согласованная поставка — 2026-11-11

Полные suites D/R: Alloy 1224, Hosting 171; Failed 0, Skipped 0.
Свежие runtime/native Skia/targets и два actual package viewport profiles (Debug build / Release publish) прошли pixels/validation/child/resource cleanup. Physical input/DPI/OS capture, PA8c.0, K7/device loss/VRAM и release matrix остаются открытыми.
Общая поставка содержит 16 packages одной версии 0.3.0.1-alpha.core85.20261111221352.
Runtime/API/dependencies сохранены; изменения CORE8.5 относятся к runners/docs.
[Подробные команды/матрица/границы](../core/HISTORY.md#core85-delivery-2026-11-11).

<a id="alloy-status-before-core85-2026-11-11"></a>
## STATUS до CORE8.5 — архив 2026-11-11

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-11 — CORE8.4: полная регрессия на .NET 11 / runtime-async=on прошла.**
Alloy — 1224 теста, Hosting — 171 в каждой конфигурации Debug/Release; **Failed 0, Skipped 0**.
Выполнены явное обнаружение тестов и обычные restore/build без test-only overrides.
Production runtime, API и зависимости в CORE8.4 не менялись. Исправление четырёх
manual fixture templates и границы повторных проверок описаны в Core HISTORY.
[Команды и результаты](../core/HISTORY.md#core84-runtime-2026-11-11), [план](../core/PLAN.md#core8-dotnet11).

Сохранены UIA1–3, SplitView, View/Data/styles, typography и закреплённый Skia native ABI. Текущие source/published CPU/GPU viewport/Editor пробы проверили пиксели и освобождение ресурсов в существующем ограниченном профиле. Прежние fresh-package/Studio проверки имеют собственные даты. Physical input/DPI/OS capture, PA8c.0, K7/device loss/VRAM и итоговая release matrix остаются открытыми.

Общая точка продолжения — **CORE8.5**: свежая согласованная поставка и итоговая документация.
[Предыдущий STATUS целиком](HISTORY.md#alloy-status-before-core84-2026-11-11).

<!-- Совместимость прежних STATUS anchors; содержание сохранено в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>

<a id="core84-2026-11-11"></a>
## CORE8.4: регрессия .NET 11 / runtime-async — 2026-11-11

Alloy — 1224 теста, Hosting — 171 в каждой конфигурации Debug/Release; Failed 0, Skipped 0.
Тесты обнаружены явно; исполнение включает обычные restore/build без test-only overrides.
Production runtime, API и зависимости не менялись; четыре manual fixture template
получили явную ссылку на Contracts. Полные suites выполнены до этого исправления;
после него повторены затронутые NativeRuntimeProcessTests (4/4 D/R) и 24 native сценария.

Сохранены UIA1–3, SplitView, View/Data/styles, typography и закреплённый Skia native ABI. Текущие source/published CPU/GPU viewport/Editor пробы проверили пиксели и освобождение ресурсов в существующем ограниченном профиле. Прежние fresh-package/Studio проверки имеют собственные даты. Physical input/DPI/OS capture, PA8c.0, K7/device loss/VRAM и итоговая release matrix остаются открытыми.

[Подробная запись с командами, матрицей и границами](../core/HISTORY.md#core84-runtime-2026-11-11).

<a id="alloy-status-before-core84-2026-11-11"></a>
## STATUS до CORE8.4 — архив 2026-11-11

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-11 — CORE7.6: итоговая configuration/package сверка.**
Hosting171/171 и Editor1496/1496 каждый D/R, Failed:0, Skipped:0.
Source/published/fresh16package configuration collection:230checks/profile, оба DI;
окно/GPU/game не активируются. Bundled native Skia/analyzer/targets/README payload
проверены по SHA. Runtime/public API/внешние dependencies не менялись.
[Guide](../core/CONFIGURATION_GUIDE.md), [команды/границы](HISTORY.md#core76-2026-11-10).

Предкоммитная UI suite11ноября: Alloy1224/1224 каждый D/R, failed/skipped0;
[команды](HISTORY.md#precommit-2026-11-11). Прежние native SplitView/Studio/physical/K7
profiles не повторялись. Таблица native/UI ниже относится к09ноября. UI очередь сохранена.
[Предыдущий STATUS целиком](HISTORY.md#status-before-core76-2026-11-10).

## Состояние реализации

- SplitView владеет двумя pane hosts/divider и их content. Constraints заданы на
  hosts; shortage сжимает minima пропорционально, конечные maxima оставляют остаток.
  Preferred размер восстанавливается после расширения. Consumer владеет persistence.
- Drag освобождает capture до callbacks. Esc/focus/capture/context loss отменяют,
  внешняя preference (включая reentrant observer) прерывает без возврата старого значения.
  Tab/axis arrows/Shift/Home/End, Dark/Light и typed/local appearance работают.
- Cobalt App/IFactory demo с отдельными Data/View/Style и воспроизводимый fresh-package
  runner находятся в ManualTests/AlloyTest. Studio/Editor layouts автоматически не мигрированы.
- UIA1 View/Data/styles, UIA2 Window, UIA3 compact/numeric controls, UIA3d validation/
  shadows/frosted fix/TextBox line fit и PA8c.3a/b typography сохранены. SkiaSharp/native
  4.155.0, ABI, App/DI/lifecycle contracts не менялись; INF5 остаётся частичным.

## Проверки готовности

| 2026-11-09, scope | Фактический результат |
| --- | --- |
| UI xUnit | 1224/1224 каждый Debug/Release, failed0/skipped0; 40 новых SplitView cases |
| Hosting xUnit | 154/154 каждый Debug/Release, failed0/skipped0 |
| Editor xUnit | 1412/1412 каждый Debug/Release, failed0/skipped0 |
| Native demo | source Debug/published Release × OpenGL/Vulkan: 4 успешных profiles, nested axes/input/state/idle/disposal; sessions0, Vulkan warning/error0 |
| Independent package consumer | 3 fresh local nupkg, отдельный cache/feed, без ProjectReference; по21checks Debug/Release, build0errors/0warnings |

Native input программно routed в реально рисуемом окне. Screenshot OpenGL Light
просмотрен. Source demo build0errors/3 прежних warnings в View2/SettingsFormSmoke;
в новых C# файлах warnings не наблюдались. Общая рабочая версия0.2.5.2-alpha
не изменена этой сессией; delivery proof использует0.2.5.2-splitview.20261109.1.
Полные solution/Aether tests, actual Studio consumer и release matrix не запускались.

Прежние UI/TextBox/backdrop/fonts результаты сохраняют свои даты и scopes:
[line fit](HISTORY.md#textbox-line-fit-2026-11-08),
[Vulkan backdrop](HISTORY.md#vulkan-backdrop-2026-11-08),
[default fonts](HISTORY.md#default-fonts-2026-11-08).
[Полный предыдущий STATUS](HISTORY.md#ui-status-before-split-view-2026-11-09).

## Блокеры и ограничения

- SplitView: physical held-button/Esc/OS capture, release вне настоящего окна,
  multi-monitor DPI и системный accessibility не доказаны routed tests.
  Collapse/docking/cursor/persistence policy не входят в v1. Synthetic scale1/1.5/2
  проверена отдельно; local CPU package consumer не заменяет fresh-package GPU matrix.
- PA8c.0 current-font visual baseline, включая прежний дополнительный shadow-overlap
  2pixels delta3/255, остаётся. Automatic opsz/arbitrary axes/per-glyph fallback не добавлены.
- Numeric physical arrows/modifiers/captured Esc и K3 physical100/200%/multi-monitor
  по-прежнему требуют своего proof; UiKey.None в automation не считается дефектом контрола.
- K7: прежний240-window run failed, GDI23→137/USER26→26, screen HDC в NVIDIA
  ICD32.0.16.1742. Поиск workaround остановлен пользователем; этим срезом не возобновлён.
- K8 device/context loss, VRAM/resource trends и final alpha/release matrix открыты.
  K9 имеет прежний managed baseline; новые rendering options требуют измерений.

## Следующий конкретный шаг

Передать Studio готовый SplitView API и проверить его actual layout/popup/capture/
draft scenario у consumer. Независимые ветки: [ED5b](../engine/EDITOR_PLAN.md#ed5b-translation),
PA8c.0 по наблюдаемому visual дефекту, INF5 по реальному diagnostics consumer.
K3/K7/K8 и wider release остаются отдельной приёмкой.

<!-- Совместимость прежних ссылок STATUS; записи перенесены в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
Прежние датированные разделы — в [полном архиве](HISTORY.md#status-before-planning-revision-2026-11-05).

<a id="precommit-2026-11-11"></a>
## Предкоммитная сверка UI — 2026-11-11

Alloy1224/1224 каждый Debug/Release, failed/skipped0. Hosting171/Editor1496 D/R —
отдельный предыдущий CORE7.6 запуск на тех же C#/csproj hashes.
[Команды/inputs/retention](../HISTORY.md#precommit-2026-11-11).
Native/GPU/demo/physical/K7 и benchmark profiles здесь не повторялись.


<a id="core76-2026-11-10"></a>
## CORE7.6: текущая итоговая сверка — 2026-11-10

[Единственная подробная запись и команды](../core/HISTORY.md#core76-2026-11-10),
[guide](../core/CONFIGURATION_GUIDE.md).
7suites6945/6945 каждый D/R; module-specific counts и exclusions указаны в текущем
STATUS. Source solution0errors в D/R;16fresh packages одной версии,5programs×3forms,
по230checks/4owned children на source/published/fresh profile, оба DI.
Window/GPU/game/native runtime не запускаются в новых configuration consumers.
Aether full3234/3234 D/R выполнен последовательно с test-only props copy; ordinary
nested restore и прежние diagnostics reliability причины не исправлены этим proof.
Current managed public API8assemblies unchanged; source C#/csproj1673/1673 сохранены.
Дальнейшая очередь модуля и hardware/native/release gates остаются самостоятельными.


<a id="core75-2026-11-10"></a>
## CORE7.5: configured window scalars — 2026-11-10

WindowSettings/WindowConfigurationSchema/UseConfiguredPresentation используют общий
profile и pure validation; renderer/fonts/chrome/view factories остаются explicit.
Editor:Window сохраняет1280x800 defaults/min1100x700. Hosting171/171 D/R,
17newcases, Editor1496/1496 D/R. Hosting.Tests имеет прямую test-only TrueMoon
reference; production Hosting не получил bootstrap dependency. Новый source/
published/fresh16package combined consumer76checks/profile на обоих DI проверяет
binding/build/resolve без window/GPU/child runtime. UI/native SplitView/Studio/
physical/K7 acceptance этим запуском не повторялась и не закрыта.
[Команды/границы](../core/HISTORY.md#core75-2026-11-10).


<a id="split-view-2026-11-09"></a>
## UIA3e SplitView — 2026-11-09

По запросу пользователя принят ui.resizable-panes, owner codex-alloy-split-view,
Claim создан через FileMode.CreateNew. Единственный task: PLAN#uia3e-split-view.
Добавлены SplitView/SplitOrientation и public API guide/PACKAGE. Две retained pane
hosts, divider и axis constraints; preferred logical size не перезаписывается
clamp при resize. Shortage пропорционально minima; finite maxima дают trailing space.
Capture/cancel/keyboard/theme/style и disposal не пересоздают content. Исправлен
reentrant preference observer: новое consumer значение прерывает gesture до
следующего move. Exception cleanup сохраняет исходную ошибку.

ManualTests/AlloyTest: отдельные Data/View/Style, Cobalt/IFactory owner-thread
creation и --split-view / --split-view-smoke. Другой репозиторий Studio, его layout
и Cobalt generator этой сессией не менялись. Чужой Directory.Build.props и
параллельные Cobalt изменения сохранены; общий solution release не объявляется.

### Фактические проверки

| Scope | Debug | Release |
| --- | --- | --- |
| TrueMoon.Alloy.Tests | Passed1224, Failed0, Skipped0 | Passed1224, Failed0, Skipped0 |
| TrueMoon.Alloy.Hosting.Tests | Passed154, Failed0, Skipped0 | Passed154, Failed0, Skipped0 |
| TrueMoon.Aether.Editor.Tests | Passed1412, Failed0, Skipped0 | Passed1412, Failed0, Skipped0 |
| Fresh-package independent CPU consumer | 21checks, build0errors/0warnings | 21checks, build0errors/0warnings |

40новых SplitView cases. Requirement-to-test evidence:

| Требование | Exact test names в TrueMoon.Alloy.Tests.SplitViewTests |
| --- | --- |
| Axis/min/max/shortage/preferred resize | Layout_UsesAxisConstraintsAndKeepsPreferredSizeAcrossHostResize; Layout_ShortageProportionallyCompressesMinimaWithoutOverflow; Layout_MaximaLeaveTrailingSpaceAndUnboundedMeasureStaysFinite |
| Capture/release/cancel/detach/dispose/error | Pointer_DragClampsAndReleaseOutsideCompletesWithoutRetainingCapture; Cancellation_RestoresPreferenceAndReleasesGesture; CaptureFailureAndPropertyObserverFailure_ReleaseGestureAndPreserveOriginalError |
| External/reentrant consumer changes | ExternalPreference_InterruptsDragAndDoesNotRollBackNewValue; ReentrantPreferenceObserver_InterruptsBeforeNextPointerMoveCanOverwriteConsumerValue |
| Keyboard/name/unrelated input | Keyboard_TabAxisArrowsShiftHomeEndRespectBoundsAndIgnoreOtherKeys; AutoPreference_ClickWithoutMovementRemainsAutomaticAndUnrelatedInputDoesNotResize |
| Retained state/theme/style/idle | ThemeAndResize_RetainChildrenTextSelectionScrollFocusAndBecomeIdle; TypedStyle_LocalOverrideAndClearRelayoutWithoutReplacingContent; Divider_UsesThemeHoverFocusDisabledAndLocalStyleWithBalancedClipping |
| Nested axes/synthetic DPI | Input_LogicalCoordinatesWorkAtViewportScaleAndNestedDividerDoesNotResizeParent (1/1.5/2) |
| Ownership/input validation | ContentOwnership_RejectsAliasesAndInvalidChildrenBeforeAdoptionAndDisposesOnce; InvalidDimensions_AreRejectedWithoutChangingLayout |

Фактические команды: dotnet test каждого из трёх csproj выше --no-restore -c
Debug/Release, -bl:TestResults/SplitView/<name>-{}.binlog, --logger
"trx;LogFileName=<name>.trx" --results-directory TestResults/SplitView -v quiet.
Итоговые raw TRX/logs: ui-debug-final, ui-release-final, hosting-debug,
hosting-release, editor-debug, editor-release. Все перечисленные команды exit0.
Native source build и publish0errors; source build3прежних warnings
(View2 XML docs и SettingsFormSmoke CS8602), новых SplitView warnings не было.

```powershell
dotnet build ManualTests/AlloyTest/AlloyTest.csproj --no-restore -c Debug '-bl:TestResults/SplitView/native-final-build-{}.binlog'
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj --no-restore -c Release -o TestResults/SplitView/publish '-bl:TestResults/SplitView/publish-final-{}.binlog'
$env:VK_LAYER_PATH = (Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
```

Каждый executable — ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe и
TestResults/SplitView/publish/AlloyTest.exe — запущен с --split-view-smoke, затем
с --split-view-smoke --vulkan --validation. 4profiles exit0, nested axes,
outside-coordinate release, Esc rollback, keyboard, retained draft/selection/theme,
idle и dispose; registry/sessions0, Vulkan warnings/errors0. Default OpenGL Light
readback TestResults/SplitView/native.png просмотрен. Native files соответствуют
финальному коду после reentrant observer fix.

Delivery: Contracts/Argentis/Alloy собраны в 3local nupkg с
Version=0.2.5.2-splitview.20261109.1 через dotnet pack <csproj> --no-build
--no-restore -c Release -o TestResults/SplitView/feed и unique /bl каждого.
Версия не публиковалась. Воспроизводимый runner:

```powershell
./ManualTests/AlloyTest/RunSplitViewPackageSmoke.ps1 -Feed TestResults/SplitView/feed -PackageVersion 0.2.5.2-splitview.20261109.1
```

Runner создаёт новый consumer без ProjectReference, со своими Directory.Build/
Directory.Packages/NuGet.Config, local-only feed/cache и process-only APPDATA,
затем restore, Debug/Release build и по21проверке. Последний actual output:
TestResults/SplitViewPackageConsumer/74b503d3cf3f4c3798fc9e851046cabb.
Все3packages найдены в project.assets как package libraries.

Начальные попытки: demo compile выявил неверные App.Builder/Services вызовы;
после исправления Cobalt сообщил missing generated data resolver. Регистрации
данных/style заменены explicit DI factories; Cobalt не менялся. Initial consumer
restore получил denied user NuGet.Config, затем унаследованный CPM/tool reference;
изолированные APPDATA/Directory.Packages устранили environmental/config проблему.
Исходные failed logs/binlogs сохранены; финальные проверки выше exit0.

Scope: Windows x64 SDK10.0.403. Routed input не доказывает physical keyboard,
held-button OS capture/release вне настоящего окна или multi-monitor DPI.
Fresh CPU packages не являются GPU package matrix. Full solution/full Aether,
actual Studio consumer, K7/K8/VRAM/release acceptance не запускались.
Raw logs/TRX/binlogs/PNG/nupkg находятся в ignored TestResults; retention локальный,
автоматическое длительное хранение не обещано. Эта versioned запись сохраняет
scope/команды/outcomes/hash даже после очистки raw artifacts. Исходный snapshot
STATUS архивирован ниже; прежние UI proofs не выдаются за новый запуск.

HEAD при проверке (рабочее дерево изменено): `2e3b2b1a00d67ef10d44e8c8deab1d811584d42d`.

Source SHA256:
- `TrueMoon.Argentis/SplitView.cs`: `8a8e70c67564bbc06e0fd450f7e293ddfc85dbfd2ab7c72d47e240000be717d4`
- `TrueMoon.Argentis/SplitOrientation.cs`: `e83f9f9740f5989bd7966e8b66c4cd8dc12ff56ef186de08ffe01645b4e7f8d1`
- `TrueMoon.Alloy.Tests/SplitViewTests.cs`: `5f8987e5c9e17350fde296eb3f6406ec93f84fbc9f78bfedf149531a1c9bd483`

Local package SHA256:
- `TrueMoon.Alloy.0.2.5.2-splitview.20261109.1.nupkg`: `3a3f7fdb50f640b78a9d8fd3810cb9b4ac522e42c643720ef620d6ac7f5f439c`
- `TrueMoon.Argentis.0.2.5.2-splitview.20261109.1.nupkg`: `0b882c08b909e1d907617b9cb6572e41a9045d6f9449637096629ac68f7fe1b1`
- `TrueMoon.Contracts.0.2.5.2-splitview.20261109.1.nupkg`: `e48c5ce6d8a9fcf048f7901f5bdec3ec184a33c6ba92cd38480fa07aadc3f9e0`

<a id="ui-status-before-split-view-2026-11-09"></a>
## Полный STATUS перед UIA3e — снимок 2026-11-09

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-08 — UIA3d.3 исправлен TextBox line fit:** Height32 с default Padding8
больше не обрезает низ default16/600 строки. Полный font line box получает место
за счёт вертикальных отступов; clip внутри border отделён от позиции по Padding.
NumberBox получает то же исправление, natural height и error badge сохранены.
Exact raster regression против Height48, selected/unselected, Dark/Light1/1.5/2
прошёл. Новые UI1184/Hosting154/Editor1412 каждый D/R, source/published3backend
по18PNG/12comparisons и Vulkan0/0 прошли. [Причина/команды/scope](HISTORY.md#textbox-line-fit-2026-11-08).
Далее PA8c.0, включая прежний дополнительный shadow-overlap случай; physical input/
DPI/full solution/fresh NuGet consumer этим исправлением не повторялись.

**2026-11-08 — UIA3d.2 завершён:** TextBox/RichTextEditor/NumberBox используют
сплошной квадрат Theme.Error стороной в высоту поля и символ Theme.OnError.
Text/focus viewport и rich auto-height учитывают блок; tooltip активен на всей площади.
Аудит исправил inline rename InvalidName binding и demo message/OverlayHost;
командные/IO diagnostics сохранены. UI1176/Hosting154/Editor1412 каждый D/R,
source/published3backend18PNG/12comparisons каждый и fresh5package Vulkan6cases D/R
прошли, validation0/0. [Изменения/аудит/команды](HISTORY.md#validation-badge-2026-11-08).
Дополнительный lower-field tooltip profile дал 2shadow-overlap pixels delta3/255
вне badge; это отдельный PA8c.0 baseline пункт, основной profile прошёл без смены
порогов. Physical input/DPI/full solution этим срезом не проверялись.

**2026-11-08 — UIA3d.1 Vulkan frosted backdrop исправлен и проверен.**
TextBox/RichTextEditor/NumberBox.Editor резервируют место для красного значка справа.
OverlayHost показывает точный ErrorMessage с delay500ms, wrap/scroll и cleanup;
Inspector сохраняет aggregate Diagnostics, draft/selection/history, inline labels убраны.
BoxShadow/Shadow, themed PanelShadow/MenuShadow и Skia outer image-filter path
подключены к Editor island styles и MenuPopup. Legacy contexts omitting optional
shadow capability совместимы; App/DI/native ABI/dependencies не менялись.
Первоначальные UIA3d opaque/raster proofs сохраняют собственный scope в [HISTORY](HISTORY.md#validation-shadows-2026-11-08); текущие native проверки — ниже.

**UIA3d.1 закрыт:** в pinned native Skia к GENERAL source stage добавлен HOST,
соответствующий существующему HOST_WRITE. DLL пересобрана, patch/hash включены в
reproducible recipe/build metadata. Blur/default backdrop/ABI/ownership сохранены.
Новые source Debug/published Release frosted profiles:18actual blur witnesses,
18PNG/12comparisons,6Vulkan validation0/0 reports каждый. Fresh5package independent
Vulkan consumer D/R по6cases и loaded native SHA прошёл. Старый native и отключённый
blur отрицательные controls отклонены. Interop18 и composition36/leases18 прошли;
UI1170/Hosting154/Editor1412 каждый D/R повторены, failed0/skipped0.
[Причина/команды/хеши/scope](HISTORY.md#vulkan-backdrop-2026-11-08).
Physical input/DPI/multi-monitor, VRAM/K7/K8/swapchain и full solution/release
этим срезом не проверялись. Далее PA8c.0 visual baseline по запросу consumer;
независимый Editor шаг — ED5b contract.

Предыдущие typography PA8c.3b и ED5a.4 результаты сохраняют собственные даты/scope:
[default fonts](HISTORY.md#default-fonts-2026-11-08),
[camera/selection acceptance](../engine/HISTORY.md#ed5a4-acceptance-2026-11-08).
[Текущая очередь](PLAN.md#current-ui-queue), [дизайн-код](DESIGN.md).

## Состояние реализации

PA8c.3b делает preferred family общим default; системный каталог применяется
к parameterless backend и RichText, file-only override сохранён.

SkiaSharp/native4.155.0 и прежний Vulkan ABI сохранены. PA8c.3a включает
FontWeight100..900/FontItalic, styled measure/draw и cache keys; Rich FontWeight,
Bold/Undo и requested→system chain→file fallback. File-only catalogs сохранены.

UIA1 typed View/Data/scoped styles и App factories, UIA2 Window, UIA3 compact
NumberBox/Vector3Editor/PropertyEditorRow, RichText auto-height, themed CheckBox
и states реализованы. Numeric adjustment opt-in, draft/capture/cancel outcomes
и stable identity gates сохранены. Platform.Silk button/wheel использует ordered
cursor position и передаёт Shift/Ctrl. Прикладные Transform/history/units — Editor.

INF1–4/6/7 имеют реализацию и bounded checks; INF5 diagnostics остаётся частичным.
TreeView/menu/bindings/appearance/DPI существуют в указанных в HISTORY scopes;
наличие API не закрывает все beta/PA1–PA10, alpha/K1–K9 или физическую приёмку.

## Проверки готовности

Последний кодовый fonts/defaults запуск **2026-11-07/08**: Alloy1126/1126, Hosting154/154,
Editor1300/1300 каждый D/R, failed0/skipped0. Source Debug/published Release ×
dark/light:4Editor native runs, actual Segoe UI Variable Text600, scale1.5,
header/menu/status/theme/idle/close/drain и UI/GPU/children owners0, validation0/0.
Parameterless backend gallery: по18captures/12complete-frame comparisons в source
Debug и published Release при synthetic1/1.5/2, outside-tolerance pixels0.
Exact fresh4nupkg consumer Debug build/run и Release publish/run подтверждает
default family и file-only override; public example build/publish также прошёл.
[Подробные команды, baseline, initial failures и ограничения](HISTORY.md#default-fonts-2026-11-08).

Предыдущая opt-in fonts matrix: [PA8c.3a](HISTORY.md#system-fonts-2026-11-07).
Прежние Skia update/full-solution/Editor/native numeric результаты сохраняют
свои даты и scopes; новые full Aether/solution/Playing proof не объявлены.

## Блокеры и ограничения

- Fonts: automatic opsz/arbitrary axes и plain-text per-glyph fallback не добавлены.
  Physical DPI, performance/VRAM и fresh package GPU/Hosting matrix не проверялись.

- Numeric physical arrows/modifiers, Esc с удерживаемой кнопкой и OS pointer
  modifiers не подтверждены. Automation arrows поступали как UiKey.None; mixed
  down/key/up не предоставляется текущим automation API. Требования не отменены.
- K3: physical100/200% и разные DPI мониторов ещё требуют своего proof.
- K7: прежний240-window run failed, GDI23→137/USER26→26; trace локализовал screen
  HDC в NVIDIA ICD32.0.16.1742. Safe app-side fix не установлен, поиск workaround
  остановлен по решению пользователя. AMD raw control не равен full UI K7.
- K8 physical device/context loss, VRAM, resource trends и итоговая alpha matrix
  открыты. OS/driver settings и hardware при документационной ревизии не менялись.
- K9 имеет прежний managed baseline; новые rendering options требуют PA8c.0 и
  текущих измерений. Старые capture/Name-binding failures не объявлены объяснёнными.

## Следующий конкретный шаг

UIA3d.1 завершён; следующий UI visual шаг — PA8c.0 baseline по конкретному consumer.
Независимый Editor шаг — [ED5b translation contract](../engine/EDITOR_PLAN.md#ed5b-translation).
Общие controls добавлять в Alloy/Argentis по конкретной потребности consumer.

Независимый visual-quality трек — PA8c.0 baseline на текущем Variable Text,
затем PA8c.1/2 по наблюдаемым дефектам. Default policy и подключение Editor уже
завершены в сохранённом scope. Numeric physical acceptance, K3/K7/K8 и wider
release/fresh package matrix остаются отдельными проверками.

Входящая Studio ui.resizable-panes остаётся proposed: Claim/Decision владельца
ещё нужны, в этой документационной актуализации работа не принята.
INF5 и отложенный RichTextEditor backlog выбирать по конкретному consumer.

<!-- Совместимость прежних ссылок STATUS; записи перенесены в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
Прежние датированные разделы — в [полном архиве](HISTORY.md#status-before-planning-revision-2026-11-05).


<a id="textbox-line-fit-2026-11-08"></a>
## UIA3d.3: TextBox не обрезает строку внутренними отступами — 2026-11-08

Пользователь заметил обрезанный снизу текст в результате UIA3d.2
(`AIR_Screenshot_2026-11-08_22-47-12.png`). На снимке — fixture TextBox Height32,
default Segoe UI Variable Text16/600 и Padding8. Для строки оставалось16logical
pixels, тогда как measured line height больше16. DrawCore ограничивал lineHeight
высотой padded area и клипал по той же области; baseline оказывался слишком низко.
Это fixed-height пример со штатными шрифтом/отступами, не natural auto-height поле.

TextBox сохраняет полный измеренный line box. Если font+padding не помещаются,
эффективные вертикальные отступы уменьшаются, сохраняя их top/bottom пропорцию.
Позиционирование по Padding отделено от clip: вертикальная обрезка идёт по внутренней
границе border, сохраняя glyph ink и сглаженные края selection; horizontal viewport
по-прежнему исключает padding справа и validation badge. Field Height, FontSize,
Value, focus, selection и scroll semantics сохранены. NumberBox получает исправление
через тот же TextBox; default auto-height по-прежнему резервирует line+Padding.
Если сама физическая высота поля меньше строки с рамкой, внешние Bounds остаются
ограничением; текст не масштабируется и fixed Height принудительно не увеличивается.
Публичных API, зависимостей или native DLL изменений нет; Nom не менялся.

| Требование | Evidence |
| --- | --- |
| «не обрезало текст» | `CompactTextBox_PreservesCompleteGlyphsAndSelectionLikeSpaciousField`: exact raster pixel equality между Height32 и Height48 со сдвигом8logical pixels, Latin/Cyrillic descenders/diacritics, TextBox/NumberBox, Dark/Light, error/no error, selected/unselected, synthetic1/1.5/2. |
| Natural height и заданные отступы | `DefaultAutoHeight_StillReservesFontLineAndConfiguredPadding`. |
| Baseline/caret/selection и очень низкое поле | `TextBox_TextSelectionAndCaretShareVerticallyCenteredLineBox`: explicit expected rectangles для normal/asymmetric/compact/physically-too-short height. |

Regression до изменения: baseline.log/TRX — 6pixel cases failed, auto-height case
passed. После первого исправления Scale2 выявил ещё два clipping cases: clip точно
по fractional line box отсекал AA край selection. Вертикальный clip расширен до
interior border; итоговое сравнение **exact**, tolerance не добавлен. Полные suites
ниже включают final selected/unselected cases; промежуточные ошибки сохранены.

Фактические новые проверки Windows x64 / SDK10.0.403 / net10.0 / xUnit2 VSTest:

| Scope | Debug | Release |
| --- | --- | --- |
| TrueMoon.Alloy.Tests | 1184/1184 | 1184/1184 |
| TrueMoon.Alloy.Hosting.Tests | 154/154 | 154/154 |
| TrueMoon.Aether.Editor.Tests | 1412/1412 | 1412/1412 |
| Source/published renderer fixture | 18PNG/12full-frame comparisons | 18PNG/12full-frame comparisons |

Failed0/skipped0 во всех final suites. Renderer: Raster/OpenGL/Vulkan × Dark/Light ×
synthetic1/1.5/2; layout, real solid badge, exact live tooltip, selection/focus/idle/
cleanup и actual menu blur прошли. Vulkan6reports/profile errors0/warnings0 including
teardown. Прежние flat2/255 + symmetric1px envelope/32 comparison thresholds
сохранены. Published dark150/light100 PNG осмотрены: строка целиком, без обрезки снизу.

Evidence: `TestResults/TextBoxViewport-1794160248/`: baseline/fixed/fixed-complete
logs/TRX, ui-/hosting-/editor-debug/release logs, уникальные binlogs, gallery-debug/
report.json и gallery-release/report.json,36PNG. Основные команды:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Debug --artifacts-path TestResults/TextBoxViewport-1794160248/ui-debug --logger 'trx;LogFilePrefix=ui-debug' --results-directory TestResults/TextBoxViewport-1794160248/tests '-bl:TestResults/TextBoxViewport-1794160248/ui-debug-{}.binlog'
# То же Release; Hosting/Editor — их csproj, собственные artifact/log/binlog paths.
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path TestResults/TextBoxViewport-1794160248/native-debug '-bl:TestResults/TextBoxViewport-1794160248/native-debug-{}.binlog'
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path TestResults/TextBoxViewport-1794160248/native-release -o TestResults/TextBoxViewport-1794160248/published '-bl:TestResults/TextBoxViewport-1794160248/native-release-{}.binlog'
$env:VK_LAYER_PATH=(Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet TestResults/TextBoxViewport-1794160248/native-debug/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll --validation-shadows --design-output TestResults/TextBoxViewport-1794160248/gallery-debug --validation
dotnet TestResults/TextBoxViewport-1794160248/published/AlloyVulkanTest.dll --validation-shadows --design-output TestResults/TextBoxViewport-1794160248/gallery-release --validation
```

Текущий scope не включает fresh NuGet consumer, physical input/DPI/multi-monitor,
native Editor workflow, full solution/Aether или release gates. Предыдущие UIA3d.2
fresh-package results не переобъявлены текущими. Дополнительный lower-field tooltip
shadow-overlap случай (2pixels delta3/255 из UIA3d.2) остаётся открытым в PA8c.0;
этот TextBox fix не заявляет его исправление. Следующий UI шаг — PA8c.0 visual
baseline, самостоятельный Editor contract — ED5b. Shared docs: fresh SHA + atomic replace.


<a id="validation-badge-2026-11-08"></a>
## UIA3d.2: квадратный блок валидации и аудит потребителей — 2026-11-08

Запрос: сплошной цветной квадрат справа, стороной в высоту текстового поля,
со значком проблемы; проверить места, где оформление ещё не применено.
[UIA3d.2](PLAN.md#uia3d2-validation-badge) завершён в указанном ниже scope.

TextBox/RichTextEditor рисуют заполненный Theme.Error блок по всей высоте поля;
Theme.OnError задаёт контрастный центрированный символ14px (Dark18/22/30,
Light255/255/255). В узких полях ширина ограничена Bounds, текстовый viewport
неотрицателен. ValidationIconBounds теперь обозначает весь badge/hit target.
Focus-контур ограничен редактируемой частью; внешний local/style border сохраняет
приоритет. Draft, caret, selection, history и размеры fixed-height поля сохранены.
RichText auto-height измеряет перенос с учётом растущего квадратного блока;
монотонный bounded расчёт начинается заново при resize и допускает уменьшение.
NumberBox передаёт HasError/ErrorMessage внутреннему Editor как fallback после
local/element style/view style; внешний дублирующий error stripe не рисуется.

Аудит tracked+untracked C# через git ls-files и Select-String; вывод:
`TestResults/ValidationBadge-1794158768/consumer-audit.txt`. Nom не менялся.

| Потребитель | Результат |
| --- | --- |
| Inspector compact Transform, generic Number/String и прежний EditorTransformView | HasError/ErrorMessage уже переданы реальному input; новый badge применяется общим renderer. Проверены существующими Editor suites. |
| Hierarchy inline rename | Исправлен пропуск: RenameError/HasRenameError только для InvalidName, привязаны к NameEditor. Отклонённый draft/история сохранены; новый ввод/Cancel/context reset снимают field error. Общая диагностика команд остаётся отдельной. |
| DefaultStyleGallery | Вместо inline ErrorLabel поле содержит ErrorMessage; добавлен OverlayHost для действительного tooltip. Исходник галереи включён в существующий UI test project, отдельная runtime проверка прошла. |
| NumberBox public composite state | Исправлен framework gap: parent local/style validation виден Editor, внутренние overrides приоритетнее. Native fixture использует parent state. |
| Documents Open/Save paths, Diagnostics export path | Общие результаты async command/IO/admission не являются адресным состоянием validator поля; их не привязывали ко всем inputs. Политика paths не менялась. |
| Diagnostics filters, Hierarchy search, demo Settings name | Строковые query/single-line drafts без отдельного отклонённого validator state; дополнительный HasError не выдумывался. |
| Read-only diagnostics/status/error text и nullable empty-value label | Это вывод состояния, не editable text field; отдельные семантические маркеры/копирование сохранены. |

Новые/обновлённые directed tests:
`ValidationBadge_FillsEntireSquareWithContrastingCenteredSymbolAndSeparateFocus`
(Dark/Light, raster fill, контраст>=4.5, tooltip по краю за пределами glyph),
`NumberBox_ParentValidationFlowsToEditorWithLocalAndStylePrecedence`,
`RichValidationBadge_AutoHeightWrapsAgainstItsOwnHeightAndReturnsToIdleAfterResize`,
`DefaultStyleGallery_RejectedDraftHasFullBadgeAndWorkingValidatorTooltip`,
`Rename_InvalidDraftRetainsInputAndEmptyDraftRestoresFallbackWithoutChangingId`.
Существующие validation lifecycle, narrow0/8/16, selection/focus и outline tests
обновлены на квадратную геометрию. 36validation cases, 18hierarchy cases прошли.

Фактические новые проверки Windows x64 SDK10.0.403 / net10.0 / xUnit2 VSTest:

| Scope | Debug | Release |
| --- | --- | --- |
| TrueMoon.Alloy.Tests | 1176/1176 | 1176/1176 |
| TrueMoon.Alloy.Hosting.Tests | 154/154 | 154/154 |
| TrueMoon.Aether.Editor.Tests | 1412/1412 | 1412/1412 |
| Shared renderer gallery | 18PNG /12full-frame comparisons | 18PNG /12full-frame comparisons |
| Fresh5package external Vulkan consumer | 6cases | 6cases published |

Все перечисленные final runs: failed0/skipped0; Vulkan6reports/profile errors0/
warnings0 including teardown. Gallery: Raster/OpenGL/Vulkan × Dark/Light × synthetic
1/1.5/2; square geometry и solid fill проверены до открытия перекрывающего нижние
поля tooltip, затем exact message/focus/selection/idle/cleanup и actual menu blur.
Пороги comparison сохранены: flat2/255, symmetric1px edge envelope/32. Старый
Vulkan HOST stage fix и DLL SHA B1C01F7D0A6DCCF9CD9CEF0027306B89EC84A71487825519EE3BCEC72D2E1754
сохранены. Source/published reports находятся в gallery-debug/report.json и
gallery-release/report.json внутри указанного TestResults каталога.

Свежий package consumer дополнен TextBox/NumberBox/RichTextEditor, square/fill,
Theme.OnError, parent validation и actual500ms tooltip/selection/idle checks.
5nupkg из private feed, consumer вне checkout, private cache; Debug build/run,
Release publish/run, Native SHA и teardown0/0 подтверждены. 12PNG сохраняют состояние
до tooltip, само popup состояние проверено отдельно после capture. Evidence:
packages/verification.json, native-debug.json, native-release.json.

Команды (везде отдельный `-bl:TestResults/ValidationBadge-1794158768/<name>-{}.binlog`):

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Debug --artifacts-path TestResults/ValidationBadge-1794158768/artifacts-debug
# То же Release; Hosting и Editor — собственные hosting-/editor-debug/release paths.
# TRX --logger trx;LogFilePrefix=<name> --results-directory .../tests.
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path TestResults/ValidationBadge-1794158768/native-debug
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path TestResults/ValidationBadge-1794158768/native-release -o TestResults/ValidationBadge-1794158768/published
$env:VK_LAYER_PATH=(Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet TestResults/ValidationBadge-1794158768/native-debug/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll --validation-shadows --design-output TestResults/ValidationBadge-1794158768/gallery-debug --validation
dotnet TestResults/ValidationBadge-1794158768/published/AlloyVulkanTest.dll --validation-shadows --design-output TestResults/ValidationBadge-1794158768/gallery-release --validation
./ManualTests/AlloyVulkanTest/VerifyBackdropPackages.ps1 -ValidationDirectory TestResults/EditorWindow-20261104/tools/validation -EvidenceDirectory TestResults/ValidationBadge-1794158768/packages
```

Первые тестовые попытки сохранены отдельно: два неверных test assumptions
(Light.OnError совпадает с цветом background, default16px line выше18px) исправлены;
hierarchy error UI использует настоящий rich backend вместо простого fake.
Первый gallery fill sample попадал под popup — перенесён до его открытия.
Дополнительная композиция с hover у нижнего RichText поля, вместо исходного
TextBox, дала **2pixels outside tolerance** в Light200 OpenGL у перекрытия теней,
вне badge. Первый (1077,457): raster254/254/254, GL251/251/251, delta3/255.
Её PNG/log сохранены в gallery-debug-visible; это не passing full-frame run.
Основная исходная композиция прошла D/R без изменения tolerance. Дополнительный
shadow-overlap случай оставлен в PA8c.0 для широкой visual baseline, не объявлен
исправленным и не переносится на Vulkan barrier/validation readiness.

Physical input/DPI/multi-monitor, full solution/Aether, VRAM/K7/K8 и release gates
этой задачей не проверялись. Следующий UI шаг — PA8c.0, включая указанный overlap;
следующий самостоятельный Editor contract — ED5b. Shared docs обновлены с fresh SHA.


<a id="vulkan-backdrop-2026-11-08"></a>
## UIA3d.1: исправление Vulkan backdrop barrier — 2026-11-08

Запрос: «Исправь Vulkan-дефект размытого backdrop у контекстного меню».
[UIA3d.1](PLAN.md#uia3d1-vulkan-backdrop) завершён в Windows x64/pinned SkiaSharp4.155.0
scope. Сохранены прежние dirty UI/Editor/ED5a файлы, parallel Nom, solution/
dependencies и src/.codex. Постоянные package versions и публичные managed API,
native ABI v1/descriptor48bytes, ownership и compiler/App/DI contracts не менялись.

### Причина и исправление

В pinned Skia `src/gpu/ganesh/vk/GrVkImage.cpp` функция
`LayoutToSrcAccessMask(GENERAL)` включает HOST_WRITE, но парная
`LayoutToPipelineSrcStageFlags(GENERAL)` возвращала только ALL_COMMANDS.
ALL_COMMANDS охватывает queue commands, HOST — отдельная host pseudo-stage:
[первичный Vulkan contract](https://docs.vulkan.org/refpages/latest/refpages/source/VkPipelineStageFlagBits.html).
При backdrop snapshot/copy temporary image проходит через GENERAL; source stage
не поддерживала объявленный source access. Core validation выдавал
`VUID-vkCmdPipelineBarrier-pImageMemoryBarriers-02819`, в том числе без shadow.

Адресная правка: GENERAL source stage теперь ALL_COMMANDS|HOST. Source access
маска сохранена, остальные layouts, queue indices, descriptor/lease protocol и
shader/blur path не менялись. Никаких suppression validation, opaque fallback,
отключения blur/shadow или CPU readback в production draw не добавлено.

Versioned `NativeInterop/vulkan-general-host-stage.patch` применяется
`ApplyVulkanGeneralStage.ps1` только к pinned Skia
c2d78902a56e24827a7273a4ed3461ce18780680 (SkiaSharp
d25e7fa628a2576e50ecc42004cc4fd03c6657f5). ApplyNativeInterop вызывает его для4.155.0;
forward applicability, apply и повторный/reverse check выполнены. Неизвестный
source revision/неподходящий hunk отвергается. Изменения upstream source вне
extension + этого hunk не выполнялись; commits/publication отсутствуют.

BuildNativeInterop source build/Cake/Ninja/MSVC прошёл сначала без установки.
Candidate прошёл исходный18image frosted reproducer, затем DLL установлена вместе
с build metadata/source patch hash. Extended exports/ABI сохранены.

| Артефакт | SHA256 |
| --- | --- |
| Прежняя libSkiaSharp.dll |229C431C90DC69FFBC1F4C4864025297D33535E5AE73E2F8254756E011E86C0C|
| Исправленная libSkiaSharp.dll |B1C01F7D0A6DCCF9CD9CEF0027306B89EC84A71487825519EE3BCEC72D2E1754|
| Source patch |58F1F52FD510A5EA234AFCCBCA35DC220B4A9832F5BAB509C0D6169B34E0AEBC|

### Regression witness

Manual `--validation-shadows` теперь по умолчанию использует настоящий frosted
MenuBackdrop, соответствующий framework default. `--design-frosted-menu` сохранён;
`--design-opaque-menu` и `--design-no-shadows` — явные controls. Под меню добавлен
чёрно-белый фон, расширенный на весь Gaussian halo. В bottom padding без текста
проверяется смешивание по обе стороны границы с учётом tint alpha. Dark100:
actual red43/57 против12.42353/91.42352 без blur, одинаково raster/GL/Vulkan.
Все18captures/profile сохраняют independent BlurWitness. Просто снять blur,
закрасить меню opaque или обойти проблемный draw теперь недостаточно для pass.
`--design-no-blur` — отрицательный control: сообщение `Backdrop blur missing`.

`FontTypographyProbe.ExerciseDecorations` проверяет actual blur вместе с UI
draft/selection/tooltip и exact geometry; `Run` требует core/sync validation0/0
для каждого Vulkan device включая teardown. Пределы pixel comparison не менялись:
flat2/255, symmetric1px edge envelope/coverage32 для decorations.

### Фактические запуски

Run root: `TestResults/VulkanBackdrop-1794155634`, SDK10.0.403/net10.0/xUnit2/VSTest.
MSVC Build Tools18/MSVC14.51/Spectre, Python3.13.17/Ninja1.13.2 из ранее проверенного
локального toolchain; установка compiler/driver/SDK и смена системных настроек
не требовались. Native source pins те же, новый native revision не подставлялся.

```powershell
$r='TestResults/VulkanBackdrop-1794155634'
$env:PYTHONHOME='C:/Program Files/LibreOffice/program/python-core-3.13.17'
$env:PATH='C:/Program Files/LibreOffice/program;'+$env:PATH
./ManualTests/AlloyVulkanTest/NativeInterop/BuildNativeInterop.ps1 -SkiaSharpSourcePath TestResults/SkiaSharp41550-20261107/SkiaSharp -VisualStudioPath 'C:/Program Files (x86)/Microsoft Visual Studio/18/BuildTools' -PythonPath 'C:/Program Files/LibreOffice/program/python-core-3.13.17/bin/python.exe' -NinjaPath TestResults/SkiaSharp41550-20261107/tools/ninja/ninja.exe -InstallToRenderer
$env:VK_LAYER_PATH=(Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path "$r/artifacts-debug" "-bl:$r/final-debug-{}.binlog" --verbosity quiet
dotnet "$r/artifacts-debug/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll" --validation-shadows --design-output "$r/final-debug" --validation
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path "$r/artifacts-release" -o "$r/published" "-bl:$r/final-release-{}.binlog" --verbosity quiet
dotnet "$r/published/AlloyVulkanTest.dll" --validation-shadows --design-output "$r/final-release" --validation
```

| Проверка | Результат |
| --- | --- |
| Live before/current old-DLL control | VUID02819 воспроизведён, exit nonzero; старая DLL сохранена в raw artifacts |
| Candidate source build, до vendor install | Исходный frosted matrix passed,18PNG/12comparisons,0/0validation |
| Final source Debug и published Release | Каждый: raster/OpenGL/Vulkan × Dark/Light × synthetic1/1.5/2,18PNG/12comparisons,18actual blur witnesses,6Vulkan reports errors0/warnings0 включая teardown, exit0 |
| Verified no-shadow frosted control |18PNG/12comparisons, actual blur,0/0validation; report.Shadows=false проверен |
| Verified opaque control |18PNG/12comparisons,0/0validation; report.OpaqueMenu=true проверен |
| Старый native на новом contrast fixture | VUID02819/exit nonzero; positive blur witness не скрывает native sync defect |
| Disabled-blur negative control | Exit nonzero, `Backdrop blur missing`; validation-only success не засчитывается |
| `--interop --validation` |18external readbacks, layout return/redraw/recreation/2contexts, core+sync0errors/0warnings включая disposal |
| `--interop-compose --validation` |36GPU compositions/18leases, premultiplied alpha/text/layout return, core+sync0errors/0warnings включая disposal |
| Full Alloy D/R |1170/1170 каждый, failed0/skipped0 |
| Full Hosting D/R |154/154 каждый, failed0/skipped0 |
| Full Editor D/R |1412/1412 каждый, failed0/skipped0 |

TRX: `{alloy,hosting,editor}-{debug,release}.trx`. Команда каждого suite:
`dotnet test <project>/<project>.csproj -c <Debug|Release> --artifacts-path <unique-per-suite> --logger "trx;LogFileName=<name>.trx" --results-directory "$r/results" "-bl:$r/<name>-{}.binlog" --verbosity quiet`.
Native binary copied hashes в Debug/publish и source metadata совпали. Просмотрен
published Vulkan Light150: blur transition присутствует, controls/text сохранены.
Это renderer/offscreen и existing interop scope; отдельный Editor workflow с
runtime child, native swapchain/K7/device-loss/VRAM/physical DPI не повторялся.
Full solution/full Aether/Nom этим исправлением не запускались.

### Свежие пакеты

Versioned `ManualTests/AlloyVulkanTest/VerifyBackdropPackages.ps1` создаёт independent
consumer вне checkout с private feed/cache, только PackageReference. Fresh5packages:
Contracts/Argentis/Alloy/Rendering.Skia/Platform.Silk, версия
`0.2.2.7-backdrop.20261108164649`. App использует public VulkanDevice/VulkanHostContext/
SkiaVulkanRenderBackend и actual MenuPopup, копирует только Manual readback helper,
framework source/ProjectReference fallback отсутствует. Debug и published Release
прошли по6Dark/Light×DPI cases, actual blur witnesses, tree/surface/device disposal
и errors0/warnings0 после teardown;12PNG. Native loaded SHA совпадает с vendor DLL.

```powershell
./ManualTests/AlloyVulkanTest/VerifyBackdropPackages.ps1 -ValidationDirectory TestResults/EditorWindow-20261104/tools/validation -EvidenceDirectory "$r/packages"
```

Archive hashes/commands/consumer path записаны в verification.json. Постоянные
package versions и external NuGet publication не менялись. Чтобы получить новую
native DLL, source host нужно пересобрать/перепубликовать; старые outputs/cache
не переписывались. Последующие README/status edits не меняют проверенный DLL.

### Неуспешные controls и retention

Первый PowerShell control batch использовал splatting single string; одиночные
flags не достигли программы. Отчёты показали Shadows=true/Opaque=false/Blur=true,
поэтому control-no-shadow/control-opaque/negative-no-blur не засчитаны как нужные
variants. Они сохранены как misconfigured attempts. В повторе переданы literal
CLI flags и проверены report markers; missing-blur действительно отклонён.
Исходные before и negative-old-native остаются ожидаемыми non-green regressions.

Raw logs/TRX/binlogs/JSON/PNG, previous native DLL/metadata и audit.json локально
в ignored run root; source checkout и toolchain в прежнем ignored SkiaSharp41550
root. Хранить до integration/review, external upload/долговременного retention нет.
Independent package app — unique `%TEMP%`, testagent notes также вне Git. Versioned
запись сохраняет commands/scope/outcomes/limits при утрате raw artifacts.



<a id="validation-shadows-2026-11-08"></a>
## UIA3d: значок ошибки, validator tooltip и тени — 2026-11-08

По прямому запросу пользователя реализован [UIA3d](PLAN.md#uia3d-validation-shadows).
Предшествующие dirty typography/Editor/ED5a файлы, Nom, solution/dependencies и
src/.codex сохранены. Публичные API добавлены в Argentis; native DLL/ABI,
App/Cobalt/factory lifetimes и зависимости не менялись.

### Поведение

TextBox/RichTextEditor (включая Editor TextBox в NumberBox) показывают красный
геометрический Warning в14logical pixels справа с inset2 при HasError. Общий
ErrorMessage хранит точное сообщение валидатора отдельно от draft. Текст, каретка,
выделение и rich wrapping используют общий viewport без области значка. Нулевые/
узкие поля не дают отрицательную ширину или ошибку scrolling; read-only marker
не перекрывает error icon. HasError вызывает layout invalidation ради wrapping.
Остальные controls сохраняют прежний структурный маркер. Значок не применяет/
исправляет draft, click по нему не двигает caret/не забирает focus.

OverlayHost владеет delayed500ms tooltip. Hover именно по icon bounds открывает
точный ErrorMessage с переносом, max width400, scrollable content ceiling240,
clamp/flip в доступном viewport. Cursor может перейти на tooltip и прокручивать
длинное сообщение. Field text/selection/focus не меняются. Уход, key/text/click,
wheel вне tooltip, focus loss, clear/message change, hide/detach/dispose/geometry
change закрывают/dispose старый popup. Hidden/disabled ancestor events снимают
ожидание, обработчики снимаются при close/detach/dispose. Disabled field сам по
себе допускает чтение ошибки. Existing menu не заменяется, nested OverlayHost
обрабатывает свою область. Host без OverlayHost показывает icon/сообщение в модели,
но сам не предоставляет popup layer; consumer должен использовать OverlayHost.

Inspector связывает ErrorMessage с existing property/Transform validator. Field
inline labels и «Ошибка» под XYZ убраны, общая копируемая панель Diagnostics
с полным адресом поля остаётся. Generic/compact/legacy Transform consumers,
Apply/Cancel/Undo/Redo, model error precedence и unchanged document/history
сохранены; theme changes не пересоздают controls.

BoxShadow — immutable value: sigma0..32, offsets±64, Color+alpha, logical pixels.
UiProperties.Shadow/Element.Shadow разрешаются обычным local→element Style→View
style→Theme/default путём; local null отключает тень. Theme.PanelShadow/MenuShadow
содержат Dark/Light значения. MenuPopup использует MenuShadow; Editor hierarchy/document и island
surfaces — PanelShadow через IViewStyle. Layout-only panels не получают лишние
тени автоматически. Backend optional IShadowDrawingContext сохраняет legacy
contexts без эффекта и без изменения IDrawingContext.

Skia DrawShadow использует DropShadowOnly image filter и исключает исходный
rounded rect: прозрачная середина/backdrop не темнеет от своей тени. Рисование
до own clip, внутри ancestor clip; subtree opacity layer включает shadow halo.
Layout/hit area не расширяется. Native filter/paint/round-rect освобождаются в
draw scope; exceptions балансируют clipping/opacity. Старый clip/opacity order
для элементов без Shadow сохранён. Long-run VRAM/GDI/performance не измерялись.

### Текущие проверки

SDK10.0.403/net10.0/xUnit2/VSTest. Raw run root:
`TestResults/ValidationShadows-1794150669`. Full final suites, failed0/skipped0:

| Suite | Debug | Release |
| --- | --- | --- |
| TrueMoon.Alloy.Tests |1170/1170|1170/1170|
| TrueMoon.Alloy.Hosting.Tests |154/154|154/154|
| TrueMoon.Aether.Editor.Tests |1412/1412|1412/1412|

44новых UI cases плюс адресно обновлённые прежние assertions вместо removed
left stripe/inline labels. Это не новый full-solution/Aether/Nom run.

```powershell
$r='TestResults/ValidationShadows-1794150669'
# Each project/configuration uses its own artifacts directory (see TRX/binlogs).
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Debug --artifacts-path "$r/artifacts" --logger 'trx;LogFileName=alloy-debug-verified.trx' --results-directory "$r/results" "-bl:$r/alloy-debug-verified-{}.binlog" --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Release --artifacts-path "$r/artifacts-release" --logger 'trx;LogFileName=alloy-release-verified.trx' --results-directory "$r/results" "-bl:$r/alloy-release-verified-{}.binlog" --verbosity quiet
# Same command for Hosting.Tests and Aether.Editor.Tests, both configurations:
# hosting-{debug,release}-current / editor-{debug,release}-verified TRX and binlogs.
```

| Требование | Конкретные tests / assertions |
| --- | --- |
| Правый красный значок, текст не под ним, retained selection/theme | `ErrorIcon_ReservesRightEdgeWithoutChangingDraftSelectionOrFocus` (TextBox/Rich × DPI1/1.5/2): exact icon bounds, content clip, red raster pixels, draft/focus/selection до/после, theme+clear |
| Numeric raw draft и узкие поля | `NumberBox_UsesInnerEditorErrorWithoutNormalizingRejectedDraft`, `NarrowErrorField_ClampsTextViewportWithoutThrowingOrLosingDraft` (0/8/16width × TextBox/Rich) |
| Exact validator tooltip/focus/disabled/idle | `HoverIcon_ShowsExactWrappedValidatorDetailsWithoutTakingFocusEvenWhenDisabled`; message+accessible name equal exact multiline diagnostic,500ms boundary, bounds/idle/focus |
| Stale details и lifecycle | `Tooltip_ContextChangeDisposesPopupAndDoesNotRetainStaleDetails` (12paths), `PendingTooltip_MessageChangeAndDetachCannotPublishOldError` |
| Icon-only trigger, menu coexistence и полное длинное сообщение | `Tooltip_OnlyIconTriggersAndExistingMenuIsNotReplaced`, `LongTooltip_ScrollsWithinViewportAndKeepsAllValidatorText` |
| Outer blur/layout/DPI | `OuterShadow_BlursOutsideBoundsWithoutDarkeningTransparentInteriorOrChangingLayout` (1/1.5/2): independent white interior/outside, near/far gradient, clear/unchanged bounds/idle |
| Clip/opacity/hit/rounding/ownership | `Shadow_RespectsAncestorClipAndSubtreeOpacity`, `Shadow_HasNoPointerHitAreaAndRoundedCornersRemainTransparent`, `LegacyContext_OmitsShadowAndExceptionRestoresShadowOpacityScope` |
| Editor panels | `PanelMaterials_AreScopedSeparateFromMenuAndThemeChangeRetainsInputsDraftFocusAndScroll`: actual nested hierarchy/inspector styles, theme/local null, retained draft/focus/scroll; compact document tools also pin PanelShadow |
| Theme/style/null/value admission | `MenuShadow_UsesThemeAndHonorsStyleLocalNullAndRemoval`, `Shadow_RejectsNonFiniteOrUnboundedValues` |
| Editor validator/model integration | `InvalidAxisDraft_RemainsExactAndShowsCompleteDiagnosticsWhileDetailsStayCollapsed`; `TwoWayInputs_CommitAndCancelThroughButtonsAndShowFieldValidation`, `FieldValidation_ShowsAddressedErrorAndCancelRestoresControlWithoutPublishingOtherDrafts`: exact model error on input, icon, Diagnostics, Cancel clears and history unchanged |

Generated tests reopened against sources. Every method has behavioral assertions,
no skipped/trivial-only/round-trip identity substitute. Static pseudo-mutation
review: icon under text fails exact clip; generic/stale message fails exact text;
focus theft or lost selection fails state assertions; retained popup fails disposal;
shadow drawn only inside own clip fails outside pixel; double shadow on transparent
interior fails independent white; layer too small/forgotten restore fails bounds/
depth. No mutation-tool or code-coverage percentage claimed. Boolean guards lead
to observable postconditions; constructor exception-only cases are intentional.

### Native source/published и package consumer

New ManualTests flag uses existing3backend matrix scaffold:

```powershell
$env:VK_LAYER_PATH=(Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path "$r/native-artifacts" "-bl:$r/native-debug-verified-{}.binlog"
dotnet "$r/native-artifacts/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll" --validation-shadows --design-output "$r/native-debug-verified" --validation
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path "$r/native-release-artifacts" -o "$r/published" "-bl:$r/native-release-verified-{}.binlog"
dotnet "$r/published/AlloyVulkanTest.dll" --validation-shadows --design-output "$r/native-release-verified" --validation
```

Оба final profiles прошли: raster/OpenGL/Vulkan × Dark/Light × scale1/1.5/2,
18PNG/profile и12full-frame comparisons. Actual logical bounds equal across
backends; flat pixels tolerance2/255, symmetric1physical-pixel edge envelope с
coverage tolerance32 для новой rounded/shadow сцены (типографический профиль
сохраняет24). Initial Light corner had1pixel outside прежнего edge24 envelope;
flat interiors и logical layout не ослаблены. Popup реально открыт через
UiSession pointer hover/OverlayHost delay; MenuPopup показан как статический
gallery sample. Draft/focus/selection/idle и owned tree/popup Dispose проверены,
6Vulkan devices/profile дали errors0/warnings0 включая teardown. Просмотрены
Light100 и Dark150 изображения; OS SendInput/physical DPI/долгая VRAM matrix
здесь не выполнялась. Это renderer fixture, не повтор всей Editor native workflow.

Fresh4package consumer: Contracts/Argentis/Alloy/Rendering.Skia,
`0.2.2.7-design.20261108154129`. Temporary feed/cache и standalone app вне checkout,
только PackageReference/no ProjectReference/source fallback. Debug и published
Release проверили новое Shadow/ErrorMessage API, actual delayed tooltip, raw value/
selection и tree disposal, raster PNG. SHA archives/paths в packages.json;
script package-consumer.ps1 сохранён вместе с evidence. Постоянные версии и NuGet
publication не менялись. Package README соответствует моменту pack; последующие
документальные правки не меняют проверенные DLL.

### Failures и открытый Vulkan backdrop gate

Initial suites ожидали прежние left stripe/inline labels; обновлены assertions
на right icon и exact model ErrorMessage, проверки history/Cancel сохранены.
Первый new raster test снимал image до Update после pointer input; исправлен
driver order. Цвет glyph на100% учитывает AA: geometry/style pin точный Theme.Error,
raster predicate проверяет достаточную red coverage вместо обязательного fully
opaque pixel. Попытка edgeRadius2 отклонена самим comparator; сохранён его1px
contract, explicit corner coverage32 относится только к новой decorations scene.

Initial native-debug/native-release и image-filter variant завершились non-green
с Vulkan `VUID-vkCmdPipelineBarrier-pImageMemoryBarriers-02819`: HOST_WRITE access
не поддержан указанными shader/all-commands stages. Первоначальное подозрение на
shadow mask filter не подтвердилось: **тот же VUID воспроизводится с полностью
отключёнными тенями**, если MenuBackdrop frosted. С opaque menu и включёнными
тенями все18cases/profile прошли. Значит новый shadow effect проверен отдельно;
точный native cause frosted backdrop ещё не установлен, не объявлен исправленным.
Default MenuBackdrop и production native library не отключены/не модифицированы.
Текущие native-frosted-repro/native-frosted-no-shadow подтвердили тот же VUID/exit nonzero.
Повторить проблемный variant можно флагами `--design-frosted-menu`, отдельно с
`--design-no-shadows`. Этот gate ведётся как UIA3d.1, не hidden validation pass.

Raw TRX/binlog/log/JSON/PNG и audit manifest локально в ignored run directory;
external package consumer в unique `%TEMP%`. Хранить до интеграции/ревью, без
external upload/обещания долговременного retention. Temporary testagent research/
plan/status находятся вне Git. Versioned запись сохраняет результат при утрате raw.



<a id="skiasharp-41550-2026-11-07"></a>
## SkiaSharp4.155.0 и native Vulkan interop — 2026-11-07

Проверка по запросу пользователя обнаружила уже внесённый выбор managed4.155.0
в Directory.Packages.props при bundled native4.154.0. Этот пользовательский diff
сохранён. Version gate воспроизвёл явный отказ exit2: native154.0 несовместим с
required range[155.0,156.0). Штатный official native155.0 также exit2, поскольку
не содержит TrueMoon exports; подмена packaged DLL не решает задачу.

Package metadata из existing NuGet cache задаёт SkiaSharp source commit
d25e7fa628a2576e50ecc42004cc4fd03c6657f5, release/4.155.0. Upstream checkout и gitlink
подтверждают Skia c2d78902a56e24827a7273a4ed3461ce18780680. SourcePins.psd1 дополнен
новой exact парой, прежние pins сохранены. Source fetched в ignored TestResults,
HEAD закреплён явно; наличие тега v4.155.0 не предполагалось. Source provenance
сверен с официальным NuGet nuspec, не с поисковым индексом более ранних previews.
[Upstream release notes](https://mono.github.io/SkiaSharp/docs/releases/4.155.0.html)
описывают переход наM155; native API signatures/exports проверялись по actual sources.

BuildNativeInterop -CheckOnly и затем source build -InstallToRenderer прошли exit0.
Инструменты: existing VS Build Tools2026 18.11.3, MSVC14.51.36231/Spectre, SDK10.0.26100.0,
Python3.13.17 из LibreOffice; Ninja1.13.2 скачан в local TestResults с проверкой known
archive SHA256. Compiler/SDK не устанавливались. PYTHONHOME/PATH/VSLANG/Git longpaths
действовали только для процесса/children; глобальные settings и NuGet cache не подменялись.
Native build1m43.8s,1532ninja steps, upstream warnings есть; нулевое число native warnings
не заявляется. Extension .h/.inc и C# bindings не менялись: ABI1,48-byte descriptor,
borrow/return/cleanup ownership сохранены.

Bundled libSkiaSharp.dll9041920bytes и build.json обновлены согласованно.
SHA256:229C431C90DC69FFBC1F4C4864025297D33535E5AE73E2F8254756E011E86C0C.
Source output, source Debug и published Release native delivery имеют этот же hash.
Прежняя DLL и failed/negative artifacts сохранены в ignored evidence.

Source Debug и framework-dependent published Release каждый прошёл:

| Probe | Результат на новой DLL |
| --- | --- |
| --interop-check | Official managed/native compatibility + TrueMoon ABI v1/48bytes, exit0 |
| --interop --validation |18external VkImage readbacks, layout return/redraw/surface recreation/2Skia contexts, exit0 |
| --interop-compose --validation |36GPU compositions/18leases, independent graphics pipelines, premultiplied alpha/text/shader-read return, exit0 |
| --backend-compare --validation |Same Argentis tree raster/OpenGL/Vulkan,3viewports/scales1/1.5/2, selected RGBA/layout/input/retained redraw, exit0 |
| Core+sync validation |0errors/0warnings в каждом GPU profile, включая teardown |

Alloy1101/1101, Hosting154/154 и Editor1295/1295 каждый Debug/Release,
failed/skipped0, exit0. Editor здесь unit/integration suite, не physical/native Play run.
Solution nonincremental Debug build exit0,0errors/1555warnings;1422normalized distinct
warning messages/files совпадают с предыдущим f.2 build, delta0.
Имеющиеся tests повторены на restored4.155.0 graph; новые unit tests не добавлялись.
Проверки не заменяют old physical input, K7 GDI soak, K8 device loss/VRAM/final matrix.

Existing RunPackageSmoke теперь сохраняет unique binlog для каждого restore/build/
publish/pack. Первый run прошёл36App processes, затем direct graph guard обнаружил
устаревшее ожидание3packages. Actual graph содержит4: Alloy/Argentis/Rendering.Skia и
Contracts для уже существующего IUiSessionFactory:IFactory. Runner теперь проверяет
этот exact set, pinned versions/local source и по-прежнему запрещает App/Core/Cobalt/
Hosting/platform. Production dependency graph не менялся. README direct consumer
и прежнее утверждение renderer об отсутствии Contracts исправлены по actual API.
Следующий run прошёл36App+4direct processes и ожидаемый missing-analyzer failure,
но whole-run source hash audit отклонил README, обновлённый во время запуска.
Это ошибка организации проверки; итоговый проход повторён на frozen sources,
предыдущие failed directories не перезаписывались и не выдаются за complete proof.

Final frozen runner exit0/Completed=true:10fresh local packages,36App+4direct cases,
Debug/Release×build/publish, raster/OpenGL/Vulkan и Cobalt/MS DI/di-only compilation.
Все runtime cases подтвердили native LoadedPath/SHA, fonts, tree/layout/input/theme/
model behavior и cleanup; missing-analyzer compile control exit1 ожидаем. Native DLL
в nupkg и outputs совпадает с installed source artifact. Direct graph — exact4packages,
full graph10, zero ProjectReferences.67commands,27unique MSBuild binlogs;366producer
source hashes сохранились. Version0.2.2.7-alpha.ui.20261107100039380. Это свежий
NuGet proof новой DLL, отдельно от source/published interop/core+sync validation.

Повторяемые команды из src (PowerShell; paths инструментов заменить при необходимости):

```powershell
$env:PYTHONHOME='C:/Program Files/LibreOffice/program/python-core-3.13.17'
$env:PATH='C:/Program Files/LibreOffice/program;'+$env:PATH
& ./ManualTests/AlloyVulkanTest/NativeInterop/BuildNativeInterop.ps1 -SkiaSharpSourcePath TestResults/SkiaSharp41550-20261107/SkiaSharp -VisualStudioPath 'C:/Program Files (x86)/Microsoft Visual Studio/18/BuildTools' -PythonPath 'C:/Program Files/LibreOffice/program/python-core-3.13.17/bin/python.exe' -NinjaPath TestResults/SkiaSharp41550-20261107/tools/ninja/ninja.exe -InstallToRenderer
dotnet restore TrueMoon.slnx '-bl:TestResults/SkiaSharp41550-20261107/solution-restore-{}.binlog'
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore -c Debug '-bl:TestResults/SkiaSharp41550-20261107/probe-final-Debug-{}.binlog'
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore -c Release --self-contained false -o TestResults/SkiaSharp41550-20261107/published '-bl:TestResults/SkiaSharp41550-20261107/probe-publish-Release-{}.binlog'
$env:VK_LAYER_PATH=(Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --interop-check
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --interop --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --interop-compose --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --backend-compare --validation
# Те же4режима повторены для published/AlloyVulkanTest.dll.
foreach($project in @('TrueMoon.Alloy.Tests','TrueMoon.Alloy.Hosting.Tests')) {
  foreach($config in @('Debug','Release')) {
    dotnet test "$project/$project.csproj" --no-restore -c $config --logger "trx;LogFileName=$project-$config.trx" --results-directory TestResults/SkiaSharp41550-20261107/Tests "-bl:TestResults/SkiaSharp41550-20261107/$project-$config-{}.binlog"
  }
}
& ./ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 -RunDirectory (Join-Path (Get-Location) 'TestResults/AlloyPackages/SkiaSharp41550-20261107-frozen')
foreach($config in @('Debug','Release')) {
  dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj --no-restore -c $config --logger "trx;LogFileName=Editor-$config.trx" --results-directory TestResults/SkiaSharp41550-20261107/Tests "-bl:TestResults/SkiaSharp41550-20261107/Editor-$config-{}.binlog"
}
dotnet build TrueMoon.slnx --no-restore --no-incremental -c Debug -m '-bl:TestResults/SkiaSharp41550-20261107/solution-Debug-{}.binlog'
```

Raw log/TRX/binlog/source checkout/previous DLL сохранены в ignored
TestResults/SkiaSharp41550-20261107; package attempts — TestResults/AlloyPackages/
SkiaSharp41550-20261107*, каждый с отдельными summary/logs/feed/cache. Команды,
outcomes и scope сохранены здесь независимо от хранения raw artifacts.
Scope audit:1598прежних файлов побайтно сохранены,12bounded existing edits, новых
versionable files0; production C#/project/dependency graph и пользовательский
Directory.Packages.props сохранены. Docs40Markdown/1947valid local links, новых link
failures0;247прежних distinct issues не относятся к update,7STATUS archives verbatim.
Git diff --check passed. Full solution/Aether tests и performance не запускались.
Editor physical/preview/Playing и Aether resource implementation не изменены;
общая engine очередь ARCH1f.3 остаётся прежней. Старые reliability failures не
объявляются устранёнными обновлением Skia.

<a id="planning-revision-2026-11-05"></a>
## Ревизия UI roadmap и STATUS — 2026-11-05

Документация после db5ea97, без новых запусков или изменений controls/rendering.
STATUS сокращён, полный старый текст сохранён verbatim внизу HISTORY с anchors.
UIA2/UIA3 scoped results отделены от physical input и general alpha readiness.
Прикладные group reset/units/camera принадлежат Editor; самостоятельный visual
трек начинает PA8c.0 baseline, INF5 расширяется по consumer. K1–K9/PA1–PA10/net10.0/
xUnit и release requirements не менялись. K7 workaround search остаётся остановленным.
Непроверенные arrows/captured Esc/pointer modifiers не объявлены исправленным
или доказанным physical defect и не заставляют повторять завершённую feature.
[Общая ревизия/evidence](../HISTORY.md#planning-revision-2026-11-05).


<a id="uia3c-native-numeric-2026-11-05"></a>
## UIA3c: native numeric follow-up — 2026-11-05

Исправлен Platform.Silk pointer adapter: button/wheel берут позицию последнего
упорядоченного cursor event вместо live IMouse.Position. State отдельный для
каждой мыши; события сохраняют value snapshot. Pointer UiInput теперь включает
Shift/Ctrl от подключённых keyboards. Публичные API/зависимости не изменялись.
`WindowPointerState.cs` включён source link в существующий native-free Alloy test
project, как WindowCallbackBoundary/WindowPixelScale. Новые regression tests:

| Behavior | Test |
| --- | --- |
| Initial point/button/modifiers survive later movement | PressSnapshotRetainsOrderedPositionAndModifiersAcrossLaterMovement |
| Wheel carries last cursor coordinates/delta/flags | WheelUsesLastOrderedCursorEventAndPreservesItsDelta |
| Buffered press/move/release drives real NumberBox, no/Shift/Ctrl/both | BufferedDragStartsOnPrefixAndRetainsPressModifiers (4cases) |

Свежие full Alloy **1101/1101 Debug/Release**, Hosting **154/154 Debug/Release**,
failed/skipped0. Focused new6/6 Debug. Отдельно full Editor1295/1295 D/R.
Native OpenGL proof: source Debug/published Release × standard/Cobalt и embedded/
MS DI, четыре passing runs; standard дополнительно6Windows-input stages каждый.
После исправления тот же быстрый OS drag меняет Scale2/3/5→2.1/3.15/5.25;
Esc draft cancel, Ctrl+Enter one transaction и Undo прошли, final UI/GPU/handles0.
Native readback и startup asset/font paths проверены; runtime children0.
Полный журнал и ограничения —
[engine history](../engine/HISTORY.md#ed4g2a-native-numeric-2026-11-05).

Открыты physical arrows/modifiers, Esc при удерживаемой кнопке и pointer modifiers.
Windows driver отправляет Up как UiKey.None; routed arrows не считаются Windows
proof. Fresh package/Vulkan/device-loss/full-solution tests не выполнялись.
Далее закрыть input gates; group reset и angle units — отдельный следующий срез.
Evidence: `TestResults/NumericNative-20261105/REPORT.md`, `verification.json`.


<a id="uia3c-numeric-gestures-2026-11-05"></a>

## UIA3c: numeric step/drag — 2026-11-05

Следующий пункт [дизайн-кода](DESIGN.md#numeric-gestures) реализован в общем NumberBox.
Opt-in AdjustmentEnabled сохраняет прежний plain-draft default. NumericKind/Step/
inclusive bounds обеспечивают checked Int64 и finite Real ↑/↓/prefix drag;4logical
pixels на tick, start-snapshot modifiers и точный string возврат на нулевой tick.
Capture принадлежит UI control до terminal event, context заимствуется. Release
сохраняет draft, Cancelled восстанавливает baseline, Interrupted не затирает внешнюю
canonical/identity. CanAdjust/IsGestureCurrent — borrowed callbacks; они очищаются
при Dispose. Failures и invalidation освобождают capture до rollback/terminal events.
Wheel/timers/native cursor warp/engine dependency не добавлены.

Во время проверок исправлены: Int64 bounds выше2^53 (candidate не проходит через
Double); callback failure в hover invalidation до HandleInput; subpixel Single
round-off на точном4px tick. Shift+Ctrl factor вычисляется до умножения, integer
minimum1 применяется корректно. Стандартные partial text drafts не coerce-ятся.

Fresh [evidence](../../TestResults/NumericGestures-20261105/REPORT.md):40новых UI
expanded cases, full Alloy **1095/1095 D/R**, Hosting **154/154 D/R**, failed/skipped0.
Final controls focused **40/40 Debug** после assertions-only усиления invalid
pointer-start. Editor **1295/1295 D/R** и focused180/180 Debug отдельно; суммарно
64новых cases. Final nonincremental Debug build0errors/1555warnings, full solution
tests не выполнялись.11actual Skia CPU captures просмотрены; source/published
native input, GPU, fresh package и physical delivery не повторялись.

Запуски: full `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore
-c Debug` и Release; аналогично Hosting, каждый с отдельными TRX/log/unique binlog.
Final focused filter `FullyQualifiedName~NumberBoxAdjustmentTests|FullyQualifiedName~NumberBoxGestureTests`.
Полные commands/hashes — в отчёте. Static pairing prerequisite NETSDK1004 снова
остановил parse-only launcher; pairing/coverage/mutation execution не заявляются.
Далее scoped source/published native numeric input/cancel proof.


<a id="uia3b-generic-editors-2026-11-05"></a>

## UIA3b: остальные редакторы и состояния — 2026-11-05

По запросу пользователя общий [дизайн-код](DESIGN.md) распространён на remaining
Inspector scalar editors. В Argentis добавлен PropertyEditorRow: owned label/value/
optional accessory, общая label column, capped/filling values, label-above на узких
ширинах и ShowEmpty без замены/очистки редактора. Входные части проверяются до
ownership transfer. CheckBox рисует state BorderColor на actual indicator, использует
семантический fill/OnEditorAccent, центрирует caption; IsReadOnly сохраняет focus,
но блокирует pointer/keyboard toggle и Click. RichTextEditor получил styled min/max
content-height bounds; прежние defaults/explicit Height/MinHeight сохраняются.

Свежие [результаты](../../TestResults/InspectorEditors-20261105/REPORT.md):
35новых direct UI cases, full Alloy **1055/1055 D/R**, Hosting **154/154 D/R**,
failed/skipped0. Прикладной Editor **1271/1271 D/R** отдельно; focused Inspector
**156/156 Debug**. Всего50новых expanded cases/23метода. Общая nonincremental
Debug сборка0errors/1555warnings; полный solution test run не выполнялся.
14Skia CPU raster captures проверены в Dark/Light, narrow и состояниях modified/
focus/error/null/non-null/read-only/details/pending-reset/disabled. Финальный preview
build0warnings/0errors; runner проверяет фактический staged reset перед capture.
Native/GPU/fresh package/physical/release acceptance не повторялась.

Direct controls35/35 прошли с первого запуска. Два прежних Inspector ожидания
целенаправленно адаптированы: fixed Height70 заменён bounds26–78 и auto-height
контрактом; scroll tooltip case использует малый viewport и доказывает фактическую
прокрутку, поскольку компактная форма теперь помещается в прежние800pixels.
Остальные validation/history/focus/disposal assertions сохранены.
Roslyn static pairing launcher снова остановился на missing analyzer assets
NETSDK1004; пакет/SDK не устанавливался, pairing/coverage/mutation execution не заявлены.

Команды: full `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore
-c Debug` и Release; аналогично Hosting. Каждый запуск имеет отдельный TRX/log/unique
`-bl:...-{}.binlog`. Полные runnable commands и input/artifact hashes — в отчёте.
Далее numeric drag/step/linked scale и отдельный gesture transaction/cancel contract;
новые enum/reference/color-picker schema contracts в этот срез не входят.


<a id="uia3-compact-editors-2026-11-05"></a>

## UIA3: компактные редакторы и дизайн-код — 2026-11-05

По согласованному [дизайну](DESIGN.md) добавлены provider-neutral `NumberBox` и
`Vector3Editor` в корне Argentis. NumberBox владеет TextBox и семантическим префиксом,
сохраняет точный строковый draft; Vector3Editor располагает три равные колонки и
переносит общую подпись над ними на узкой панели. Controls не знают engine types,
не парсят и не применяют значения. Вложенные части наследуют ColorRole с обычным
local/Style/ViewStyle приоритетом; смена темы/ширины не заменяет редакторы.

Theme получила отдельные Number/Text/Boolean/Reference/AxisX/Y/Z, Modified и
BorderHover токены для Dark/Light. Общий themed border разрешает disabled → error →
focus → modified → hover → role. Явные BorderColor overrides сохранены; структурные
error/edit markers и внутренний focus ring независимы. TextBox центрирует строку
текста, selection и caret внутри padding, включая ограниченную высоту. Новых
timers/idle frames, native API, renderer backend или package dependencies нет.

Fresh evidence: [TestResults/CompactInspector-20261105](../../TestResults/CompactInspector-20261105/REPORT.md).
44новых expanded UI cases; полный Alloy **1020/1020 Debug/Release**, Hosting
**154/154 Debug/Release**, failed/skipped0. Прикладной Editor **1256/1256** в обеих
конфигурациях проверен отдельно. Финальный focused Inspector **141/141 D/R** после
assertions-only review, production прежний; общий nonincremental Debug build
**0errors/1555warnings**. Полный solution test run не выполнялся.

9Skia CPU raster PNG получены и проверены для Dark/Light, narrow, modified, focused,
error, details и компактных Transform previews. Это raster evidence, без native
window/GPU/package/physical acceptance. Manual inspector smoke адаптирован к
раскрытию сведений перед reset и проверяет retained3rows, но native run не повторён.
Первые controls failures были ошибками ожидания bounds центрированного Text.
Новые состояния выявили лишние dispatcher notifications в Editor: view updates
объединены, InspectorProperty.Load уведомляет только изменённые observable values.
Existing single-update selection/history checks сохранены; неподдержанный reserved
Transform v2 проверяется как admission failure, другой тип с теми же ключами — fallback.

Команды: `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore -c Debug`
и `-c Release`; аналогично `TrueMoon.Alloy.Hosting.Tests`. Для каждого запуска сохранены
TRX, полный log и отдельный `-bl:...-{}.binlog`; точные commands/границы — в отчёте.
Первый preview restore встретил sandbox-denied NuGet.Config; повтор с ordinary-user
доступом прошёл. Новых SDK/packages и системных настроек не устанавливалось.

Далее numeric drag/step, linked scale и отдельный transaction/cancel contract жеста.
Success/busy transitions, wider native/GPU/physical/release gates остаются отдельными.


<a id="uia2-editor-window-consumer-2026-11-04"></a>

## UIA2: Editor Window consumer — 2026-11-04

Прикладной [ED4f.3](../engine/EDITOR_PLAN.md#ed4f3-window-root) интегрирует existing
Window API в standard Editor через EditorMainWindow : Window<EditorViewModel>.
Один nested EditorView сохраняет собственный style scope и viewport/overlays;
typed IFactory/immutable creation arguments сохраняют configure overrides и
borrowed/owned lifetimes. Default/custom header callback получает EditorView,
caption/header используют один UI-independent formatter. Existing close policy
и first-presentation GPU initialization прежние; embedded consumer остаётся View.
Новых common renderer/platform/window APIs в этом срезе нет.

Фактически выполнены собственные full Alloy976/976 и Hosting154/154 отдельно
Debug/Release, failed/skipped0. Отдельно full Editor1126/1126 Debug/Release,
включая64новых cases, solution Debug nonincremental0errors/1584existing warnings.
Fresh15packages/headless8/8, source Debug/published Release/fresh NuGet Release
×standard/Cobalt и embedded/MS DI6/6WindowRoot workflows прошли.84children
reaped/released,78graceful reports с validation enabled0errors/0warnings,
30Game с selected private DLL, maxLive1, final UI/GPU/handles0.
12startup failure/cancel cases прошли;3representative PNG просмотрены;
2855source/package/validation/startup artifact hashes без drift.
Документационный audit9PLAN/STATUS/HISTORY +report:54local links/anchors,
broken0, git diff --check exit0.

UIA2d targeted independent Window App delivery подтверждён через свежие NuGet
пакеты standard Editor/Cobalt; embedded/MS DI проверен отдельно в том же consumer.
Для текущего OpenGL UI parent/Vulkan runtime profile временно распакован official
Khronos layer в ignored evidence, только child-process environment. Это не
повторный validation run прежнего plain Window Vulkan UI presenter. Старые
NotSupportedException/user NuGet.Config ограничения относятся к run2026-11-03;
в новом run обычный restore с разрешённым доступом выполнен успешно. Широкая
Window backend matrix, PA8c.0, physical/DPI/hardware/K7/release gates открыты.

Canonical implementation/requirement matrix, exact commands, provenance и failures —
[engine HISTORY](../engine/HISTORY.md#ed4f3-window-root-2026-11-04).
Evidence: `TestResults/EditorWindow-20261104/{verification.json,hash-checks.json,REPORT.md}`,
six final suite TRX, package/native manifests и startup reports. Следующий
основной Aether шаг остаётся measured observer cost с default10s/5s.

## UIA2 Window: сверка планов и consumers — 2026-11-03

Документационная работа после реализации Window. Сверены сохранённые six full TRX,
native App reports, producer packages summary и16source hashes: drift0. Предыдущие
Alloy976/Hosting154/Editor1062 Debug/Release и94new cases сохраняют дату и scope
code run ниже; build/test/native повторно не запускались. UIA2a–c отмечены как
реализованные/проверенные, UIA2d independent package consumer остаётся открытым;
validation layer и fresh-restore ограничения не потеряны.

По source review Window нужен как адресный consumer стандартного Editor host,
а не dependency core Aether/offscreen Runtime/HUD. EditorView — reusable typed
View; новый Window root оборачивает именно этот экземпляр, не меняет embedded
contract и не создаёт второго native окна. Детальный предлагаемый срез/guards —
[ED4f.3](../engine/EDITOR_PLAN.md#ed4f3-window-root). Player рассматривается только
в ENG7b.2 с прежним единственным native/device owner. Новых C# изменений нет.

Документационный audit:9PLAN/STATUS/HISTORY files,35added local links/anchors,
broken0, diff whitespace0;16source/2package hashes без drift,6previous TRX сверены.
Evidence: `TestResults/WindowPlanning-20261103/verification.json`; это read-only
проверка прежних результатов, не новый passing runtime/test run.

## UIA2 Window component — 2026-11-03

По запросу пользователя реализованы Window/Window<TData>, IWindowController,
WindowHostConnection, WindowPresentationState/WindowCloseReason и Fluent helpers
в Argentis. Window наследует View; typed форма наследует Window, реализует
IView<TData> и использует те же content/binding/scoped-style правила. Новых
dependencies/assemblies/DI scopes нет. Data/style/controller заимствуются; Window
владеет content и subscriptions. Native/GPU ресурсы остаются у HostedUiWindow.

Title/ClientSize — typed properties. Requested dimensions: whole logical pixels
[1,32768]; предел конкретного backend/device этим не обещан. Element.Width/Height
остаются layout. ActualClientSize допускает fractional DPI и zero suspension,
наблюдение не перезаписывает request. State/IsActive/HostStateChanged публикуются
на owner thread; commands не подменяют фактический native state.

Host connection эксклюзивна для fresh detached root. Root construction теперь
выполняется до HWND/graphics, чтобы применить component settings/validate root;
это явное изменение прежнего timing, а не требование current graphics context.
Title/ClientSize компонента, включая defaults, переопределяют host Title/Width/Height.
Backend/appearance/chrome остаются Hosting options. HostedUiWindow добавляет одну
existing WindowFrame, обновляет native/default painted caption и effective style/
binding properties без rebuild. Вложенные Window отвергаются при startup.

Window.RequestCloseAsync делегирует прежнему coordinator; callbacks компонента
перед host callbacks, snapshot на попытку. Application/Native veto/error сохраняют
окно; Shutdown игнорирует veto, drains все handlers и сохраняет errors. Отмена
caller wait не отменяет accepted attempt. Disconnect до tree/native disposal;
startup failure освобождает только принятый fresh root. Native side effects имеют
owner/exclusive-lifetime fences, включая reentrant disconnect из caption delegate
и HostStateChanged. Попытка менять connected Window с worker ничего не публикует.

Новый public Window конфликтует с unqualified Silk.NET.Windowing.Window при обоих
using; in-repo native factory calls квалифицированы. Migration note и новые
ownership/timing правила добавлены в Argentis/Hosting package README и Hosting README.
Штатное создание — existing UsePresentationFactory<TWindow>/IFactory<TWindow>.

Текущие проверки, Windows x64/net10.0/SDK10.0.403:

| Область | Результат |
| --- | --- |
| New direct component/connection/fluent cases |57/57 Debug; входят в full suites ниже |
| New Hosting binding/startup/close cases |37/37 Debug; входят в full suites ниже |
| Full Alloy |976/976 Debug и976/976 Release, failed/skipped0 |
| Full Hosting |154/154 Debug и154/154 Release, failed/skipped0 |
| Full Editor regression |1062/1062 Debug и1062/1062 Release, failed/skipped0; это собственный текущий run Editor, не вывод из Alloy |
| Solution build |Debug --no-restore --no-incremental exit0,0errors/1584warnings; исходные XML/nullable и cached NU1900 предупреждения не подавлялись |
| Producer packages |Argentis/Alloy.Hosting Release pack --no-build --no-restore; DLL hashes/XML/new Window docs проверены, без NuGet push |
| Native Window component |source Debug и published Release, по OpenGL/Vulkan2/2 +App Cobalt/MS DI2/2; model/style/IFactory, lazy Build, UI-owner creation, single product, actual cleanup |
| Native legacy async-close |source Debug/published Release exit0: native veto/save failure/retry, canceled wait, responsive owner, forced Stop, cleanup failures, GL/Vulkan |

Native component lane проверяет initial settings, одну рамку, native/painted caption,
resize/maximize/restore/minimize, requested-size сохранность, retained focused draft
при theme/resize, component veto до host callback, pending async drain и cleanup.
После каждого lane sessions/native chrome+DPI hooks0. App model заимствуется Window
и dispose-ится App один раз; factory Create1. Два final OpenGL PNG просмотрены.
Device metadata — NVIDIA RTX5070Ti/OpenGL NVIDIA621.01; это observation, не K7 soak.

Evidence: `TestResults/WindowComponent-20261103/`: six full TRX/logs, RunTests.ps1,
tests.json, solution-debug-no-restore.log, NativeAppDebug/NativeAppRelease report.json
и PNG, legacy-close logs, Packages, REPORT.md/verification.json. Команды:

```powershell
dotnet build TrueMoon.slnx -c Debug --no-restore --no-incremental -v quiet
pwsh -NoProfile -NonInteractive -File TestResults/WindowComponent-20261103/RunTests.ps1
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --no-restore
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-component --component-output TestResults/WindowComponent-20261103/NativeAppDebug
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/WindowComponent-20261103/PublishFinal
dotnet TestResults/WindowComponent-20261103/PublishFinal/AlloyVulkanTest.dll --window-component --component-output TestResults/WindowComponent-20261103/NativeAppRelease
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --async-close
dotnet TestResults/WindowComponent-20261103/Publish/AlloyVulkanTest.dll --async-close
dotnet pack TrueMoon.Argentis/TrueMoon.Argentis.csproj -c Release --no-build --no-restore -o TestResults/WindowComponent-20261103/Packages
dotnet pack TrueMoon.Alloy.Hosting/TrueMoon.Alloy.Hosting.csproj -c Release --no-build --no-restore -o TestResults/WindowComponent-20261103/Packages
```

Initial native harness вызывал Update из InvokeAsync callback и получил правильный
reentrancy rejection; capture перенесён в FramePresented. Новый app probe отдельно
исправил ambiguous target-typed Color. Production fixes не ослабляли эти guards.
Первый solution build с implicit restore failed на access denied user NuGet.Config;
cached-assets --no-restore build выше прошёл. Static pairing analyzer/IDE findTests
не были доступны (temp analyzer restore тоже блокирован user NuGet.Config); это
не выдано за выполненный Roslyn pairing. Assertion/pseudo-mutation review выполнен
по public outcomes, без executed mutation score и без coverage claims.

Directed --validation attempt **failed**: VK_LAYER_KHRONOS_validation unavailable.
Plain native successes не являются validation0/0. Fresh independent NuGet Window App
consumer, hardware DPI/OS input/device loss/VRAM/K7 soak, full solution test run и
release readiness не выполнены. Следующий UIA2 шаг — independent package Window
consumer с factory/borrowed model/style и указанной backend/provider matrix.

## Editor ED6b.2b.1 captured compiler consumer — 2026-10-31

Scene action включает capture C# compiler inputs; общие UI API/renderer не менялись.
Aether1683/Editor943 отдельно Debug/Release, failed/skipped0; fresh15packages/headless8
и published source/NuGet standard/embedded4/4workflows.44Runtime children/40graceful
Vulkan validation0/0, final UI/GPU/handles0;4PNG просмотрены.188files/42105392bytes
на native compile, stable capture fingerprints и staging release до Start проверены.
Alloy/Hosting suites/physical/quality/performance gates не повторены; historical popup/
output-drain observations остаются открытыми. [Полные evidence/границы](../engine/HISTORY.md#ed6b2b1-захваченная-c-компиляция--2026-10-31).
Далее ED6b.2b.2 preparation closure; собственная UI quality ветка — PA8c.0.

## Editor ED6b.2a build inputs consumer — 2026-10-31

Editor scene actions проверяют observed SDK input witness до game startup. Общие
controls/renderer не менялись. Aether1657/Editor943 отдельно Debug/Release, failed/
skipped0; fresh15packages/headless8 и final published source/NuGet standard/embedded
4/4workflows,44children/40graceful validation0/0, final UI/GPU/handles0.4PNG просмотрены.
Initial package embedded Preview popup timeout до SDK Build сохранён отдельно;
exact frozen binary replay и final package2/2 прошли без смены deadlines, причина
остаётся ED8 follow-up. Alloy/Hosting suites и physical/quality/performance gates не
повторялись. [Полные команды/evidence/границы](../engine/HISTORY.md#ed6b2a-наблюдаемые-входы-сборки--2026-10-31).
Следующий consumer — ED6b.2b source capture; собственная quality ветка — PA8c.0.

## Editor ED6b.1 scene playback consumer — 2026-10-31

Editor использует прежние Run/Pause/Stop/header/status controls и retained models
для current unsaved scene Build/Play. Common UI APIs/renderer не изменялись. Shared
document admission и inspector draft guard сохраняют parent history/dirty/selection.
Editor943/943 и Aether1635/1635 Debug/Release, failed/skipped0; Alloy/Hosting/Core и
прочие suites не повторялись. Source/fresh NuGet standard/Cobalt +embedded/MS DI:
4/4workflows,44children reaped/released (8game),40graceful validation0/0, final
UI/GPU/handles0.4paused scene PNG визуально просмотрены. Selected scene pixels и
controls проверены; новый PA8c font/rendering quality baseline этим не выполнен.
[Контракт/команды/initial findings/границы](../engine/HISTORY.md#ed6b1-запуск-открытой-сцены--2026-10-31).
Далее ED6b.2 source/artifact policy; physical/device/K7/VRAM/release gates прежние.

## План качества рендеринга и текста PA8c — 2026-10-31

По запросу пользователя в [UI плане](PLAN.md#pa8c-качество-рендеринга-и-текста--2026-10-31)
добавлены PA8c.0–6: исходные captures/замеры, text AA/hinting, DPI/pixel alignment,
font metrics/shaping/fallback, image sampling/color/premultiplied composition,
измеряемая стоимость/cache lifetime и visual/native/package acceptance.
Общий roadmap ссылается на этот единственный детальный checklist. Старые K2/K4
goldens/tolerances сохраняются; intentional changes требуют отдельного reviewed baseline.
Synthetic fractional scales и physical DPI учитываются раздельно. Функциональный RTE
backlog и 3D rendering остаются у своих владельцев; общий приоритет ED6b сохранён.
Сверены текущий UI PLAN/STATUS, RTE plan и simple Skia text/font adapter. Это
документационное изменение без реализации, build/tests/native/package запусков.

## UIA1e: Bindable и ViewModel — 2026-10-31

По запросу пользователя реализованы root Argentis abstract Bindable и ViewModel:
общий event, SetProperty с default equality/CallerMemberName/bool result и virtual
OnPropertyChanged. Значение committed перед синхронным event; observer failure
не откатывает field. ClearPropertyChangedSubscribers сохраняет прежнее освобождение
UI observers при конкретном Dispose, не добавляя ownership/lifecycle в базу.
Полный контракт ведётся в [UIA1e](PLAN.md#uia1e-bindable-и-viewmodel--2026-10-31),
пример использования — [package README](../../TrueMoon.Argentis/PACKAGE.md).

EditorViewModel, EditorStatusBarViewModel, EditorDocumentViewModel,
EditorInspectorViewModel, EditorHierarchyViewModel и EditorDiagnosticsViewModel
наследуют ViewModel; InspectorProperty/TransformField получают Bindable. Notifications
из partial files перенесены вместе с основной декларацией. SettingsModel наследует
ViewModel, SettingsRow — Bindable. Shared dependency ownership, owner-thread guards,
computed notifications и binding subscriptions сохранены; новых DI registrations нет.

Фактический Windows x64/SDK10.0.403/net10.0/xUnit2/VSTest run:

| Suite | Debug | Release | Failed/skipped |
|---|---:|---:|---:|
| BindableTests, focused |10|—|0/0|
| Alloy UI, full |919|919|0/0|
| Aether Editor, full |923|923|0/0|

Focused tests входят в UI suite, не прибавляются к4full runs3684cases.
Новые10cases: inheritance и committed caller-name event; equality/value identity,
null transitions; explicit property/all-properties names; virtual hook; observer
failure/unsubscribe; release/resubscribe; existing retained two-way binding.
Первый compile выявил недостающий private HeadlessSurface в новом fixture; добавлен
обычный локальный test surface, production behavior/assertions не ослаблялись.
IDE findTests tool недоступен, neighbouring tests прочитаны напрямую.
[Команды/5TRX/10cases/source hashes/quality review](../../TestResults/Bindable-20261031-1/verification.json),
[runner](../../TestResults/Bindable-20261031-1/RunTests.ps1),
[docs/namespace/diff audit](../../TestResults/Bindable-20261031-1/docs-audit.json).
Tests/production diff сверены по поведению, empirical mutations и coverage не собирались.
Hosting/Aether/Core/прочие suites и full solution не повторялись; прежние package/native/
physical results не относятся к текущим input fingerprints. Далее ED6b consumer,
общие K3/K7/K8/VRAM/final alpha ограничения прежние.

## Editor ED1b.2: project picker consumer — 2026-10-31

Editor использует существующие MenuBar/MenuAction/TextBox/typed View/Data/Style для
project path и Close actions. Project/scene/first-save drafts разделены, focus/theme и
retained controls сохраняются; caption показывает selected portable project name.
Header coalesce-ит command notifications после найденной RunButton latency regression.
UI library/provider API не менялись, новых UI services/owners нет.

Editor923/923 Debug/Release, failed/skipped0; Aether1631 отдельно, UI/Hosting/Core и
остальные suites не повторялись. Published source/fresh NuGet standard/Cobalt и embedded/
MS DI4/4workflows прошли, включая active preview drain при switch, Save/Cancel,
reopen и прежний edit/diagnostics/crash/recovery profile.32children reaped/released,
28graceful validation0/0, final UI/GPU/handles0.14finalPNG просмотрены. Initial native
harness input-before-layout findings и условия input readiness сохранены в engine истории.
[Scope/команды/границы](../engine/HISTORY.md#ed1b2-project-picker-и-runtime-rebinding--2026-10-31),
[final audit/PNG hashes](../../TestResults/ProjectPicker-ED1b2-20261031-1/acceptance.json).

Следующий consumer — ED6b document-aware Build/Play. OS file picker/recents, physical
input/DPI, accessibility/device loss/K3/K7/K8/VRAM/final alpha и старый engine output-drain
follow-up остаются отдельными; historical checks не объявляются текущими runs.

## PA4c: MenuPopup и ED4c.3 — 2026-10-31

Общий MenuPopup принимает1..64distinct MenuAction до создания/подписки MenuItem rows;
заимствует commands, OverlayHost владеет transient subtree. Up/Down/Home/End/Tab
пропускают disabled rows, all-disabled popup получает focus сам, activation закрывает
popup до Execute. Escape focused popup проходит раньше expanded menu bar и восстанавливает
focus trigger; общий host затем сворачивает bar по прежней Closed policy.
Dispose отсоединяет каждую command subscription. Shift+F10 оставлен
context consumers; plain F10 menu-bar path сохранён. Silk mapping добавляет Insert/F
без изменения прежних UiKey values.

Editor consumer использует semantic icon actions, retained query/control/style и
shared commands для buttons/keyboard/context menu. Popup используется у внешнего
editor OverlayHost либо standalone fallback. Snapshot/selection/admission смена
закрывает context; captured command guard отклоняет позднее выполнение. Model не
содержит controls/theme. Tree projection coalesce-ит latest items+selection, suppress-ит
feedback при SetItems и не пересоздаёт data на selection-only/theme refresh.

Alloy909/909, Hosting117/117, Editor883/883 отдельно Debug/Release, failed/skipped0.
MenuPopup9direct cases: keyboard/disabled/tab/dismiss, invalid/64/65bounds, subscriptions,
Shift/plain F10 и Escape при expanded bar. Editor17new cases: presets/child/duplicate/delete/shared history,
real store Save/reopen, admission/stale owner, name/ID search, context/focus/dispose,
late activation и несколько structural commits перед одним update. Engine1629
проверен отдельно и не подменяет UI evidence.
[Audit/команды/8TRX](../../TestResults/EntityOperations-ED4c3-20261031-1/verification.json).

Initial focused inspector latency исправлена адресным command availability refresh;
native RED выявил Select(newID) раньше SetItems. Добавлена coalesced projection и
прямая regression; final Editor повторён. Published source/fresh NuGet standard/Cobalt
workflows2/2 прошли:4PNG actions/created scene просмотрены, New→create/Transform→
duplicate/delete/Undo/Redo→search→Save/reopen подтверждён.14children reaped/released,
12graceful validation0/0, UI/GPU/handles0.
[Initial findings/границы](../engine/HISTORY.md#ed4c3-операции-объектов-поиск-и-контекстное-меню--2026-10-31),
[native/package audit](../../TestResults/EntityOperations-ED4c3-20261031-1/acceptance.json).

Nested/scrolling menus, physical OS input/DPI, accessibility, device loss/K3/K7/K8/
VRAM/final alpha и прежний engine output-drain follow-up остаются открытыми.
Следующий consumer — project picker/switch и ED1/ED6 workflow.

## PA4c: sibling reorder и focus lifecycle для ED4c.2 — 2026-10-31

TreeView получил optional ReorderEnabled (default false), consumer-owned
PlacementRequested, Ctrl+↑/↓ и edge-quarter Before/After drop. Центр строки и blank
root area сохраняют parent semantics. Capture отменяется также при смене reorder
capability; item snapshot, IDs и selection не меняются контролом. Inline rename —
retained TextBox композиция Editor, данные/engine history принадлежат consumer.

Element.FocusChanged сообщает focus transfer/FocusLost/detach. UiSession.CancelInput
выполняется перед dispatcher Close: focus-loss callback может отменить bound draft;
queued work после этого отменяется и не исполняется во время disposal. Initial
Editor regression воспроизвела прежний ObjectDisposedException, final исправлена.
F2 нормализован в SilkWindowHost; общая mapping используется обоими host backends.

Alloy900/900, Hosting117/117 и Editor866/866 отдельно Debug/Release, failed/skipped0.
Новые UI7cases проверяют edge placement, keyboard siblings, отмену позднего release
и transfer/FocusLost/detach без duplicate focus notifications. Tree focused48/48.
Editor cases покрывают inline position, retained theme/caret/selection, shared history,
invalid/stale/replaced owner, focus/selection/dispose cancel, global shortcuts и
реальный JsonSceneDocumentStore Save/reopen. Engine1602 проверен отдельно, его
passing не заменяет UI/Hosting evidence.
[Audit/команды/8TRX](../../TestResults/HierarchyMetadata-ED4c2-20261031-1/verification.json),
[engine scope](../engine/HISTORY.md#ed4c2-имена-и-порядок-сущностей--2026-10-31).

Final source и fresh NuGet published standard/Cobalt GUI workflows2/2 прошли после
замены unsupported arrow glyphs на Up/Down в hint.4окончательных PNG просмотрены;
name/order, shared Undo/Redo/Save/reopen, inspector retention и GPU pixels подтверждены.
14children reaped/released,12graceful validation0/0, UI/GPU/handles0.
[Native/package audit](../../TestResults/HierarchyMetadata-ED4c2-20261031-1/acceptance.json).
Отдельный headless process-output drain timeout и два успешных binary replays описаны
у engine; повторная passing приёмка не объявляется исправлением его причины.

Multiselect/typeahead/autoscroll/autoexpand/virtualization, physical DPI/OS input,
loss/K3/K7/K8/VRAM и final alpha этим срезом не закрыты. Следующий consumer — ED4c.3.

## INF5: cached device observation для Editor — 2026-10-31

В Alloy.Runtime добавлены optional IUiRenderDiagnostics и immutable UiRenderDeviceInfo
(API/name/vendor/version). OpenGL/Vulkan Skia surfaces возвращают только host-cached
value. HostedUiWindow читает GL strings при current-context initialization через
частный API wrapper, не передавая ему владение window context. VulkanDevice копирует
properties выбранного physical device после успешного logical-device creation;
SilkVulkanHost передаёт value в raw VulkanHostContext. Raw hosts могут оставить null.
Native queries в getters/exporter, новые handles/resources/scopes и renderer→platform
dependency не добавлены. Existing constructors/interfaces/lifetimes сохранены.
Raster не выдаёт фиктивный GPU. Editor View копирует строки в собственный DTO.

Alloy893/893, Hosting117/117 и Editor847/847 отдельно Debug/Release, failed/skipped0.
Два published standard/Cobalt consumer workflows — SourceRelease и fresh NuGet
PackageRelease — проверили actual OpenGL device metadata, Vulkan child snapshot
после crash, layout/native Skia/fonts и dispose.14children/2owned crashes,
12graceful Vulkan validation0/0, surfaces/slots/devices/handles и active UI0.
4diagnostic PNG просмотрены. Native Vulkan UI metadata и остальная backend/provider
matrix в этом шаге не запускались. Physical input/device loss/K3/K7/K8/VRAM/long-load
и общий release остаются открытыми; INF5 целиком не закрыт.
[Точные команды/fixture findings/evidence](../engine/HISTORY.md#ed8a2-child-health-и-device-observations--2026-10-31),
[audit/8TRX](../../TestResults/RuntimeObservation-ED8a2-20261031-1/verification.json).

## INF3: dirty frame после Update — 2026-10-29

ED6a.2 native mode cycle Structured→stdout→stderr→Health→Structured с сохранённой
строкой воспроизвёл InvalidOperationException «Update UI before using its OpenGL
output» из HostedUiWindow.PresentOutput. TreeView selection reveal меняет
ScrollViewer.Offset во время Arrange; UiSession.Update оставляет visual dirty
для следующего layout. UiFramePump раньше без проверки передавал этот кадр в
strict OpenGL output boundary. Это renderer-independent scheduling defect,
не изменение Vulkan copy/native library и не основание ослабить NeedsRender guard.

Два headless cases `SelectionReveal_DefersOutputUntilLayoutSettlesAndKeepsFrameCadence`
(OnDemand/Continuous) и `VisualInvalidationDuringDraw_DefersOutputWithoutLoopingUpdateOnTheOwner`
дали **RED3** до fix. Теперь pump сохраняет presentation/work request и возвращает
false, если Update оставил NeedsRender; следующий tick выполняется по прежнему
deadline, без unbounded Update-loop. Pending commands/future RequestFrame без
visual dirty по-прежнему допускают готовый cached image.
Полный Hosting **117/117 Debug/Release**, failed/skipped0, включая GREEN3,
fairness/queue/coalescing/resize/suspend/cached presentation contracts.
Editor823/823 проверен отдельно. [8TRX и hashes](../../TestResults/ED6a2-20261029-1/audit.json).

Native run1/2 зависали в cleanup после terminal output guard failure; run2 managed
stack показал owner wait, но не объяснял первичную ошибку. В run3 acceptance helper
сохранил underlying HostedUiWindow fault до cleanup. Driver/owned failed tree
завершены; увеличение deadlines или обход guard не применялись. Run4 build был
заблокирован DLL оставшегося failed consumer, после его scoped termination run5
прошёл полностью. Run6 подтвердил final code после замены unsupported glyph в
raw budget label. General terminal render-fault/active-preview cleanup этим не
объявляется исправленным: нормальный mode cycle больше не вызывает этот fault.

SourceDebug/standard window/Cobalt **1/1**,7children (1owned crash),6graceful Vulkan
core/sync reports0errors/0warnings, UI sessions/GPU resources/handles0 после App
Dispose. PNG Structured/stdout/stderr/Health осмотрены; текущий raw stdout534chars,
stderr capture пустой и доступный, прежняя generation released и остаётся читаемой.
[Native manifest](../../TestResults/ED6a2-Native-20261029-6/verification.json),
[raw PNG](../../TestResults/ED6a2-20261029-1/diagnostics-stdout.png),
[health PNG](../../TestResults/ED6a2-20261029-1/diagnostics-health.png).
Новые общий controls/UI runtime не добавлялись; UI893, other native providers,
NuGet/published/full solution и physical/K7/VRAM/BSOD acceptance не запускались.

## ARCH2e.3: native consumers и lifetime callback — 2026-10-29

Подробная [engine acceptance](../engine/HISTORY.md#arch2e3-native-editor-consumers-и-startup-cancellation--2026-10-29)
подтвердила standard Editor window на Cobalt и parent-owned embedded View на
MS DI в source Debug/published Release и NuGet Debug/published Release.
24/24native cases включают8workflows с actual font/native loading, GPU preview
pixels/Undo/Redo/save/reopen, dirty close Cancel/save failure, owned child crash/
recovery и16startup failure/cancel cases. Embedded View detach/dispose/recreate
сохраняет borrowed model; notifications остаются на UI owner thread.

Production fix — только RegisterWindow: callback cleanup больше не обращается
к disposing resolver, IAppLifetime захватывается заранее в factory. Native RED
ObjectDisposedException на cancellation сменился GREEN. Full Hosting114/114 и
Editor763/763 Debug/Release прошли; UI893/Aether1543/full solution не перезапускались.
Fresh15packages/headless8/8 после fix проверены отдельно от native24/24.

48graceful Runtime producer reports прошли core/sync validation0/0 и actual
surface/slot/device/handle teardown.8killed children в эту цифру не включены.
UI session count0 и App disposal наблюдены во всех24cases;40PNG и actual
extended-Skia/NotoSans/loaded package DLL hashes сохранены в
[audit](../../TestResults/ARCH2e3-20261029-9/audit.json).
Windows26300/RTX5070Ti32.0.16.2101/local validation1.4.363; OS/driver settings не
менялись. Этот bounded pass не закрывает physical DPI/input/monitors, K3/K7/K8/
VRAM/long trends и не объясняет прежний BSOD. HUD/Player features ещё в плане.

## ARCH2e: headless Editor consumer и package payloads — 2026-10-29

В [engine package proof](../engine/HISTORY.md#arch2e-independent-packages-и-cpu-runtime-startup--2026-10-29)
использованы fresh NuGet packages и решение вне checkout/isolated cache.
8/8cases build Debug/publish Release × DLL/apphost × parent Cobalt/MS DI
проверили Editor View factory, parent ownership/borrowed model и повторное создание.
22file delivery checks включают managed UI assemblies, custom/stock native
Skia, HarfBuzz/GLFW и host-owned font/OFL; дополнительно проверены embedded shaders
и hashes фактически загруженных framework DLL из nupkg. UI code/API прежние.
Это headless/resource delivery; native/font loading, renderer/window/input/
GUI workflow и K3/K7/K8/VRAM не проверены. UI/Hosting/Editor suites не повторялись;
новый full Aether1543/1543 Debug/Release не переносится на UI. Следующий ARCH2e.3
сохраняет отдельную native acceptance; HUD/runtime launch планы не реализованы.

## Runtime HUD: план UI integration — 2026-10-29

По запросу пользователя игровой HUD строится поверх Alloy/Argentis в Runtime.
[UI план](PLAN.md#runtime-hud-aether--2026-10-29) задаёт общие external-host,
owner-thread/data/style/input/rendering границы и ссылается на единственный
подробный [engine checklist ENG5c.4](../engine/PLAN.md#eng5c4-runtime-hud-поверх-alloyargentis--2026-10-29).
Same HUD composition используется в Editor Play и Player; Aether core остаётся
без UI dependency. Новых UI API, кода, build/tests/GPU/package runs нет;
Skia4.154/893UI/114Hosting/763Editor результаты ниже остаются датированными28октября.

## SkiaSharp 4.154.0 и Vulkan interop — 2026-10-28

По запросу пользователя обновлён SkiaSharp4.153.1 → **4.154.0**, последний stable
в [официальном NuGet index](https://api.nuget.org/v3-flatcontainer/skiasharp/index.json)
на момент проверки. Source tag v4.154.0 и gitlink проверены через upstream Git/API:

| Вход | Revision / SHA-256 |
| --- | --- |
| SkiaSharp | 8771a4343c7ca2e5edf18f79a3b7b23c77fff60d |
| Skia | 993e88f35c9d107669824cf5575c002964e4b087 |
| Новая extended win-x64 DLL | AAC2943459738978422DAC15F5A44A5813887448D4AFFB373110099FBC91DB1F |
| Прежняя extended4.153.1 DLL, negative control | 96525E8EFC1E3BB4B9C64000307D4D11C378FEDAEEB7C1E62D518EF84CDD1ABE |

Directory.Packages.props обновлён централизованно. Новая libSkiaSharp.dll собрана
из pinned sources с прежним truemoon_vk_interop.inc/h; C ABI v1, descriptor48bytes,
SafeHandle, same-queue acquire/return, mutable layout tracking и ownership не менялись.
DLL/build.json заменены вместе; native binary остаётся в Git у Rendering.Skia.

Подтверждён исходный отказ: managed4.154 со старой DLL возвращает exit2 до создания
device — native153.0 не входит в поддержанный интервал[154.0,155.0). Version gate
сохранён. Stock native4.154 тоже возвращает exit2 из-за отсутствия TrueMoon exports.
После source build расширенная154.x проходит официальный version gate и ABI gate.

Build recipe исправлен: новый upstream .gitmodules больше не объявляет
externals/depot_tools. BuildNativeInterop всегда получает externals/skia и
добавляет depot_tools только для объявляющих его source pins. Новый4.154 pin
добавлен рядом с прежними; неизвестные revisions/install mismatches отвергаются.
MSVC14.44.35207/SDK10.0.26100.0, Spectre x64, Ninja1.13.2 и Python3.13.15;
Cake Vulkan=true/Direct3D=false, native build1533steps/exit0. Upstream LNK4199
для отсутствующих D3D delay imports сохранены; zero native warnings не заявляются.

Обычный Git clone/lazy blob fetch зависал. Для exact Skia commit получен официальный
codeload archive (SHA256 B76C139F9ACB04589C4350FA0F4E2E024ACCA25EF41CDD013CC6F55FB466B6BF),
worktree всех tracked files сверено с pinned Git tree через update-index и
`git --no-lazy-fetch diff --exit-code --quiet` до применения extension. Git revisions
не подменялись, official prebuilt DLL вместо source build не использовалась.
Interrupted download logs сохранены отдельно от успешного native build.

Validation layer1.4.363.0 извлечён локально из официального LunarG SDK archive:
SHA25694A82D378F7A5E3E54C9DB7D2FB7016AF136E14AC0A18DBF0F2F67A36352D141,
Authenticode Valid. Installer не запускался; VK_LAYER_PATH задан только процессам
проверок. Текущая конфигурация: Windows x64/build26300, .NET SDK10.0.403,
NVIDIA RTX5070Ti/driver32.0.16.2101. Это отличается от прежнего K7 ICD32.0.16.1742;
passing offscreen checks не доказывает исправление WSI/GDI trend или BSOD.

| Проверка | Текущий результат |
| --- | --- |
| ABI preflight | Source Debug и published Release: exit0 |
| External VkImage copy/readback, return/layout/redraw |18readbacks/profile,2contexts/3sizes/3frames; оба exit0 |
| Independent Vulkan graphics composition |36compositions/18leases/profile; оба exit0 |
| Исходный Skia Vulkan smoke |12compositions/profile; оба exit0 |
| Vulkan core/synchronization validation |0errors/0warnings во всех перечисленных GPU runs, включая teardown |
| Raster App/MS DI, snapshot/input/retained redraw/stop | Debug/Release exit0, PNG сохранены |
| Raster/OpenGL/Vulkan parity | Один View/3viewports/scales1/1.5/2, layout/input/selected RGBA и retained redraw; Debug/Release exit0, validation0/0 |
| Старый native153.x и stock native154.x | По2expected exit2/profile; соответствующие version/exports messages проверены |
| Полный Alloy.Tests | Debug893/893, Release893/893, failed/skipped0 |
| Полный Alloy.Hosting.Tests | Debug114/114, Release114/114, failed/skipped0 |
| Полный Aether.Editor.Tests | Debug763/763, Release763/763, failed/skipped0 |
| Solution nonincremental Debug build | Exit0/errors0/warnings1541 |
| Renderer Release pack | Native payload hash совпал с новой DLL; nuspec требует SkiaSharp4.154.0 |

Итого6current TRX: **3540passed/0failed/0skipped**. Это три отдельных suites в двух
конфигурациях, не full solution test run.26owned SDK/probe commands сохранены в
summary; каждый MSBuild build/test/publish/pack имеет отдельный binlog. Проверены
8source inputs before/after, changes0; native source/provenance выше отдельно.

Дополнительно исправлен существующий RasterProbe InvalidCastException:
IUiSessionFactory alias теперь является BorrowedUiSessionFactory, а probe приводил
его к HostedUiSessionFactory. Создание остаётся через публичный interface; registry
inspection получает concrete registration из composition root. Sole App owner,
Stop/tree cleanup и snapshot-after-dispose assertions сохранены. Это fixture fix,
не Skia API regression. [Исходный failed run](../../TestResults/SkiaUpgrade-20261028/initial-verification-raster-failure.json)
сохранён, затем raster прошёл в обеих поставках. Аналогичные source downcasts ещё
есть в legacy OpenGL App/raw-host/SettingsHud probes; эти workflows этим шагом
не объявлены проверенными и требуют отдельного fixture cleanup.

Основной evidence: [verification.json](../../TestResults/SkiaUpgrade-20261028/verification.json),
[runner с exact arguments](../../TestResults/SkiaUpgrade-20261028/VerifyUpgrade.ps1),
[backend/solution runner](../../TestResults/SkiaUpgrade-20261028/VerifyExtra.ps1),
[успешный source build](../../TestResults/SkiaUpgrade-20261028/native-build-3.log),
[solution log](../../TestResults/SkiaUpgrade-20261028/solution-Debug.stdout.log).
Финальный documentation QA:23Markdown/739local links/437anchors, ошибок0;
8проверенных source inputs и native SHA совпадают. Отчёт —
`TestResults/SkiaUpgrade-20261028/docs-check.json`.
Команды GPU proof после build/publish, с VK_LAYER_PATH на извлечённый layer:

```powershell
$probe = 'ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll'
dotnet $probe --interop-check
dotnet $probe --interop --validation
dotnet $probe --interop-compose --validation
dotnet $probe --validation
dotnet $probe --backend-compare --validation
```

Runtime libraries/ABI/ownership не расширены. Полный Editor Open/Transform/preview/
Undo/save/reopen, window/WSI soak/K7, physical DPI, real loss/VRAM, golden360,
performance и independent NuGet consumers не повторялись. Local renderer pack
не закрывает ARCH2e.1/2; targeted GPU update по новому запросу не закрывает ARCH2d/e
GUI acceptance, прежние hardware/BSOD ограничения остаются у владельцев.

## Подключаемый Editor: решение ARCH2 — 2026-10-27

Согласован переход TrueMoon.Aether.Editor из WinExe в library/NuGet package;
host подключает reusable View и настраивает поддержанный window/backend/resources.
Подробные шаги/acceptance находятся в
[engine ARCH2](../engine/PLAN.md#arch2-aether-и-editor-как-пакеты--2026-10-27).
UI PLAN/STATUS уточняют роль consumer и порядок ARCH2 → console/export → authoring,
общие controls/input/layout и K/PA/INF критерии сохраняются у UI. Изменены только
документы; code/API/build/tests/native/package checks не запускались. Прежние
passing результаты сохраняют свои даты; новая library integration ещё не реализована.

## PA8b.4: системный акцент границы — 2026-10-25

Общие WindowFrame.UseSystemAccentBorder/SystemAccentColor, IWindowSystemColors и
Hosting opt-in связывают cached platform accent с рамкой. Null возвращает Theme.Border,
inactive RGB60% за160мс; explicit style/local BorderColor имеет приоритет. Новый
Element.ThemeBorderColor сохраняет прежнюю default/error palette остальных controls.
Default frame opt-out, unchanged state не создаёт frames; detach/dispose останавливают
transition. Layout/foreground/native hit regions остаются прежними.

Platform.Silk читает UISettings3 Accent на owner thread с transient HSTRING/COM refs
и balanced apartment init. HRESULT/API failure даёт null. Native color/theme/settings
messages ставят dirty flag; cache refresh/render вне WndProc, без per-frame native read.
Общий contract не требует Windows-specific TFM/новых пакетов. App/Cobalt window factory
и существующий ownership не менялись. Editor включает опцию в composition root.

15новых cases (UI7/Hosting8), narrow67/67. Текущие UI893/Hosting114/Editor741 Debug/
Release:3496passed/0failed/0skipped; nonincremental Debug solution build0errors/
1532warnings.12native cases/206PNG/16reaped children,validation0/0 и zero owned
UI/GPU/mappings; actual border pixels и active/inactive PNG проверены.
Evidence: TestResults/AccentBorder-20261024/verification.json.
[Точные TRX/binlogs/ABI/ownership/границы](../engine/HISTORY.md#ed4f2-системная-граница-окна--2026-10-25).
Реальные OS personalization settings не менялись; HRESULT failure не индуцировался,
fallback/recovery проверены через nullable host. Packages/full solution tests/physical/
performance/VRAM/final alpha не повторены. Очередь ED4c.2 → ED4c.3 сохраняется.

## PA8b.3: статус-бар поверх content — 2026-10-24

Опциональные StatusBar.OverlayContent/KeepBackdropVisible используют render-only
ScalarTransition160мс: idle tint alpha≤72/sigma0 → PanelBackdrop при hover/focus
или consumer signal. Foreground/geometry/input/overflow прежние. Detach/disable/
dispose сбрасывают переход, repeated settled input не инвалидирует render. Focus
return теперь выполняется только при pending overflow, отдельно от animation frames.
Default opt-out сохраняет прежний контрол; null material — opaque Surface.

7новых UI cases проверяют159/160мс/idle/reversal/focus/activity/teardown, темы/null,
raster blur и sharp foreground при scale1/1.5. Editor добавил3cases важных состояний
и popup с focus вне бара. Узкий запуск93/93; related UI886/Hosting106/Editor741
Debug/Release:3466passed/0failed/0skipped. Последний nonincremental Debug solution
build0errors/1532warnings.12native cases/182PNG/16reaped children,validation0/0 и
zero owned UI/GPU/mappings; финальные idle/hover/Light/null PNG просмотрены.
Evidence: TestResults/StatusOverlay-20261024/verification.json; TRX/binlogs/точные
границы и исключённый interrupted run — в
[engine истории](../engine/HISTORY.md#ed4f1-прозрачный-статус-бар--2026-10-24).

App/Cobalt/IFactory и прежняя caption integration сохранены. Aether/full solution
tests/packages/physical/performance/VRAM/final alpha не повторены; OS/driver settings
не менялись. Следующий consumer прежний: ED4c.2 names/order → ED4c.3 create/delete.

## PA8b.2: заголовок поверх content — 2026-10-24

Общий opt-in WindowFrame.TitleBarOverContent и validated/snapshot Hosting option
сохраняют default layout; overlay content занимает полный client rect, затем
рисуются title и grip. Stable Content/TitleBar не зависят от Children paint order.
WindowTitleBar использует render-only OverlayContent и frame-driven ScalarTransition
160мс для backdrop: idle tint alpha≤72/sigma0 → Theme.PanelBackdrop. Foreground,
hit regions и scene framing не меняются. IWindowHeaderActivity сообщает custom
menu state, active focus/menu удерживают фон, inactive pointer hover поддержан.
Повторные одинаковые события не инвалидируют settled scene; detach/dispose сбрасывают
переход без timers. Null material возвращает Surface, unsupported renderer — fallback.

OverlayHost.PopupInsets имеет finite/nonnegative validation; measure/place popup
ограничены clamped safe area, content сохраняет полную геометрию. Editor использует
inset36 для меню/Tooltip, retained document prompts принадлежат своему View/layout.
Windows hook передаёт WM_NCMOUSEMOVE/HTCAPTION и leave в логические UiInput coordinates
даже при выключенном NativeSnapLayouts; default dispatch и native drag/doubleclick/
Snap regions сохранены. Используются прежние owner/thread/native signatures.

Текущий итог после Tooltip visual fix: UI879/Hosting106/Editor738 в каждой из Debug
и Release,3446passed/0failed/0skipped;84новыхcases, из них UI37/Hosting8. Related
TRX/binlog: TestResults/OverlayChrome-20261024/managed-160136478. Nonincremental
Debug solution build0errors/1532warnings: solution-build-160200516 того же root.
12native source/published cases,166PNG/16reaped children,validation0/0 и zero owned
UI/GPU/mappings: native-160207207/summary.json. Финальные PNG просмотрены, hashes
source/binary/PNG актуальны. Evidence: TestResults/OverlayChrome-20261024/verification.json.

Регрессии проверяют stable ownership/default geometry, paint/input/native regions,
160мс/reversal/menu/focus/inactive/detach, отсутствие idle work, отдельный frosted
background при чётком foreground, tiny/narrow/logical DPI и popup safe area.
Owned-HWND probe доставляет caption NC events без глобального cursor/focus, затем
продвигает160мс на owner; это native routing proof, не physical input matrix.
Ранние nonsettling hover/inactive/Exit-smoke failures исправлены, описаны в
[engine истории](../engine/HISTORY.md#ed4f-viewport-под-оконным-chrome--2026-10-24).
Детальные прикладные document/Tooltip задачи остаются у Editor.

Aether/full solution tests/packages/physical DPI/OS input/VRAM/performance/final
alpha не повторены. Общая alpha/K7/K8 не объявлена завершённой; настройки OS/driver
не менялись. Следующий прикладной consumer прежний: ED4c.2 names/order → ED4c.3.

## PA8b.1: group opacity и островки Editor — 2026-10-24

Добавлены Element.Opacity/UiProperties.Opacity с finite0..1 validation и только
render invalidation, optional IOpacityDrawingContext.SaveOpacity/обычный Restore.
Skia применяет alpha один раз ко всему subtree через transient SaveLayer/paint,
сохраняя баланс при nested groups и throwing child. Zero subtree не рисуется,
без capability fractional opacity рисуется opaque. Opacity не меняет layout/input.
Отдельный Theme.PanelBackdrop: sigma8logical, Dark tint#12161E/D0,
Light#F2F5FA/D8, opaque fallback; null consumer использует Surface.
Editor ED4e — anchored content-height islands над viewport, parent-owned shadow/
fade/slide без фоновых timers; nested View scope/retention сохранены.

41новый UI и26Editor cases. Narrow103/103; полные related UI842/Hosting98/
Editor699 Debug/Release =3278passed/0failed/0skipped. Nonincremental Debug solution
build0errors/1532warnings.12native source Debug/published Release cases,158PNG,
16reaped children,validation0/0 и zero owned UI/GPU/mappings. Raster tests покрывают
overlap/image/nested groups/backdrop/current frame/sharp foreground при scale1/1.5/2;
только прямой .5-alpha remainder oracle допускает±1byte квантования, endpoints exact.
Native OpenGL actual preview Dark/Light/null material и geometry/retained fields
проверены; итоговые PNG просмотрены. Полная evidence matrix —
`TestResults/Islands-20261024/verification.json`; engine consumer/history
[ED4e](../engine/HISTORY.md#ed4e-островки-поверх-viewport--2026-10-24).
Aether/full solution tests/packages/physical DPI/Vulkan HUD/performance/VRAM/
final alpha не повторены. Общее effect graph/cache и свободный docking не добавлены.

## ED4d.1: иконки и условный Inspector — 2026-10-24

UiSymbol.Add/Delete добавлены в конец enum; существующий IconButton и OverlayHost
используются consumer Inspector. Actions26/reset24, semantic names, delayed500мс
Tooltip с opaque Theme.Control в обеих темах, focus/input/clip/lifecycle и отсутствие
idle кадров проверены. Это прикладной hint consumer; новый global Tooltip service
или DI lifetime не введён. EditorLayout отдаёт скрытую колонку/gap viewport.

Текущие related UI801/Hosting98/Editor673 Debug/Release:3144passed,failed/skipped0;
25новыхEditorcases, narrow181/181. Nonincremental Debug solution build0errors/
1532warnings после переноса generated output в OS TEMP из-за заполненного E:.
12native cases/152PNG/16reaped children,validation0/0 и zero owned UI/GPU/mappings.
Финальные Dark Tooltip/Light component/hidden PNG просмотрены. Подробные commands,
attempts и [requirement matrix](../engine/HISTORY.md#ed4d1-компактные-действия-и-контекст-инспектора--2026-10-24).
Evidence: `TestResults/InspectorChrome-20261024/verification.json`. Aether/full solution
tests/packages/physical/performance/final alpha не повторены; прежние gates открыты.

## ED4d: Inspector consumer — 2026-10-24

Новый Editor inspector использует существующие CheckBox/TextBox/RichTextEditor,
ScrollViewer, typed bindings и dynamic style roles. Retained section/property identity
и parent-owned View; model/style/typed factory регистрируются через App/Cobalt.
Generic UI contracts не расширялись. Dynamic editors и common authoring APIs —
в Aether/Editor; [прикладной контракт](../engine/EDITOR_PLAN.md#ed4d-динамический-инспектор-компонентов--начат-2026-10-24).

Scoped style: inputs12/height26, label11/width58, reset10/width42, null10/width60
с left padding32, multiline12/height70, metadata10/errors11. Scalar row выделяет
input оставшуюся ширину; theme/refresh сохраняют controls/focus/selection/scroll.
Ctrl+Enter/Esc маршрутизируются из multiline editor, его text undo не перехватывается.

Текущие полные связанные UI801/Hosting98/Editor648 Debug/Release, Aether1142 отдельно:
2689/configuration,5378всего,failed/skipped0. Новые163cases относятся к engine/editor.
Nonincremental Debug solution build:0errors/1532warnings.12native source Debug/
published Release cases вне repo,146PNG/16reaped children,validation0/0 и zero owned
UI/GPU/mappings. Header/status/Transform/hierarchy/documents/legacy regressions
прошли. Финальные dark/light/empty/diagnostic/preview и legacy/documents PNG просмотрены.
Null label spacing исправлен до final run. Existing font glyph coverage не расширялась.

Точные commands/paths/attempts/requirement matrix и границы —
[engine HISTORY](../engine/HISTORY.md#ed4d-динамический-инспектор-компонентов--2026-10-24).
Evidence: `TestResults/Inspector-20261024/verification.json`. Full solution tests/
packages/physical input/DPI/performance/VRAM/final alpha не повторены; прежние
hardware/quality gates сохраняются. Следующий consumer — ED4c.2 names/order.

## PA4c: TreeView и ED4c.1 — 2026-10-24

Общий `TreeView/ITreeView` реализован под первый editor hierarchy consumer.
Frozen TreeItem forest до4096items: stable ID, ParentId, text, UiSymbol. Валидация
duplicate/missing/cycle/labels предшествует замене; контрол не меняет предметный
граф. Один retained Element рисует только строки внутри viewport/ancestor clip.
Expansion/selection сохраняются для surviving IDs; Select раскрывает ancestors
и выполняет ScrollViewer reveal после layout. Up/Down/Home/End/Left/Right/
Enter/Space, parent move drag/drop, Ctrl+Left/Right и blank root drop поддержаны.
Self/descendant/same-parent/outside clipped viewport drop не публикуются.
Esc/FocusLost/disable/detach/геометрия/new snapshot отменяют capture; равный SetItems
тоже отменяет жест, но без лишнего invalidation в idle. Новых timers нет.

Entity/Cube/Interaction/ChevronRight/ChevronDown дописаны в UiSymbol с сохранением
старых enum values; Draw использует геометрию. Editor style: text12/row24/indent16/
icons14/padding8, selectable read-only diagnostics. View/Data/Style и factory
в Editor, domain reparent/history — Aether. Parent root style использует semantic
roles только для legacy частей, не нарушает style scope вложенного hierarchy View.
Full virtualization, rename/reorder/multiselect/typeahead, drag autoexpand/autoscroll
и world-preserving move оставлены следующим consumers.

### Текущие проверки

Narrow `treeview-draw-final.trx`:41cases/0failed/0skipped. Иконки и disclosure
доказаны непосредственно `Draw_DisclosureAndPerItemIconsUseDeclaredSymbolsAndHierarchyDepth`;
`PointerDrag_ParentAndBlankRootDropsPublishRequestsWithoutChangingItems` проверяет
request без UI-only mutation. Unit cases покрывают frozen validation, deep graph,
keyboard/reveal/scroll, selection/theme retention, capture cancellation, clipped
draw и dispose. Это часть71новых methods/130cases engine+UI+Editor.

Текущие полные связанные suites Debug/Release: **UI801/Hosting98/Editor577**,
failed/skipped0; engine1050 отдельно. Всего2526/configuration/8TRX. После последней
правки текстовой подсказки Editor577/configuration повторён отдельно,2TRX.
Финальный nonincremental Debug solution build:0errors/1532warnings.
SDK10.0.402/net10.0/xUnit2/VSTest; commands/reports и [подробный consumer proof](../engine/HISTORY.md#ed4c1-дерево-сущностей-и-reparent--2026-10-24)
не означают новый full solution test baseline.

Native final `TestResults/Hierarchy-20261024/native-092503209/summary.json`:
source Debug/published Release вне repo, **10cases/118PNG/14reaped children**,
empty/legacy/documents/Transform/hierarchy. Во всех reports0owned UI sessions/
mappings/GPU resources/handles и validation0/0, Header5/status4 captures,
BottomAligned/ResizeGripClear. Hierarchy pointer drag/collapse/reveal, keyboard
history, Save/reopen, retained Dark/Light tree/inspector и real parented preview
прошли. Dark hierarchy/published light preview/legacy/documents PNG просмотрены.
Подсказка использует Ctrl+Left/Right, чтобы не зависеть от наличия arrow glyphs.

Промежуточные driver failures сохранены и не засчитаны: старые header wait/focus
assertion и document Capture со старым status format. Исправлены ожидания driver,
source consumer не ослаблен; final10cases повторены после последней source правки.
Подробности/точные paths/команды — в engine HISTORY. Evidence:
`TestResults/Hierarchy-20261024/verification.json`; TRX/log/binlog/JSON/PNG,
source/binary fingerprints и scripts ignored. Планы/статусы/default style/README,
local links/anchors/namespaces/whitespace проверены отдельно.

Full solution tests/прочие модули/packages/physical DPI-input/performance/VRAM/
Vulkan UI material matrix/final alpha не повторены. Предыдущие hardware/quality
ограничения сохраняются; поиск OS/driver workaround не выполнялся. Следующий
consumer — ED4c.2 rename/reorder после persistent engine metadata/history.

## PA4b: выравнивание StatusBar по нижней границе — 2026-10-24

По скриншоту пользователя подтверждена пустая полоса под статусбаром: default
WindowFrame вычитал DesiredSize.Height resize grip из content и добавлял его
к измеренной высоте. Это была отдельная строка16logical, а не лишний padding
самого StatusBar. Предыдущее решение default frame изменено явно в PLAN/DEFAULT_STYLE.

WindowFrame теперь измеряет и размещает content до внутреннего нижнего бордера.
Grip размещается поверх правого нижнего угла, ограничен доступными шириной и
высотой content, рисуется последним и сохраняет native ResizeBottomRight region.
Показ/скрытие grip не резервирует высоту; отдельный footer/API или компенсирующий
отрицательный отступ не добавлены. Editor StatusBar уже резервирует справа24,
поэтому details и preview не пересекаются с grip16. View/Data/Style/DI прежние.

Регрессия сначала воспроизведена на прежнем production:8ожидаемых failures,
включая footer Y755 вместо771 и measured height134 вместо118. После исправления
узкий прогон: **Passed:57,Failed:0,Skipped:0**, exit0. Exact checks:

| Требование | Тест |
| --- | --- |
| Нет лишней высоты контейнера/нижней строки | DefaultStyleTests.DefaultFrame_ResizeGripOverlaysContentWithoutAddingMeasuredHeight |
| StatusBar и Bar совпадают по bounds и доходят до бордера, grip не перекрывает details | EditorStatusBarViewTests.DefaultFrame_StatusBarReachesBottomBorderWithoutExtraRowAndKeepsResizeGripClear (scale1/1.5/2; resize/maximize/restore/theme/idle и native regions) |
| Согласованные capabilities и legacy shell | DefaultFrame_CommandsCapabilitiesRegionsAndIdleFollowObservedWindow; DefaultFrame_LayoutUsesLogicalUnitsAndSettlesWithoutRedraw |

Итоговые related: UI760/Hosting98/Editor530 — **Debug1388/1388,Release1388/1388**,
6TRX,failed/skipped0,4новыхcases. Команды с isolated artifacts/log/binlog/TRX:

    pwsh -NoProfile -File TestResults/StatusBarAlignment-20261024/VerifyNarrow.ps1
    pwsh -NoProfile -File TestResults/StatusBarAlignment-20261024/VerifyFinal.ps1

Native:2empty cases source Debug/published framework-dependent Release вне repo,
20PNG; header/status popup/theme/dismissal и cleanup passing. Status smoke теперь
проверяет footer bottom == inner frame bottom, Bar bounds == View bounds и отсутствие
пересечения details/grip. UI sessions/mappings/GPU resources/handles0,View disposed;
compiler/children не запускались. Dark source и Light published PNG просмотрены:
под footer нет пустой полосы, popup остаётся над footer. Input directed в owned
UiSession; physical OS drag/DPI acceptance этим запуском не подтверждается.

Evidence: TestResults/StatusBarAlignment-20261024/verification.json — exact counters,
methods/commands, source/binary/PNG hashes, native reports и doc checks. SDK10.0.402,
net10.0,xUnit2/VSTest. Full solution build/tests,Aether/headless,legacy/Transform
native workflows,packages/performance/golden/VRAM/final alpha не повторены.
Прежние CPU receiver/Mithril fixture failures открыты; следующий шаг прежний.

## PA4b: StatusBar и ED4b Editor — 2026-10-24

По согласованному дизайну добавлен общий StatusBar/IStatusBar в Argentis:
primary/action, ordered secondary и details. Список частей фиксируется при
создании; distinct/live/unowned validation предшествует adoption. Secondary
скрываются owned slots, child visibility bindings сохраняются. Более ранние
secondary уступают место более поздним. Details/action имеют приоритет, bounds
конечны/неотрицательны, hidden input/Tab исключены. Расширение восстанавливает те
же экземпляры. Focus hidden descendant возвращается на details на owner frame;
detach/dispose отменяют deferred focus, не создают постоянных idle frames.
Новые UiSymbol.Info/Warning/Busy/Objects/Preview используют геометрию.

Editor footer:28logical px, text12, icons14, targets24, top border и right24 под
resize grip. Слева краткий semantic status и доступная Cancel текущей операции,
справа objects/preview/details. Цвет дополняет иконку/текст, Tick/PID/full error
вынесены в подробности. Документ/decision/game operation/preview busy/error имеют
явный приоритет. Активный independent preview показывает «Редактирование сцены»;
его runtime/Tick/PID помечены Runtime Edit Preview в подробностях, game pause
остаётся отдельным состоянием. Фиктивных progress/counters нет.

Типизированные EditorStatusBarViewModel/View/Style и popup factories зарегистрированы
публичным UseAetherEditorStatusBar через App/Cobalt. Model заимствует прежние
runtime/document/Transform models; окно владеет View, OverlayHost — popup, App —
models/styles. Controls создаёт View; нет service locator/per-frame resolution.
Production UseEditing(previewInStatusBar:true) скрывает старые inspector preview
actions/status; standalone compatibility сохранена. Popup использует прежний
committed preview coordinator, а Cancel — существующих owners. Отмена при
busy preview drains его owner; active idle preview останавливается своей кнопкой.
Ошибки нормализованы в LF для readonly selectable RichTextEditor. Esc/Tab/outside/
FocusLost закрывают popup, one-click переключение footer segments сохранено.
Theme/refresh сохраняют controls/selection/focus, overflow закрывает только
принадлежащий скрытому trigger popup, не крадёт фокус replacement popup.

Проверки: Windows x64, SDK10.0.402, net10.0, xUnit2/VSTest.

| Требование | Exact checks |
| --- | --- |
| «текст поменьше», «добавить иконок» | EditorStatusBarViewTests.CompactSegments_Use28PixelBar12PixelText14PixelSymbolsAndRetainIdentityAcrossThemes |
| «вынести какие-то кнопки туда» | CancellationSegment_TracksBusyOperationAndInvokesExistingCommand; PreviewPopup_StartAndStopUseSharedCommittedPreviewAndKeepThePopupAndFocus |
| Runtime/ошибки/настоящий preview | RuntimeSnapshot_MapsSemanticStatusAndRetainsExactTickPidAndEntityCount; DocumentError_PreservesFullRuntimeAndDocumentDiagnosticsAndClearsOnRecovery; ActiveEditPreview_ReportsEditingRatherThanGameSimulationAndRetainsErrorPriorityAndRuntimeDetails |
| Document/game/preview cancellation | PendingDocumentSave_TakesStatusAndCancellationPriorityOverGame; GameCancellation_InvokesExistingCancelExactlyOnceAndIdleCancellationIsInert; BusyPreview_CancelDrainsItsOwnerAndDoesNotCancelRuntime |
| Narrow/overflow/input | SecondaryFit_AtExactWidthKeepsAllAndOnePixelLessCollapsesLowestPriority; OverflowCollapse_PreservesChildVisibilityAndExcludesItFromTabUntilExpanded |
| Focus/detach/replacement | OpenPreviewPopup_WhenItsTriggerOverflowsClosesAndReturnsFocusToDetails; PendingOverflowFocus_DoesNotStealFocusFromAReplacementPopup; DetachingDuringPopupOverflow_CancelsDeferredFocusWithoutDisposingBorrowedModel |
| Theme/full error/read-only | ErrorPopup_NormalizesCrLfAndRetainsDiagnosticSelectionFocusAndIdentityAcrossThemeChanges |
| Cobalt/MS DI/ownership/failed factory cleanup | BothProviders_FactoriesBorrowSharedModelsAndStylesWhileConsumersOwnIndependentProducts; FactoryStyleFailure_DisposesUnpublishedProductPreservesErrorsAndBorrowedModels |

80новых случаев: StatusBar20, Editor60. Итоговые related UI759/Hosting98/Editor527
**Debug1384/1384 и Release1384/1384**,6TRX,failed/skipped0. Два прежних expectations
обновлены под footer28 и structured runtime notifications с точными/no-op checks.
Первый related прогон обнаружил именно эти2устаревших ожидания; они не скрыты.
Новые regression checks выявили deferred focus при detach и сохранение original
factory error при cleanup failure; production исправлен, regression passing.
Первый native proof подсветил неверную подпись game pause у Edit Preview; добавлены
4случая и native assertion, итоговый прогон повторён на исправленном исходнике.

Команды и исходные отчёты:

    pwsh -NoProfile -File TestResults/StatusBar-20261024/VerifyFinal.ps1
    pwsh -NoProfile -File TestResults/StatusBar-20261024/FinalizeEvidence.ps1

VerifyUi запускает три связанных test projects в Debug/Release с isolated artifacts,
уникальными TRX/log/binlog. VerifyFinal затем выполняет nonincremental Debug build
TrueMoon.slnx:0errors/1532warnings. VerifyNative строит Editor Debug/Release,
публикует framework-dependent Release и запускает6cases вне repo:
empty/legacy/Transform × source Debug/published Release.68PNG/12reaped children,
validation errors/warnings0/0; UI sessions/mappings/GPU resources/handles0,
View disposed и child reap. В каждом case5header+4status PNG; empty добавляет1,
legacy3,Transform3. Реальные footer start/stop, committed revision/pixel checks,
Undo/Redo/Save/reopen без game compilation; invalid game csproj fixture не строился.
Header commands/keyboard/theme/dismissal сохранены. Dark/Light/details/Preview/
Transform screenshots просмотрены; popup над footer, inspector preview скрыт.
Это directed input собственного UiSession, не physical mouse/keyboard acceptance.

Evidence: TestResults/StatusBar-20261024/verification.json содержит exact commands,
TRX counters/test methods, source/binary/PNG hashes, native/status/header/cleanup
reports и документационные checks. Источники/бинарники проверены после native runs.

Границы: full solution tests, Aether/headless probes, fresh packages, physical
DPI/OS input, performance/golden/HUD/native Vulkan effect matrix/VRAM/final alpha
не повторены. Прежние CPU FrameReceiver TakeLatest null и Mithril ready JSON
file-sharing race не исправлялись этим UI срезом. Нет новых базовых prerequisite;
следующий прикладной шаг — minimal create/delete общего API/history и UI consumer.
[Дизайн Editor](../engine/EDITOR_PLAN.md#ed4b-компактная-строка-состояния--2026-10-24).

## PA8b: матовые поверхности — 2026-10-24

По запросу «матовую полупрозрачность для задников меню и в целом такой механизм»
добавлены immutable BackdropMaterial (sigma0..64logical, tint alpha, opaque fallback),
UiProperties.Backdrop/Element.Backdrop, WithBackdrop и ViewStyleRule.Backdrop.
Local/element style/view style/theme/default precedence прежний. Material рисуется
до обычного Background и foreground/children. Для эффекта обычный Background
должен быть прозрачным; фокус, layout и input semantics не меняются.

Optional IBackdropDrawingContext не расширяет обязательный IDrawingContext.
Unsupported context рисует fallback. Skia snapshot берётся с текущего surface до
отрисовки foreground; область capture — current visible clip+halo3sigma, ограничена
surface. Gaussian sigma масштабируется в device pixels, rounded clip и translate
учитываются. Snapshot заменяет исходные pixels через Src, затем tint SourceOver:
полупрозрачный исходный фон не смешивается сам с собой второй раз. Draw-local
snapshot/filter/paint освобождаются using; GPU path не вызывает ReadPixels/CPU blur.
Нет предыдущего-frame cache, дополнительных кадров, timers или фоновых задач.
Sigma0 и opaque tint не требуют capture. Other transforms возвращают fallback.
У render/text adapter нет нового App lifecycle; существующий owner surface
заимствуется только на время draw. Vulkan сохраняет публичный Draw(Action<SKCanvas>),
общая реализация получает surface через internal draw lease.

В меню Theme.MenuBackdrop задаёт Dark sigma12/tint#12161E A176 и Light
sigma12/tint#F2F5FA A192; null возвращает opaque Surface. MenuItem idle/disabled
прозрачны, hover/pressed и focus outline прежние. Повторная смена темы сохраняет
popup/focus/команды. Editor не добавляет второй effect или renderer service.

Проверки, SDK10.0.402/net10.0/xUnit2/VSTest/Windows x64:

| Требование | Exact checks |
| --- | --- |
| Матовый фон, чёткий foreground, kernel вне clip | BackdropRenderingTests.FrostedPanel_BlursEarlierContentAndKeepsForegroundSharp (scale1/1.5/2) |
| Alpha, rounded clip, свежий frame, paint order | FrostedPanel_ReplacesSampledAlphaInsteadOfBlendingTheBackdropTwice; RoundedBackdrop_ClipsBlurAndTintAndDoesNotReuseThePreviousFrame; NestedBackdrops_SampleEarlierMaterialsInPaintOrder |
| Общий material/Fluent/styles/fallback | TintOnlyOrOpaqueMaterial_DoesNotRequireASamplingSurface (2cases); UnsupportedSampling_PaintsOpaqueFallbackBeforeForeground; SkiaWithoutSurfaceOrUnsupportedTransform_ReturnsFalseWithoutPainting; Material_RejectsUnboundedOrInvalidBlur (4cases); Material_RequiresOpaqueFallbackAndSupportsStyleOverrideRemoval |
| Меню и Theme без потери popup/focus | MenuInteractionTests.MenuBackdrop_FollowsThemeWithoutReplacingPopupOrFocusAndCanBeDisabled |

16новыхcases (Backdrop15, menu1). Narrow44/44,failed/skipped0:
TestResults/Backdrop-20261024/narrow-195958793/backdrop.trx. Команда:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --artifacts-path TestResults/Backdrop-20261024/artifacts -c Debug --filter 'FullyQualifiedName~BackdropRenderingTests|FullyQualifiedName~MenuInteractionTests' --logger 'trx;LogFileName=backdrop.trx' --results-directory <narrow-run> /bl:<narrow-run>/tests.binlog -v minimal
```

Финальные related unfiltered Debug/Release: UI739 + Hosting98 + Editor467 =1304
в каждой конфигурации,failed/skipped0,6TRX в managed-200023773. VerifyUi.ps1 выполняет
для каждого из трёх проектов dotnet test <project>/<project>.csproj с тем же
--artifacts-path, -c <configuration>, --logger trx, --results-directory <run> и
unique /bl:<run>/<project>-<configuration>.binlog. Это не full solution/Aether run.

Native-200054605: source Debug/published Release, external cwd, empty/legacy
profiles ×2:4cases/28PNG/4reaped children. Все header/hover/disclosure/keyboard/
theme/tooltip/FocusLost proofs успешны. Empty без compiler/child, legacy по9
прежних игровых команд/2children. ViewDisposed/Reaped=true; UI sessions/mappings/
GPU resources/handles0, Vulkan child validation errors/warnings0 во всех cases.
File/View screenshots source/published просмотрены. OpenGL PNG показывает material,
а не fallback: например, File point(520,325)=15,20,30 при underlying10,15,26;
(400,275)=17,22,31 при том же underlying, opaque fallback18,22,30.
Kernel sampled grid/text behind menu; foreground glyphs/focus outline остаются чёткими.

VerifyFinal.ps1 последовательно запускает VerifyUi.ps1 и VerifyNative.ps1.
Native script собирает Editor Debug/Release --no-restore, публикует Release
--no-build --no-restore --self-contained false вне repo, затем --smoke <case>
--validation, для legacy --project <absolute Game.Logic.csproj>. Все build/test/
publish имеют unique binlogs; stdout/stderr и header/cleanup JSON сохранены.
Пользовательские Editor/Debugger процессы и обычный bin не затронуты.
Aggregate TestResults/Backdrop-20261024/verification.json связывает TRX/native
commands/reports и source/binary/PNG hashes; renderer source/binary fingerprints
дополнительно сняты после native run. Current code соответствует проверенным builds.

Ранний compile выявил отсутствие SKCanvas.BaseLayerSize в закреплённом SkiaSharp;
использован root DeviceClipBounds, зафиксированный при создании контекста до
Element clips. Первые narrow запуски имели одну неверную pixel assertion при150%:
контрольная точка попадала на default Border outline. Тест изолировал material
через BorderWidth0, production blur ради прохождения assertions не менялся.
Финальные narrow/related/native выше выполнены после коррекции.

Vulkan adapter подключён и компилируется, но отдельный native Vulkan/HUD material
proof не выполнялся. Full solution, Aether/headless и остальные native document/
Transform/exit workflows, packages, golden/performance/VRAM/physical/full alpha
не повторены. Прежние CPU receiver/Mithril fixture issues этим не исправлены.
Не заявлены OS desktop blur/window transparency, arbitrary canvas layers/transforms,
saturation/noise/effect graph/cache. Следующий прикладной шаг — create/delete.

API сверены с первичными источниками:
[SKSurface.Snapshot](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.sksurface?view=skiasharp),
[SKImageFilter.CreateBlur](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.skimagefilter.createblur?view=skiasharp-3.119).

## ED4a: знак TrueMoon и анимированное раскрытие — 2026-10-24

MenuBar использует общий reveal для поворота ⋮→⋯; click/Enter/Space открывает первую
группу после transition, повторный click закрывает. Esc/Tab/outside/FocusLost/detach
отменяют pending open, IInputContext не удерживается между кадрами. More сохраняет
hit area, hover/pressed/focus состояния без обычного бордера. F10/heading navigation
прежние. Добавлен геометрический UiSymbol.TrueMoon с прозрачным вырезом; Editor
выбирает Accent через typed ViewStyle и сохраняет Caption region.

UI11/Editor2 новыхcases. Текущие UI723/Hosting98/Editor467 Debug/Release =1288/config,
6TRX/failed0/skipped0. Source Debug/published Release вне repo:4native cases/28PNG/
4reaped children, validation0/0 и UI sessions/mappings/GPU resources/handles0.
После визуальной коррекции AA seams рисунка весь related/native scope повторён;
финальные collapsed/File PNG просмотрены. Full solution/headless/прочие native
profiles/packages/physical/golden/performance/loss/VRAM/final alpha не повторялись;
прежние отдельные CPU receiver/Mithril fixture failures не объявлены исправленными.
[Контракт](PLAN.md#pa3apa4apa8b-меню-и-компактный-анимированный-заголовок--2026-10-23),
[точные тесты, команды, отчёты и границы](../engine/HISTORY.md#ed4a-знак-truemoon-и-анимированное-раскрытие--2026-10-24).
Evidence: TestResults/HeaderBrand-20261024/verification.json.

## ED4a: компактный заголовок и меню — 2026-10-23

Общие menus/commands/overlays/frame transitions и default title header hook реализованы
в bounded PA3a/PA4a/PA8b scope. Первый consumer — Editor через View/Data/Style и
App/Cobalt/IFactory. UI51+Hosting13 новых cases; UI712/Hosting98 Debug/Release.
Editor41 новых cases, related1275/configuration.10native/header proofs,64PNG,
12reaped children, validation0/0 и zero owned resources;10headless cases отдельно.
[Контракт](PLAN.md#pa3apa4apa8b-меню-и-компактный-анимированный-заголовок--2026-10-23),
[реализация, команды, evidence и все failures](../engine/HISTORY.md#ed4a-компактный-заголовок-и-меню--2026-10-23).

Последний full Debug3048/3049 с Mithril ready-file fixture race; последний
Release3049/3049. Прежний CPU FrameReceiver null также записан отдельной задачей.
Passing related UI не означает общий green solution. Nonincremental build0errors/
1532warnings. Related source/native proof не закрывает PA3 modal stack, fresh
packages/HUD/physical DPI/drag/Snap/golden/performance/loss/VRAM/final alpha.

Архив создан2026-10-09 при разделении общего и модульных планов. [Текущий статус](STATUS.md), [UI план](PLAN.md), [общий статус](../STATUS.md).

## UIA1 View, ViewModel и typed styles — 2026-10-22

По запросу пользователя подход закреплён в AGENTS.md и реализован в Argentis и
Aether.Editor. View<TData> сохраняет Fluent-композицию/явные bindings; данные могут
быть обычными, observable ViewModel не требует framework base class. В Argentis
добавлены IViewStyle<TView>, IViewStyleBuilder<TView>, ViewStyleRule и typed
ViewStyleRole<TElement>. WithViewStyle применяет/заменяет/снимает view layer;
WithRole возвращает конкретный тип элемента. Root/Part/Role правила задаются в
порядке precedence; role token использует reference identity, не имя.

Контракт: local/binding → direct element Style → view style → Theme → default.
Каждый View, включая root вложенного View, является отдельной границей. Part
выбирает живой элемент уже собранного текущего View, roles покрывают будущие
элементы. Adopt/orphan обновляют cached layer. Новые правила не выполняются на
обычных кадрах/Get; theme callbacks вычисляются перед commit. Configure/invalid
part/value failures сохраняют предыдущий слой/Theme. Theme validation выполняется
также до adoption, чтобы nested View не оставлял частично изменённое ownership.
Builder/rules замораживаются после Configure. Observer failures сообщаются после
commit. Style definitions не хранят View; per-view scope хранит выбранные части.

EditorView теперь View<EditorViewModel> с Fluent tree и typed bindings. В
EditorViewStyle вынесены padding/spacing/fonts/colors/heights/action tones;
динамические property rows/entities используют роли. EditorViewModel реализует
INotifyPropertyChanged и хранит presentation strings/selection/availability,
guarded actions; controls/themes/container dependencies отсутствуют. Workspace
и EditorCommands заимствуются. View снимает свои subscriptions, ViewModel отдельно
принадлежит App. Constructor rollback освобождает unpublished tree, сохраняя
original cause и aggregate original+cleanup failures. Root создаётся DI-injected
IFactory на owner thread; Cobalt default и Microsoft DI tests сохранены.

### Проверки

Output root `TestResults/ViewStyles-20261022-214241`, pointer
`TestResults/view-style-current.txt` (далее `$viewRun`), SDK10.0.402/net10.0/xUnit/
VSTest/Windows x64. Добавлены28cases в19methods: view styles18, VM6, factory4;
existing EditorScreen tests мигрированы без удаления проверок поведения.

| Требование | Прямая проверка |
| --- | --- |
| Typed root/parts/roles, scope и порядок | ViewStyleTests.StyleScopes_TypedRootPartsAndRolesRespectBoundaryAndDefinitionOrder |
| Приоритеты/replace/remove | StylePriority_LocalThenDirectThenViewThenThemeThenDefault; StyleReplacementAndRemoval_ClearAllOldSetters |
| Dynamic controls/transfer | DynamicRoleControls_UseNearestStyleAndClearOldScopeAfterTransfer |
| Theme без потери tree/focus/selection/scroll | ThemeChange_RecomputesWithoutRebuildingOrLosingFocusSelectionAndScroll |
| Invalid selectors/Configure/values/whole-tree failures | InvalidParts_RejectBeforeChangingAnyEffectiveValues; ConfigureOrThemeFailure_RetainsPreviousStyleAndSettledFrame; FailedThemeChange_KeepsPreviousThemeAndEffectiveValuesAcrossTheTree |
| Failed adoption/immutable builder | FailedAdoption_ValidatesNestedViewThemeBeforeTransferringOwnership; CompletedStyleDeclaration_CannotMutateRulesOrAddPartsAfterApplication |
| Optional Data и explicit bindings | TypedView_OptionalDataSupportsFluentBindingsWithoutOwningTheModel |
| Model notifications и commands | EditorViewModelTests.Selection_PublishesChangedNamesAndRowsWithoutRepeatedNotifications; Refresh_PublishesOnlyChangedStatusErrorAndAvailabilityValues; Execute_RejectsUnavailableCommandsAndForwardsAllowedActions |
| Model stop/borrowed ownership/UI-independent API | StopAsync_ForwardsShutdownAndWaitsForAcceptedCommand; Dispose_DisconnectsModelAndPreservesBorrowedWorkspaceAndCommands; ModelSurface_HasNoControlThemeOrContainerDependencies |
| View input/theme/borrowed disposal | EditorScreenTests.HierarchyInput_UpdatesReadOnlyGridAndThemePreservesSelectionAndFocus; Disposal_UnsubscribesModelAndKeepsBorrowedWorkspaceAndModelUsable |
| DI constructor failure ownership | DiFactory_BorrowsSharedModelAndStyleWhileSessionsOwnIndependentViews; FactoryFailure_DisposesUnpublishedViewAndPreservesBorrowedModelAndErrors — Cobalt/Microsoft DI и original/cleanup causes |

```powershell
$viewRun = Get-Content TestResults/view-style-current.txt
dotnet build TrueMoon.slnx --configuration Debug --no-incremental -m "-bl:$viewRun/nonincremental-debug-{}.binlog"
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory "$viewRun/full-debug" "-bl:$viewRun/full-debug-{}.binlog"
dotnet test TrueMoon.slnx --configuration Release --logger trx --results-directory "$viewRun/full-release" "-bl:$viewRun/full-release-{}.binlog"
dotnet publish TrueMoon.Aether.Editor/TrueMoon.Aether.Editor.csproj --configuration Release --output "$viewRun/publish" "-bl:$viewRun/editor-publish-{}.binlog"
```

Все exit0. Nonincremental build0errors/1520warnings (не warning-free build).
Full Debug/Release: **2321/2321/configuration**,10TRX/configuration, failed0/skipped0:
Core117/Cobalt179/generator91/Enerit126/generator114/Mithril99/UI661/Hosting85/
Aether800/Editor49. Адресные Debug UI661/Editor49 также прошли. Assertion-quality/
gap review завершены; отмеченный constructor rollback gap закрыт regression.
Editor tests получили reference на существующий DI adapter только для проверки
обоих providers. UI owner-thread tests завершают UI work до asynchronous awaits.

Итоговый Debug apphost запущен из isolated copy последнего build, published Release
из publish: RunNative.ps1 с --smoke fresh directory --validation, VK_LAYER_PATH
только в собственном process tree. Оба exit0; каждый8commands/3PNG/9material pixel
checks/2reaped children, zero UI sessions/mappings/GPU resources/handles,
ViewDisposed=true. Все4runtime reports: validation enabled,0errors/0warnings,
devices/surfaces/slots created=released, LiveSlots/OpenHandles0. Dark PNG визуально
сверен; native assertions проверяют реальный viewport/input/selection/Replace/close.
Initial pre-final Debug smoke также прошёл, но не заменяет final evidence.

Fresh package proof: ValidatePackages.ps1/VerifyPackages.ps1, output
`view-style-packages`, версия`0.2.2.7-alpha.viewstyle.20261022165426831`.
14fresh packages/20commands/4Cobalt+DI consumer runs, все exit0: Debug build и
Release publish, только PackageReference, собственные feed/cache/source mapping.
Actual typed styles/root/part/roles, theme values, future controls, style removal,
retained data/tree/focus и caller-owned factory results выполнялись в каждом
consumer; ViewStyleContract=true у4records. Повторены прежние Aether/viewport/
GPU/lease ownership и actual Aether/Skia/native payload hashes/immutable packages.
Packages не публиковались. README Argentis/Hosting/Editor обновлены до pack.

VerifyFinal.ps1 повторно сверил tests/native/package JSON и source/docs paths,
записал verification.json:6projects/177C#sources/170namespace declarations,
нарушений0;25documents/674local links/missing targets0; git diff --check exit0.
Это path-link/source namespace scope, не полный аудит historical anchors.
Не повторялись полный Settings golden/RTE, physical
DPI/input, device loss/VRAM/K3/K7/K8/final alpha, performance/allocations и все
независимые module consumer matrices. Автоматический DataContext rebind отсутствует:
смена публичного DataContext сама не перенаправляет explicit bindings; модель
созданного EditorView стабильна. CSS cascade/templates/animations/mass migration
и ENG7 property editing остаются за пределами UIA1.

## PA8a дефолтный квадратный стиль — 2026-10-22

По запросу пользователя реализован согласованный PA8a0–2 и автоматический scope
PA8a3. [Палитра, размеры, контракты и команды галереи](DEFAULT_STYLE.md).
Argentis содержит semantic Theme tokens, local/style/theme overrides, action tones,
inside border/focus/error/read-only markers, square check/slider/progress/icons,
scrollbar с pointer capture/cancellation. Theme switch сохраняет editor selection,
focus, values и scroll. Button constructors/factories используют одну тему.

WindowFrame.CreateDefault/WindowTitleBar/WindowResizeGrip остаются в Argentis.
DefaultWindowFrameBinding находится в Alloy.Runtime, автоматическая композиция —
в Hosting, native grip/focus — в Platform.Silk. App путь и system-decorated default
сохранены; explicit Chrome включает стандартную рамку, TitleBarFactory имеет
приоритет, UseDefaultWindowFrame=false оставляет caller root. Кнопка close проходит
через cancellable asynchronous close coordinator. Fixed/maximized capability,
caption/client/Snap/grip regions и отсутствие перекрытия content проверены.

Skia квадратный stroke рисуется четырьмя неперекрывающимися полосами с прежней
centered geometry; rounded override сохраняет round-rect. Это устранило отличия
сглаживания тонкого бордера между CPU/GPU. Отмеченный checkbox рисует одну solid
поверхность вместо наложения fill/stroke на одном краю. Tolerances не увеличены.

Текущие managed проверки, Windows x64/SDK10.0.402:

| Проект | Debug | Release |
| --- | ---: | ---: |
| Alloy / Hosting |643 /79|643 /79|
| Aether |780|780|
| Mithril / Core |95 /107|95 /107|
| Cobalt / Generator |179 /91|179 /91|
| Enerit / Generator |126 /114|126 /114|
| Всего,9TRX |2214|2214|

Failed0/skipped0 в обеих конфигурациях.28новых cases:25DefaultStyleTests и3raster
border cases. Существующие assertions геометрии scroll viewport/progress/slider,
disabled drawing, enum endpoint и pressed color обновлены на точные новые
ожидания. Assertions не заменялись на presence-only проверки.

| Требование | Проверка |
| --- | --- |
| Общие square defaults, factories, overrides | `DefaultStyleTests.SquareDefaults_ApplyToConstructorsFactoriesAndEditors`, `Appearance_LocalStyleThemePriorityAndClearAreStableAcrossThemeChanges`, `InvalidAppearance_RejectsBeforeMutation` |
| Контраст action text normal/hover/pressed | `DefaultStyleTests.EnabledText_ContrastRemainsAtLeastFourPointFiveAcrossActionStates` —8cases, ratio≥4.5 |
| Форма focus/error и полупрозрачный border | `DefaultStyleTests.FocusAndError_UseInsideSquareOutlineAndStructuralErrorMarker`, `RasterRenderingTests.SquareBorder_StaysInsideBoundsAndPaintsTranslucentCornersOnce` —exact bounds/colors/RGBA на3scales |
| Readonly без изменения selection/clipboard | `DefaultStyleTests.ReadOnly_RejectsMutationWithoutTouchingSelectionOrClipboard` —Backspace/Delete/CtrlX/CtrlV, Unicode, copy/navigation |
| Theme state / idle | `DefaultStyleTests.ThemeSwitch_PreservesFocusSelectionValuesAndScrollAndReturnsToIdle` |
| Scroll capture / secondary / hide / cancel | `DefaultStyleTests.Scrollbar_DragClampsIgnoresSecondaryButtonAndCancellationStopsGesture`, `HiddenScrollbar_CancelsCapturedDragBeforeChangingOffset` |
| Capabilities/commands/regions/content/idle | `DefaultStyleTests.DefaultFrame_CommandsCapabilitiesRegionsAndIdleFollowObservedWindow` —fixed/resizable; native proof отдельно |

Команды и evidence:

- `dotnet build TrueMoon.slnx --configuration Debug --no-incremental -m --verbosity quiet`:
  `TestResults/PA8a/build-debug-current.log`, exit0. Existing warnings сохранены.
- `dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/PA8a/tests-debug-current --verbosity quiet`
  и аналог Release в `tests-release-final`; `TestResults/PA8a/test-summary.json`.
- Новый golden record `TestResults/PA8a/golden-record-final/report.json`:90GPU/current
  comparisons, validation0/0. После визуального просмотра Dark/Light/compact/scale
  кадров30PNG+manifest скопированы в `Golden/SettingsSquare`. Прежний Settings
  baseline сохранён; format/tolerances2/edge radius1/edge24 прежние.
- `RunSettingsGolden.ps1 -OutputDirectory TestResults/PA8a/golden-verify -ValidationLayerPath TestResults/ENG4b/validation-layer/Bin`:
  normal180comparisons/configuration, всего360; current raster/golden, GL/Vulkan,
  current backend comparisons,40steps ×3synthetic scales; validation0/0 включая
  teardown. `summary.json` Passed=true, fixtures unchanged.
- `--style-gallery --style-output <fresh>` и `--default-frame --validation`:
  `TestResults/PA8a/native-current-summary.json`, Passed=true. Debug и published
  Release из golden-verify/publish: по6gallery PNG и4native окна OpenGL/Vulkan ×
  fixed/resizable. Commands, caption/client/Snap/grip hit-test, max/restore,
  close veto и asynchronous save/drain, zero registry/hooks/validation messages.
  Финальные Dark100%/Light150% PNG просмотрены; весь набор имеет6файлов/configuration.
- `AlloyFactoryConsumer/RunIntegration.ps1 -Profile Source`:
  `TestResults/AlloyInfrastructure/pa8a-source-20261022/summary.json`, Completed=true,
 16cases/21commands.8source App Cobalt/DI ×GL/Vulkan ×Debug/published Release и
 8Scheduling/Close/Dispatcher/HUD native runs. Read-only VerifyIntegration прошёл.
- `AlloyPackageConsumer/RunPackageSmoke.ps1 -RunDirectory TestResults/AlloyPackages/pa8a-20261022`:
  Completed=true,10nupkgs,36App+4direct renderer cases, omitted-analyzer negative
  control, native/fonts/analyzer/source fingerprints. Version
  `0.2.2.7-alpha.ui.20261022115217348`. Packaged consumer проверяет новый appearance
  API и default frame, переключение темы/состояние; native cases используют рамку.
  Build/publish Debug/Release, Cobalt/DI/DI без consumer analyzer, raster/GL/Vulkan.
  Пакеты не публиковались.

Промежуточные отказы сохранены: первая сборка3CS1061 из-за отсутствия
NativeWindow.IsFocused исправлена cached GLFW focus/events. Первая UI suite:
596passed/19failed из615 — точные ожидания прежнего оформления; после обновления
615passed. Первый новый test build отверг отсутствующий Color.White; использован
явный RGB. Golden `golden-record` failed4comparisons/22outliers суммарно, после
square bands `golden-record-bands` failed2comparisons/2outliers. После удаления
двойного checkbox edge final record и normal verification прошли без ослабления
допусков. Эти failed directories не считаются passing результатами.

Physical multi-monitor DPI/OS input, real device/context loss, VRAM/K7/full alpha,
новые beta controls и расширенный RTE backlog не закрыты. NVIDIA workaround не
возобновлялся. Engine native/3D/performance matrix на этапе PA8a не повторялась.
Следующая engine точка — ENG5c.3 collisions камеры, затем HUD; UI implementation
не переносилась в Aether.

Финальные checks:83pending C# файла (включая прежнюю engine работу), namespace
errors0; локальные ссылки/anchors изменённых Markdown и whitespace diff прошли.
`TestResults/PA8a/completion.json` Passed=true. Test-generation research/plan,
Roslyn pairing и assertion/gap review сохранены в temporary PA8a scratch;
измеренная coverage/mutation score не заявляется.

## ENG4d2 ordinary GPU Editor — 2026-10-20

UI production APIs не менялись. ManualTests ViewportView/Canvas и App binding
подключают GpuViewportTransport к общим GameEditor commands. Owner callback copies
texture в независимый Skia image, ticket хранится рядом, actual FramePresented
подтверждает только текущую presentation. CPU default/legacy API остаются. Viewport
availability/transport caption использует neutral surface; Start ждёт GL ready.
Background transport failure виден пользователю; cleanup удерживает borrowed UI
owner до завершения. Native ordinary GPU proof повторяет selected A/B DLL/
20Replace/checkpoint/rollback/cancel/close pipeline в одном App/window,53children.
Imported ReadPixels0,47devices/141slots balanced, core/sync validation0/0, resources/
handles/mappings/UI sessions0. Full Debug1898/1898 повторяет UI615/Hosting79;
UI615 Release отдельно. Package consumers проверяют managed transport contracts
и transitive Skia native delivery, не actual GPU rendering из nupkg. Команды,
окончательный snapshot и точные limits —
[engine HISTORY](../engine/HISTORY.md#eng4d2-ordinary-gpu-gameeditor--2026-10-20).
Далее ENG4e measured reference baseline; полноценный 3D renderer, golden/RTE/VRAM/
performance/hardware/final alpha не подтверждены. K7 workaround/driver settings
не менялись. Прежние результаты ниже сохраняют собственные scopes.

## ENG4d retained GPU image bridge — 2026-10-20

Rendering.Skia получил `SkiaOpenGLSurface.CopyTexture` без зависимости от Aether:
borrowed RGBA8/premul/stored-sRGB/top-left texture → независимый retained GPU
SKImage. Last source use submitted до return/throw, source не adopted и pixels не
читаются. Image требует исходный Skia surface/context owner для drawing/dispose
до UI teardown; drawing adapter отклоняет raster/foreign context. Size получает
image один раз, failed owner dispose сохраняет image для retry, disposed use
отклоняется. Existing CPU pixel copy/decoder API остаётся.

UI615/615 Debug/Release, Hosting79 Debug в full Debug1858/1858. После review
`ImageContextGuard_RejectsRasterOrForeignSurfaceAndAcceptsOrigin` проверяет сам
SkiaDrawingContext.Image и actual successful red pixel, чтобы removal draw guard
не проходил через отдельный helper-only test. Solution Debug/UI Release повторены.
`ImageOwnerFailure_RetainsImageForDisposeRetryAndThenRejectsUse` проверяет cause,
живой native wrapper при failure, retry/idempotence и use-after-dispose.

Reference viewport per Debug/published Release:17checks/14captures/20GPU copies/
6children. Independent PNG decoder rechecked3,051,552interior canvas pixels при
actual150% DPI: alpha/background/stored sRGB/origin/bilinear/clipping. Imported
ReadPixels0. Retained image переживает reuse/resize/suspend/Stop/crash; return во
время source use отвергается. WM_CLOSE drains App GPU imports до UI disposal.
Core/sync validation0/0; resources/handles/UI sessions0. Проверяется retained UI
surface после actual presentation, не OS compositor/physical display. GPU producer
source extents16²/64×32/320×180; это не performance/VRAM/zero-copy proof.

Fresh12packages/4Cobalt+DI consumers проверили Aether+Skia APIs, exact managed
DLL identity и transitive native payload. GPU native rendering шёл через source
Debug/published Release, не package consumer; full own UI package/native/golden/
RTE/performance/hardware matrix не повторялся. K3/K7/K8/VRAM/final alpha прежние.
Commands, reports и failed initial100%-DPI reference —
[engine HISTORY](../engine/HISTORY.md#eng4d-gpu-viewport-bridge--2026-10-20).
Ordinary CPU GameEditor остаётся default; следующий shared code шаг ENG4d2.

Ниже целиком сохранён прежний STATUS со всеми датированными запусками, решениями, failures, commands, tables и историческим VCS контекстом. Это снимок перед реорганизацией; его формулировки «сейчас» и «следующий шаг» относятся к указанным датам. Актуальная точка продолжения находится в STATUS. Общие build/другие module failures учитываются в общем и соответствующих локальных статусах; архив не является новым passing run.

Новые подробные записи добавлять датированными разделами истории, текущую сводку обновлять отдельно. Согласованные UI критерии сохраняются.

## ENG4a actual GL capabilities — 2026-10-20

Existing Alloy/OpenGL owner context read-only UUID/driver/extensions/procedures/
RGBA8/tiling/fence-polling queries сопоставлены с App-owned Vulkan child. RTX5070Ti
eligibility допускает следующий import-probe; CPU selected/ImportTested=false.
UI production APIs прежние. Full Debug повторил UI613/Hosting79; native old+new
cases Debug/published Release прошли, новые cases по1reaped child/instance destroyed/
mappings/UI sessions0/authoring preserved. [Подробные tests/commands/raw evidence](../engine/HISTORY.md#eng4a-gpu-capabilities-и-transport-decision--2026-10-20).
Actual GPU imports/pixels/completion, own Release UI/golden/RTE/UI packages/
performance/hardware не повторялись; K3/K7/K8/VRAM/final alpha прежние. Далее ENG4b,
drivers/Windows settings не менялись, K7 workaround search не возобновлялся.

## ENG3d Editor commands и replacement proof — 2026-10-20

Viewport example использует AetherHost.Editor commands/immutable context; UI
production API прежние. Full Debug повторил UI613/Hosting79. Debug apphost и
published Release: classic viewport по17cases/27children/20StartStop; отдельный
editor-proof по20A/B Replace при одном App/window,20failure cases,775actual GL
pixel checks,53children/maxlive1/allreaped/released. Проверены body colors,
DLL hashes, полный restored checkpoint/first tick и новый Step, native close при
held replacement/compiler до UI disposal, authoring unchanged, sessions/mappings0.
[Единственные подробные engine tests/команды/evidence](../engine/HISTORY.md#eng3d-команды-editor-и-20replace-proof--2026-10-20).
ENG3 завершён в bounded CPU scope, далее общий ENG4a capabilities/transport decision.
Own Release UI/golden/RTE/UI packages/performance/hardware не повторялись;
K3/K7/K8/VRAM/final alpha и отложенный RichTextEditor backlog сохраняются.

## ENG3c replacement first-present regression — 2026-10-20

ViewportProbe использует AetherHost.Replacement для selected artifact и сравнивает
полный checkpoint/tick после actual GL first-present. UI production API прежние.
Debug apphost/published Release: по17cases/27game children/20StartStop,
137/135pixel checks, compiler/child drain до UI disposal, mappings/sessions0.
Full Debug повторил UI613/Hosting79; own Release UI/golden/RTE/UI packages/
performance/hardware matrix не повторялись. K3/K7/K8/VRAM/final alpha остаются
открытыми; далее общий ENG3d Editor commands/20Replace proof.
[Подробные commands/failures/fingerprints принадлежат engine](../engine/HISTORY.md#eng3c-serialized-replace-и-rollback--2026-10-20).

## ENG3b restored first-present regression — 2026-10-20

ViewportProbe после Step/capture/Stop запускает checkpoint restore на fresh
generation и подтверждает сохранённые tick/camera/interaction после actual GL
first-present.2runs Debug apphost/published Release: по16cases/26game children/
20StartStop,86/84pixel checks, compiler/child cleanup до UI disposal и mappings/
sessions0. Full Debug повторил UI613/Hosting79. UI production code не менялся;
own Release UI/golden/RTE/UI packages/performance/hardware matrix не повторялись.
K3/K7/K8/VRAM/final alpha остаются открыты; следующий общий шаг ENG3c.
[Подробные commands, failures и fingerprints принадлежат engine](../engine/HISTORY.md#eng3b-checkpoint-и-startup-restore--2026-10-20).

## ENG3a compiler close regression — 2026-10-20

ViewportProbe Closing вызывает terminal AetherHost.DisposeAsync до UI disposal.
Новый smoke case при живой game session запускает held compiler и native close;
проверяет отмену build task и reap compiler/PowerShell worker до освобождения
canvas/window. UI production code не менялся.2runs Debug apphost/published Release:
по15cases/25game children/20StartStop, actual OpenGL pixels, mappings/sessions0.
Full Debug повторил UI613/Hosting79; own Release UI/golden/RTE/UI package/
performance/hardware matrix не повторялись. K3/K7/K8/VRAM/final alpha открыты.
[Подробные commands, failures и fingerprints принадлежат engine](../engine/HISTORY.md#eng3a-compiler-artifacts-и-child-loader--2026-10-20).

## Aether App lifecycle regression — 2026-10-19

Viewport example переведён на UseAether и App-owned AetherHost.Supervisor/Frames.
UI close/drain порядок сохранён, UI production code не менялся. Полный Debug
повторил UI613/Hosting79;2native viewport runs Debug apphost/published Release
прошли с actual GL pixels,14cases/25children/20StartStop каждый, native close
до UI disposal и mappings/sessions0/childrenreleased. Own Release UI/golden/RTE/
UI package/performance/hardware matrix не повторялись; K3/K7/K8/VRAM/final alpha
прежние. [Подробные команды/evidence принадлежат engine](../engine/HISTORY.md#app-integration-реализация--2026-10-19).

## Интеграция TrueMoon.Aether — 2026-10-19

Engine implementation/contracts выделены в Aether; Alloy viewport остался в
отдельном example consumer. UI production code не менялся. В full Debug1490
повторены UI613/Hosting79, два native viewport runs Debug apphost/published Release
прошли с actual GL pixels, native-close-before-UI-disposal и mappings/sessions0.
Own Release UI/golden/RTE/package/performance/hardware matrix не повторялись;
K3/K7/K8/VRAM/final alpha прежние. Подробные
[команды/results/evidence принадлежат engine](../engine/HISTORY.md#truemoonaether--2026-10-19).

## Сверка очередности после INF7 — 2026-10-19

Проверка общего плана: bounded INF завершён, full INF5 и RTE backlog остаются
по потребности UI, аппаратные alpha acceptance прежние. В отложенном
RICH_TEXT_EDITOR_PLAN исправлено устаревшее указание next ENG1; текущий шаг —
ENG3a. Подробные [findings и execution plan принадлежат engine](../engine/HISTORY.md#сверка-плана-после-ui-inf7--2026-10-19).
Production/test/project code не менялся, новых build/tests/native/performance runs
нет; прежний INF7 evidence ниже не является новым runtime run этой сверки.

## INF7: воспроизводимый integration runner — 2026-10-19

По запросу следующего шага временные INF6 workflows заменены воспроизводимым
entrypoint `ManualTests/AlloyFactoryConsumer/RunIntegration.ps1`, normal tracked
Integration/Common.ps1/Package.ps1/Verify.ps1 и Consumer.csproj.template. Нет
substring extraction/dynamic-scriptblock imports из TestResults/другого runner.
[Профили/requirements/запуск](../../ManualTests/AlloyFactoryConsumer/README.md#inf7-воспроизводимый-integration-runner).
Production C#/public API/test project wiring не менялись; existing linked tests
сохранены, новые linked copies не добавлялись. Пользовательский RichTextEditor
edit сохранён, staging/commit/push не выполнялись.

Assembly запускает real Hosting и UI suites Debug/Release, явно отклоняя zero/
failed/skipped/inconsistent TRX. Hosting csproj должен иметь actual ProjectReference
и не компилировать linked Hosting production copies. UI legacy linked helpers
не выдаются за independent assembly proof. Source выполняет8factory processes/
48App cases Cobalt/DI×OpenGL/Vulkan и8native scheduling/close/dispatcher/HUD processes.
Package строит fresh dependency graph/feed/cache и8independent factory apphost runs
без source ProjectReference, inherited CPM и Cobalt analyzer/view registration.
Обязательные Cobalt analyzer/targets и Skia native/targets payloads проверяются
отдельно: disabled-analyzer consumer сам по себе не обнаружил бы missing payload.

Manifest фиксирует selected scope/phases, SDK/OS, owned PID/arguments/exit code/
timeout/logs, reports и SHA256 input set/source/binaries/packages. Проверяется весь
набор commands/reports; новый source file также invalidates snapshot. Native
validation обязательна, только process-local VK_LAYER_PATH с restore в finally;
никаких machine/driver changes. Новый output directory строго внутри
src/TestResults/AlloyInfrastructure; existing evidence не overwrite, delete нет.
Timeout180s/command по умолчанию завершает только owned process tree; ошибки и
partial manifest сохраняются. `VerifyIntegration.ps1` read-only, не rebuild/repack/
rewrite hashes; этот drift proof не является подписанной аттестацией.

### Directed runner guards

```powershell
pwsh -NoProfile -File ManualTests/AlloyFactoryConsumer/TestRunner.ps1 -RunDirectory TestResults/AlloyInfrastructure/INF7-runner-checks-reviewed
```

Passedtrue,21checks без GPU/.NET test execution. [Tracked checks](../../ManualTests/AlloyFactoryConsumer/TestRunner.ps1):

| Requirement | Evidence: check name |
| --- | --- |
| Не overwrite прошлый run / path traversal | `Existing evidence is never overwritten`, `Traversal outside output root rejected` |
| Незавершённый/неполный scope не passing | `Incomplete manifest rejected`, `Partial command matrix rejected` |
| Source/artifact integrity | `Unchanged fingerprint accepted`, `Artifact/source drift rejected`, `New source input invalidates snapshot` |
| TRX nonempty/all-passed/results consistency | `TRX empty rejected`, `TRX failed rejected`, `TRX skipped rejected`, `TRX missing-results rejected`, `Real nonempty passing TRX accepted` |
| Pure package graph и обязательные payloads | `Package assets cannot hide a source dependency`, `Missing analyzer/native archive entry rejected` |
| Literal paths/arguments/UTF-8 | `Paths and arguments with spaces/metacharacters preserved` |
| Nonzero exit и сохранение error/logs | `Nonzero exit fails command`, `Failed process retains exit code and logs` |
| Bounded cleanup только owned tree | `Timeout fails and reaps owned process tree`, `Both owned timeout processes exited` |
| Prerequisite failure до dotnet/native build | `Native prerequisite fails before dotnet/build`, `Failed preflight persists incomplete manifest with zero commands` |

Первый self-test INF7-runner-checks-1 обнаружил codepage loss в controlled pwsh
child: Ω превращалась в ?. Transport и child output явно переведены на UTF-8;
INF7-runner-checks-2 прошёл18checks. Review добавил incomplete command matrix/new
source input guards (20checks), затем missing payload (21checks). Не обнаруживался
production UI defect; первоначальные failed logs сохранены.

### Authoritative All proof

Windows x64, PowerShell7.6.7, SDK10.0.402/runtime10.0.13, VSTest/xUnit2.9.3.
Native validation SDK уже существовал в TestResults/VulkanInterop/tools;
его путь передан параметром, scripts из TestResults runner не читает.

```powershell
pwsh -NoProfile -File ManualTests/AlloyFactoryConsumer/RunIntegration.ps1 -Profile All -RunDirectory TestResults/AlloyInfrastructure/INF7-reviewed -ValidationLayerPath TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin
pwsh -NoProfile -File ManualTests/AlloyFactoryConsumer/VerifyIntegration.ps1 -RunDirectory TestResults/AlloyInfrastructure/INF7-reviewed
```

Summary Completedtrue, Assembly/Source/Package Passed,46successful commands,
394source inputs и840artifact hashes.4TRX: Hosting79 +UI613 Debug и те же Release,
1384passed/failed0/skipped0. Counts берутся из фактического TRX, а не hard-coded
test-count target. Это module suites, не новый full solution run.

24native apphost processes:8source consumers/48App cases;8native probes (каждая
конфигурация scheduling2pairs, close2target backends, legacy dispatcher3pairs,
external HUD90frames/36draws/2sessions/5readbacks);8independent factory consumers.
Debug apphost/published Release, actual GL/Vulkan paths, native refresh, queued
work, resize/suspend/resume, close/save/drain/error/ownership и borrowed-device
cleanup assertions прошли. Native probes проверяют validation включая teardown,
registry/hooks0; public factory consumers проверяют собственные session/dependency
lifetime/registry, internal hook counters из них не объявляются прочитанными.

Fresh10nupkgs version `0.2.2.7-alpha.inf7.20261019130522173`, local only. Assets —
10matching package versions/feed, project dependencies0; собственные consumer
Directory.Build/Packages/global.json/NuGet.Config, source mapping/fresh cache.
Actual analyzer dumps0Cobalt generator, view service registration0. Loaded managed
DLL и native Skia в Debug/publish совпадают с fresh archives;4required payload
hashes сохранены и повторно сверены. Это bounded factory/package matrix, прежняя
36App+4direct/font/RTE full package matrix не повторялась.

Отдельный `-Profile Assembly -RunDirectory TestResults/AlloyInfrastructure/INF7-assembly`
прошёл без Vulkan prerequisite:5commands/4TRX/1384passed, затем read-only verifier.
Source/Package phase functions выполнены внутри All; verifier scope branches
дополнительно проверены на in-memory projection фактического All evidence без
новых native executions. Standalone Source/Package CLI отдельно не повторялись.
Повторный All verifier после standalone Assembly подтвердил отсутствие binary drift.

Предыдущие INF7-initial и INF7-final All прошли до усиления archive-payload guard;
их evidence исторический, authoritative final source — INF7-reviewed. Не выполнялись
новые full-solution/nonincremental build/golden/RTE/engine viewport/32headless/
performance/hardware matrix. Read-only31golden fixtures unchanged проверены отдельно;
старые full Debug1490/engine/Golden passing результаты не объявляются текущими.

Итоговая read-only сверка `TestResults/AlloyInfrastructure/INF7-completion.json`:
Passedtrue;10Markdown files/482local links/206anchors,6PowerShell scripts parsed,
31golden fixture hashes unchanged. All/Assembly manifests повторно проверены;
owned helpers завершены, git diff --check прошёл, staged0, пользовательский
RichTextEditor diff1/1 сохранён. Это проверка evidence/документации, не новый native run.

Bounded INF7 завершён. Общая alpha, full INF5 window/queue/resource projection,
K3/K7/K8/VRAM и deferred RTE остаются; следующий общий code шаг ENG3.

## INF6: явные factories и совместимость — 2026-10-19

Следующий инфраструктурный шаг по запросу пользователя: non-generic
UsePresentation(rootFactory, configure), snapshot до Build/service resolution,
UiRendererKind и nullable GraphicsApi, IUiWindowSessionFactory preflight перед
native allocation. [Принятый контракт](PLAN.md#inf3inf6-условия-интеграции),
[guide/matrix/migration](../../TrueMoon.Alloy.Hosting/README.md#явная-фабрика-root-и-совместимость).
Existing generic overload/Cobalt/DI сохранены; для fully factory-based graph view
registration/generated resolver не требуется. Direct custom standalone factory
теперь явно объявляет graphics capability; external IUiSessionFactory не меняется.
Root null/disposed/parented/attached отвергается до передачи ownership; already-owned
дерево не освобождается. Допустимый returned root очищается на owner при закрытии/
subsequent startup failure. Layer dependencies/rendering algorithms не менялись.
Пользовательский RichTextEditor edit сохранён, staging/commit/push не выполнялись.

### Requirement / Evidence

Новые portable checks — actual Hosting ProjectReference,
`TrueMoon.Alloy.Hosting.Tests.AlloyIntegrationTests`, без linked production copies.
Existing linked AlloyOptions font tests сохранены, массового переноса не было.

| Requirement | Evidence: exact test method / consumer scenario |
| --- | --- |
| Known/custom renderer metadata, positive/negative standalone pairs | `Factory_DeclaresOnlySupportedStandalonePairs` (8cases) |
| Unsupported renderer/API до root/native startup | `UnsupportedWindow_RejectsBeforeRootOrNativeStartup` (4cases) |
| Custom standalone capability обязателен | `UndeclaredCustomWindowFactory_RejectsBeforeCallingCreate` |
| Backend/target mismatch без native callbacks и без root ownership | `WrongTarget_RejectsBeforeHostCallbacksOrRootOwnership` (6cases) |
| Renderer/window snapshot | `Snapshot_FreezesRendererAndEveryMutableWindowSetting`; `AlloyFactoryConsumer.Run` мутирует options сразу после UsePresentation, до Build/service resolution |
| Explicit API mismatch до Services/root, generic и factory пути | `Registration_RejectsExplicitPresenterMismatchWithoutServicesOrRoot` (2cases) |
| Lazy root и null argument guards | `ExplicitRootRegistration_IsLazyAndValidatesArgumentsBeforeRegistering` |
| Invalid enum до native/services | `InvalidGraphicsEnum_IsRejectedBeforeRegistrationOrNativeStartup` |
| Cobalt/DI, owner root start/disposal и dependency lifetime | `AlloyFactoryConsumer.Run`, scenarios `factory`/`legacy`, dependency disposal1/session registry0 |
| Factory exception, null/disposed/parented roots | `AlloyFactoryConsumer.Run`, scenarios `throw`/`null`/`disposed`/`parented`, startup/Completion faults, caller-owned root preserved |
| Attached root не забирается вторым окном | `AlloyFactoryConsumer.Run`, scenario `factory`: rejected duplicate window, first root alive/sessioncount1 |
| Factory path без view registration и Cobalt analyzer | independent package `factory` scenario, Cobalt/DI×OpenGL/Vulkan×Debug/Release; analyzer dump содержит0Cobalt generator |

24новых cases к предыдущим55Hosting. Focused Debug24/24 прошёл с первого test run:

```powershell
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Debug --filter FullyQualifiedName~AlloyIntegrationTests --logger trx --results-directory TestResults/AlloyInfrastructure/INF6/focused --verbosity quiet
```

IDE findTests недоступен; существующие conventions прочитаны из Hosting tests.
В HostedUiWindowCloseTests NoSessions теперь декларирует supported graphics, чтобы
старый rejected-dispatcher startup test продолжал проверять прежнюю ветку, а не
случайно проходил на новом capability rejection.

### Current final run

Windows x64/net10.0, SDK10.0.402/runtime10.0.13, VSTest/xUnit2.9.3.
`TestResults/AlloyInfrastructure/INF6/RunValidation.ps1`: hidden owned helper,
child timeout180s/consumer deadline60s; existing validation SDK включён только
process-local VK_LAYER_PATH. Machine/driver settings не менялись.
`final/summary.json` Completedtrue,19commands,136source/178binary fingerprints.

```powershell
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF6/final/hosting-Release --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF6/final/ui-Release --verbosity quiet
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF6/final/solution-Debug --verbosity quiet
dotnet build ManualTests/AlloyFactoryConsumer/AlloyFactoryConsumer.csproj --configuration Debug --verbosity quiet
dotnet publish ManualTests/AlloyFactoryConsumer/AlloyFactoryConsumer.csproj --configuration Release --output TestResults/AlloyInfrastructure/INF6/final/consumer-publish --verbosity quiet
```

Hosting79/79 и UI613/613 Debug/Release. Full Debug1490/1490,9TRX/failed0/skipped0:
Core107, Cobalt179/generator91, Enerit126/generator114, Mithril94, UI613, Hosting79,
engine87. INF3 Mithril readiness race не повторилась, fix не вносился; passing run
не доказывает устранение race. Новый nonincremental solution build не выполнялся.

Debug apphost/published Release consumer выполнялся для каждой пары Cobalt/DI ×
OpenGL/Vulkan с mode `all` и validation:8processes/48App cases. По6cases/process,
включая legacy generic, четыре root failure scenarios и new factory success с
дополнительным attached-root rejection вторым окном. Settings мутируются до Build;
native logical size/title/API, owner creation/cleanup, dependency disposal1 и
sessions0 проверяются фактически. Source legacy path использует consumer graph/
analyzer; factory path не регистрирует view service. Internal native hook counters
этот public consumer не читает и не объявляет проверенными.

Отдельно actual AlloyVulkanTest Debug apphost/published Release:
`--async-close --validation --close-output <report>` и `--settings-hud --validation`.
Это ещё4native processes, close2backend cases/config с multi-window/resize/suspend/
resume/cancel/save/drain/cleanup failure, HUD90frames/36draws/2sessions/5readbacks/
config с borrowed device usable после UI/App Stop. Validation including teardown,
hooks и session registry0. Всего source/manual12native processes; package8 ниже
считаются отдельно. Engine viewport и legacy dispatcher/scheduling отдельными
CLI в INF6 не повторялись; их предыдущие результаты не переносятся автоматически.

### Independent packages without generated view resolver

`TestResults/AlloyInfrastructure/INF6/RunPackageProbe.ps1 -RunName packages-reviewed`:
fresh10nupkgs, version `0.2.2.7-alpha.inf6.20261019112009540`, isolated feed/cache/
source mapping и собственные Directory.Build/Packages settings; ProjectReference0,
10matching package assets. Тот же Program.cs, mode factory; consumer csproj задаёт
EnableCobaltGenerator=false, фактический analyzer dump Debug/Release содержит0
TrueMoon.Cobalt.Generator.dll. Cobalt/DI ×OpenGL/Vulkan ×Debug/published Release —
8native consumers прошли, без view registration, с registration-time snapshot,
attached-root rejection, dependency lifetime и registry0, validation0. Loaded
Hosting/Alloy/renderer/App DLL SHA совпадают с fresh packages.249source/10package
fingerprints; Completedtrue. Producer version/config не менялись, пакеты локальные,
не опубликованы. Это новая bounded factory matrix, не прежние36App+4direct/font/RTE
package scenarios. Source consumer использует apphost, package consumer — dotnet DLL
из Debug/published output; RID/self-contained/trimmed/AOT не проверялись.

Первый `packages/` run тоже прошёл8cases, но mutation options происходила после
window resolution. Review усилил regression до Build/service resolution; authoritative
evidence — `packages-reviewed` и `final` с одинаковым финальным Program.cs.

### Initial failures and limits

Initial source build использовал internal hook counters и неверный Children.Add:
CS0122/CS1929 исправлены в probe на public API; production из-за этого не менялся.
Первый native `native-initial` упал на сравнении logical width260 с physical native
size при DPI150%; исправлено на viewport/scale и отдельную affinity assertion.
Callback failure теперь завершает probe TCS, а не ждёт deadline. `native-initial-dpi-fixed`
прошёл factory scenario и затем упал на legacy Cobalt missing generated FactoryRoot
resolver. Для source legacy возвращён явный consumer graph/analyzer; новый factory
overload не изменялся. `native-initial-generator-fixed` прошёл все6cases; после review
усилена registration-time mutation и выполнены свежие final/package runs выше.

Финальная сверка `TestResults/AlloyInfrastructure/INF6/CheckCompletion.ps1`: текущие
source/binary/package fingerprints,11TRX, source/package reports,31unchanged golden
fixtures, Markdown links/whitespace, preserved user edit и staged0. Passedtrue:
11Markdownfiles/472local links/197heading links. Rendering code
в INF6 не менялся, нового golden run нет. CPU/GPU/BDN, engine viewport/32headless,
native RTE, full Release solution и K3/K7/K8/VRAM/final alpha не проверялись.
INF6 завершён в данном scope; следующий UI шаг INF7 — воспроизводимый integration
runner для уже существующих real assembly/factory/package checks. Full INF5 частичен;
engine ENG3 и deferred RTE backlog сохраняют собственную очередь.

## INF4: асинхронное закрытие — 2026-10-18

Реализован следующий инфраструктурный шаг по запросу пользователя. Public
HostedUiWindow API: RequestCloseAsync, Closing, UiCloseReason, IsCloseRequested,
IsClosed, CloseError. Contract подробно в [плане](PLAN.md#inf3inf6-условия-интеграции)
и [Hosting guide](../../TrueMoon.Alloy.Hosting/README.md#асинхронное-закрытие).
UiCloseCoordinator находится в real Hosting assembly; thread-safe acceptance,
owner-only polling/handler start, bounded batch64, async continuation только будит
owner. Native IsClosing отменяется до разрешения close. Forced shutdown ждёт save/
drain, игнорирует veto, не повторяет уже начатый handler; все ошибки доходят до
Completion после best-effort owner cleanup. Legacy closed callback остаётся
lifetime notification включая failure, успешный Closed по нему не определяется.
Engine ViewportProbe использует Closing вместо собственного native interception.
Existing user edit RichTextEditor не менялся; коммита/push в этом шаге нет.

### Requirement / Evidence

Новые tests в `TrueMoon.Alloy.Hosting.Tests`, через ProjectReference без linked copies.
Имена ниже относятся к классам UiCloseCoordinatorTests и HostedUiWindowCloseTests.

| Requirement | Evidence: exact test method |
| --- | --- |
| Worker concurrency, один attempt | `WorkerRequests_ShareAttemptWithoutInvokingHandlersOnWorkers` |
| Sequential owner start, save затем drain, repeat join | `ConcurrentRequests_JoinAndDrainSequentialOwnerCallbacks` |
| Veto и новый retry | `Veto_KeepsOpenAndFreshAttemptCanApprove` |
| Sync/async save errors, observable error и retry | `SaveFailure_IsObservableAndRetryable` (2cases) |
| Null task и canceled handler | `NullHandlerTask_FaultsAttemptAndKeepsOpen`, `CanceledHandler_CancelsUserAttemptButForcedShutdownContinues` |
| Upgrade к forced и veto | `ForcedUpgrade_DrainsPendingHandlerAndIgnoresVeto` |
| Ошибки не пропускают remaining drain | `ForcedFailures_PreserveEveryErrorAfterRemainingDrain` |
| Caller wait cancellation | `WaitCancellation_DoesNotCancelSharedAttempt` |
| Snapshot/bounded callback batch | `HandlerBatch_IsBoundedAndSnapshotIsStable` |
| Responsive shared owner, cleanup affinity/success/failure | `OwnerLoop_StaysResponsiveAndCompletesOnlyAfterCleanup` (2cases) |
| Never-started lifetime/command rejection | `RequestBeforeStartup_ClosesWithoutAllocatingOrCallingHandlers` |
| Pre-canceled public request не принимается | `PreCanceledRequest_DoesNotAcceptClose` |
| Startup fault не превращается в successful closed | `RejectedStartup_FaultsCloseWaitAndNeverReportsClosedSuccess` |

Сначала focused coordinator11/11; затем Hosting53/53 Debug. Первая попытка полного
Hosting build остановилась на xUnit2014/CS0619 в новом pre-cancel assertion:
исправлено на await ThrowsAnyAsync, implementation defect этим не заявляется.
После добавления worker/null regressions итог55cases,16новых к INF3.
Логи `TestResults/AlloyInfrastructure/INF4/focused`, `hosting-Debug.log`,
`hosting-Debug-fixed`; authoritative final suite — ниже.

### Итоговые проверки

Windows x64, net10.0, SDK10.0.402/runtime10.0.13, VSTest/xUnit2.9.3.
`TestResults/AlloyInfrastructure/INF4/RunValidation.ps1` запускался hidden owned
helper; каждый child process bounded240s, close probe deadline60s. Vulkan layer
из уже существующего SDK включён только process-local VK_LAYER_PATH; machine
configuration/драйверы не менялись. `final/summary.json`: Completedtrue,13commands,
132source и90binary fingerprints. Финальные команды:

```powershell
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF4/final/hosting-Release --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF4/final/ui-Release --verbosity quiet
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF4/final/solution-Debug --verbosity quiet
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --verbosity quiet
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Release --output TestResults/AlloyInfrastructure/INF4/final/publish --verbosity quiet
```

Hosting55/55 и UI613/613 в Debug/Release; full Debug1466/1466,9TRX, failed/skipped0:
Core107, Cobalt179/generator91, Enerit126/generator114, Mithril94, UI613, Hosting55,
engine87. INF3 Mithril readiness race здесь не повторилась, fix не вносился.
Это текущий solution test pass; новый nonincremental solution build не выполнялся.

Из Debug apphost и published Release `AlloyVulkanTest.exe` выполнены:

```text
--async-close --validation --close-output <configuration-close.json>
--frame-scheduling --validation --scheduling-output <configuration-scheduling.json>
--hosted-dispatcher --validation
--settings-hud --validation
```

`AsyncCloseProbe.RunAsync`: по2target backend cases/config (GL и Vulkan с sibling
другого backend); native WM_CLOSE veto, save error/retry, concurrent API join,
canceled wait, оба UI обслуживаются при pending save, resize/minimize/posted work/
restore, owner-affine cleanup, forced App Stop ждёт drain и игнорирует veto.
Отдельный fatal command во время pending drain сохраняет root до завершения
handler; native command + forced handler + root cleanup ошибки сохраняются вместе;
faulted Completion никогда не IsClosed. Registry/hooks/validationmessages0.
Initial Debug close probe прошёл до добавления fatal-command scenario; authoritative
обе финальные конфигурации включают и этот scenario.

Legacy dispatcher3pairs/config, scheduling2pairs/config и external HUD90frames/
36draws/2sessions/5readbacks/config прошли; последний сохраняет borrowed device
живым после UI/App Stop. Это8native manual processes, отдельный fake proof ими
не подменяется. Rendering code в INF4 не менялся; read-only golden не повторялся,
его предыдущие360comparisons относятся к INF3.

```powershell
./ManualTests/EngineSessionProbe/RunProbe.ps1 -RunDirectory TestResults/EngineSessions/inf4-native -IncludeViewport -Scenarios @()
```

Ещё2native processes (Debug apphost/published Release):14scenarios/config,
25child launches/config и20Start/Stop, actual GL pixels, native-close drain нового
API до root/canvas disposal, child EOF/crash/first-frame cancel/deadline,
mappings0/UI sessions0/childrenreleased/editorpreserved. Engine manifest Completedtrue,
332source/76binary fingerprints. Это ENG2 integration rerun, ENG3 не начинался,
32headless ENG1 и собственный engine Release suite здесь не повторялись.

### Независимая поставка

`TestResults/AlloyInfrastructure/INF4/RunPackageProbe.ps1`: fresh7runtime dependency
nupkgs, version `0.2.2.7-alpha.inf4.20261018100226980`, isolated source mapping/cache
и собственные Directory.Build/Packages settings. Только PackageReference Hosting,
7matching package assets, source ProjectReference0. Debug и published Release
native Vulkan consumer прошли: native veto, public save exception/retry, pending
concurrent/canceled wait, session.InvokeAsync во время handler, forced dispatcher
drain/veto/remaining handlers, cleanup owner и IsClosed, registry0. Loaded Alloy/
Hosting/Rendering.Skia DLL SHA совпадают с fresh nupkg;174source/7package hashes.
Пакеты только локальные, не опубликованы; full10package/40consumer matrix не
повторялась. Эти2processes отдельно от10manual/engine native processes выше.

Окончательная сверка `TestResults/AlloyInfrastructure/INF4/CheckCompletion.ps1`
проверяет manifests/fingerprints/TRX/native resource reports, Markdown links,
whitespace и сохранение user RichTextEditor edit. Passedtrue:12Markdownfiles/
482local links/202heading links,31golden fixtures unchanged, staged0. CPU/GPU/BDN/native RTE/VRAM/
physical DPI/K7/K8 и full Release solution не проверялись. INF4 завершён в данном
scope; следующий UI шаг INF6, full INF5 частичен, INF7 сопровождает изменения.

## INF3: запросы кадров и scheduling — 2026-10-18

После INF2/минимального INF5 реализованы frame policy Automatic/OnDemand/Continuous,
coalesced UiSession/HostedUiWindow.RequestFrame, private work signal, monotonic
frame cadence и minimum participant wait на shared owner. Public policy enum
находится в нейтральном Alloy runtime. [Единственный контракт/compatibility](PLAN.md#inf3inf6-условия-интеграции),
[API guide](../../TrueMoon.Alloy.Hosting/README.md#запросы-кадров-и-polling).
Пять слоёв/ProjectReference graph и прежние signatures сохранены; runtime friend
access позволяет Hosting прикрепить private non-user wake без telemetry callback API.

Default Automatic сохраняет polling для existing FramePresented observers;
OnDemand их не считает heartbeat, Continuous задаётся явно. Чистый OnDemand не
вызывает Update/draw/present. Native expose представляет cached image; resize/
DPI/restore могут выполняться immediately, input предварительно синхронизирует
geometry. Minimized viewport empty; suspended queue work выполняется, dirty
сохраняется до resume. Native Poll остаётся bounded до16ms; CPU/GPU idle usage
здесь не измерялся. Direct Run/Pump() сохраняют periodic behavior; Pump(false)
отключает только periodic rendering. New manual-loop resize/state callbacks
отключены в direct Run, чтобы не добавлять nested HUD rendering.

Найденное на native flood уточнение: pending queue/future frame request должны
оставлять last completed output доступным. Добавлен NeedsRender, отличающийся от
NeedsUpdate; raster/GL/Vulkan output helpers проверяют actual visual dirty. Прямое
изменение дерева по-прежнему требует Update. Export не исполняет очередь. Этот
contract явно записан в PLAN; painting/layout/fixture tolerance не изменялись.

Новые **19frame-pump +2owner-scheduling +1raster =22cases**:

| Требование | Evidence: точные имена tests |
| --- | --- |
| Idle/observer compatibility/continuous | `UiFramePumpTests.OnDemand_CleanTreeWithObserversDoesNotUpdateOrPresentUntilRequested`; `Modes_PreserveLegacyObserverPollingAndExplicitContinuousMode` (4rows); `Automatic_ObserverRemovalReturnsToIdleAndAddingObserverResumesPolling` |
| Coalesced wake/budget/FIFO-independent frame/cadence | `UiFramePumpTests.WorkSignal_WakesOnceForFloodAndDrainsWithinTheFrameBudget`; `FrameRequests_CoalesceOutsideQueueCapacityAndRespectMonotonicCadence`; `FullQueue_DoesNotRejectAnIndependentFrameRequestOrInvalidateCompletedOutput` |
| Draw-time request/native cached expose/suspend/resume | `UiFramePumpTests.RequestDuringDrawing_IsRetainedForTheNextFrame`; `NativeRefresh_PresentsCachedImageImmediatelyWithoutMeasureOrDraw`; `Suspended_DrainsPostedWorkOnceAndResumesWithTheRetainedRedraw` |
| Retry/failure/fairness/detach/invalid config | `UiFramePumpTests.SkippedPresentation_RetriesAtTheNextDeadlineWithoutDrawingAgain`; `CallbackFailure_PreservesTheCauseAndPendingWorkForRetry`; `SiblingSession_ReceivesFramesWhileTheFirstContinuouslySelfPosts`; `Detach_RemovesWakeTargetWithoutClosingTheSession`; `InvalidPolicy_IsRejectedBeforeAttachingAClockOrSession` (3rows) |
| Real owner assembly: wait wake and participant isolation | `UiOwnerSchedulingTests.Wake_InterruptsParticipantWaitAndStopDrainsOnTheSameOwner`; `DelayFailure_FaultsOnlyItsParticipantAndPreservesCleanup` |
| Actual raster pixels and dirty-output guard | `RasterRenderingTests.PendingCommandsAndFutureFrameRequests_KeepCompletedPixelsExportableUntilApplied` — old red pixels while Post/request pending, blue after Update, direct green mutation rejects export |

Clock-controlled tests используют injected TimeProvider, без real sleep/global
clock overrides; frame-pump/owner checks относятся к реальной Hosting assembly,
не linked copies. Existing linked UiOwnerLoop tests сохранены. Focused Hosting
сначала38, после full-queue case39/39; runtime-focused72/72. Final UI613/613 и
Hosting39/39 **Debug и Release**, failed/skipped0.

**Failures и поправки, не скрытые финальным успехом:**

- Первый Debug native scheduling failed на `Update UI before using its OpenGL
  output`: bounded queue/future request оставляли NeedsUpdate=true при готовой
  image. Исправлен output guard и добавлены вышеупомянутые behavioral regressions.
- Следующий native run прошёл GL portion, но Vulkan startup остановился без
  validation layer. Финальные processes используют прежний manifest
  `TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin` через process-only
  VK_LAYER_PATH; системные settings/driver не менялись.
- Runtime test build не нашёл новый enum в linked AlloyOptions. Нейтральный enum
  перенесён в runtime вместо копирования новых scheduler sources в tests; затем
  runtime-focused72 прошли. После этого использованы fresh package/final binaries.
- Первый full Debug **1449/1450**, единственный failure — Mithril93/94 readiness
  sharing IOException. Targeted method20/20 и повторный full Debug1450/1450 прошли.
  [Точный Mithril failure/scope](../mithril/HISTORY.md#readiness-file-race-при-ui-inf3--2026-10-18).
  Mithril/probe code не менялся; passing retry не объявляется fix этой race.

Фактические команды Windows x64/net10.0/SDK10.0.402/runtime10.0.13/xUnit2:

```powershell
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF3/focused2 --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --filter 'FullyQualifiedName~RasterRenderingTests|FullyQualifiedName~UiDispatchTests|FullyQualifiedName~UiDiagnosticsTests|FullyQualifiedName~UiOwnerLoopTests' --logger trx --results-directory TestResults/AlloyInfrastructure/INF3/runtime-focused2 --verbosity quiet
& TestResults/AlloyInfrastructure/INF3/RunPackageProbe.ps1
& TestResults/AlloyInfrastructure/INF3/RunFinal.ps1
```

RunFinal выполняет UI/Hosting Release, full solution Debug и nonincremental Debug
build, затем build AlloyVulkanTest Debug/publish framework-dependent Release без RID.
Для каждого apphost выполняются последовательно:

```powershell
AlloyVulkanTest.exe --frame-scheduling --validation --scheduling-output <fresh-report.json>
AlloyVulkanTest.exe --hosted-dispatcher --validation
AlloyVulkanTest.exe --settings-hud --validation
AlloyVulkanTest.exe --settings-golden --validation --golden-output <fresh-directory>
& ManualTests/EngineSessionProbe/RunProbe.ps1 -RunDirectory TestResults/EngineSessions/inf3-final-native -IncludeViewport -Scenarios @()
```

Final full Debug **1450/1450**:
Core107/Cobalt179/generator91/Enerit126/generator114/Mithril94/UI613/Hosting39/engine87,
9TRX/failed0/skipped0; с Release UI/Hosting final11TRX/2102passed.
Nonincremental build **0errors/1211warnings**; warnings не подавлялись.

**Independent package API:**7fresh Hosting dependency nupkgs, version
`0.2.2.7-alpha.inf3.20261018091913737`, isolated feed/source mapping/cache и отдельные
Directory.Build/Packages files. Debug/published Release2/2 без ProjectReference
проверили FrameMode/FPS, RequestFrame до window startup, dynamic redraw, NeedsRender
против NeedsUpdate, snapshots и registry0. Loaded Alloy/Hosting hashes совпали
с fresh packages; producer source172files и7nupkg fingerprints сверены. Это не
прежняя full10package/40consumer Cobalt/DI/fonts/analyzer native delivery matrix.

**Native8AlloyVulkanTest +2engine processes =10/10**, Debug apphost/published Release:

- Scheduling: по2pairs GL/GL и GL/Vulkan, OnDemand даже с observers; idle Update/
  Render counters стабильны, периодического present нет. Posted background change
  проверен actual GL centre pixels;1000requests coalesce; cached WM_PAINT не делает
  новый draw. Проверены sibling refresh/context, resize, minimize/zero, suspended
  task drain, restore,200commands versus sibling redraw, close и registry/hooks0.
- Legacy dispatcher: GL/GL,Vulkan/Vulkan,mixed3pairs/config; shared owner, resize/
  retained selection, native sibling refresh/context restoration, close/recreate,
  startup/command fault isolation, separate scopes, cancel wait/close/cleanup.
- External shared Settings HUD: по90GPU compositions/presents,36UI draws,2sessions,
  5readbacks/config; model/list/input, scene passthrough/alpha, resize/suspend/
  restore, registry0 и borrowed host device после UI teardown остаётся usable.
- Read-only Settings golden:180comparisons/config, всего360; прежние31fixture
  files unchanged, raster/GL/Vulkan current/persisted pixels и40-step model/input/
  focus/scroll/layout checks. Validation включая teardown0errors/0warnings.
- Engine viewport явно выбирает Continuous receiver polling и RequestFrame после
  upload: по14scenarios/25child launches/20Start-Stop, actual GL pixels/counter,
  resize16–1920, suspend/resume/slow UI, EOF/crash, first-frame cancel/15s deadline/
  native close drain. Reports: disposed diagnostics, sessions0/mappings0,
  ChildrenReleased/EditorPreserved, Present count matches host.

Provenance после всех запусков:330engine/production source +85manual/fixture files,
76engine binary +90manual binary fingerprints; golden reports дополнительно
сверяют font/native/source/binary hashes. Игнорируемые artifacts:
`TestResults/AlloyInfrastructure/INF3/final-checks-reviewed/summary.json`,11TRX,
native JSON/logs/golden outputs/publish; `packages/summary.json`, `runtime-focused2/`,
`focused2/`, `mithril-targeted/`, initial failures и `CheckCompletion.ps1`/
`completion.json`; engine — `TestResults/EngineSessions/inf3-final-native/summary.json`.
Первая aborted matrix сохранена в `final-checks/`, не смешана с final reviewed pass.

Документы/links/anchors/whitespace/fingerprints проверены. Пользовательское изменение
RichTextEditor.cs сохранено; staging/commit/push не выполнялись. Native checks
functional/bounded, не idle CPU/GPU speedup или alpha acceptance. Новый BDN run не
выполнялся; pre-INF3 overhead не переносится на текущий source. Full Release
solution/32ENG1 headless/прежняя full package/native RTE matrix не повторялись;
K3 physical DPI/K7/K8/VRAM/final alpha остаются. Shared owner всё ещё polls OS events,
а один медленный callback не прерывается. Full INF5 частичен. Далее INF4 async close,
engine ENG3 и отложенный RTE backlog сохраняются отдельно.

## INF5: минимальная диагностика — 2026-10-18

После INF2 выполнен минимальный diagnostics шаг перед INF3. Добавлены process-local
`UiSession.Id`/`HostedUiWindow.Id`, opt-in `EnableDiagnostics`/window option и
thread-safe value snapshots: lifecycle/viewport/first graphics classification,
queue backlog/depth/high-water/outcomes, отдельные Update/root measure/root arrange/
surface render/host present CPU aggregates. Согласованный API/scope/остаток полного
INF5 — в [плане](PLAN.md#inf3inf6-условия-интеграции), использование — в
[Hosting README](../../TrueMoon.Alloy.Hosting/README.md#диагностика-сессии) и package README.
Прежние constructor/Create signatures и graph зависимостей сохранены.

Collector хранит фиксированные скаляры и пять phase aggregates, без history,
callbacks/tree/device/exception references. Queue updates находятся под прежним
dispatcher gate и collector lock, snapshot берёт только collector lock: user
callbacks/observers под этими locks не выполняются. Observation начинается с
InitialPending; поздний Enable внутри callback не считает уже запущенную команду
или partial Update. Snapshot остаётся доступным после cleanup, включая fault
classification. Failed preflight не объявляется Disposing; terminal reporting и
cleanup observers видят соответствующее состояние.

Hosting `UiPresentationBoundary` измеряет output после Update и до FramePresented;
его tests обращаются к реальной Hosting assembly через ProjectReference и friend
access, без Compile-linked copy. Output result/исходная exception сохраняются;
false=Skipped, exception=Failed. OpenGL boundary включает UI blit/SwapBuffers,
Vulkan — существующий presenter. Boundary сама не переводит session в fault:
это по-прежнему делает existing host exception boundary. External host может
сообщить завершённую попытку через `RecordPresentation`; это не GPU command.

Новые **16UiDiagnosticsTests +4UiPresentationBoundaryTests =20cases**:

| Требование | Evidence: точные методы новых tests |
| --- | --- |
| Opt-in, stable IDs, initial backlog и immutable snapshot | `UiDiagnosticsTests.OptIn_PreservesIdentityAndStartsFromCurrentBacklogWithoutInventingHistory`; `Enable_RespectsOwnerLifetimeAndRejectsInvalidWindowIdentityWithoutPartialObservation` |
| Раздельные phases, clean/render-only и zero-size/resume | `UiDiagnosticsTests.Phases_SeparateLayoutRenderCleanUpdateAndHostPresentation`; `Suspended_StillDrainsCommandsButDoesNotClaimLayoutRenderOrPresentation` |
| Queue capacity/cancel/error/close, поздний Enable и concurrent reads | `UiDiagnosticsTests.Queue_AccountsForCapacityCancellationCallbackErrorsAndCloseWithoutChangingSemantics`; `EnableInsideCallback_DoesNotCountTheAlreadyRunningCallbackOrPartialUpdate`; `ConcurrentSnapshots_PreserveQueueAccountingWhileTheOwnerDrainsWork` |
| Callback/layout/render failure и retry | `UiDiagnosticsTests.PostFailure_IsCountedAndRethrownWhileRemainingWorkCanBeRetried`; `LayoutFailure_ReportsTheFailingPhaseAndPreservesRetry` (2rows); `DrawFailure_DistinguishesRetryableErrorFromTerminalGraphicsFailure` (2rows) |
| Lifetime/fault observers/late Enable/retained cause | `UiDiagnosticsTests.Disposal_GuardFailureDoesNotPretendCleanupStartedAndObserversSeeDisposingThenDisposed`; `ExternalFault_DiscardsPendingWorkBeforeNotificationAndRetainsClassificationAfterDisposal`; `LateEnable_AfterTerminalFailureReportsStateWithoutClaimingEarlierPhaseSamples` |
| Exact external present durations/outcomes и invalid-input atomicity | `UiDiagnosticsTests.Presentation_UsesExactHostReportedDurationsAndValidatesInputWithoutChangingCounters` |
| Реальная Hosting boundary: presented/skipped/failure/off | `UiPresentationBoundaryTests.Presentation_TracksOnlyTheOutputBoundaryAndPreservesResult` (2rows); `Presentation_ObservesFailureWithoutReplacingTheOriginalExceptionOrFaultingSessionItself`; `DiagnosticsOff_DoesNotCreateACollectorOrAlterOutputErrors` |

Фактические команды Windows x64/SDK10.0.402/runtime10.0.13/net10.0/xUnit2:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --no-build --filter 'FullyQualifiedName~UiDiagnosticsTests|FullyQualifiedName~UiDispatchTests|FullyQualifiedName~RenderingFailureTests' --logger trx --results-directory TestResults/AlloyInfrastructure/INF5/focused-final --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF5/final-checks/ui-Release --verbosity quiet
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF5/final-checks/hosting-Release --verbosity quiet
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF5/final-checks/solution-Debug --verbosity quiet
dotnet build TrueMoon.slnx --configuration Debug --no-incremental --verbosity quiet
& ManualTests/EngineSessionProbe/RunProbe.ps1 -RunDirectory TestResults/EngineSessions/inf5-final-native -IncludeViewport -Scenarios @()
& TestResults/AlloyInfrastructure/INF5/RunPackageProbe.ps1
```

Focused **57/57**, UI **612/612 Debug/Release**, real Hosting **18/18 Debug/Release**.
Full Debug **1428/1428**:
Core107/Cobalt179/generator91/Enerit126/generator114/Mithril94/UI612/Hosting18/engine87,
9TRX/failed0/skipped0; final11TRX/2058passed с отдельными Release UI/Hosting.
Nonincremental Debug build **0errors/1211warnings**; предупреждения не подавлялись.
Первый focused54 был до трёх дополнительных lifetime/fault cases, final57 — после
окончательного source. Initial Hosting18 и final full tests scopes разделены в logs.

**Independent API package proof:** семь fresh Hosting dependency nupkgs, версия
`0.2.2.7-alpha.inf5.20261018083803903`, isolated source mapping/cache и собственные
Directory.Build/Packages files. Только PackageReference на Hosting, assets graph
содержит7matching TrueMoon packages и никаких source ProjectReference; metadata
указывает fresh local feed. Debug и framework-dependent published Release без RID
прошли2/2 с portable fake surface: counters/IDs, suspended/fault/disposed state,
external presentation report, retained snapshot и registry0. Loaded Alloy/Hosting
DLL SHA совпал с содержимым fresh nupkg. Producer source169files/package hashes
сверены; packages не публиковались. Это новый diagnostics API proof, не прежняя
10package/40native consumer Cobalt/DI/fonts/analyzer matrix.

**Native 2/2 ENG2 viewport:** diagnostics включены window option до первого Update;
Debug apphost и published framework-dependent Release. Каждый14scenarios,
25child launches/20Start-Stop, actual GL readback/frame counter, resize16–1920,
zero-size/resume/slow UI, crash/live-child EOF, cancel/15s deadline/native close.
Новая acceptance проверяет WindowId, measure/arrange/render>0, Present.Completed
равен HostedUiWindow.PresentedFrames, Present.Failed0, State=Disposed/Queue.Pending0.
Оба reports также подтверждают sessions0/mappings0/ChildrenReleased/EditorPreserved.
Native327source/76binary fingerprints сверены после проверок.

**Overhead:** task-scoped BenchmarkDotNet0.15.8, DefaultJob, same build on/off;
Windows11 build26300.9711, AMD Ryzen9 9900X, .NET10.0.13 x64 RyuJIT. Dry4cases
проверил execution/setup, затем representative Idle.Disabled DefaultJob и final
4cases (idle и posted/layout/render fake-surface Update ×off/on). Setup/disposal,
initial layout и cached delegates вне benchmark body, MemoryDiagnoser включён.
Каждый benchmark возвращает результат Update; manual timing loops не добавлялись.

```powershell
dotnet add TestResults/AlloyInfrastructure/INF5/Overhead/Overhead.csproj package BenchmarkDotNet
& TestResults/AlloyInfrastructure/INF5/RunBenchmarks.ps1 # build, Dry, representative
dotnet TestResults/AlloyInfrastructure/INF5/Overhead/bin/Release/net10.0/Overhead.dll --filter '*' --noOverwrite --artifacts TestResults/AlloyInfrastructure/INF5/final-checks/bdn
```

| Workload | Disabled mean | Enabled mean | Enabled/disabled | Managed allocation/op |
| --- | --- | --- | --- | --- |
| Clean idle Update |9.530ns |60.524ns |6.35 |0B/0B |
| Posted callback +changed width +fake layout/render |107.4ns |352.8ns |3.29 |176B/176B |

Final means/error/stddev/GC columns сохранены в BDN GitHub/CSV reports; delta
около51ns/245ns относится только к этим uncontended headless workloads. Это
измерение opt-in overhead в новом build, не before/after INF2 comparison, реальный
UI idle CPU, GPU time, whole-frame throughput или performance budget acceptance.
Snapshot reads, enabled collector construction, native presentation и contention
отдельно не benchmarked. Выключенный путь не делает timing/collector allocation;
new process IDs/cached host delegate имеют construction cost, не включённый в BDN.

Ignored evidence: `TestResults/AlloyInfrastructure/INF5/RunFinal.ps1`,
`final-checks/summary.json` и TRX/build/BDN reports, `focused-final/`,
`RunPackageProbe.ps1`/`packages/summary.json`, `RunBenchmarks.ps1`/`benchmarks/`,
`CheckCompletion.ps1`/`completion.json`; native —
`TestResults/EngineSessions/inf5-final-native/summary.json` и viewport reports.
Проверены Markdown links/anchors/whitespace и fingerprints; staged0, пользовательское
изменение RichTextEditor.cs сохранено. Commit/push не выполнялись.

Полный INF5 остаётся частичным: window lifecycle до session creation/failed startup,
Hosting native command queue и resource projection не инструментированы; Vulkan
Resources counters не дублировались. Native Vulkan/validation/WSI, прежняя full
package/golden/native RichTextEditor matrix,32ENG1 headless и full Release solution
не повторялись. K3/K7/K8/VRAM/final alpha, engine ENG3 и отложенный RTE backlog
сохраняются. Scheduling/close policy в этом шаге не менялась. Далее bounded INF3
с explicit frame requests/idle-continuous policy и своим native/HUD proof.

## INF2: ограниченный dispatcher — 2026-10-18

Следующий согласованный UI шаг после INF1 выполнен: `UiSession` использует bounded
FIFO очередь и action budget, появился `InvokeAsync(Action, CancellationToken)`.
Принятые defaults/overloads/overflow/cancel/owner-inline/close semantics сохранены
в [единственном контракте INF2](PLAN.md#inf2-queue-и-dispatch-contract), краткий API
пример — в [Hosting README](../../TrueMoon.Alloy.Hosting/README.md#posted-work-и-awaitable-dispatch).
Старые constructor/Create signatures сохранены. Новый options overload validates
limits до attachment/transfer ownership; прямой Create — также до surface creation.

Acceptance/cancellation/close сериализованы одним gate. Pending cancellation
удаляет callback, освобождает capacity и не расходует Update budget. Cancellation
registrations освобождаются вне gate; task continuations асинхронны. При закрытии
ссылки на pending callbacks освобождаются, каждый task получает отдельную ошибку
с нужной причиной. Failed Dispose preflight guards сохраняют рабочую очередь;
принятый Dispose закрывает её до Root/surface cleanup. Root attachment generation
продолжает фильтровать устаревшие Element dispatch. Terminal graphics error также
faults session; обычная awaitable callback ошибка faults только task.

PropertyBinding явно объединяет latest-value notifications per connection;
overflow сбрасывает pending flag и сообщается source caller, позволяя повторить
notification. CollectionBinding и two-way canonical write semantics сохранены.
Произвольные UI commands/input cleanup не объединяются.

Новые regressions: **23dispatch +3property =26cases**, все на настоящих Alloy/
Argentis ProjectReference с portable fake surface. Матрица точных имён:

| Требование | Evidence: методы в TrueMoon.Alloy.Tests |
| --- | --- |
| Bounded self-posting, draw и соседняя session | `UiDispatchTests.SelfPosting_LeavesTimeForRenderingAndAnotherSession`; `DefaultBudget_BoundsTheOriginalTwentyThousandActionReproduction` — первый Update64callbacks вместо прежних20000 |
| FIFO/capacity/overflow и ownership limits | `UiDispatchTests.Capacity_RejectsOverflowAndRetainsFifoAcrossUpdates`; `InvalidLimits_DoNotTakeRootOrSurfaceOwnership` (4rows); `AwaitableOverflow_IsObservableAndDoesNotReplaceAcceptedWork` |
| Owner-inline/nested dispatch и observable worker errors | `UiDispatchTests.OwnerDispatch_RunsImmediatelyEvenWithFullQueueAndReturnsErrorsAsTasks`; `NestedOwnerDispatch_DoesNotWaitForAnotherUpdate`; `WorkerDispatch_CompletesOnOwnerAndReportsCallbackFailureWithoutSkippingNextCommand`; `PostError_PropagatesButRemainingCommandsCanBeRetried` |
| Cancel до/после acceptance/start, capacity/budget | `UiDispatchTests.PreCanceledDispatch_DoesNotUseCapacityEvenWhenFull`; `Cancellation_RemovesPendingCommandImmediatelyAndReleasesCapacity`; `Cancellation_AfterCallbackStartsDoesNotChangeItsResult`; `Cancellation_DoesNotConsumeUpdateBudgetOrReorderRemainingCommands` |
| Pending tasks/owned cleanup/guard retry | `UiDispatchTests.Disposal_ClosesQueueBeforeOwnedCleanupAndSettlesPendingTasks`; `FailedDisposalGuard_DoesNotCloseDispatch` |
| Terminal failure, owner и worker, original cause | `UiDispatchTests.TerminalCallbackFailure_FaultsSessionAndAllPendingTasks` (2rows) |
| Producer flood/accept versus close race | `UiDispatchTests.ConcurrentProducers_RespectCapacityWithoutLosingAcceptedCommands` — 32accepted/368rejected; `ConcurrentClose_SettlesEveryDispatchWithoutExecutingIt` (Dispose/fault, по1000tasks) |
| Property coalescing/rejected request/stale attachment | `PropertyBindingTests.NotificationFlood_CoalescesLatestValueWithoutConsumingTheCommandQueue` — 20000notifications/одно чтение; `RejectedSynchronization_CanBeRequestedAgainAfterOverflow`; `DelayedSynchronization_AfterTransferCannotOverwriteTheNewAttachment` |

Фактически выполнены Windows x64/SDK10.0.402/runtime10.0.13/net10.0/xUnit2:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --no-build --filter 'FullyQualifiedName~UiDispatchTests|FullyQualifiedName~PropertyBindingTests|FullyQualifiedName~CollectionBindingTests|FullyQualifiedName~TwoWayBindingTests|FullyQualifiedName~RenderingFailureTests' --logger trx --results-directory TestResults/AlloyInfrastructure/INF2/focused-reviewed --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF2/final-checks-reviewed/ui-Release --verbosity quiet
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF2/final-checks-reviewed/hosting-Release --verbosity quiet
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF2/final-checks-reviewed/solution-Debug --verbosity quiet
dotnet build TrueMoon.slnx --configuration Debug --no-incremental --verbosity quiet
& ManualTests/EngineSessionProbe/RunProbe.ps1 -RunDirectory TestResults/EngineSessions/inf2-reviewed-native -IncludeViewport -Scenarios @()
```

Focused **150/150**; UI **596/596 Debug и Release**, real Hosting assembly
**14/14 Debug/Release**. Full Debug **1408/1408**:
Core107/Cobalt179/generator91/Enerit126/generator114/Mithril94/UI596/Hosting14/engine87,
9TRX/failed0/skipped0. Release отдельно UI596/Hosting14; суммарно final11TRX/2018passed.
Nonincremental Debug build **0errors/1211warnings**, предупреждения не подавлялись.

Native **2/2 bounded ENG2 viewport smoke**: Debug apphost и published framework-
dependent Release без RID. Каждый14scenarios/25child launches/20Start-Stop,
actual GL readback/counter, resize16–1920, zero-size suspend/resume, slow UI,
crash/EOF, first-frame cancel/15s deadline и native close drain. Reports:
ActiveUiSessions0/Mappings0/ChildrenReleased=true/EditorPreserved=true;
source fingerprints325 и binary76 сверены после всех запусков. Это functional
integration, не idle/frame-time performance acceptance.

Ignored evidence: `TestResults/AlloyInfrastructure/INF2/RunFinal.ps1`,
`final-checks-reviewed/summary.json`, TRX/build logs, `focused-reviewed/`,
`CheckCompletion.ps1`/`completion.json`; native reports/source/binary hashes —
`TestResults/EngineSessions/inf2-reviewed-native/summary.json`. Первый focused
run147cases был до трёх дополнительных regressions, последующий150cases и первый
full/native pass предшествовали финальному исправлению повторного использования
exception; они сохранены отдельно, final acceptance относится к reviewed paths.
Исходная diagnostic replay с20000callbacks относится к INF0/INF1 истории;
новый default-budget regression непосредственно проверяет64callbacks.

Проверены локальные Markdown links/anchors и whitespace. Пользовательское изменение
RichTextEditor.cs сохранено; staging/commit/push в этом шаге не выполнялись.
Полный Release solution,32ENG1 headless native cases, packages/golden/native RTE,
physical DPI/K7/K8/VRAM/final alpha не повторялись/не закрывались. Hosting owner-loop
commands здесь не ограничивались, новые wake/idle/frame policies не вводились.
Action budget не прерывает один медленный/рекурсивный owner-inline callback.
Следующий UI шаг: минимум INF5 diagnostics, затем INF3 scheduling; engine ENG3 и
отложенный RTE backlog сохраняются.

## Отложенный план RichTextEditor — 2026-10-17

По запросу пользователя обсуждённые улучшения сохранены в отдельном
[RICH_TEXT_EDITOR_PLAN.md](RICH_TEXT_EDITOR_PLAN.md): RTE0 исходная сверка,
RTE1 editing/history, RTE2 caret/viewport, RTE3 formatting/commands,
RTE4 codec/rich clipboard, RTE5 paragraphs/search, RTE6 measurements,
RTE7 IME/bidi/accessibility. Все этапы запланированы и отложены до дальнейшего
развития UI. API names и использование RichTextKit TextDocument остаются
предложениями для сверки, а не принятыми изменениями текущего API.

UI PLAN/STATUS/API guide и индекс документации ссылаются на единственный детальный
план; общий roadmap содержит ссылку без дублирования задач. Следующий code шаг
остаётся ENG1, межмодульные блокеры и readiness не изменились. В этом шаге
implementation/build/tests/native/package checks не выполнялись; предыдущие
результаты2026-10-17 сохранены со своей датой.

Документационная проверка:16Markdown documents, relative links/anchors,
fences/whitespace/conflicts/NUL и наличие восьми этапов RTE0–RTE7 прошли;
scoped git diff --check чистый с Windows CR-at-EOL policy. Существующие10staged
entries сохранены; новый план не staged. Отчёт ignored:
TestResults/RichTextEditor/plan-validation.json. Первый запуск вспомогательного
checker не определил PSScriptRoot в dynamic scriptblock; после исправления
переиспользуется только Markdown-часть проверки с явно заданным workspace.

## RichTextEditor — 2026-10-17

По запросу пользователя перед headless ENG1 реализован отдельный UI control
поверх Topten.RichTextKit0.6.170. [Контракт PA7a](PLAN.md#pa7a-richtexteditor-перед-eng1--2026-10-17),
[API/options/fonts/binding](RICH_TEXT_EDITOR.md),
[manual demo](../../ManualTests/RichTextEditorTest/README.md).
Это расширение не закрывает весь PA7/beta, UI alpha или engine этапы.

### Реализация и ownership

- Argentis: immutable RichTextDocument/Run/Style/EditorOptions, LF/valid UTF-16,
  bindable Document/Text/Options, multiline editor, grapheme selection/navigation,
  plain clipboard, formatting selection/insertion, bounded undo/redo, read-only,
  wrap/alignment/tab/selection color и обычные Element font/color/padding.
  Новые optional rich-layout/drawing capabilities не меняют базовые interfaces.
  Argentis не получил зависимости от Skia/RichTextKit.
- Rendering.Skia: per-paragraph TextBlock adapter с UTF-16/code-point mapping,
  caret/visual line metrics, selection painting и одним layout для hit testing/
  rendering. Owner-thread/surface checks; layouts освобождаются при reflow/detach/
  dispose. Один adapter используется raster/OpenGL/Vulkan.
- SkiaFontCatalog.LoadFaces регистрирует реальные normal/bold/italic variants;
  прежний Load сохранён. Explicit catalogs используют snapshot bytes и U+FFFD
  для missing glyph без system fallback. Synthetic bold из Regular не обещается.
  RichTextKit содержит process-wide native shaper caches: adapter повторно
  использует face identity, а не создаёт retained shaper при каждом input/session.
  Session Dispose не объявлен очисткой глобальных third-party caches.
- Silk key mapping дополнен; UiSession перед Tab traversal даёт focused control
  обработать Tab. Editor вставляет4spaces при AcceptsTab; Shift+Tab/read-only
  сохраняют traversal. Toolbar — отдельные Button/CheckBox в demo, не часть editor.
- Independent App/package и direct-renderer consumers теперь используют rich
  text; проверяется транзитивная доставка Topten/HarfBuzz/native assets.
  Packaged Cobalt example уточнён до существующего App.Builder(_ => {}) API.

### Фактические проверки

Windows x64/net10.0/SDK10.0.402, xUnit2.9.3/VSTest, SkiaSharp4.153.1.
Пользовательские central package версии сохранены. Own headless suites не повторялись.

| Проверка | Результат | Артефакты внутри ignored TestResults |
| --- | --- | --- |
| UI suite Debug |563passed/0failed/0skipped;31новый RichTextEditor case | RichTextEditor/verification/ui-Debug.trx и ui-Debug.stdout.log |
| UI suite Release |563passed/0failed/0skipped | RichTextEditor/verification/ui-Release.trx и ui-Release.stdout.log |
| Full solution nonincremental Debug build |0errors/1200warnings, exit0; не full-solution tests | RichTextEditor/verification/solution-debug.stdout.log, summary.json |
| Rich editor native demo |6/6:Debug и published Release ×raster/OpenGL/Vulkan; format/edit/undo/redo/options/scroll/cleanup | RichTextEditor/smoke-final/summary.json,6reports, initial/final raster PNG и process logs |
| Independent packages |10fresh nupkgs,36App +4direct runtime processes; Cobalt/DI/DI без analyzer, Debug/Release ×build/publish без RID | AlloyPackages/richtext-20261017/summary.json; version0.2.2.7-alpha.ui.20261017144524509 |
| Negative analyzer control |Ожидаемый build exit1/CS0246; в passing runtime count не включён | В том же package summary/logs |
| Прежний Settings read-only golden |360/360,180/configuration; validation0errors/0warnings including teardown, source fixtures unchanged | AlloyGolden/richtext-20261017/summary.json, Debug/Release/report.json/logs/PNG |

Package summary:67commands,266source fingerprints и265evidence entries; финальное
сравнение source/package/analyzer/native/font fingerprints прошло. Пакеты не
публиковались. Новый rich editor не добавлен в прежние Settings golden fixtures:
он имеет отдельные real-raster pixel tests и6native demo cases.

Команды из src:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --logger "trx;LogFileName=ui-Debug.trx" --results-directory TestResults/RichTextEditor/verification --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Release --logger "trx;LogFileName=ui-Release.trx" --results-directory TestResults/RichTextEditor/verification --verbosity quiet
dotnet build TrueMoon.slnx --configuration Debug --no-incremental --verbosity quiet
pwsh -NoProfile -File ManualTests/RichTextEditorTest/RunSmoke.ps1 -RunDirectory E:/source/my/TrueMoon/src/TestResults/RichTextEditor/smoke-final
pwsh -NoProfile -File ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 -RunDirectory E:/source/my/TrueMoon/src/TestResults/AlloyPackages/richtext-20261017
pwsh -NoProfile -File ManualTests/AlloyVulkanTest/RunSettingsGolden.ps1 -OutputDirectory E:/source/my/TrueMoon/src/TestResults/AlloyGolden/richtext-20261017 -ValidationLayerPath E:/source/my/TrueMoon/src/TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin
```

Регрессии проверяют rich runs/history/insertion style, invalid Unicode/options,
graphemes/empty paragraphs, property observer/binding consistency, clipboard failure,
read-only/disabled, Tab/keyboard/pointer capture/focus, reflow/wheel, real colored
pixels/static redraw, thread/surface checks, detach/reattach/disposal и shared face
identity across catalogs/sessions. Например:
Formatting_ChangesOnlySelectionAndUndoRestoresRunsAndSelection,
Options_EnterAndKeyboardFormattingUseTheSameDocumentHistory,
WordWrapAndResize_ChangeVisualLinesWithoutChangingDocumentOrSelection,
NativePainting_UsesRichColorsAndHasNoStaticRedraw,
RichFontMapper_ReusesProcessShapingFaceAcrossCatalogsAndSurfaceDisposal.

### Failures и границы вывода

Первый focused run18passed/5failed: найден и исправлен реальный caret reveal defect
при wrap/resize; остальные failures — ошибочные exact exception expectations,
UTF-16 InlineData metadata и отсутствие UiSession.Update в incoming binding test.
Следующий21passed/3failed уточнил property validator exception type. Последующий
compile failure в test helper (Elements вместо Items) исправлен. Focused финал
30/30; затем добавлен shared-shaper-face regression и выполнены полные563/563 в
обеих configurations. Initial demo compile failure App.Builder() исправлен до
App.Builder(_ => {}), финальная demo matrix6/6. Исходные logs сохранены.

Initial raster PNG визуально проверен: padded multiline editor, colored text,
italic/underline, независимые toolbar/options. Scripted input не доказывает весь
physical keyboard/mouse/clipboard/IME путь. Полная bidi caret affinity, IME/
accessibility, rich clipboard, RTF/HTML, lists/tables и long memory/VRAM trends
вне scope; наличие emoji grapheme navigation не доказывает каждый emoji glyph.
K3/K7/K8/VRAM/final alpha прежние. Следующий общий code шаг — ENG1; engine code
и собственные engine проверки этим расширением не созданы.

Документация:15Markdown files/452local links/135anchors, fences/whitespace/
conflict/NUL checks прошли. Финальная повторная сверка266source +265evidence
fingerprints прошла; git diff --check с Windows CR-at-EOL policy чистый,
staged entries0. Артефакт: ignored RichTextEditor/completion.json.
Первый вариант checker ошибочно отключил CRLF normalization без cr-at-eol и
пометил CR в пользовательском Directory.Packages.props как trailing whitespace;
исправлена только настройка проверки, package файл не менялся.
Rider connection на финальном docs этапе вернул HTTP502; read-only сверка
завершена резервным терминалом. Уже завершённые runtime checks не повторялись.

## UI package/Hosting quality — 2026-10-15

Выполнен согласованный5.4/5.5 scope после headless quality. Production fix:
`UsePresentation` регистрировал HostedUiDispatcher через constructor registration,
но Hosting не генерирует Cobalt resolvers. Новый independent Cobalt OpenGL consumer
воспроизвёл `No generated resolver for HostedUiDispatcher` в App.Build, до GPU startup.
Регистрация заменена `Singleton<HostedUiDispatcher>(_ => new HostedUiDispatcher())`;
новой зависимости Hosting→Cobalt и изменений dispatcher ownership нет.

Consumer явно регистрирует `Singleton<ConsumerModel>().Transient<ConsumerView>()`:
generic UsePresentation внутри пакета сам по себе не делает concrete consumer
constructor graph видимым source generator. Один consumer binary запускается на
Cobalt/DI; отдельный variant компилируется с EnableCobaltGenerator=false и работает
на DI без generated graph. Compile-time registration type, module initializer и
consumer Model/View resolvers подтверждают фактическую compilation bundled analyzer.
Analyzer DLL/CodeAnalysis отсутствуют в runtime output; standalone generator nupkg
не создаётся (producer IsPackable=false учитывается).

Runner сохраняет exact commands/PIDs/exit codes, stdout/stderr, case deadlines
(pack/build/restore180s, runtime45s), завершает только own launched process trees.
Доставляются собственные Noto Sans/Symbols и OFL; explicit SkiaFontCatalog передан
все backend/Hosting overloads и direct renderer. Catalog Load валидирует fonts
через native Skia до App.Build; Build проверяется на отсутствие sessions/bindings.
Render/update, layout, two-way binding, theme/posted update, nonblank raster/PNG,
native LoadedPath, сохранение модели и отсутствие sessions/subscriptions после
Stop/Dispose проверены. Model singleton без aliases получает1Dispose; равенство
alias disposal counts providers не заявляется.

### Команды и итоговый package scope

```powershell
pwsh -NoProfile -File ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 `
  -RunDirectory E:/source/my/TrueMoon/src/TestResults/AlloyPackages/quality-20261015-final
```

Final `summary.json`: Completed=true/Failure=null, version
`0.2.2.7-alpha.ui.20261015171322569`,67commands,263source fingerprints и265evidence
fingerprints. Windows NT10.0.26300.0/x64, SDK10.0.402/runtime10.0.13/net10.0,
framework-dependent без RID. **10nupkgs**, matching producer/package runtime/analyzer
и native hashes; isolated TrueMoon source/cache; **36App +4direct renderer processes**.
Generated Cobalt/DI и DI-only ×Debug/Release ×build/publish ×Raster/OpenGL/Vulkan
прошли. Direct renderer имеет только3local UI runtime packages без App/Hosting/
Core/Contracts/platform;4raster processes прошли. Всего6successful consumer builds
и6publishes, каждый без compiler warnings/errors. Negative control без analyzer
и с compile-time generated reference завершился ожидаемым **CS0246/exit1**; в40runtime
passing cases не включён. Финальные source/nupkg/copied source/generated/native/font
hashes совпали;12raster PNG сохранены. Source code и packaged docs после final run
не менялись; дальнейшие правки planning/status документов в producer inputs не входят.

Pack logs:750warning entries (не unique defects):CS1591=687, nullable
CS8602/03/04/18/25/29=59,CS9113=2,NU5100=1,RS1041=1. NU5100 относится к native DLL
вне managed lib; net10 Cobalt analyzer требует .NET10 compiler. Warnings сохранены,
NoWarn не добавлялся; общий warnings policy/release readiness этим run не закрыты.

### Регрессии и read-only golden

Точные args/exit codes/TRX находятся в
`TestResults/AlloyPackages/verification-20261015-171053691/summary.json`.
Запуск для каждого project и каждой Debug/Release configuration:

```powershell
foreach ($project in @('TrueMoon.Alloy.Tests', 'TrueMoon.Tests', 'TrueMoon.Cobalt.Tests', 'TrueMoon.Cobalt.Generator.Tests')) {
  foreach ($configuration in @('Debug', 'Release')) {
    dotnet test "$project/$project.csproj" --configuration $configuration `
      --logger "trx;LogFileName=$project-$configuration.trx" `
      --results-directory TestResults/AlloyPackages/verification-20261015-171053691 --verbosity quiet
  }
}
```

UI **532**, Core **107**, Cobalt runtime **179**, generator **91** passed отдельно в
каждой configuration;8TRX/**1818passed/0failed/0skipped**, все exit0. Это выбранные
module regressions, не full-solution tests. Production code между этим run и final
package run не менялся; финальные дополнительные harness checks относятся к copied
source fingerprints и raster pixels.

```powershell
pwsh -NoProfile -File ManualTests/AlloyVulkanTest/RunSettingsGolden.ps1 `
  -OutputDirectory E:/source/my/TrueMoon/src/TestResults/AlloyGolden/quality-20261015 `
  -ValidationLayerPath E:/source/my/TrueMoon/src/TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin
```

Debug build и Release publish/probe exit0: **360/360** full comparisons,
180/configuration, fixtures unchanged; ValidationPassedIncludingTeardown=true в
обоих reports. NVIDIA RTX5070Ti/OpenGL3.3/NVIDIA617.42; прежние fonts,30reference PNG,
3logical scales,40-step Settings script и tolerances сохранены. Не physical DPI
transitions и не WSI soak. Это отдельный source consumer proof, а не пакетный run.

### Сохранённые промежуточные failures

- `quality-20261015-a`: consumer build прошёл, runner ожидал неверное имя generated
  resolver file. Проверка заменена на фактический encoded filename pattern.
- `quality-20261015-b`: Cobalt raster прошёл; Cobalt OpenGL/App.Build воспроизвёл
  missing HostedUiDispatcher resolver. Runtime defect исправлен explicit factory.
- `quality-20261015-c`:36+4cases и negative control прошли после fix. Затем добавлены
  final copied-source fingerprints/nonblank raster check и документы; final run
  выполнен из нового feed/cache/version, старые evidence не перезаписаны.

Full solution build, Enerit/Mithril suites, performance, physical DPI/K3,
K7/lifecycle long soak, real loss/K8, VRAM и final alpha matrix здесь не выполнялись.
NVIDIA workaround search остаётся остановлен; driver/Windows settings не менялись.
Пакеты не публиковались. Следующий выбор — доступная UI acceptance на подготовленном
окружении либо отдельно согласованный bounded ENG0; engine/PA1–PA10 не начинаются
автоматически. Общая quality matrix обновлена с сохранением этих ограничений.

Итоговая независимая сверка `final-verification.json`:40package processes,
1818unit passes,360golden comparisons;263source +265evidence fingerprints совпали.
11изменённых Markdown documents/375local links/117heading links:0issues,
fences/conflict markers/NUL/replacement characters проверены;git diff --check
passed, staged changes0. Это validation итоговых artifacts/docs, не новый suite run.

## Package и независимый UI consumer — 2026-10-11

Выполнена подготовка поставки5.4/5.5. Новый `ManualTests/AlloyPackageConsumer` не включён в solution, имеет собственные Directory.Build.props/targets/Directory.Packages.props и только PackageReference на Hosting/App/Microsoft DI adapter. Его собственные model/view проверяют layout, двухстороннюю binding, смену theme, posted update, static raster redraw, сохранение модели, tree/subscription/session registry cleanup и App startup/shutdown/disposal. ProjectReference/compile-link library sources отсутствуют. Скрипт копирует consumer в новый ignored run, пакует source graph, проверяет local package origin в isolated cache и запускает native cases последовательно.

Первый `first-consumer` run: pack/restore/build/publish Debug exit0, но extended native Skia **не доставлена** в consumer output транзитивно через Hosting. Старый contentFiles/copy-to-output и успешные ProjectReference consumers не являлись доказательством transitive NuGet delivery. Исправление renderer: DLL в nupkg `nativeAssets/win-x64/`, canonical `build/TrueMoon.Alloy.Rendering.Skia.targets` с None/TargetPath/PreserveNewest для build/publish и `buildTransitive` forwarder. Runtime output остаётся `truemoon-native/win-x64/libSkiaSharp.dll`, loader/ABI/production ownership не меняются. Первый `transitive-fix` packaging run дополнительно выявил SDK RecursiveDir: folder PackagePath создавал build/build и buildTransitive/buildTransitive; явные PackagePath filenames исправили layout. Эти failures сохранены, не скрыты последующим успехом. Canonical sibling import — обязательный package contract, отсутствие targets приводит к build failure. Custom Copy targets/NoWarn/cache/driver workaround не добавлялись.

В Hosting/Rendering.Skia nupkg добавлены самостоятельные `PACKAGE.md` и descriptions: подключение, controls/binding, backend choice, thread/resource ownership, migration и deployment ограничения. README в nuspec и наличие файлов в окончательных archives сверены. Root package version не изменена; локальные probe версии задаются CLI. Alpha/NuGet публикации нет.

**Финальный текущий run:** Windows x64, .NET SDK10.0.401, net10.0, framework-dependent без RID, Microsoft DI adapter. Команда из src:

```powershell
pwsh -NoProfile -File ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1 `
  -RunDirectory E:/source/my/TrueMoon/src/TestResults/AlloyPackages/final-contract
```

- Probe package version `0.2.2.7-alpha.consumer.20261011065747061`;11packages собраны,10TrueMoon runtime packages восстановлены именно из local feed в isolated cache. Analyzer package входит в pack graph, но не в restored runtime graph; его delivery/исполнение не проверяются этим Microsoft DI UI consumer.
- Transitive consumer: Debug/Release build и publish — exit0,0warnings/0errors. **12/12 отдельных процессов passed**:3backends ×2configurations ×2output kinds; raster6script steps +PNG, OpenGL/Vulkan20presented frames каждый. Skia не инициализируется на App configuration/Build, после render загружается только output DLL; Vulkan interop ABI проверен. App stop/disposal выполняется после window completion либо owner-thread raster disposal; tree/binding/registry cleanup и сохранение модели подтверждены.
- Direct renderer consumer: только Rendering.Skia PackageReference; dependency graph без Hosting/App/Core/Contracts/window platform. Debug/Release build и publish exit0/0warnings/0errors; **4/4 build/publish raster процессов passed**, загружена output DLL. Это дополнительная проверка прямого package hook и независимого runtime пути.
- SHA-256 native DLL во всех8build/publish output совпал с source: `96525E8EFC1E3BB4B9C64000307D4D11C378FEDAEEB7C1E62D518EF84CDD1ABE`.
- 11pack logs сохраняют **780warning entries**: CS1591=715, CS8602=3, CS8603=35, CS8604=3, CS8618=15, CS8625=1, CS8629=2, CS9113=2, NU5100=1, NU5128=2, RS1041=1. NU5100 относится к native DLL вне managed lib; NU5128/RS1041 — Cobalt generator. Не объявляется zero-warning production pack или закрытие COB4.
- Artifacts: ignored `TestResults/AlloyPackages/final-contract` — summary,245input fingerprints,11nupkg SHA-256, local cache/source metadata, project.assets.json и imports, copied consumer source, Debug/Release output/publish,12JSON reports/4PNG, direct source/output, logs. Предыдущие `initial`, `first-consumer`, `transitive-fix`, `targets-layout-fix`, `final-consumer` сохранены с их собственной областью/версией; только `final-contract` соответствует окончательному обязательному forwarder import.

**Границы:** unit/full solution tests и исходный ProjectReference manual regression не запускались отдельными командами в этом шаге; Release pack builds source dependency graph. Vulkan validation, HUD/полная Settings comparison, full golden/fixed fonts, physical DPI/chrome, controlled/real loss, long lifecycle/VRAM/driver resources не проверялись.4consumer builds/4publishes и16process smokes — проверки поставки, не полный K1–K9 проход. Self-contained/single-file/trimming/AOT/ARM64/другие OS и Core5/COB4 independent headless/analyzer scope открыты. Внешний NVIDIA K7 блокер и решение отложить app-side workaround сохраняются. Следующий независимый UI шаг — fixed-font goldenK2/K4.

## Дальнейшие UI задачи и внешний K7 блокер — 2026-10-10

По решению пользователя текущий NVIDIA GDI defect пока учитывается как внешний блокер, нерешённый со стороны TrueMoon. Дальнейший поиск app-side workaround прекращён; это не утверждение о всех NVIDIA drivers и не отмена K7/alpha acceptance. Private/handles growth сохраняется как отдельная неопределённость. Возврат к полному K7 требует supported driver/ICD решения либо отдельно согласованной и полностью проверенной alternate GPU configuration; raw AMD evidence не заменяет full UI проверку.

Сверены планы, package metadata и текущие consumers. AlloyTest/AlloyVulkanTest используют ProjectReference. Rendering.Skia включает custom native DLL через contentFiles/PackageCopyToOutput, но отдельный package consumer ещё не проверен. Fixed-font assets/full golden fixtures отсутствуют, SkiaDrawingContext загружает системный typeface через SKTypeface.FromFamilyName. Поэтому ближайшая независимая задача — подготовка поставки5.4/5.5: локальный feed, отдельный net10.0 consumer только с PackageReference, transitive/native build/publish доставка, raster/OpenGL/Vulkan и App startup/shutdown Debug/Release, документация подключения/ownership. Следом — K2/K4 fixed fonts и полные golden fixtures. Подготовка пакетов не разрешает публикацию alpha; physical DPI/4.9 matrix, real loss, VRAM и итоговый K1–K9 сохраняются, PA1/PA2 остаются после alpha.

В этом шаге выполнены только чтение исходников/планов и правки документации. Новых build, test, publish или native results нет; предыдущие WSI/dispatcher результаты сохраняют свою дату и область вывода.

---

# TrueMoon.Alloy: состояние реализации и точка продолжения

Дата последней работы: **2026-10-09** — реализован Windows DPI contract4.9d/K3 и выполнены текущие build/tests/GPU/publish. **12/12 focused DPI, 463/463 UI, non-incremental solution build0errors/1341warnings, оба Release publish exit0, regression32/32.** На доступном native DPI144 теперь UiScale1.5. Итоговый alpha проход не завершён: физические100/200% и переходы между разными DPI ещё не проверены.

Исторический запуск **2026-10-08**: **21/21 focused chrome**, **451/451 UI**, **0 ошибок / 1341 предупреждение** при non-incremental solution build, оба Release publish exit0. Тогда physical input, Snap bar, desktop alpha и regression20/20 прошли отдельно в Debug/published Release; validation0/0, hooks0. Эти результаты не заменяют текущие проверки DPI ниже.

## 4.9d / K3: native Windows DPI — реализация и запуск 2026-10-09

**Изменения реализации.** [SilkWindowHost](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs) создаёт HWND в scoped per-monitor-v2 thread context с восстановлением caller context; размеры создания/Resize — логические96-DPI единицы. UiViewport сохраняет физические framebuffer dimensions и получает Scale=GetDpiForWindow/96 вместо framebuffer/client ratio. Mouse coordinates нормализуются один раз, wheel delta сохраняется. Raw NativeWindow.Size/Position остаются физическими. Первоначальный resize выполняется до показа окна. Process-wide DPI settings новый adapter не изменяет.

Новые [WindowPixelScale](../../TrueMoon.Alloy.Platform.Silk/WindowPixelScale.cs) и [Win32WindowDpi](../../TrueMoon.Alloy.Platform.Silk/Win32WindowDpi.cs) вычисляют размеры и обслуживают WM_GETDPISCALEDSIZE: logical client сохраняется, standard frame добавляется через AdjustWindowRectExForDpi, WM_DPICHANGED rectangle применяет GLFW. DPI subclass/GC root и borrowed HWND имеют owner-thread cleanup; ошибки callbacks откладываются до managed loop. Viewport/Resize/Run защищены от DPI virtualization caller context.

[Win32WindowChrome](../../TrueMoon.Alloy.Platform.Silk/Win32WindowChrome.cs) использует текущий HWND DPI для caption input/menu и track limits; minimum округляется вверх, maximum вниз. Snapshot с прежним размером/Scale не участвует в caption hit testing, при DPI message map/pending input сбрасываются, native maximize capture отменяется. [HostedUiWindow](../../TrueMoon.Alloy.Hosting/HostedUiWindow.cs) синхронизирует viewport/layout/regions до input при изменении размера/Scale. UI tree/model сохраняются. Public API, пакеты, native Skia ABI, net10.0/xUnit и K1–K9 не менялись; уточнение контракта явно внесено в PLAN и README.

**Новые проверки и адаптация probes.** [WindowDpiTests](../../TrueMoon.Alloy.Tests/WindowDpiTests.cs) compile-link только pure coordinate helper, без новой зависимости UI tests на Platform.Silk. [WindowDpiProbe](../../ManualTests/AlloyVulkanTest/WindowDpiProbe.cs), `--window-dpi --dpi-output <JSON>`, проверяет native/session Scale, logical resize, limits, exactly-once client click, focus/selection, доступные мониторы и cleanup. Directed WM_GETDPISCALEDSIZE96/144/192 записывается отдельно от physical DPI transitions. Отдельно проверен DPI-unaware caller: HWND per-monitor-v2, exact viewport/resize, восстановленный thread context и hooks0.

Chrome/Snap probes переводят logical hit targets в physical pixels; raw client edges и hover dismissal уже physical и не масштабируются повторно. Win+Z detector учитывает native right edge, hover остаётся привязан к custom maximize button. Settings HUD перед вводом синхронизирует viewport, использует logical host Resize и масштабирует координаты readback. ProbeWindow пропускает presentation/export при empty viewport после minimize.

**Фактически выполненные проверки текущего кода.** SDK10.0.401, net10.0, xUnit2.9.3/VSTest. Native процессы выполнялись последовательно, validation layer manifest передавался через process VK_LAYER_PATH:

- Focused: `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter FullyQualifiedName~WindowDpiTests --logger "trx;LogFileName=dpi-focused.trx" --results-directory TestResults/AlloyDpi -v:q` — **Passed12/Failed0/Skipped0**. Вся UI suite, тот же project с `--no-build --no-restore`, dpi-ui.trx — **Passed463/Failed0/Skipped0**. Это UI suite, не все solution tests.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental -v:q` — **0errors/1341warnings**. `dotnet publish` обоих manual projects с `-c Release --no-restore` в publish-backends/publish-standalone — exit0. Последний solution build/backend publish выполнен после исправления HUD probe.
- Debug/published Release `--window-dpi --validation` — по **12samples**, native DPI144/Scale1.5, logical600×400→physical900×600, оба backend ×3appearance modes ×standard/custom frame. Logical resize/input, fractional limits, caption hit, retained focus/selection, minimize/restore и hooks0/validation0/0 прошли. По **36directed scaled-size requests**, **1monitor**, **0physical DPI transitions**, unavailable96/192. Преобразования100/200% в unit/directed probes не выдаются за физический проход.
- Debug/published Release `--window-chrome --validation` — по **8windows/116directed hits**, negative coordinates, all resize codes, stale geometry, ceil/floor limits, exact logical resize, bounded/unbounded maximize/work area, owner/disposed guards. Hosting title/queued commands и title-factory failure прошли для GL/Vulkan, registry/hooks0. `--window-snap --validation` — по **8cases** hover/click/cancel/outside release/disabled/keyboard/menu/double-click/lifetime, validation0/0. Directed input не объявляется physical input.
- Debug/published Release `--window-appearance --custom-chrome --native-snap --validation` — по **6cases/80samples/240RGB/48native per-pixel targets**; без custom chrome — по **12cases/160samples/480RGB/96targets** с decorated/borderless. Все Matches=true, source checks и released resources, hooks0/0, validation0/0. Resize/forced paint/minimize-zero-size-restore проходят на двух desktop backgrounds. Это desktop alpha evidence при150%, не fixed-font golden.
- Final `run-regression.ps1` плюс `-RepairFlagCases`: **32/32 actual cases** — все перечисленные DPI/chrome/Snap/alpha/compare/HUD/controlled failure probes и16standalone smoke (Debug/Release ×GL/Vulkan ×ordinary/custom/per-pixel/opacity). Shared comparison:3scales×3backend,40steps/29draws; HUD по90compositions/36UI draws/2sessions/5readbacks. Failure/recreate проверяет terminal injection, borrowed lease, registry/errors/Completion и новые окна, physical device/context loss не индуцируется. Standalone по40frames, disposal/validation0/0; нерегулярный прежний Name mismatch этим успешным прогоном не объявляется исправленным.
- Debug `--window-snap-input --validation --capture-snap --snap-output TestResults/AlloyDpi/debug-input.json` — **6cases/150checks**, failed0, Failure=null, SettingsUnchanged=true, hooks0/0, native DPI144/UiScale1.5. Physical drag/resize, editor exclusion/focus, exactly-once maximize/work area, drag restore/double-click, caption right-click menu, edge/4corner Snap, hover и Win+Z после каждого этапа прошли. По6skipped physical Alt+Space: global PowerToys.PowerLauncher interception. Все12 Debug hover/keyboard context PNG визуально сверены: настоящая Shell grid, Win+Z с цифровыми подсказками. Numeric target HWND не выдаётся за полные flyout bounds. Настройки Windows/PowerToys не менялись, injected keys/buttons и курсор восстановлены.

- Published Release тот же `--window-snap-input --validation --capture-snap --snap-output TestResults/AlloyDpi/release-input.json` — также **6cases/150checks**, failed0,6skipped Alt+Space, Failure=null, SettingsUnchanged=true, hooks0/0, native DPI144/UiScale1.5, validation0/0. Все12 Release hover/keyboard context PNG визуально сверены; вместе с Debug **24PNG** подтвердили настоящую Shell grid/Win+Z. Snap bar этим запуском не проверяется.

Артефакты текущего запуска: ignored `TestResults/AlloyDpi` — focused/UI TRX, solution-build/publish logs, debug/release-{dpi,chrome,snap,alpha,decorated-alpha,compare,hud,failure} logs/JSON, app smoke logs, regression.json и repair log, debug/release input JSON/PNG. regression.json после repair содержит32exit0 и отдельные правильные Arguments у10повторённых cases; scope каждой проверки подтверждён её собственным log/report, одного exit0 недостаточно.

Финальная независимая сверка `verify-docs.ps1` прошла:5Markdown/14source files,223local links, fences/whitespace/conflicts/NUL; TRX12/463 без failed/error/aborted, все текущие DPI/input/alpha JSON counts и32unique exit0 cases с проверкой actual scope10повторённых probes. Scoped git diff --check прошёл. Рабочее дерево:92entries(39modified/53untracked),0staged/0conflicts, против88(39/49) в начале этапа. Четыре новых source files автоматически добавлялись IDE в index; убрано только их staging, рабочие файлы и прежние изменения сохранены. Native probe процессов после завершения нет.

**Промежуточные неуспехи и исправления.** Probe изначально пытался присвоить read-only selection, затем настроен через keyboard input. Empty viewport при minimize обнажил export до первого render: helper теперь пропускает presentation. При переводе awareness scope в allocation-free struct исправлены constructor visibility/default conditional. Дополнительный unit test сначала использовал несуществующий TextBox constructor, заменён на Value initializer. Первый physical Win+Z detector искал меню под custom button: PNG показал реально открытый flyout справа; поиск keyboard target исправлен, финальные Debug/Release matrix прошли. Общий PowerShell runner склеивал single-argument flags с --validation:5types×2configuration тогда запускали default smoke и не считаются соответствующей evidence; аргументы исправлены, все10cases повторены. Настоящий HUD check затем обнаружил logical/physical readback mismatch, исправленный в helper; final Debug/Release HUD прошёл. Ни один промежуточный failure не считается passed.

**Оставшиеся блокеры и следующий конкретный шаг.** Доступна Windows11 build26300/NVIDIA RTX5070Ti, один монитор с DPI144(150%). Native contract реализован и проверен на нём; **полный K3/4.9d ещё не закрыт**. Следующий шаг — physical100/200% и перенос окна между мониторами с разными DPI (туда/обратно, GL/Vulkan ×3modes ×standard/custom): logical size/focus/selection/capture, fresh regions/input, desktop alpha, minimize/restore/cleanup. Использовать подготовленное окружение, не менять пользовательские Windows settings. Затем оставшаяся settings off/Aero Shake/physical cancel matrix4.9, fixed-font golden, long lifecycle/VRAM, real loss и consumer evidence. Текущий запуск не повторяет Snap bar proof2026-10-08 и старые4.9b opacity/legacy capture failures.

| Требование | Свидетельство текущего запуска |
| --- | --- |
| Native Scale и logical client100/150/200% | WindowDpiTests.Scale_UsesNativeDpiEvenWhenFramebufferEqualsClient —3cases; WindowDpiProbe.Run —12samples/configuration только physical150% |
| Input/hit targets и negative capture coordinates | WindowDpiTests.Pointer_PreservesLogicalHitTargetsAndNegativeCapturedCoordinates —3cases; client click/native Snap input на150% |
| Ceil min/floor max/nearest resize | WindowDpiTests.Limits_FractionalSizesRoundInward_ResizeRoundsNearest —3cases; native fractional limits150% |
| Logical size при переходе | WindowDpiTests.Transition_ResizesPhysicalClientAndRetainsLogicalSize; directed scaled-size36/configuration; physical переход не проверен |
| Focus/selection при смене только Scale | WindowDpiTests.Session_DpiChangeWithoutPixelResizeRetainsFocusAndSelection; native resize retained editor150% |
| Invalid/overflow values | WindowDpiTests.InvalidDpiAndUnrepresentableDimensionsAreRejected |

Записи сверки и планирования ниже сделаны до реализации этого этапа; их фразы «следующий шаг — определить DPI contract» являются историческими. Актуальные сводка и точка продолжения обновлены ниже.

## Планирование UI после alpha — 2026-10-09

По запросу пользователя предложения добавлены в [план развития UI после alpha](PLAN.md#развитие-ui-после-alpha). Согласованы цель beta на одном используемом редакторе настроек/ресурсов, приоритет контролов/форм/диагностики, общий overlays/commands механизм и направления больших данных, текста/accessibility, оформления, Vulkan/HUD и производительности. Пункты PA1–PA10 имеют статус **запланировано**; конкретные API, сроки и критерии отдельных расширений уточняются при начале работ.

**Изменения:** только PLAN/STATUS; добавлены порядок, архитектурные ориентиры и планируемые критерии beta. Требования alpha, net10.0/xUnit и её K1–K9 сохраняются; новые механизмы этим изменением не реализованы.

**Проверки:** прочитаны оба актуальных документа и VCS status; после правки успешно проверены точность вставок, сохранность прежнего текста, структура Markdown и новая локальная ссылка. Build/tests/GPU/publish не запускались. Native exec_command снова не смог создать процесс (`helper_unknown_error: apply deny-read ACLs`); документация прочитана и изменена через Rider. Результаты предыдущих запусков остаются датированными.

**Оставшиеся блокеры и следующий конкретный шаг:** полнота alpha по-прежнему открыта, прежде всего native DPI/monitor transitions, оставшиеся window/input проверки, golden/resource/loss/consumer evidence. Следующий шаг кода — native DPI → UiViewport.Scale/input/client min-max contract, затем реальные 100/150/200% и monitor transitions. После завершения alpha начать PA1 и минимальный PA2 на контрольном приложении, затем PA3–PA5; Vulkan/HUD PA9 развивать по потребности конкретного engine host.

## Сверка планов 2026-10-09 — документация и исходники

Подтверждено чтением: Alloy зависит только от Argentis; renderer не ссылается на Platform.Silk; net10.0/xUnit сохраняются. Найдены UiSession.RenderingFailure/RenderingFailed, Win32 clipboard adapter, SkiaDrawingResources с paint/FIFO16fonts, shared Settings backend/HUD/failure probes и Win32WindowChrome. Это подтверждает наличие реализации, а не новый успешный запуск её поведения.

Исправлены устаревшие сводные статусы clipboard, shared scene,2.4/K8,K9 и точки продолжения; добавлен4.9 в таблицу этапа4. Датированные подробные записи прошлых запусков сохранены. План получил актуальный маршрут до alpha; цели/архитектура/критерии готовности не менялись.

Проверки этой сверки: чтение PLAN/STATUS, исходников и csproj, VCS status; после правки — повторное чтение обоих документов и проверка внесённых замен. Native exec_command не смог создать процесс: `helper_unknown_error: apply deny-read ACLs`; использованы read/patch tools Rider. Build/tests/GPU/publish не запускались, старые logs не засчитываются как результаты2026-10-09. Рабочее дерево до правки:88entries (39modified/49untracked),0staged/0conflicts; существующие изменения сохранены.

Ближайший конкретный шаг — native DPI → UiViewport.Scale/input/client min-max contract. В SilkWindowHost.Viewport scale по-прежнему вычисляется как FramebufferSize.X/Size.X, mouse coordinates передаются без преобразования; это согласуется с записанным native DPI144/UiScale1. Затем проверить реальные100/150/200% и monitor transitions с chrome/input/alpha regression. Оставшиеся4.9checks, fixed fonts/golden, long lifecycle/VRAM, real loss и отдельный/package consumer открыты.

## 4.9d: real input, минимальные native styles и desktop alpha — предыдущий запуск 2026-10-08

**Изменения реализации.** [Win32WindowChrome](../../TrueMoon.Alloy.Platform.Silk/Win32WindowChrome.cs) снимает GLFW WS_POPUP и WS_CAPTION, сохраняет SYSMENU/minimize и resizable THICKFRAME/maximize. Overlapped semantics вместе с HTCAPTION обеспечивают реальную system drag loop и Shell Snap. WM_NCCALCSIZE с wParam=true оставляет полный client; actual HWND/client geometry проверяется независимо от style bit. Добавленный в prototype WS_CAPTION не нужен: он расширял unbounded maximize на11pixels с каждой стороны при native DPI144; финальный вариант сохраняет exact work area и application limits. API4.9c/d, immutable snapshots и queued input вне WndProc сохраняются.

Alt+Space обрабатывается также как WM_SYSKEYDOWN/VK_SPACE с Alt context и без autorepeat до GLFW keyboard suppression. Disabled SystemMenu подавляет этот вход. Directed probe проверяет его, SC_KEYMENU, service и caption right-click. Глобальные shortcuts не перехватываются адаптером. Экспериментальные WM_NCACTIVATE/GETTITLEBARINFOEX/global DWM forwarding и неиспользуемый TryGetBounds удалены; production не получил их обходных путей.

[WindowSnapInputProbe](../../ManualTests/AlloyVulkanTest/WindowSnapInputProbe.cs) использует scan-code SendInput, own-HWND foreground/point guards, GUI_INMOVESIZE/MenuOwner и native rectangles. Проверяет Win+Z при создании, после move/resize/drag restore/Snap и после hover. Hover закрывается перемещением в свободную область собственного окна с повторной проверкой WindowFromPoint. Shell targets сверяются по Xaml_WindowedPopupClass и explorer/ShellHost/ShellExperienceHost. HWND цифровой подсказки может отличаться от HWND всего flyout: target rectangle не выдаётся за полные menu bounds. Сохранены отдельные target/context PNG каждого backend/mode, pointer и только введённые keys/buttons восстанавливаются.

`--window-snap-bar` удерживает system drag у верхнего края, показывает bar, выбирает зону и измеряет результат drop. Bar пропускает hit testing, а preview окна перекрывает указатель: автоматический WindowFromPoint detector для неё отвергнут. В текущем окружении все6cases/configuration получили правую треть work area `(2560,0)-(3840,2088)`; системная bar/selected zone подтверждены отдельными PNG до release. Desktop capture использует owned SafeHandle DC/bitmap, BitBlt/GetDIBits, восстанавливает selection до readback и не участвует в presentation.

**Фактически выполненные проверки.** net10.0, SDK10.0.401, xUnit2.9.3/VSTest; packages/native Skia ABI не менялись. Все native процессы запускались последовательно:

- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter FullyQualifiedName~WindowChromeTests --logger "trx;LogFileName=snap-unlocked-focused.trx" --results-directory TestResults/AlloyTransparency -v:q`: **Passed21, Failed0, Skipped0**. Unfiltered тот же project с `--no-build --no-restore`, snap-unlocked-ui.trx: **Passed451, Failed0, Skipped0**. TRX независимо сверены, error/aborted0. Новых unit tests этого запуска нет; временный тест неиспользуемого API удалён вместе с API.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental -v:q`: **0errors/1341warnings**, snap-unlocked-solution-build.log. Финальные Release publish обоих manual projects exit0, snap-publish/snap-standalone; новые CS/SYSLIB warnings устранены. Последняя правка cast/unused locals устраняла предупреждения и не меняла проверенное x64 behavior.
- Debug/published Release `--window-snap --validation`: по**8cases**, queued hit/hover/press/capture cancel/outside release/disabled/exactly-once button, Space/Enter, double-click и **4menu entry points**, held Alt+Space repeat не открывает меню. MenuOwner/GUI_INMENUMODE проверены на потоке собственного HWND; capture/hooks0 после teardown, Vulkan validation0/0.
- Debug/published Release `--window-chrome --validation`: прежние8configuration/116directed hits, negative coordinates, resize edges, stale geometry, limits/rounding/exact resize, bounded/unbounded maximize/work area, owner/disposed guards. Unbounded rectangle теперь точно совпадает с work area. Hosting GL/Vulkan title button/queued commands и title-factory failure cleanup прошли, registry/hooks0.
- Debug/published Release `--window-snap-input --validation --capture-snap`: по**6cases/150checks**, failed0, Failure=null, SettingsUnchanged=true, hooks0/0. Все25checks на case true: full client, move +80/+70, resize +70, editor exclusion/focus, exactly-once maximize/exact work area, maximized drag restore, double-click maximize/restore, right-click menu, edge/4corner Snap, hover, Win+Z и cleanup/validation. По6skipped Alt+Space: PowerToys.PowerLauncher получает foreground; отдельный стандартный decorated control подтвердил такое же перехватывание. После первого подтверждения остальные5cases пропускают отправку сочетания при том же global shortcut. Это не приложение-specific failure и не успешный физический Alt+Space тест. Настройки Windows/PowerToys не менялись.
- Debug/published Release `--window-snap-bar --validation --capture-snap`: по**6cases**, system modal drag, Snap drop и cleanup true, validation0/0. Все **12bar PNG** визуально сверены; **24hover/keyboard context PNG** отдельно подтверждают реальную Shell grid и цифровые подсказки Win+Z. Visual confirmation не заменена случайным nearby HWND.
- Debug/published Release `--window-appearance --custom-chrome --native-snap --validation`: по**6cases/80samples/240RGB**, Matches=true для всех, **48per-pixel native hit targets** на configuration, source RGBA checks, initial/forced paint/resize/minimize-zero-size-restore на двух известных фонах. Hook/renderer/device teardown прошёл; opaque/opacity clears0, per-pixel clears23/case без очистки на10обычных frames. Оба отчёта независимо сверены, validation0/0, resources Released=true.
- Финальный `run-snap-unlocked-regression.ps1`: **20/20** —16standalone smoke (Debug/Release × GL/Vulkan × ordinary/custom/per-pixel/opacity) и4settings compare/HUD. Frames/model/input/theme/disposal, source comparisons, queued opacity прошли; Vulkan validation0/0, Skia GL NoError. OS clipboard не использовался.

Артефакты этого запуска в ignored `TestResults/AlloyTransparency`: snap-unlocked-{debug,release}-{native,chrome,input,bar,alpha}.log/JSON/PNG, focused/UI TRX, build/publish/regression logs; run-snap-unlocked.ps1 и run-snap-unlocked-regression.ps1. Counts выше взяты из этих текущих reports, а не старых snap logs. Scoped git diff --check, whitespace/conflict scan изменённых source files, Markdown fences и195local links четырёх обновлённых документов прошли.

**Промежуточные неуспехи.** Старый GUI_INMOVESIZE helper измерял флаг до первого move: исправлена проверка после реальных pointer moves. Popup+captionless styles мешали system move/drag restore/Snap; retained-caption prototype исправлял их, но нарушал unbounded maximize. Финальный минимальный вариант убирает только popup semantics и сохраняет отсутствие caption. Post-hover Win+Z initially failed: прежняя dismissal point `(240,250)` лежала внутри hover popup `(135,192)-(681,588)`. Перемещение в собственный свободный client исправило probe; title `offscreen` и WM_NCACTIVATE гипотезы не подтвердились. Первый Alt+Space helper отправлял Escape при удерживаемом Alt; modifiers теперь отпускаются до Escape. Native forwarding сам по себе не устранял global PowerToys shortcut; skipped сохраняется явно. Первый Snap bar detector не находил HWND несмотря на видимую bar; proof теперь разделён на capture и measured drop.

Медленный диагностический screenshot через сотни тысяч GetPixel был остановлен только для проверенного собственного dotnet probe процесса; результат snap-visual-prototype не считается passed. Быстрый capture заменён на BitBlt/GetDIBits. Один chrome diagnostic запуск остановился на отсутствующем VK_LAYER_PATH после успешной geometry/GL части; финальные запуски с указанным validation manifest прошли полностью. Неуспешные prototype logs сохранены; временные trace hooks/metadata API удалены.

**Оставшиеся ограничения и следующий конкретный шаг.** Windows11 build26300/NVIDIA RTX5070Ti, work area3840×2088, native HWND DPI144, **UiScale1**. SilkWindowHost сейчас выводит scale из framebuffer/window ratio, который на этой Windows не равен native content scale. Следующий конкретный шаг — определить native DPI → UiViewport.Scale/coordinates/min-max contract и проверить100/150/200% с переходом между мониторами, затем повторить chrome/input/alpha checks. Settings off/Aero Shake, physical release outside/cancel прозрачных областей, callback fault injection, долгий lifecycle/VRAM, hardware context/device loss, другие OS/GPU и package consumer остаются открытыми. Старые4.9b opacity/legacy capture failures отдельно не расследованы и не объявлены исправленными. Полные4.9d/alpha критерии PLAN сохраняются; текущий physical/desktop этап на доступном desktop пройден.

| Требование | Свидетельство текущего запуска |
| --- | --- |
| Maximize role, disabled/Client/occlusion | WindowChromeTests.Map_MaximizeButtonIsExplicit_AndDisabledOrClientAncestorExcludesIt; Map_MaximizeRoleRespectsTopmostOcclusionAndDisabledAncestor |
| Opt-in/options/menu switch | WindowChromeTests.Options_SnapRequiresResizable_AndSystemMenuCanBeDisabledIndependently |
| Adaptive sample/header/layout readiness | WindowChromeTests.DemoTitleBar_NarrowSnapSizeKeepsWindowButtonsVisibleAndRegionsCorrect; DemoTitleBar_FirstUpdateAndResizeLeaveSessionReadyForPresentation |
| Native menu/keyboard/capture/work area | WindowSnapProbe.Run; WindowChromeProbe.Run/RunAsync, текущие Debug/Release logs |
| Real drag, edges/corners/hover/Win+Z | WindowSnapProbe.RunInput, по150checks и6skipped/configuration;24context PNG |
| Snap bar and drop | WindowSnapProbe.RunBarInput, по6cases/configuration;12визуально сверенных PNG |
| Desktop alpha and per-pixel native target | WindowAppearanceProbe.Run, по80samples/240RGB/48targets/configuration |

Предыдущие bindings подэтапы **3.5a/b / часть3.6**, **2026-10-06**: one-way focused24/24 и тогда UI110/110; two-way focused44/44 и тогда UI154/154, build0errors/1341warnings. Прежние 359 cases (включая фабрики, коллекции, условные области и взаимодействия) повторно прошли в исторических запусках386/410; текущий UI результат указан выше.

Предыдущий подэтап кода — ownership Remove/SetContent/transfer (3.4/2.3), **2026-10-05**: новые ownership tests **27/27**, тогдашняя UI suite **86/86**, сборка **0 errors/1341 warnings**, 9 manual сценариев в Debug и Release publish, Vulkan validation **0 errors/0 warnings**, короткий retirement KHR/legacy с нулевыми ресурсами/подписками/retained references. GPU/manual/publish результаты относятся к предыдущему запуску. Последний полный запуск тестов решения — 2026-09-27. Полный план: [PLAN.md](PLAN.md).

## 4.9d: native contract — предыдущий запуск с LockApp blocker, 2026-10-08

**Этот раздел исторический:** counts, блокеры и слово «текущий» ниже относятся к предыдущему запуску до разблокировки desktop. Новые результаты находятся выше.

**Реализация.** [WindowChromeOptions](../../TrueMoon.Alloy/Runtime/WindowChrome.cs) получил NativeSnapLayouts (defaultfalse, требует Resizable), SystemMenu (defaulttrue) и optional IWindowSystemMenu.ShowSystemMenu с logical client coordinates. Platform adapter требует Windows11 для Snap до allocation; capabilities сообщают platform support, а не состояние Windows settings. [WindowRegionRole.Maximize](../../TrueMoon.Argentis/WindowRegionRole.cs) явно разрешает native maximize роль enabled focusable кнопки; disabled кнопка, disabled ancestor, explicit Client subtree и topmost overlay оставляют Client. Snapshot сохраняет прежнее отсутствие UI references.

[Win32WindowChrome](../../TrueMoon.Alloy.Platform.Silk/Win32WindowChrome.cs) возвращает HTMAXBUTTON при opt-in и актуальной геометрии, пересылает NC hover/leave DwmDefWindowProc. TrackMouseEvent обеспечивает NC leave; native pointer values ставятся в очередь UiInput. Capture используется на maximize press, captured move/up передаются UI; default native maximize на этом press подавлен, командой владеет Argentis OnClick. Отпускание вне кнопки, cancel/capture loss/focus loss/teardown снимают press/capture. Native callback не вызывает Element/input handlers; [SilkWindowHost.DispatchPendingWindowInput](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs) доставляет очередь после DoEvents, Hosting включает этот шаг автоматически. Keyboard Space/Enter остаются routed UI input. HWND/menu borrowed SafeHandle; interop использует LibraryImport, WM_NCDESTROY/Dispose снимает root/subclass и очищает очередь.

Alt+Space перехватывается до GLFW SC_KEYMENU suppression, caption right-click и menu service открывают настоящий GetSystemMenu/TrackPopupMenuEx. EnableMenuItem учитывает normal/minimized/maximized state и Resizable; выбранный SC command PostMessage адресуется этому HWND. SystemMenu=false отклоняет service call и подавляет оба жеста. [HostedUiWindow.ShowSystemMenu](../../TrueMoon.Alloy.Hosting/HostedUiWindow.cs) валидирует finite coordinates/options и ставит вызов на owner thread. Caption double-click делегируется system default procedure. Windows settings не меняются, native previews не рисуются в Argentis.

[CustomTitleBar](../../ManualTests/AlloyTest/CustomTitleBar.cs) у --custom-frame сохраняет правые3×40 buttons и editor≥160 при minimum330×300; ширина text уменьшается. Layout вычисляет private геометрию без property mutation во время Measure. Maximize кнопка имеет новую роль; оба backend и обе формы прозрачности используют тот же title. Demo --custom-frame теперь включает NativeSnapLayouts и требует Windows11. [WindowSnapProbe](../../ManualTests/AlloyVulkanTest/WindowSnapProbe.cs) и [WindowSnapInputProbe](../../ManualTests/AlloyVulkanTest/WindowSnapInputProbe.cs) разделяют directed messages и physical input. Новый --native-snap flag существующей appearance matrix включает opt-in adapter.

**Фактически выполненные проверки текущего запуска.** net10.0/xUnit/VSTest, packages и native Skia ABI не менялись:

- Focused `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --filter FullyQualifiedName~WindowChromeTests --logger "trx;LogFileName=snap-focused.trx" --results-directory TestResults/AlloyTransparency -v:q`: **Passed21, Failed0, Skipped0**. Unfiltered та же project: **Passed451, Failed0, Skipped0**, snap-ui.trx/log. Дополнены tests native role/disabled/occlusion/options и linked actual CustomTitleBar source; first Update/resize не оставляют NeedsUpdate, static Update=false.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental -v:q`: **0 errors/1341 warnings**, snap-solution-build.log. Release publish обоих manual projects exit0 в snap-publish и snap-standalone. SYSLIB interop diagnostics отсутствуют.
- Debug/published Release `--window-snap --validation`: по**8 configurations** (GL/Vulkan × Snap on/off × SystemMenu on/off), HTMAXBUTTON/Client opt-in, queued hover/leave/press вне callback, exactly-once click, release outside, cancelled press, disabled exclusion, Space/Enter, caption double-click maximize/restore. В enabled menu cases три входа проверены через GetGUIThreadInfo GUI_INMENUMODE/MenuOwner собственного потока, закрыты адресными Escape/CancelMode; disabled menu отклоняет service и не входит в menu loop. Teardown pressed button освобождает capture/hooks, Vulkan validation0/0 включая device Dispose. Это **не** реальное наведение/перетаскивание и не Shell flyout proof.
- Debug/published Release повторно прошёл `--window-chrome --validation`: прежние8 adapter configurations/116directed hits на configuration, negative coordinates,8 resize edges, exclusions/stale map, limits/fractional rounding/exact resize, bounded/unbounded maximize/work area, команды/owner/disposed guards. Hosting real GPU/title composition, routed button/queued commands и title-factory failure cleanup прошли; registry/hooks0, validation0/0.
- Финальный `run-snap-regression.ps1`: **20/20**, native processes строго последовательно. 16AlloyTest smoke Debug/published Release × GL/Vulkan × ordinary/custom/per-pixel/opacity; ≥40frames, settings/list/theme/input/disposal, queued opacity. Ещё4settings compare/HUD, synthetic scales1/1.5/2, validation0/0. Clipboard не использовался. Это GPU/UI regression, не current desktop RGB proof.
- Debug physical probe: собственный HWND не стал foreground. Published Release повтор подтвердил **SetForegroundWindow=0**, foreground class Windows.UI.Core.CoreWindow, process **LockApp**, own HWND DPI144. В final guarded attempt **foreground_owned=false**, остальные physical checks не запускались; hooks0, SettingsUnchanged=true. Input не отправлялся до отказа guard. Отчёты snap-{debug,release}-input.json/log. Это environment blocker; DPI144 одного HWND не закрывает150% interaction/monitor matrix.
- Debug `--window-appearance --custom-chrome --native-snap --validation` остановился на **Known backdrop is obstructed** до первой desktop alpha sample, snap-debug-alpha.log. Published Release alpha не запускался при том же LockApp blocker. Предыдущие4.9c RGB successes ниже исторические, не результат текущего запуска.
- Scoped git diff --check, whitespace/conflict scan новых source files, Markdown fences и214local file links прошли. TRX независимо сверены:21/451passed, failed/error/aborted0; native logs содержат8cases в каждой configuration.

**Исправления в процессе.** Первый regression остановился на `Update UI before using its OpenGL output`: CustomTitleBar.Measure менял Width/IsVisible и invalidated сессию после layout. Убраны property mutations; добавлен first-update/resize/static test, финальные21/451 и20manual checks прошли. Первичный physical helper делал unconditional key/button cleanup даже при раннем foreground отказе; исправлен на tracking только введённых событий и cursor restore только после собственного движения. Финальный guarded Release run подтвердил остановку до input.

**Блокеры и следующий конкретный шаг.** Разблокировать рабочий desktop и последовательно выполнить --window-snap-input --validation в Debug/published Release, затем --window-appearance --custom-chrome --native-snap. Physical probe пока рассчитан на GL/Vulkan × opaque/per-pixel, settings читает; detected nearby Xaml/Snap HWND — только flyout candidates, нужны visual confirmation и проверка detector на реальном Shell. Даже успешный этот probe не закрывает corners/Snap bar, opacity input, settings off, Aero Shake,100/150/200% monitor transitions и длинный lifecycle. Native maximized drag/edge Snap/hover/Win+Z пока **не подтверждены**; возможные дополнительные требования к native styles должны решаться после реального prototype, не объявлены рабочими по одним сообщениям. Прежние4.9b opacity/legacy capture failures не расследованы.4.9d/alpha readiness остаются открытыми; принятые критерии PLAN не сокращены.

| Требование | Свидетельство текущего запуска |
| --- | --- |
| Явный Maximize, disabled/Client/snapshot | WindowChromeTests.Map_MaximizeButtonIsExplicit_AndDisabledOrClientAncestorExcludesIt |
| Overlay и disabled ancestor | WindowChromeTests.Map_MaximizeRoleRespectsTopmostOcclusionAndDisabledAncestor |
| Snap requires resize, independent menu switch | WindowChromeTests.Options_SnapRequiresResizable_AndSystemMenuCanBeDisabledIndependently |
| Header330/640 и правильные input regions | WindowChromeTests.DemoTitleBar_NarrowSnapSizeKeepsWindowButtonsVisibleAndRegionsCorrect (2 cases) |
| Layout готов к presentation после first Update/resize | WindowChromeTests.DemoTitleBar_FirstUpdateAndResizeLeaveSessionReadyForPresentation |
| Native caption/menu/keyboard/capture lifetime | WindowSnapProbe.Run,8cases/configuration, Debug/published Release |
| Physical Snap/flyout/drag и desktop alpha | Не пройдено: LockApp foreground/obstructed backdrop; logs/input JSON выше |

## 4.9c: собственный заголовок и custom frame — предыдущий запуск 2026-10-08

Все counts/build/native/desktop результаты этого раздела относятся к предыдущему4.9c запуску. Текущие4.9d результаты и блокеры находятся выше.

**Реализация.** [WindowChrome](../../TrueMoon.Alloy/Runtime/WindowChrome.cs) содержит immutable WindowChromeOptions, UiWindowState, необязательные IWindowCommands/IWindowChromeHost, capabilities и WindowRegionMap. Commands/state/geometry не используют Silk/Win32 типы; исходный IWindowHost не изменён. NativeDrag defaultfalse, Resizable defaulttrue, finite border0–64 в96-DPI units, min/max client sizes и запрос resize валидируются. Windows x64 + Decorated=false обязательны; unsupported configuration не переключает backend и не создаёт молча иной frame.

Argentis [WindowRegionRole](../../TrueMoon.Argentis/WindowRegionRole.cs)/Element.WindowRegion задаёт Inherit/Caption/Client. Snapshot копирует paint order/clipping/visibility; Focusable controls, включая disabled Button/TextBox/Slider, и explicit Client subtree остаются client input. Собственные non-focusable interactive controls требуют explicit Client. Snapshot не удерживает Element/delegate/session. [WindowFrame](../../TrueMoon.Argentis/WindowFrame.cs) принимает два unowned subtree, резервирует height title bar и передаёт content оставшуюся область; children read-only, ошибочная конструкция/cleanup сохраняет ownership contract.

[Win32WindowChrome](../../TrueMoon.Alloy.Platform.Silk/Win32WindowChrome.cs) сохраняет нужные SYSMENU/min/max/THICKFRAME styles при отключённом caption, возвращает0 на WM_NCCALCSIZE и HTCAPTION/eight resize codes на WM_NCHITTEST. Caption применяется только при NativeDrag и актуальном размере snapshot; fixed/maximized окна не получают resize edges. Screen coordinates декодируются со знаком. Border использует GetDpiForWindow; min/max track limits используют существующий viewport scale (ceil minimum/floor maximum), work area текущего монитора ограничивает maximize, application maximum учитывается. Прямой client resize делает SetWindowPos: GLFW standard-frame adjustment больше не добавляет невидимую рамку к requested size. SafeHandle HWND borrowed, static delegate/explicit GCHandle живут до RemoveWindowSubclass/WM_NCDESTROY; callback failures сохраняются EDI и сообщаются снаружи native dispatch. Hooks снимаются до HWND destruction на owner thread.

SilkWindowHost предоставляет commands/state/capabilities/geometry/Resize; Hosting фиксирует snapshot Chrome/TitleBarFactory, сообщает capabilities после startup, queue-команды Minimize/Maximize/Restore/Resize доступны с caller thread. TitleBarFactory выполняется на owner thread с IWindowCommands и создаёт header из Argentis; UiSession владеет WindowFrame/title/original view и освобождает все subtree. После UI update Hosting публикует геометрию, native callback не вызывает factory/tree. Factory failure освобождает исходный root и window/device, сообщает original error через StartAsync/Completion. Без Chrome сохраняется исходная рамка/appearance/HUD path. [AlloyTest](../../ManualTests/AlloyTest/Program.cs) получил --custom-frame: text/editor и3window buttons, drag и min760×400; shared form smoke теперь ищет View1 внутри WindowFrame.

**Фактические проверки предыдущего запуска4.9c**, тогдашняя Windows/NVIDIA, native DPI100%:

- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter FullyQualifiedName~WindowChromeTests --logger "trx;LogFileName=chrome-focused.trx" --results-directory TestResults/AlloyTransparency -v:q`: **Passed15, Failed0, Skipped0**. Последующий unfiltered запуск той же UI project: **Passed445, Failed0, Skipped0**, chrome-ui.trx/log. net10.0/xUnit/VSTest, package changes отсутствуют.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental -v:q`: **0 errors/1341 warnings**, chrome-solution-build.log. Оба Release publish exit0: AlloyVulkanTest→chrome-publish, AlloyTest→chrome-standalone. Interop build diagnostics SYSLIB отсутствуют.
- `--window-chrome --validation` в Debug/published Release: **8GL/Vulkan × NativeDrag × Resizable cases**, по**116directed native hit tests/configuration**, disabled Button/TextBox exclusions, eight border/corner codes, negative screen coordinates, stale-map rejection, native exact size limits и resize700×500. Minimize/restore/close, wrong-thread commands/Dispose, disposed commands, incompatible decoration rejection и hooks0 прошли. Ещё2windows/configuration подтвердили exact unbounded maximize→current monitor work area,2 — fractional min/max inward rounding.
- В том же probe2Hosting cases/configuration: реальный OpenGL/Vulkan rendering, WindowFrame composition, routed Argentis maximize button и queued restore/minimize/client resize; title/content disposed, ActiveSessionCount0, hook0. Ещё2factory-failure cases/configuration: original exception identity в StartAsync/Completion, root disposed, registry/hooks0, Vulkan validation0warnings/errors включая teardown. Directed messages и UiInput не заменяют physical OS drag/resize interaction proof.
- `--window-appearance --custom-chrome --validation`: Debug/published Release, по6production custom-frame combinations,80samples/240RGB/configuration; итого**160samples/480RGB точек**, все Matches=true. Оба backend × Opaque/Opacity/PerPixel, initial/forced paint/resize/minimize-zero-size-restore,2known backdrops, источник premultiplied RGBA. PerPixel clearCount23/case, другие0, обычные frames не вызываютclear. **96native WindowFromPoint targets всего**, ChromeHooks0/transparentHooks0 и Releasedtrue послекаждогоокна. Независимая сверка JSON пересчитала RGB/source/lifetime/validation/counters; successful source assertions не подменены одним report flag.
- `run-chrome-regression.ps1`: **20/20**, все native processes последовательно. Debug/published Release: 16AlloyTest smoke (OpenGL/Vulkan × ordinary/custom/custom-per-pixel/custom-opacity),40frames/case, shared form/list/theme/input assertions; opacity0.5→0.75 через очередь. Ещё4settings compare/HUD scenarios: unchanged raster/GL/Vulkan bounds/input/scales1/1.5/2 и game-owned HUD; Vulkan validation0/0. Scales здесь synthetic UI scale, не physical OS DPI. OS clipboard не использовался.
- Logs/reports в ignored TestResults/AlloyTransparency: chrome-{debug,release}-native.log и chrome-{debug,release}-alpha.json/log, chrome-ui/focused.trx/log, chrome-solution-build.log, publish logs и chrome-regression.log/20individual logs. Scoped diff --check, whitespace/conflict-marker check новых файлов, Markdown fences и204local file links прошли. Результаты ниже4.9b/a относятся к предыдущим запускам.

**Промежуточные failures.** Первичный native probe ошибочно ожидал HTCLIENT на top-left у fixed window при включённом NativeDrag: точка принадлежит Caption и правильно возвращала HTCAPTION. Исправлена ожидаемая роль, production hit-test algorithm не менялся; финальные Debug/Release116checks прошли. Первичный probe build имел CS0170 в диагностическом rectangle check; чтения разделены, финальная сборка прошла. Ошибка округления fractional native maximum исправлена на floor и подтверждена отдельными native limits cases.

**Оставшиеся проверки/следующий шаг.** Реализация4.9c существует и прошла перечисленные native/window/desktop checks; вся interaction/DPI matrix4.9 ещё не закрыта. Следующий конкретный шаг4.9d — maximize-button native role/HTMAXBUTTON, Windows11 Snap Layouts/Win+Z, системное меню/double-click/maximized drag, real pointer move/resize/Snap со включёнными/выключенными Windows settings; затем DPI150/200%/monitor transitions и длинный lifecycle. Settings Windows не менялись. Прежние4.9b intermittent Opacity captures и поздний legacy control-background blocker не расследовались и не повторялись этим этапом; новая successful custom-frame alpha matrix не является их root-cause исправлением. Не проверены hardware loss, других GPU/OS, long VRAM, fault injection native callback и package consumer; alpha не объявлена готовой.

| Требование | Конкретное свидетельство |
| --- | --- |
| Caption/text inheritance, controls/disabled exclusions | WindowChromeTests.Map_CaptionIsInheritedByText_ControlsRemainClientIncludingDisabled; native116checks |
| Explicit subtree exclusion | WindowChromeTests.Map_ClientSubtreeCannotBeMadeCaptionByDescendant |
| Paint order/visibility/stale tree snapshot | WindowChromeTests.Map_TopmostVisibleRegionWins_AndSnapshotSurvivesRemovalAndDisposal |
| Clipping/outside/invalid coordinates | WindowChromeTests.Map_ClipsScrolledDescendants_AndDoesNotExposeOffscreenCaption; Map_EmptyAndInvalidPointsAreClient_NullAndDisposedRootsRejected |
| Header/content layout and ownership | WindowChromeTests.Frame_ReservesTitleHeightAndGivesContentRemainingViewport; Frame_RejectsSameOrOwnedChildWithoutChangingOwnership |
| Enum/options/endpoints/bounds | WindowChromeTests.Role_RejectsUnknownValues; Options_DefaultsAreOptIn_AndSizesIncludeExactEndpoints; Options_InvalidBorderRejected; Options_InvalidAndInvertedSizesRejected |
| Native resize/limits/work area/commands/lifetime | WindowChromeProbe.Run/RunAsync, --window-chrome --validation Debug/published Release |
| Header commands/creation failure | WindowChromeProbe.RunAsync, title button and title-factory failure cases обоих backend |
| Appearance preserved with custom frame | WindowAppearanceProbe.Run --custom-chrome,480RGB/96hit targets; current20/20regression |

## 4.9b: публичная прозрачность и Windows lifecycle — предыдущий запуск 2026-10-08

Все counts/build/native результаты этого раздела относятся к предыдущему4.9b запуску. Текущие4.9c результаты находятся выше.

**Реализация.** [WindowAppearance](../../TrueMoon.Alloy/Runtime/WindowAppearance.cs): Opaque/Opacity/PerPixel, finite initial opacity0–1, независимый Decorated flag; режим и decoration фиксируются при создании, uniform opacity меняется только в Opacity mode. `IWindowAppearanceHost` расширяет IWindowHost опционально, без изменения существующих implementors. Native capabilities не подменяют Vulkan surface capability: [VulkanWindowPresenter](../../TrueMoon.Alloy.Hosting/VulkanWindowPresenter.cs) отдельно проверяет advertised PreMultiplied и отвергает неподдержанные/некорректные flags до allocation/presentation; выбранный alpha повторно проверяется при recreation. Публичный mode-selecting constructor требует Opaque для opaque/opacity и PreMultiplied для per-pixel; прежний no-argument constructor остаётся совместимым с alpha precedence существующих HUD callers.

[SilkWindowHost](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs) принимает immutable appearance, задаёт TransparentFramebuffer/WindowBorder до Initialize, проверяет actual GLFW attribute, предоставляет owner-thread/disposed guards и SetOpacity с native roundtrip. Uniform opacity объявлена только для Windows. [Win32TransparentFramebuffer](../../TrueMoon.Alloy.Platform.Silk/Win32TransparentFramebuffer.cs) создаёт HWND subclass через SetWindowSubclass; static callback и explicit GCHandle сохраняют target до снятия. При creation/WM_PAINT/WM_SIZE/show/DPI/composition выполняется BLACKNESS очистка client DC; передача в DefSubclassProc сохраняет GLFW event/input/refresh handling. WM_PAINT очищается до GLFW damage callback. Client DC освобождается SafeHandle, HWND borrowed; hooks и GC roots снимаются перед native window destruction на owner thread, WM_NCDESTROY — дополнительный cleanup. Managed callback errors сохраняются EDI и сообщаются вне native dispatch через VerifyWindowAccess/hosting loop.

[Hosting options](../../TrueMoon.Alloy.Hosting/AlloyOptions.cs) валидируют settings; [HostedUiWindow](../../TrueMoon.Alloy.Hosting/HostedUiWindow.cs) фиксирует snapshot, передаёт appearance в host/presenter, предоставляет capabilities и combined SupportsPerPixelTransparency после startup, а SetOpacity ставит owner-thread command. Argentis/native ABI/packages и renderer ownership не менялись. `Decorated=false` реализует только системную рамку off; custom title bar, commands/resize/Snap не реализованы. Клиентские per-pixel alpha0/128/255 точки остаются native hit targets этого окна; managed click-through не включён.

[AlloyTest](../../ManualTests/AlloyTest/Program.cs): --transparent, --opacity <0–1>, --borderless для обоих backend. Полупрозрачность framebuffer не меняет alpha непрозрачного фона view. Smoke проверяет capabilities и queued opacity0.5→0.75. [WindowAppearanceProbe](../../ManualTests/AlloyVulkanTest/WindowAppearanceProbe.cs) использует production host/public presenter, а не ручной redirection clear: оба backend × оба decoration settings × три режима, initial/forced WM_PAINT/resize/minimize-zero-size-restore, два фона, source RGBA и desktop RGB. Проверяет actual WS_CAPTION, owner/disposed guards, source readbacks, per-pixel WindowFromPoint и отсутствие native clear на10 обычных frames. Предыдущий prototype сохранён; early-alpha rejection probe адаптирован к constructor rejection.

**Фактические проверки на текущей Windows/NVIDIA**, source/window scale1, не native DPI150/200%:

- WindowAppearanceTests: **20/20**; вся UI suite: **430/430**, Failed0/Skipped0, TRX appearance-focused.trx/appearance-ui.trx. net10.0, SDK10.0.401, xUnit/VSTest; новых packages нет.
- Non-incremental TrueMoon.slnx build: **0 errors/1341 warnings**, logs appearance-solution-build.log; manual финальный incremental build0errors/14warnings. Release publish AlloyVulkanTest и AlloyTest — exit0, appearance-publish/appearance-standalone. Новых interop SYSLIB diagnostics нет.
- Публичная матрица: Debug/published Release, по12 foreground create/dispose,160 samples/480 RGB точек и160 source readbacks/configuration; все Matches=true. Opaque и per-pixel дают по8samples/case, Opacity по24. Actual frame: начальные420×180, resize480×220; native minimize и zero-size suspension/restore проверены. Принудительный WM_PAINT вызывает clear только у per-pixel, обычные presentation frames — без clear; у opaque/opacity clearCount0. Hooks после каждого окна0.
- Native per-pixel hit target: 96точек/configuration (alpha0/128/255, оба фона/четыре фазы/оба backend/decorations). Это WindowFromPoint proof, не полный physical mouse/capture interaction suite. Native actual WS_CAPTION совпал с Decorated. Wrong-thread Verify/Dispose отвергнуты без потери live window; после Dispose Verify отвергнут.
- Native regression первый проход **28/28**. Последний проход: **27/28**; Release historical transparency matrix — failure на обязательном backdrop control, остальные27сценариев прошли. Debug и published Release: shared settings raster/OpenGL/Vulkan compare, HUD, short KHR/legacy retirement, controlled graphics failure/recreate и ordinary/transparent/borderless/opacity scripted AlloyTest для обоих backend. Все16app cases последнего прохода завершились, включая native queued opacity0.5→0.75 и startup capabilities. Vulkan validation0errors/0warnings включая teardown в завершённых сценариях, Skia GL NoError. Scene/model/input assertions прошли; OS clipboard не использовался. Старый Name binding failure в этом запуске не воспроизведён и не считается исправленным.
- Local ignored artifacts: appearance-debug.json/appearance-release.json, build/UI/TRX/publish logs, appearance-regression.log и run-appearance-regression.ps1, отдельные28logs/old-matrix JSON. Historical 4.9a/a.1 результаты ниже не считаются текущими проверками.

**Промежуточные failures и ограничения.** После первых успешных Debug/Release matrix два последующих Debug runs остановились на desktop RGB assertion в Vulkan Opacity/forced paint: decorated, background1,opacity1; затем borderless,background0,opacity0. Для второго случая nativeOpacity=0 и foreground WindowFromPoint=false, actual RGB(4,4,4)/(4,4,4)/(6,11,4), expected background RGB(40,100,180); без background target logging причина не определена. Добавлены actual/expected RGB, foreground/background native targets и visibility diagnostics. Production alpha/opacity алгоритм не менялся; успешные финальные повторы не являются исправлением root cause. Логи сохранены appearance-debug-intermediate-failure.log/appearance-debug-intermediate-target.log. Расследовать capture/z-order/composition стабильность отдельно и не считать неуспешные runs успешными. Per-pixel/source/validation assertions в завершённых случаях проходили.

Поздний Release legacy matrix отдельно остановился на GetPixel unavailable, затем на backdrop control. Добавлены координаты/state diagnostics, завершение restore перед hide и bounded ожидание только известного фона; alpha результаты не подбираются ожиданием. Последняя диагностика: backgroundVisible=true, backgroundState=Normal, но backgroundTarget=false и actual RGB(3,3,3)/(3,3,3)/(5,9,3), ожидаемый RGB(40,100,180). Следовательно, в этот момент измеряется не контрольное фоновое окно; это не успешная проверка alpha и не основание изменять production composition. Остальные независимые Release app checks выполнены отдельно8/8. Предыдущий успешный28/28 не заменяет последний27/28. Для повторения legacy capture нужен доступный desktop без перекрытия; вопрос об этом направлен пользователю. Публичные Debug/Release reports и их 960 RGB/192hit-target точек прошли независимую сверку; implementation, failed runs и успешные checks разделены.

**Следующий конкретный шаг.** Повторить оставшийся Release legacy capture на доступном desktop, затем4.9c: независимые window commands и drag/resize regions для собственного Argentis title bar, далее4.9d native Snap. Полнота4.9/alpha остаётся открыта: реальные DPI150/200%/monitor transitions, физические mouse interactions прозрачных областей, native callback fault injection, long lifecycle/VRAM, hardware device/context loss, другие GPU/OS и package consumer не проверены этим запуском. Общая opacity и transparent framebuffer не комбинируются, backend fallback отсутствует. Реализация4.9b существует и проходит указанные проверки; portability/DPI/capture stability ещё не закрыты.

| Требование/контракт | Конкретное свидетельство |
| --- | --- |
| Opaque default | WindowAppearanceTests.Default_PreservesOpaqueDecoratedWindow; native --window-appearance Opaque cases |
| Opacity0–1 и validation | OpacityMode_AcceptsEndpointsAndIntermediateValue; Opacity_RejectsOutOfRangeAndNonFiniteValues; Opacity_RejectsValuesImmediatelyOutsideInclusiveBounds |
| Нельзя совместить uniform/per-pixel | NonOpacityModes_RejectUniformOpacity; native host SetOpacity rejection |
| Независимое оформление и валидный mode | Decoration_IsIndependentOfAlphaMode; UnknownMode_IsRejected; actual WS_CAPTION native checks |
| Desktop per-pixel/lifetime | WindowAppearanceProbe.Run, --window-appearance --validation, Debug/published Release; WM_PAINT/hit target/hook/source checks |

## 4.9a.1: изоляция Vulkan и redirection surface — предыдущий запуск 2026-10-08

**Реализация.** [VulkanTransparencyIsolation](../../ManualTests/AlloyVulkanTest/VulkanTransparencyIsolation.cs) запускается через `--vulkan-transparency-isolation` до `SkiaNativeLibrary.Initialize`. Контрольный фон рисуется raw OpenGL; источник — owned RGBA8 GPU image, заполненный `vkCmdClearColorImage`, затем существующий `VulkanWindowPresenter` выполняет GPU blit в swapchain. Ни UiSession, ни native Skia не используются; отсутствие `libSkiaSharp.dll` проверяется по process modules. `VulkanHostReadback` только независимо проверяет premultiplied RGBA всех пикселей источника и actual image layout; CPU upload/readback не участвуют в presentation.

[DesktopCompositionClear](../../ManualTests/AlloyVulkanTest/DesktopCompositionClear.cs) экспериментально очищает client DC через `PatBlt(BLACKNESS)` + GdiFlush/DwmFlush после обработки show/resize, перед измеряемой серией. HWND заимствован у Silk, client DC освобождается SafeHandle до HWND; window class/styles и shared background brush не меняются. Новых callbacks/hooks нет. Это диагностическая инициализация DWM surface, не production WM_PAINT обработчик. Raw probe явно активирует собственные контрольные окна и ограниченно ожидает известный backdrop при переходах show/restore; ожидание не подбирает проверяемый alpha результат. В существующую [Skia matrix](../../ManualTests/AlloyVulkanTest/WindowTransparencyProbe.cs) флаг `--redirection-clear` добавляет восьмой candidate `per-pixel-premultiplied-clear`, сохраняя исходные negative cases и обычные GL/Vulkan пути. Публичный default presenter остаётся Opaque-first.

**Фактический результат**, RTX5070Ti/NVIDIA617.42, Windows build26300, SDK10.0.401/runtime10.0.12, Silk2.23/GLFW3.4; supportedCompositeAlpha Opaque|PreMultiplied, swapchain B8G8R8A8Unorm. В raw matrix совпало в каждой конфигурации:

| Raw Vulkan конфигурация | Стандартная рамка | Без рамки |
| --- | --- | --- |
| Transparent framebuffer, Opaque swapchain, без очистки (negative alpha control) | 18/18 с ожидаемым opaque RGB | 18/18 с ожидаемым opaque RGB |
| Transparent framebuffer, PreMultiplied, без очистки | 6/18: только opaque endpoint | 18/18 |
| Transparent framebuffer, PreMultiplied, BLACKNESS очистка | **18/18** | **18/18** |

Для фонового RGB(40,100,180) и foreground RGB(220,40,80) decorated PreMultiplied без очистки дал RGB(255,255,255), (237,147,167), (220,40,80). После очистки: **(40,100,180), (130,70,130), (220,40,80)** — ожидаемые alpha0/128/255. На втором фоне результат тоже совпал; initial420×180, resize480×220 и minimize/restore прошли. Borderless baseline на этой машине уже работал без очистки; это не обещание для других driver/configurations. Гипотеза об инициализации DWM redirection surface подтверждается A/B измерениями; внутреннее устройство драйвера не исследовалось. Источники: [GLFW PR #2815](https://github.com/glfw/glfw/pull/2815), [PatBlt](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-patblt).

С настоящим Skia UI дополнительный decorated candidate прошёл **6/6 samples / 18 RGB точек на configuration**: три полосы alpha0/128/255, оба фона, initial/resize/minimize-zero-size-restore. Исходные Vulkan Opaque и PreMultiplied без очистки по-прежнему имеют Supported=false; OpenGL opaque/opacity/per-pixel и Vulkan opaque/opacity прошли. Совпадение включает отдельный непрозрачный endpoint — исчезновение всего Vulkan изображения не принимается за прозрачность.

**Фактически выполненные проверки.** Manual project Debug build: 0 errors / 14 warnings (NU1507 и прежние CS1591); publish Release в `TestResults/AlloyTransparency/isolation-publish` — exit0. В Debug и published Release выполнены `--vulkan-transparency-isolation --validation --isolation-output …` и `--window-transparency --redirection-clear --validation --transparency-output …`: 4/4 exit0. Raw — 6 foreground create/dispose/configuration, 108 source readbacks и 108 desktop RGB точек/configuration; Skia — 8 candidates, 72 samples/216 RGB точек/configuration, 3 rejection checks/configuration. Live presenter swapchains/semaphores/fences/command pools после Dispose0; validation0errors/0warnings включая device teardown; raw GL backdrop NoError, Skia GL checks NoError. Локальные ignored artifacts: `isolation-debug.json`, `isolation-release.json`, `skia-clear-debug.json`, `skia-clear-release.json`, соответствующие logs, build/publish logs. Первые диагностические запуски не являются успешными проверками: без VK_LAYER_PATH validation layer не найден; затем слишком широкий поиск имени Skia принял managed SkiaSharp.dll за native DLL — исправлен на точное libSkiaSharp.dll, финальные проверки проходят.

Повтор raw Debug однажды остановился на обязательном backdrop control после restore: фиксированный settling интервал не гарантировал видимость фона; alpha результат не принимался. После явной активации собственных окон и bounded ожидания известного backdrop финальные Debug/published Release выполнены заново. Промежуточный failure не считается успешным запуском или проверкой per-pixel. Независимая PowerShell-сверка пересчитала raw expected RGB по формуле premultiplied composition, Matches из raw/Skia RGB, проверила 216/432 точки, source/lifecycle/validation, отсутствие native Skia и три rejection checks/configuration; прошла. SHA256 текущих probe sources и итоги сохранены в ignored `isolation-verification.json`. Build/publish и текущие native результаты отделены от прежней UI suite. Scoped whitespace/conflict markers/Markdown fences, diff --check и 138 локальных файловых ссылок документов проверены.

**Блокеры и следующий шаг.** Desktop proof существующего GPU пути выполнен; отдельный CPU/layered-window или DirectComposition transport сейчас не требуется. Следующий конкретный шаг4.9b: согласовать и реализовать независимый window configuration/capability contract; связать TransparentFramebuffer и поддержанный PreMultiplied с per-pixel mode, включить redirection initialization в Windows lifecycle и выполнить native paint/resize/recreate regression. Диагностическая очистка после show не заменяет обработку дальнейших WM_PAINT, DPI и monitor transitions. Неподдержанный composite alpha должен сообщать причину, без fallback; общую opacity не совмещать с transparent framebuffer. Input в прозрачных областях, title bar/native Snap, DPI150/200%, monitor transitions и production hooks пока не проверены. Unit/solution tests, обычные scripted standalone interactions, HUD, long lifecycle/VRAM soak, device loss и K9 timings в этом запуске не выполнялись. План пересмотрен явно; net10.0/xUnit/retained UI/HUD ownership сохраняются.

## 4.9a: оконная прозрачность — предыдущий запуск 2026-10-08

**Реализация.** [WindowTransparencyProbe](../../ManualTests/AlloyVulkanTest/WindowTransparencyProbe.cs) и assertion-only [DesktopCompositionNative](../../ManualTests/AlloyVulkanTest/DesktopCompositionNative.cs) добавлены в существующий AlloyVulkanTest, запуск — `--window-transparency --validation`. Окна создаются через тот же Silk 2.23.0 / GLFW 3.4.0 с явным TransparentFramebuffer; renderer и PresentOpenGL/VulkanWindowPresenter прежние. Контрольная сцена — три полосы alpha 0/128/255 либо opaque цвет; GPU readback независимо проверяет premultiplied source RGBA. Другое OpenGL-окно даёт два известных цвета фона. Foreground скрывается для проверки самого backdrop, затем показывается; после bounded settling/DwmFlush GetPixel(screen DC) читает центры полос. Opaque endpoint — отдельный положительный контроль. Проверяются initial 420×180, resize 480×220, native minimize и zero-size UI suspension, restore; во всех фактических samples framebuffer равен logical size (scale 1).

В Hosting добавлен **internal**, доступный только manual assembly через InternalsVisibleTo, alpha-selecting constructor и диагностика реально созданных composite alpha/format. Публичный constructor по-прежнему выбирает Opaque первым; конфигурационный API окон не добавлен. Нулевой, составной и отсутствующий composite-alpha flag отвергаются до CreateSwapchain; три native rejection probes проверяют cleanup и пригодность прежнего UiSession/presenter после отказа. Если driver не объявляет PreMultiplied, prototype записывает явный unsupported result без несовместимого swapchain/fallback; эта ветвь на текущей GPU не выполнялась. HWND заимствован у Silk, screen DC закрывается SafeHandle на потоке чтения; новых message hooks/callbacks нет. Packages/native DLL/ABI, Argentis и публичные backend/window contracts не менялись.

**Фактические возможности данной конфигурации**, одинаковые Debug/published Release:

| Путь | Opaque | Whole-window opacity 0/0.5/1 | Desktop per-pixel alpha |
| --- | --- | --- | --- |
| OpenGL / обычный либо transparent framebuffer | Да | Да, отдельный opaque framebuffer | Да, transparent framebuffer |
| Vulkan / обычный presenter, Opaque | Да | Да, отдельный opaque framebuffer | **Нет**, несмотря на GLFW transparent attribute |
| Vulkan / internal PreMultiplied experiment | Отдельный opaque endpoint прошёл | Не совмещалось с transparent framebuffer | **Нет**, хотя driver объявляет PreMultiplied |

Windows 11 Pro Workstations build 26300 x64; RTX 5070 Ti / NVIDIA 32.0.16.1742 (GL 3.3.0 / NVIDIA 617.42); SDK 10.0.401/runtime 10.0.12. GL default framebuffer alphaBits=8. Vulkan surface supportedCompositeAlpha — Opaque|PreMultiplied; реально созданный swapchain format — B8G8R8A8Unorm / SRGB nonlinear color space. Эти результаты не являются утверждением для других GPU/Windows configurations.

Для фона RGB(40,100,180), UI RGB(220,40,80) ожидаются desktop RGB(40,100,180), (130,70,130), (220,40,80). OpenGL дал эти значения. Vulkan Opaque дал (0,0,0), (110,20,40), (220,40,80); PreMultiplied — (255,255,255), (237,147,167), (220,40,80). Последние значения соответствуют смешиванию с белым, но конкретная причина в Windows/driver presentation не установлена. Замена цвета фонового окна не дала ожидаемого per-pixel результата на Vulkan. GPU source alpha/premultiplication при этом прошли отдельные assertions. Не объявлять advertised flags или прозрачную UI-текстуру доказательством desktop transparency.

**Фактически выполненные проверки**, exit 0:

```powershell
dotnet build TrueMoon.slnx --no-restore --no-incremental -v quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger 'trx;LogFileName=ui.trx' --results-directory TestResults/AlloyTransparency -v quiet
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/AlloyTransparency/publish -v quiet
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore -o TestResults/AlloyTransparency/standalone-publish -v quiet
./TestResults/AlloyTransparency/run-final.ps1
```

- Build: 0 errors / 1339 warnings. UI: Passed: 410, Failed: 0, Skipped: 0; новых xUnit cases нет. Оба publish exit 0.
- Final runner: **14/14**, по 7 Debug/published Release: transparency matrix, Settings comparison raster/OpenGL/Vulkan, HUD, short KHR/legacy retirement, обычный standalone OpenGL/Vulkan. Comparison — scales 1/1.5/2, 40 steps, 29 draws/backend; HUD — 90 compositions/presents, 36 UI draws, 2 sessions, 5 readbacks. Standalone GL — 40/41 frames, Vulkan — 40/40. Все scripted взаимодействия прошли, clipboard не использовался.
- Каждый short soak — 5 sessions / 50 frames / 10 created/destroyed swapchains / 1 minimize-restore; resources/subscriptions/retained references 0. Vulkan validation 0 errors / 0 warnings, включая teardown; GL prototype checks NoError.
- Матрица: 7 путей × 2 configurations, по 66 samples / 198 RGB-точек; 6 negative alpha-request cases, 14 create/dispose foreground sessions, background teardown успешен. Во всех четырёх Vulkan путях на configuration — 3 swapchain generations, live swapchains/semaphores/fences/command pools после Dispose 0.
- Независимая PowerShell-сверка пересчитала Matches из raw Expected/Desktop RGB (допуск 3), проверила 7 строк/66 samples на configuration, effective scale 1, rejection counts, lifecycle/validation, UI TRX и совпадение текущих source hashes. Локальные ignored artifacts: TestResults/AlloyTransparency/debug-final.json, release-final.json, environment.json, ui.trx, native-final.log, отдельные native logs, publish directories. Первый диагностический debug.json был без PreMultiplied candidate/GL error guard; final conclusions используют только final reports. Исходные ошибки компиляции bindings исправлены до успешных сборок.
- Итоговый diff не содержит whitespace errors; новые source files проверены на trailing whitespace/conflict markers. Markdown code fences и 136 локальных целей ссылок PLAN/STATUS/manual README проверены. Git index не менялся. Новых interop SYSLIB diagnostics в final build/publish logs нет.

**Исторический вывод и его пересмотр.** После этой матрицы был предложен отдельный Windows composition adapter с CPU/layered-window proof и последующим GPU interop. Новая изоляция4.9a.1 выше установила рабочую комбинацию существующего GLFW/Vulkan пути: план adapter переведён в резерв, следующим шагом стал4.9b. Публичная configuration/lifecycle интеграция ещё не реализована; renderer/HUD ownership сохраняются.

4.9b validation/input в прозрачных областях, borderless/title bar/Snap 4.9c/d, реальные DPI 150/200% и monitor transitions, длинный lifecycle/VRAM soak, настоящий device/context loss, fixed-font full golden и package consumer не проверялись. Sampled alpha bands не заменяют полноценную оконную демонстрацию. K9 timings в этой сессии не повторялись; нижний K9 report относится к предыдущему запуску. Старый Name binding mismatch не воспроизведён в четырёх текущих standalone runs и не считается исправленным. Полный solution test suite не запускался; alpha не завершён.

## K9: профиль и reuse ресурсов Skia — предыдущий запуск 2026-10-08

**Реализация.** Один session-owned SKPaint и bounded FIFO16 SKFont/metrics по family/size разделяются Measure/Draw на raster/OpenGL/Vulkan surfaces. Resize/scale/suspend сохраняют cache; eviction и Dispose освобождают fonts, teardown/constructor rollback включают cache. Thread/disposed guards защищают cached text service. Mutable canvas/context/device и managed typeface wrappers не заимствуются cache; public API/native ABI/packages не менялись. Доступ тестов — новый AssemblyInfo InternalsVisibleTo. [Полный профиль, команды и результаты](PERFORMANCE_BASELINE.md#профиль-и-оптимизация-2026-10-08), [renderer contract](../../TrueMoon.Alloy.Rendering.Skia/README.md#ресурсы-рисования-и-текста).

**Измерения.** Два свежих Release processes до и два после,12cases×500samples —24000rawframes; trace отдельно от timing. GPU driver сейчас32.0.16.1742, поэтому сравнение сделано между свежими парами, не с прежним driver baseline2026-10-07. Managed Update~120KB →46KB/property и140KB →66KB/list (−61.3%/−53.2%). Median Update в этих runs уменьшилась10–14% raster и33–60% GPU; confidence/budget/GPU throughput не заявляются. Все16static batches:0Measure/Arrange/Draw/Update allocations, stable tree/surface/Vulkan image. Verbose EventPipe traces до/после lost0, подтверждены font/paint allocation stacks; первый trace без allocation ticks не использован для этого вывода. Оставшийся sampled text allocation путь — SKTextBlob/Builder; native CPU/VRAM не профилировались.

**Фактически выполнено**, exit0:

- `dotnet build TrueMoon.slnx --no-restore --no-incremental -v quiet`:0errors/1339warnings.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter FullyQualifiedName~SkiaDrawingResourceTests ...`:6passed/0failed/0skipped.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger 'trx;LogFileName=ui.trx' --results-directory TestResults/AlloyPerformanceProfile -v quiet`:410passed/0failed/0skipped; solution --list-tests видит6новых cases.
- Release publish AlloyVulkanTest/AlloyTest:exit0. До/после MeasureSettings.ps1 по2runs,500samples/100frames+500ms warmup,validation off.
- Итоговый локальный run-native.ps1:16/16, по8Debug/published Release: failure/compare/HUD/baseline correctness/standalone GL/Vulkan/short retirement KHR/legacy. Validation0errors/0warnings включая teardown,GL NoError. Каждый soak5sessions/50frames/10swapchains,resources/subscriptions/retained roots0; long200 не запускался.
- verify.ps1 пересчитал24000rawframes и summary/nesting/counters/fingerprints;current source/afterpublish hashes совпали. Artifacts/TRX/logs/traces/analyzer — ignored TestResults/AlloyPerformanceProfile.
- Итоговый `git diff --check`: exit 0. Парность Markdown code fences и локальные цели ссылок в PLAN/STATUS/PERFORMANCE_BASELINE/renderer README проверены успешно; Git index не менялся.

| Проверяемое требование reuse | Точное доказательство |
| --- | --- |
| Stroke/fill/text, color/alpha/font changes сохраняют raster pixels при scales1/1.5/2 | `ReusedPaintAndFonts_AlternatingCommandsMatchUncachedPixels` (3cases) |
| Bounded cache, eviction, метрики и освобождение всех font handles | `FontCache_EvictsOldFontsAndPreservesMeasurementAcrossFamilyAndSizeChanges` |
| Foreign-thread не мутирует/dispose ресурсы; owner Dispose освобождает font/paint и закрывает доступ | `DrawingResources_ForeignAccessCannotMutateOrDisposeOwnerResources` |
| Text service живёт через resize/suspend, после Dispose Measure отвергается | `SurfaceTextService_ResizeSuspensionAndDisposeRespectResourceLifetime` |

**Оставшийся риск.** Первый native runner получил Name binding mismatch в published Release Vulkan smoke (SettingsFormSmoke.Frame stage2/line83 →VerifyValues/line311),exit−532462766. Отдельный retry того же exe и итоговый16/16pass выполнены без изменения кода, но причина/actual values не установлены и исправление не заявлено. First-failure/first-run/retry/final logs сохранены. Rider debugger tools доступны, но для точного repro нет Program.cs run point и AlloyTest run config не поддерживает dynamic args; IDE setup не менялся, suspended/value evidence не получено. При повторе собрать runtime state/call order/input evidence; этот риск учитывается до alpha.

Полный solution test suite, OS clipboard, fixed fonts/full golden, physical DPI/device loss, long lifecycle/VRAM и consumer/packages в этой сессии не проверялись. K9 profile/одна подтверждённая оптимизация/повтор baseline выполнены; alpha не завершён. Следующий конкретный шаг —4.9a: минимальное прозрачное окно OpenGL/Vulkan и capability matrix. Дополнительный text blob cache или dirty-subtree layout не являются следующим согласованным этапом.

## Планирование 4.9: прозрачность и собственное оформление окна — предыдущая документационная работа 2026-10-08

По запросу пользователя в [PLAN](PLAN.md#подзадача-49-прозрачные-окна-и-собственное-оформление--добавлена-2026-10-08) добавлены4.9a (проверка оконной композиции OpenGL/Vulkan),4.9b (общая opacity и per-pixel alpha как отдельные режимы),4.9c (собственный заголовок/кнопки/resize),4.9d (опциональный native move/resize/Snap и Windows11 Snap Layouts). Это расширение объёма первой версии перед итоговым alpha; текущий ближайший K9 profile сохраняется. Имена API и presentation adapter ещё не выбраны. Platform/renderer ownership и net10.0/xUnit сохраняются.

**Состояние:** требования записаны;4.9 не реализован и не проверен. Статически прочитан SilkWindowHost: окно создаётся через Silk WindowOptions и имеет borrowed Win32 HWND для clipboard; этим поддержка прозрачности/native Snap не подтверждается. Проверена официальная документация GLFW и Microsoft: whole-window opacity и transparent framebuffer нельзя совмещать на GLFW пути; custom non-client hit testing — направление native интеграции. Риски до prototype: фактическая desktop alpha в каждом GPU backend, сохранение системного Snap при скрытом chrome, DPI/resize и lifecycle hooks. Наличие renderer UI alpha не снимает эти риски.

В предыдущем документационном запуске изменены только PLAN/STATUS и перечень следующих шагов. Выполнено повторное чтение сохранённых разделов и сверка новых пунктов/ссылок/порядка. Build, xUnit, native/GPU, clipboard, publish и profiling тогда не запускались; результаты от2026-10-07 ниже являются предыдущими. На тот момент следующим шагом был CPU/allocation profile K9; он выполнен в текущем запуске выше. Первый шаг4.9 — минимальный прозрачный OpenGL/Vulkan оконный prototype и capability matrix. Нижние старые таблицы этапов/K1–K9 содержат промежуточные summaries; актуальные evidence shared scene/clipboard/controlled K8/K9 находятся в датированных разделах выше этих таблиц.

## Settings performance baseline K9 — предыдущий запуск 2026-10-07

**Реализация.** [SettingsPerformanceProbe](../../ManualTests/AlloyVulkanTest/SettingsPerformanceProbe.cs) запускается через `--settings-baseline` в AlloyVulkanTest. Использует actual compile-linked AlloyTest.View1/SettingsModel,32 строки/195 исходных элементов, view720×1000/viewport900×1100/scale1, dark/default density/Ready без фокуса. Четыре варианта (raster, OpenGL, Vulkan offscreen, Vulkan HUD) × static/property-edit/list-edit. Изменение Name и bounded append/remove измеряются отдельно от Update; в list-edit33строки/200элементов на нечётном состоянии. Proxy surface и transparent profiling Panel фиксируют Update/MeasureCore/ArrangeCore/Render, сохраняют identity controls/row models/generated nodes/UI Vulkan image, проверяют no creates/resize за batch и Dispose/unsubscribe. HUD продолжает scene composition и presentation при static UI, swapchain generation1, presenter-owned handles0 после Dispose.

[PerformanceReport](../../ManualTests/AlloyVulkanTest/PerformanceReport.cs) сохраняет все raw frame samples и JSON/CSV/Markdown summaries, timer calibration, warmup/batch/GC counters, scene/runtime/native revision/asset/source/binary/font fingerprints. [MeasureSettings.ps1](../../ManualTests/AlloyVulkanTest/MeasureSettings.ps1) записывает Windows/CPU/GPU/driver/SDK/Git/power metadata и выполняет независимые sequential Release processes. Runtime/Argentis/backend/native ABI/packages этим подэтапом не менялись; новый harness находится только в manual project. Метод отражён в PLAN и [PERFORMANCE_BASELINE.md](PERFORMANCE_BASELINE.md); запускаемые команды добавлены в [manual README](../../ManualTests/AlloyVulkanTest/README.md#performance-baseline-settings-k9).

**Фактически выполненные final checks**, exit0:

```powershell
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/AlloyPerformance/publish -v quiet
$env:VK_LAYER_PATH=(Resolve-Path TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin).Path
./ManualTests/AlloyVulkanTest/MeasureSettings.ps1 -Executable TestResults/AlloyPerformance/publish/AlloyVulkanTest.exe -OutputDirectory TestResults/AlloyPerformance/correctness -Samples 4 -Warmup 2 -WarmupMilliseconds 0 -Runs 1 -Validation
./ManualTests/AlloyVulkanTest/MeasureSettings.ps1 -Executable TestResults/AlloyPerformance/publish/AlloyVulkanTest.exe -OutputDirectory TestResults/AlloyPerformance/baseline
dotnet build TrueMoon.slnx --no-restore --no-incremental -v quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger 'trx;LogFileName=ui.trx' --results-directory TestResults/AlloyPerformance
./TestResults/AlloyPerformance/verify-baseline.ps1
./ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.exe --settings-baseline --baseline-samples 4 --baseline-warmup 2 --baseline-warmup-ms 0 --baseline-output TestResults/AlloyPerformance/debug-final.json --validation
./TestResults/AlloyPerformance/publish/AlloyVulkanTest.exe --settings-compare --validation
```

Final solution build **0errors/1339warnings**, UI **404passed/0failed/0skipped**. Release publish exit0. Короткие correctness baseline в Debug и published Release — по12cases×4measured frames, все contract assertions прошли, Vulkan validation **0errors/0warnings включая teardown**, OpenGL GetError=NoError. Release shared backend comparison — scales1/1.5/2, по40interaction steps/29script draws на backend плюс restore; layout/model/input и выбранные RGBA pixels с допуском1 совпали, validation0/0. Полный solution test suite и standalone publish в текущем K9 запуске не выполнялись; их прежние результаты ниже исторические.

Два performance-процесса по12cases×500samples (6000кадров на процесс,12 000 всего), warmup≥100frames **и** ≥500ms. Validation в timing выключен; отдельные validation checks приведены выше. Во всех8static batches —0Measure/Arrange/Render,0B/Update,0Gen0/1/2collections; в16edit batches ровно500Measure/Arrange/Render. UI surface Creates/Resize=0 за batch, исходные195nodes/32rows сохранились, Vulkan image не менялся. Timing/counter assertions не утверждают отсутствие всех native allocations/VRAM. Локальный verifier пересчитал12 000raw frames/216phase summaries/216CSVrows: nearest-rank median/p95/mean/bytes/calls совпали, nested intervals/allocations не превышают Update, warmup/node/resource bounds соблюдены. Source/binary/font/native/scene/runtime fingerprints обоих процессов одинаковы.

Final documentation/source verification:6 документов/178local links включая anchors,63changed/untracked text files без NUL/conflict markers/trailing whitespace; git diff --check exit0, index0. Текущие source/binary SHA256 совпадают с измеренным Release report; UI TRX и3 enabled-validation native logs проверены отдельно. Проверки — TestResults/AlloyPerformance/verify-docs.ps1 и docs-verification.log; новые и предыдущие изменения не staged/committed.

**Результат.** Median Update property-edit: raster3.796/3.798ms,GL1.202/1.183ms,Vulkan0.898/0.878ms,HUD1.239/1.200ms. List-edit: raster3.989/3.913ms,GL1.417/1.217ms,Vulkan0.940/0.910ms,HUD1.293/1.309ms. Mean Update allocations~120KB/property и~140KB/list, mutation368B/248B отдельно; render~86–88KB, measure~31–32KB. Эти вложенные bytes/time нельзя складывать с Update повторно. GL Flush/Vulkan recording имеют разные точки завершения; GPU throughput таким сравнением не доказан. GL completion/Vulkan export-return/HUD composition/presentation вынесены отдельно. Median host presentation13.6–15.2ms; статичное Update около timer floor, no-op median0µs/p950.1µs. OpenGL list median отличается на−14.2% во втором запуске, поэтому малые изменения времени требуют повторных сравнений, без arbitrary performance threshold.

Конфигурация: Windows11build26300x64, Ryzen9 9900X12cores/24threads, RTX5070Ti выбран дляGL/Vulkan, NVIDIA driver32.0.16.1692/GL616.92, SDK10.0.401/runtime.NET10.0.12, Release/net10.0, workstation GC/Interactive, no debugger; affinity/priority/power/GC не менялись. NativeSkia4.153.1/ABI1 и PNG hashes прежние; exact native revisions/source+binary+font hashes — в baseline документе и JSON. Шрифты Segoe/system fallback, ещё не доставляемые fixed-font fixtures. Raw reports/environment/logs/publish/TRX и verifier — ignored TestResults/AlloyPerformance; timing reports20261007-215144-run1/run2, Release correctness20261007-214811-run1, Debugdebug-final. Clipboard не читался.

**Промежуточные попытки.** Первые Debug/Release сборки harness использовали guessed presenter resource member names и не собирались; исправлены по фактическому public API. Короткий ранний Debug dry-run прошёл до окончательной проверки UI image/native/source metadata, поэтому его timings не используются как baseline. Один вспомогательный PowerShell read ошибочно поставил pipeline после foreach statement; исправлен, до замеров/проверок результата не доходил. Финальные результаты выше относятся к текущему исправленному коду.

**Следующий конкретный шаг и границы.** Baseline K9 зафиксирован; основная наблюдаемая фаза allocations/time — surface-render, но конкретные call stacks ещё не получены. Выполнить CPU/allocation profile её и text measure/draw пути на этой же сцене, определить lifetime/ownership кандидата на reuse, реализовать одну подтверждённую оптимизацию и повторить baseline + UI/native correctness. Dirty-subtree layout/partial redraw, native/VRAM профилирование, fixed fonts/goldenK2, physical DPImonitor transitionsK3, long soakK7, физический device/context lossK8 и consumer/package delivery5.4/5.5 остаются отдельными требованиями. Baseline не завершает alpha и не является benchmark confidence/budget claim.

## Отказ графики и явное пересоздание 2.4/K8 — предыдущий запуск 2026-10-07

**Реализация.** [UiRenderingException](../../TrueMoon.Alloy/Runtime/UiRenderingException.cs) хранит backend/operation/kind и original cause; DeviceLost/ContextLost/BackendFailure обозначают подтверждённый terminal failure. [UiSession](../../TrueMoon.Alloy/Runtime/UiSession.cs) сохраняет первый RenderingFailure/IsFaulted, сообщает RenderingFailed один раз на owner thread, отменяет focus/capture/hover и queued posts. Все session rendering/input/export/Post/theme entry points после fault отвергаются; VerifyAccess допускает cleanup. Отказ, сообщённый внутри Post или layout без throw, проверяется до следующего Render. Обычный untyped DrawCore error остаётся retryable и сохраняет invalidation.

[UiCleanup](../../TrueMoon.Alloy/Runtime/UiCleanup.cs) сохраняет operation error и выполняет все переданные безопасные cleanup actions. Session Dispose продолжает освобождение дерева/surface/registry observers при cleanup errors; Root caller-owned при ошибке direct Create. IUiRenderSurface.VerifyAvailable проверяет thread/lifetime/lease отдельно от GPU health. Borrowed frame, foreign thread, notification/Update/reentrant Dispose отвергаются до destructive cleanup. CancelInput пытается обработать независимые focus/capture/hover даже при ошибке одного элемента.

Skia GL/Vulkan abandoned context сообщает ContextLost; session GL/Vulkan export helpers фиксируют typed failures. VulkanDevice.Check(ErrorDeviceLost) сообщает DeviceLost с исходным Result error. VulkanTextureLease.AbandonAfterDeviceLoss разрешён только для подтверждённого DeviceLost, освобождает export handle и abandons context без GPU calls; borrowed device/instance/loader живут до UI context teardown. При обычном fault lease всё ещё требуется вернуть после завершённой GPU работы. Return abandoned context пропускает native state update, сохраняя обязательный host completion. Неизвестный wait/current-context failure сохраняется, Skia cleanup использует abandon и не обещает освобождение driver allocations.

[HostedUiWindow](../../TrueMoon.Alloy.Hosting/HostedUiWindow.cs) сохраняет original operation + cleanup errors, catching Closing/render/input/commands внутри native callback boundary. Explicit report без throw также завершает окно с первым failure. Порядок cleanup: UI → presenter/device → window/input, close callback один раз. Host-owned root освобождается при Create failure. Vulkan presenter сохраняет presentation error при Return failure, при подтверждённом DeviceLost abandons lease; teardown проверяет WaitIdle/fences и сохраняет DeviceLost. Presenter/device не разрушаются, если UI/presenter cleanup не завершился. Registry после thread/lease preflight пытается закрыть все сессии при ошибке одной. Конкретный контракт добавлен в PLAN и [Hosting README](../../TrueMoon.Alloy.Hosting/README.md#отказ-графики-и-явное-пересоздание-24k8); backend-independent Alloy остаётся Argentis+BCL, packages/native ABI/assets не менялись.

**Проверки контракта.** [RenderingFailureTests](../../TrueMoon.Alloy.Tests/RenderingFailureTests.cs): 15 методов/18 xUnit cases. Existing tests не изменялись. Source/assertion review через assertion-quality/test-gap-analysis выполнен ограниченно для новых cases; не является coverage/mutation-tool прогоном. Выявленные пробелы Post/layout continuation, independent input cancellation и zip без проверки количества rows закрыты конкретными assertions. Внутренние research/plan/pairing/review artifacts сохранены вне stageable workspace.

| Требование | Evidence текущего запуска |
| --- | --- |
| Kind/operation/backend/cause и constructor guards | `Exception_PreservesClassificationOperationAndOriginalCause`, `Exception_RejectsMissingCauseNamesAndUnknownKind` |
| Terminal Render/Resize, first failure once, cancellation, no subsequent work | `TerminalRenderOrResize_ReportsOnceAndBlocksFurtherWorkUntilExplicitDisposal` |
| External report, posts discarded, observers all attempted, reentrant Dispose guard | `ExternalFailure_DiscardsPendingPostsAndNotifiesEveryObserverWhilePreventingReentrantDisposal` |
| Untyped draw retry | `OrdinaryDrawError_RemainsRetryableAndDoesNotReportTerminalFailure` |
| Failure inside Post/layout without throw prevents draw | `FailureReportedByPostedWork_PreventsThePendingDrawAndCancelsRemainingPosts`, `FailureReportedDuringLayout_PreventsRenderingAfterMeasurementReturns` |
| Input cancellation error still cancels capture/hover and reaches observers/cleanup | `InputCancellationError_DoesNotSkipCapturedElementHoverOrFailureObservers` |
| Borrowed-frame/thread ownership before cleanup | `BorrowedSurface_FaultDoesNotTransferOwnershipOrPermitPrematureDisposal`, `ForeignThread_ReportAndDisposalRejectBeforeMutation` |
| All cleanup actions, cause identity/order and argument validation | `Cleanup_AttemptsEveryActionAndPreservesPrimaryAndCleanupErrorIdentityInOrder`, `Cleanup_ValidatesAllActionsBeforeStartingAndRethrowsSingleCleanupError` |
| Tree/surface/registry observer cleanup errors preserved, once disposal | `SessionDisposal_ReportsAllCleanupErrorsAndStillDetachesTreeAndNotifiesRegistryOnce` |
| Failed Create preserves caller-owned root and both errors | `CreationRollback_KeepsCallerRootAndPreservesAttachmentAndSurfaceCleanupErrors` |
| Actual View1/SettingsModel recreated with preserved row count/identities, new controls/input and no old subscriptions | `ExplicitRecreation_PreservesCallerModelRowsAndCreatesNewTreeWithoutOldSubscriptionsOrFocus` |
| Real raster/GL/Vulkan surface/readback after injected terminal failure and explicit recreation | `RenderingFailureProbe.Exercise`, Debug + published Release |
| Real Vulkan lease retained at fault; invalid abandonment rejected, normal Return unlocks cleanup; result classification | `RenderingFailureProbe.RunAsync`, healthy actual device + synthetic Check result; validation0/0 |
| Registry best-effort / native callbacks / Ready/Completion/StopAsync / retained-model new windows | `RenderingFailureProbe.RegistryCleanup`, `WindowAsync`, `CreationFailureAsync`; GL/Vulkan draw/report/create failures,4 explicit new windows per configuration |

**Фактически выполненные final checks**, exit0:

```powershell
dotnet build TrueMoon.slnx --no-restore --no-incremental -v quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter 'FullyQualifiedName~RenderingFailureTests' --logger 'trx;LogFileName=focused.trx' --results-directory TestResults/AlloyRenderingFailure
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger 'trx;LogFileName=ui.trx' --results-directory TestResults/AlloyRenderingFailure
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/AlloyRenderingFailure/publish-backends -v quiet
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore -o TestResults/AlloyRenderingFailure/publish-standalone -v quiet
./TestResults/AlloyRenderingFailure/run-native.ps1
```

Focused **18 passed/0 failed/0 skipped**, whole UI **404 passed/0 failed/0 skipped** (все прежние386 прошли). Final solution build **0 errors/1339 warnings**, оба publish exit0. Native script последовательно запускает в Debug и published Release `--settings-failure --validation`, `--settings-compare --validation`, `--settings-hud --validation`, standalone `--smoke` и `--vulkan --smoke --validation`: **10/10 exit0**. Comparison3scales×3backend×40steps,29 script draws +restore; HUD90 compositions/36 UI draws/2sessions/5readbacks; standalone GL41frames/Vulkan40frames в обеих конфигурациях. Failure probe: controlled draw/report/create failure, operation/tree/close error identities сохранены, new model windows, registry0. Vulkan validation **0 errors/0 warnings** включая teardown; comparison/failure GL GetError=NoError. OS clipboard не использовался. Логи/TRX/publish/native runner — ignored TestResults/AlloyRenderingFailure; промежуточные logs — TestResults/AlloySharedSettings/k8-*.

**Неуспешные промежуточные попытки.** Первая сборка обнаружила CS1056: UiSession.cs/Rendering.cs/UiRenderingException.cs содержали NUL bytes; причина записи неизвестна. Эти три файла переписаны из уже прочитанного текущего source и внесённых изменений, без Git restore/checkout; final reads/build подтверждают обычный текст. Test/probe compilation сначала использовали несуществующие имена API/internal OpenGL option, исправлены по public API. Две промежуточные unit checks выявили неверный pressed-state fixture и ожидаемую OnInputCancelled ошибку при detach; assertions исправлены. Native checks сначала сравнивали порядок AggregateException.Flatten вместо структуры original/cleanup, затем ожидали pending binding в уже faulted editor; probe исправлен на structural error identity и сохранение caller model отдельно от отменённого binding. Финальные checks после этих исправлений приведены выше. Новый nullable warning HostedUiWindow устранён; final count вернулся к1339.

**Границы и следующий конкретный шаг.** Контракт2.4/K8 и controlled failure/recreate реализованы и проверены. Физические device/context loss, accepted DeviceLost abandonment, native lost-device teardown, driver allocations после abandon и standalone retention при неизвестном completion failure не индуцировались; typed result classification не является доказательством real loss. Пересоздание выполнено на здоровом прежнем device после controlled BackendFailure; настоящий replacement device/context предоставляет host. Полный K8/alpha этим не объявляется завершённым. Следующий шаг по K1–K9/5.4–5.5: **K9 baseline текущей settings сцены** — зафиксировать Windows/GPU/driver/SDK/native revisions, warmup/samples, logical size/element count, измерить layout/draw time и allocations в static/property-edit/list-edit режимах; scene composition/presentation учитывать отдельно. Fixed fonts/full golden/K2/K4, физические DPI transitions, full solution tests, long K7/VRAM и consumer/NuGet delivery остаются. Коммит не создавался.

Final review: `git diff --check` exit0;5 документов,165 local links/anchors и59 changed/new text files проверены на NUL/conflicts/whitespace/final newline. Текущие focused18 и UI404 TRX, все10 final native logs сверены. PNG/native Skia hashes совпали для Debug и обоих publish; delivery.json сохранён с final evidence. Git index0. Последние правки после native runs — тестовые assertions и документы; runtime/backend/host код не менялся.

## Общая сцена raster/OpenGL/Vulkan/HUD 5.1c/5.2–5.3 — предыдущий запуск 2026-10-07

**Реализация.** [AlloyVulkanTest.csproj](../../ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj) compile-link исходные View1/SettingsModel/SettingsRow/LoadStatus/LoadStatusRegion/VolumeMeter/SettingsFormSmoke из AlloyTest; доставляет исходный PNG через PreserveNewest, не зависит от manual executable и не вводит shared assembly/packages. SettingsFormSmoke.Frame принимает optional View1 для вложенной формы HUD, identity checks ограничены этой формой. Standalone caller без аргумента сохраняет прежнее поведение. [AlloyTest Program](../../ManualTests/AlloyTest/Program.cs) выбирает OpenGL по умолчанию или Vulkan через `--vulkan`; тот же View1/model/40-frame script. `--validation` требует Vulkan, bounded smoke считает warning/error messages и отвергает ненулевой результат после teardown.

[SettingsBackendProbe](../../ManualTests/AlloyVulkanTest/SettingsBackendProbe.cs) выполняет40 interaction steps на raster/OpenGL/Vulkan для3 viewports scale1/1.5/2 с logical900×1100. На каждом шаге сохраняет bounds всего дерева и model/rows/focus/selection/scroll/appearance/disabled state; сравнивает все записи и draw count. Readback после static/suspend/restore сравнивает5 selected RGBA samples (theme background, button, PNG, meter, scroll) с tolerance1 на канал; glyph/AA edges не используются. После40steps каждый backend выполняет5 static Update без redraw, zero viewport без draw, restore с одним draw, Dispose формы/branches/generated nodes и model mutation после Dispose без обновления старого editor. Raster/GL CPU image и Vulkan lease/readback используются только для assertions, Vulkan lease возвращается с actual layout в finally.

[SettingsHudProbe](../../ManualTests/AlloyVulkanTest/SettingsHudProbe.cs) включает ту же форму720×1000 в прозрачный Panel game-owned окна1100×1100, alpha metrics overlay/scene button рядом. App регистрирует external Vulkan backend; raw host descriptor заимствует device handles/loader/wait callback. Host owns device/window/compositor/presenter и кадры сцены; UI owns дерево/сессию/Skia output.40-step script тот же, background сцены меняется каждые15 compositions без изменения UI; необработанный и незахваченный ввод идёт сцене. Script проверяет outside passthrough/scene button capture, actual resize1280×1200→minimize/restore→1100×1100, explicit zero UI viewport, первый Dispose с registry0 и новое дерево из той же модели с Unicode Name/Rows. Old focus отменён; новая сессия также маршрутизирует scene input в новые metrics. UI/textures освобождаются перед host device, device.WaitIdle после App stop подтверждает доступность borrowed host. Managed callback failures перехватываются внутри GLFW handlers, после Run становятся managed failure; bound30s. `--settings-hud-demo` интерактивен до Escape/закрытия, scripted assertions отключены.

| Требование | Свежие evidence |
| --- | --- |
| Одни controls/model/list/regions/theme/scroll/input для3 backend | `SettingsBackendProbe.Exercise` + исходный `SettingsFormSmoke.Frame`;3scales×3backend×40steps |
| Layout/state/selected RGBA и retained draw согласованы | `SettingsBackendProbe.Match`,29 script draws на сессию,5 selected samples с tolerance1;5 static Update без draw,+1 restore draw |
| HUD model/list/passthrough/alpha и scene composition отдельно от UI | `SettingsHudProbe.Run`,90 compositions/presents против36 UI draws,5 GPU readbacks |
| Смена UI-сессии из прежней модели, focus cleanup, новое scene routing | `SettingsHudProbe.Run`,2sessions, registry0 между ними и после stop; Unicode Name/Rows сохранены |
| Standalone backend selection на общем script | AlloyTest `--smoke` и `--vulkan --smoke --validation`, по40frames в Debug/Release |
| Borrowed device/validation/lifecycle | HUD raw handles; lease.Return finally, registry/tree0, device.WaitIdle после UI/App teardown; Vulkan0errors/0warnings включая disposal |

**Фактически выполненные проверки.** Все команды exit0 (log redirects опущены). Process-only VK_LAYER_PATH для native Vulkan команд указывает на уже существующий `TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin`; системная конфигурация не менялась.

```powershell
dotnet build TrueMoon.slnx --no-restore --no-incremental
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --logger 'trx;LogFileName=ui.trx' --results-directory TestResults/AlloySharedSettings
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/AlloySharedSettings/publish-backends
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore -o TestResults/AlloySharedSettings/publish-standalone
./ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.exe --settings-compare --validation
./ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.exe --settings-hud --validation
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --vulkan --smoke --validation
./TestResults/AlloySharedSettings/publish-backends/AlloyVulkanTest.exe --settings-compare --validation
./TestResults/AlloySharedSettings/publish-backends/AlloyVulkanTest.exe --settings-hud --validation
./TestResults/AlloySharedSettings/publish-standalone/AlloyTest.exe --smoke
./TestResults/AlloySharedSettings/publish-standalone/AlloyTest.exe --vulkan --smoke --validation
```

UI386passed/0failed/0skipped, existing xUnit cases не менялись/не добавлялись. Solution0errors/1339warnings; both publish exit0. Debug/Release comparison каждый3scales×3backend,40steps,29 script draws +1 restore draw; all bounds/states/pixels совпали. HUD каждый90frames/90compositions/36UI draws/2sessions/5readbacks; standalone каждый40frames. Vulkan comparison/HUD/standalone validation0/0 включая teardown, GL comparison GetError=NoError. Первоначальный HUD35draws прошёл до добавления проверки scene routing новой сессии; final HUD36draws повторно прошёл в Debug/Release. Других неуспешных build/test/native attempts этого подэтапа не было.

PNG hash source/Debug-GPU/published GPU/published standalone совпал: `BB07D1AC6AC509E052F45F2304980DCCBB42B3089DA49BE75C52DA99A3089B3E`. Native Skia hash original/both publish совпал: `96525E8EFC1E3BB4B9C64000307D4D11C378FEDAEEB7C1E62D518EF84CDD1ABE`. Логи/TRX/delivery.json/publish — ignored `TestResults/AlloySharedSettings`. PLAN и оба manual README описывают source sharing/запуск/ownership/ограничения. Production runtime/controls/backend/native ABI/assets/packages не менялись; изменения в manual integration/script/docs.

**Пределы и следующий шаг.** Это функциональный shared-view проход5.2/5.3, не итоговая alpha/K1–K9 сертификация. Fixed-font assets/full golden/text raster equivalence не добавлены; используются существующие system fonts и selected solid pixels. Comparison scales — logical simulation, HUD actual resize здесь scale1; физический Windows DPI transition/native OS input не проверен. OS clipboard не использовался; прежний native clipboard pass не повторялся. Full solution tests, legacy probes, device/context-loss, injected backend failure, interactive `--settings-hud-demo`, long K7 soak/VRAM/driver profiling/K9 baseline/NuGet consumer не запускались. Counters не заменяют VRAM/allocations/time measurements; успешная смена UI-сессии не моделирует device loss. Следующий шаг — согласованный2.4/K8: уточнить backend error→host contract, остановку недопустимой работы, best-effort cleanup и explicit new session из сохраняемой модели, с отдельным evidence controlled injection/real device loss. Коммит не создавался.

Final review/проверка: shared sources не скопированы, callback boundary/lease return/owner disposal проверены; old scene metrics после смены сессии заменены новыми, final scripted passthrough проверяет именно новую ветвь. `git diff --check` exit0;47 changed/new text files без whitespace/conflict/final-newline ошибок. Fences5 документов парны,156 local links/anchors существуют; текущий TRX386/386 и все8 Debug/Release native logs сопоставлены с passing evidence. Verification script/log в ignored TestResults/AlloySharedSettings, Git index0. Последние изменения после executable checks — только документы.

## Windows clipboard native fixture 4.3/5.1c — предыдущий запуск 2026-10-07, 17:35–17:36

Пользователь сообщил «скопировал текст… готово», разрешив использование подготовленного заменяемого fixture. Read-only PowerShell `Get-Clipboard -Raw` до запуска подтвердил точное case-sensitive совпадение строки `Alloy clipboard smoke fixture v1`, length32; содержимое произвольного clipboard не выводилось. Native smoke дополнительно проверяет ту же строку внутри UiSession перед любой записью/restore.

**Свежие проверки**, последовательно, все exit0:

```powershell
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke-clipboard
./TestResults/AlloyClipboardWrite/publish/AlloyTest.exe --smoke-clipboard
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --window-lifetime
./TestResults/AlloyClipboardWrite/publish/AlloyTest.exe --window-lifetime
```

Native OS smoke Debug40/Release41 frames: Latin/Cyrillic/emoji ввод, selection целой `🧑‍💻` графемы, Ctrl+C с повторным native чтением той же графемы, Ctrl+X с обновлением модели, Ctrl+V с восстановлением текста и model/UI binding. Оба сценария прошли остальную interaction сцену и Dispose/detach формы, generated rows/status branches; вывод `OS clipboard: verified`. Это actual SilkWindowHost/Win32 Get/Set на UI owner thread в HostedUiWindow, без controlled IUiClipboard. Успешная публикация через SetClipboardData и последующие native чтения теперь проверены, а не только fake ownership protocol.

Lifecycle Debug6/Release6 OpenGL/Vulkan: live HWND через Run/Closing/caught render failure, повторное чтение после Run, invalid null/NUL write и Get/Set с чужого потока отвергнуты до native записи, Get/Set после Dispose отвергнуты, input освобождён до окна, повторный Dispose безопасен. В отличие от предыдущих неуспешных попыток все6 сценариев каждой сборки завершились.

После всех четырёх запусков независимый `Get-Clipboard -Raw` подтвердил **точное восстановление fixture**. Metadata snapshot: sequence103, formats4, open window0; fixture length32. Probe восстанавливает только текст, не исходные произвольные formats, как согласовано. Sequence/format snapshot не является before/after доказательством сохранения форматов; native запись в этом запуске намеренно выполнялась только на разрешённом fixture. Логи: ignored `TestResults/AlloyClipboardWrite/{debug-os-ready,release-os-ready,debug-lifetime-ready,release-lifetime-ready}.log`, `metadata-ready.json`.

**Пределы и продолжение.** Код/PLAN/API/бинарные артефакты не менялись; использованы проверенные ранее Debug и published Release сборки. Build/xUnit/publish/controlled recovery/factory probes сейчас повторно не запускались, их результаты в следующем разделе. Реальный OS отказ записи с последующим восстановлением не индуцировался: error/cleanup/retry evidence остаётся deterministic tests + controlled window smoke. Предыдущий OpenClipboard/error5 сейчас не воспроизводится на fixture; это не устанавливает его причину. Access/fixture блокер native positive checks снят. Следующий шаг — shared View1/model сцена для5.2–5.3; full backend/HUD/font/DPI/OS-events/soak/alpha проход ещё предстоит. STATUS и sample README обновлены, коммит не создавался.

## Windows clipboard запись и recovery 4.3/5.1c — предыдущий запуск 2026-10-07

**Реализация и согласованное решение.** Пользователь разрешил реализовать рекомендации: общий Win32 read/write, явное владение памятью и сохранение UI после operational clipboard errors. [Win32Clipboard](../../TrueMoon.Alloy.Platform.Silk/Win32Clipboard.cs) готовит UTF-16 draft до Open; [Win32ClipboardApi](../../TrueMoon.Alloy.Platform.Silk/Win32ClipboardApi.cs) использует GlobalAlloc(GMEM_MOVEABLE|ZEROINIT), lock/copy/unlock, EmptyClipboard/SetClipboardData. Draft освобождается при отказе до передачи; после успешной публикации принадлежит Windows даже при Close failure. Все operation/cleanup errors сохраняются в nested AggregateException. Open error5 допускает десять10ms waits, другие ошибки не повторяются. Изменение clipboard после EmptyClipboard не откатывается. Это те же replacement semantics, что у прежнего GLFW setter; нового обещания сохранения произвольных форматов нет. Read memory остаётся borrowed. Native ABI renderer/packages не менялись.

[SilkWindowHost](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs) оборачивает только operational Win32/invalid-data/GLFW errors и их aggregates в [UiClipboardException](../../TrueMoon.Alloy/Runtime/UiClipboardException.cs), сохраняя Read/Write и cause. Owner-thread/disposed/null/NUL guards работают до native записи; programming errors не понижаются до operational. [UiSession](../../TrueMoon.Alloy/Runtime/UiSession.cs) перехватывает только этот тип в routed input, сообщает ClipboardFailed и возвращает handled input. Прямой Get/Set и ошибки подписчика продолжают распространяться; Dispose снимает подписчиков. TextBox уже записывал clipboard до удаления выделения при Cut, изменения контрола для recovery не потребовались. PLAN и Hosting README фиксируют контракт.

Первый setter patch снова отклонён automatic approval review из-за существующих18 форматов. Повторный review принял патч после предъявления явного разрешения пользователя, эквивалентных прежних setter semantics и уже установленного exact-fixture guard. Это разрешение реализации кода, не факт выполнения native записи. Текущего review-блокера реализации нет.

[SettingsFormSmoke](../../ManualTests/AlloyTest/SettingsFormSmoke.cs) допускает native copy/cut/paste **только** если Get возвращает точную строку `Alloy clipboard smoke fixture v1`; проверка стоит до write/restore try-finally. Restore сохраняет только текст fixture. [ClipboardFailureSmoke](../../ManualTests/AlloyTest/ClipboardFailureSmoke.cs) через DI-декоратор IUiSessionFactory подставляет controlled clipboard в настоящий HostedUiWindow: проверяет три ошибки, сохранение редактора, успешные повторы и registry0 после закрытия. OS clipboard этот режим не использует. [WindowLifetimeProbe](../../ManualTests/AlloyTest/WindowLifetimeProbe.cs) дополнен invalid-text/owner-thread/write-after-dispose guards; native read остаётся обязательной частью probe.

**Точное test evidence.** [Win32ClipboardTests](../../TrueMoon.Alloy.Tests/Win32ClipboardTests.cs):19 methods/31 cases, из них новые9/14. [ClipboardInteractionTests](../../TrueMoon.Alloy.Tests/ClipboardInteractionTests.cs):8 methods/13 cases, compile-linked actual View1/TextBox. UI tests также compile-link настоящий Win32ClipboardApi для native memory roundtrip без доступа к системному clipboard; AllowUnsafeBlocks нужен LibraryImport generator, новых dependencies нет.

| Требование | Evidence |
| --- | --- |
| Empty/Unicode draft, Prepare→Open→Publish→Close, transfer без Free | `WriterSuccess_PreparesBeforeOpenTransfersBeforeCloseAndDoesNotFree` |
| Transient1/10, persistent11 и other error; draft освобождён без Publish/Close | `WriterTransientAccessDenied_RetainsDraftUntilPublish`, `WriterOpenFailure_FreesDraftWithoutPublishingOrClosing` |
| Allocation/publish/close/free failures, все causes; успешный transfer необратим | `AllocationFailure_DoesNotOpenOrPublish`, `PublishFailure_ClosesAndFreesUntransferredDraft`, `PublishCloseAndFreeFailures_PreserveAllErrorsInOrder`, `SuccessfulPublishAndCloseFailure_NeverFreeSystemOwnedMemory` |
| null/NUL до Allocate, native UTF-16 empty/Unicode с repeated read/unlock/free | `InvalidWriterText_IsRejectedBeforeAllocation`, `NativeGlobalMemory_Utf16RoundTripAndRepeatedReadReleaseBorrowedLock` |
| Copy/cut/paste failure: value/model/focus/selection/static frame сохранены, notification и успешный retry | `ClipboardFailure_ReportsOperationAndPreservesActualDemoEditorUntilRetry` |
| Без подписчика ввод handled; direct access throws без notification | `ClipboardFailure_WithoutSubscriberRemainsHandledAndSessionUsable`, `DirectClipboardAccess_ThrowsTypedFailureWithoutInputNotification` |
| Programming/observer exceptions распространяются; empty selection не обращается к сервису | `UnexpectedClipboardProviderFailure_IsNotSilenced`, `ClipboardObserverFailure_PropagatesAndDoesNotModifyEditor`, `CopyAndCutWithoutSelection_DoNotAccessClipboard` |
| Clipboard publication может состояться до отказа, editor не меняется; invalid operation/null cause | `FailureAfterPublication_PreservesEditorWithoutPromisingClipboardRollback`, `ClipboardException_RejectsInvalidOperationAndMissingCause` |

Reader/parser evidence прежних17 cases находится в следующем историческом разделе; все они повторно прошли. Final quality review: fake проверяет observable protocol/ownership, UI asserts используют actual demo/model и сохранённые исходные значения; unexpected exceptions и post-publication side effect проверены отдельно. Неподтверждённое native ownership transfer не выдаётся за доказанное тестом памяти. Coverage/empirical mutation не запускались. Roslyn pairing выполнен один раз:1649 sources/212 tests/189 paired/1460 unpaired — эвристика source-name pairing, не измерение coverage. Internal research/plan/status/pairing находятся в Windows temp вне stageable workspace.

**Свежие успешные команды** (все exit0; перенаправление логов опущено):

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter 'FullyQualifiedName~Win32ClipboardTests|FullyQualifiedName~ClipboardInteractionTests' --logger 'trx;LogFileName=focused.trx' --results-directory TestResults/AlloyClipboardWrite
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --logger 'trx;LogFileName=full.trx' --results-directory TestResults/AlloyClipboardWrite
dotnet build TrueMoon.slnx --no-restore --no-incremental
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore -o TestResults/AlloyClipboardWrite/publish
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke-clipboard-failure
./TestResults/AlloyClipboardWrite/publish/AlloyTest.exe --smoke-clipboard-failure
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --collection-failure
./TestResults/AlloyClipboardWrite/publish/AlloyTest.exe --collection-failure
```

Focused44 passed/0 failed/0 skipped; UI386 passed/0 failed/0 skipped (359 прежних+27 новых). Solution0errors/1339warnings; Release publish exit0. Recovery smoke Debug41/Release40 frames вместе с обычной interaction сценой, три сообщения Write/Write/Read, successful C/X/V retries, UI disposed/registry0. Factory failure оба режима: initial/update→Completion/StopAsync, subscriptions/registry0, once-only draft/tree disposal. NativeGlobalMemory тесты реально выполнились на Windows, не skipped. На final review assertions дополнены проверкой реального lock count через GlobalFlags после Allocate и обоих Read; focused44 и full386 повторно прошли. Production после solution build/publish не менялась, кроме уточняющего комментария о владении.

**Неуспешные попытки и пределы.** Свежий `--window-lifetime` Debug и published Release остановился на первом Get после Run: UiClipboardException(Read) с Win32Exception5/OpenClipboard. Шесть сценариев целиком в этих запусках не прошли; прежние6+6 pass не засчитываются. Guard checks до первого Get выполнены, after-dispose guard в текущем native запуске не достигнут. Предварительный controlled-native-lock harness трижды не смог получить OpenClipboard(NULL/helper HWND), также error5; настоящий OS отказ записи/восстановление этим не проверены. Последний diagnostic GetOpenClipboardWindow0/pid0/tid0 не устанавливает причину отказа. Harness заменён controlled IUiClipboard, OS content не менялся. First focused compile выявил неверный новый test ctor, исправлен;42/42 перед добавлением post-publication cases не является final44. First demo build имел relative Silk.NET namespace error, исправлен global::Silk.NET до успешных checks. Логи: ignored `TestResults/AlloyClipboardWrite/{focused,full,solution-build,publish,debug-recovery,release-recovery,debug-collection-failure,release-collection-failure,debug-lifetime,release-lifetime,debug-failure}.log`, TRX и publish рядом.

**Блокер и следующий шаг.** Пользователь ещё не сообщил о подготовке fixture; native positive `--smoke-clipboard` в этом запуске не выполнялся. После подготовки точной строки повторить read-only lifetime и positive OS smoke в Debug/published Release из контекста, где clipboard доступен. Текущие metadata sequence61/formats18/open window0; snapshot после проверок, не before/after доказательство неизменности sequence. Native write path/успешный SetClipboardData transfer и реальный OS recovery остаются незакрытыми. Full solution tests, полный raster/OpenGL/Vulkan/HUD/font/DPI/OS-events/soak/GPU validation/native heap проход не выполнялись. После clipboard — общая View1/model сцена для5.2–5.3; 5.1c/alpha не закрыты. Git index пуст, коммит не создавался.

Final static verification: `git diff --check` exit0;42 changed/new text files без whitespace/conflict/final-newline ошибок. Fences четырёх документов парны,133 local file links существуют; fragment anchors в этом запуске отдельно не проверялись. Все27 exact clipboard test methods сопоставлены с44 passing cases свежего focused TRX. Две preliminary ошибки нового verification script (включил fake method и использовал Git root-relative paths из src) исправлены, final script exit0. Скрипт/логи в ignored TestResults/AlloyClipboardWrite; внутренние research/plan/status/pairing вне workspace, index0. Последние изменения после executable checks — test assertions с повторными focused/full pass, уточняющий ownership comment и документация.

## Windows clipboard чтение 4.3/5.1c — предыдущий запуск 2026-10-07

**Диагностика.** Rider остановлен в SilkWindowHost constructor после Initialize/CreateInput (тогда line50): fresh stack `SilkWindowHost..ctor → HostedUiWindow.Run:53`, owner thread `TrueMoon Alloy UI`, managed thread5, `NativeWindow.IsInitialized=true`, keyboards count1, native window pointer nonzero. Вычисление методов отключено (`Implicit evaluation is disabled`), поэтому GetText в debugger не выполнен. Два agent breakpoints удалены, собственная session остановлена;21 user breakpoints не менялись. Текущая loaded GLFW DLL сообщает FileVersion/ProductVersion3.4.0, SHA256 `A107A8E8378527897D5E99F3A53D01A7289EF5FDA564952FBEC2769386ECCD58`; managed Silk.NET2.23.0 revision `94605142f7b7bd6e69c9201e8e721d245c69eb7e`. Это версия/hash бинарного файла, не доказательство точной native build revision.

Read-only native probe открыл clipboard через NULL и helper HWND GLFW успешно; clipboard содержит18 форматов, Unicode text недоступен, GLFW вернул error65545/FormatUnavailable. Отдельный managed probe на owner thread с реальным SilkWindowHost поймал FormatUnavailable; после него `GetOpenClipboardWindow` указывает на HWND собственного процесса (pid42812/thread23632), повторный OpenClipboard(NULL) вернул0/error5. Неизменённый baseline `--smoke-clipboard` также завершился FormatUnavailable до записи. Это подтверждает дефект cleanup: [Silk.NET Windows error callback](https://github.com/dotnet/Silk.NET/blob/v2.23.0/src/Windowing/Silk.NET.GLFW/Glfw.cs) бросает исключение; [GLFW3.4 reader](https://github.com/glfw/glfw/blob/3.4/src/win32_window.c) вызывает error callback до CloseClipboard. Результаты объясняют воспроизводимый lock leak; происхождение каждой прежней AccessDenied попытки отдельно не доказано. Clipboard content не выводилось и не менялось. Попытка создать отдельную Windows window station для изолированного native fixture отказала CreateWindowStationW/error5; GPU/clipboard проверки в ней не состоялись.

**Реализация.** [SilkWindowHost.GetText](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs) выбирает [Win32Clipboard](../../TrueMoon.Alloy.Platform.Silk/Win32Clipboard.cs) для Windows/Win32 HWND; другие платформы сохраняют прежний Silk keyboard путь. [Win32ClipboardApi](../../TrueMoon.Alloy.Platform.Silk/Win32ClipboardApi.cs) использует net10 LibraryImport, borrowed HWND/HGLOBAL, возвращает null без текстового формата, копирует UTF-16 только в пределах GlobalSize и требует terminator. GlobalUnlock/CloseClipboard выполняются в finally; отсутствующий текст и ошибки не оставляют открытый clipboard. Error5 допускает десять retry waits по10ms; остальные/persistent errors наблюдаемы. Ошибки чтения и закрытия сохраняются обе в AggregateException. GetText после host Dispose отвергается. `IUiClipboard` XML уточняет null/no-text/access-errors; [PLAN](PLAN.md) явно фиксирует это решение.

Новый Windows setter **не применён**: automatic approval review отклонил патч с EmptyClipboard из-за риска удаления существующих18 форматов. SetText остаётся прежним через Silk.NET. [SettingsFormSmoke](../../ManualTests/AlloyTest/SettingsFormSmoke.cs) теперь останавливает `--smoke-clipboard` до записи, если прежний текст отсутствует; probe сохраняет только текст, не все форматы, что явно указано в README. [WindowLifetimeProbe](../../ManualTests/AlloyTest/WindowLifetimeProbe.cs) дважды читает OS clipboard после Run и проверяет отказ после Dispose. Никакой запуск copy/cut/paste после исправления не выполнен. Next setter и native test требуют согласованного fixture, замену которого разрешено выполнить.

Focused tests compile-link только реальный Win32Clipboard helper, без добавления Silk packages/ProjectReference в UI tests. [Win32ClipboardTests](../../TrueMoon.Alloy.Tests/Win32ClipboardTests.cs): **10 methods /17 cases**; fake IWin32ClipboardApi доказывает порядок/error/retry протокол, parser читает настоящие выделенные UTF-16 buffers. Точные требования/evidence:

| Требование | Evidence |
| --- | --- |
| Нетекстовый clipboard/null/repeated release | `NontextClipboard_ReturnsNullAndClosesBeforeNextRead` |
| Error5 transient1/10 failures, persistent11, other error без retry | `TransientAccessDenied_RetriesThenReadsAndCloses`, `PersistentAccessDenied_StopsAfterTenWaitsWithoutReadingOrClosing`, `OtherOpenError_IsReportedImmediatelyWithoutRetryOrClose` |
| Format/read failure cleanup, close failure и обе ошибки | `FormatOrReadFailure_ClosesAndPreservesOriginalError`, `CloseFailure_IsObservableAfterSuccessfulRead`, `ReadAndCloseFailures_PreserveBothErrorsInOrder` |
| Empty/Unicode/graphemes/first terminator | `DecodeText_UsesUtf16AndFirstTerminatorWithinBorrowedBuffer` |
| Size0/1/odd/overflow и missing terminator/bounds | `DecodeText_InvalidSizeIsRejectedBeforeReadingPointer`, `DecodeText_MissingTerminatorDoesNotReadBeyondDeclaredBuffer` |

**Фактические проверки**, команды exit0:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --filter FullyQualifiedName~Win32ClipboardTests --logger 'trx;LogFileName=focused.trx' --results-directory TestResults/AlloyClipboard
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyClipboard
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore --verbosity quiet -o TestResults/AlloyClipboard/publish
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --window-lifetime
./TestResults/AlloyClipboard/publish/AlloyTest.exe --window-lifetime
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
./TestResults/AlloyClipboard/publish/AlloyTest.exe --smoke
```

Focused17 passed/0 failed/0 skipped; UI359 passed/0 failed/0 skipped (342 прежних+17). Build0errors/1339warnings, publish exit0. Native lifetime6 scenarios Debug и6 published Release, каждый дважды читает clipboard, сохраняет live handle через Run/Closing/failure, отвергает GetText после Dispose. Release metadata capture: sequence unchanged=true, format count18→18, open clipboard window0, native child exit0. Smoke Debug40/published Release42 frames, оба OS clipboard:not requested. Логи/TRX/metadata/publish — ignored `TestResults/AlloyClipboard`. Два preliminary xUnit analyzer warnings исправлены до финальной UI suite; окончательный focused запуск использует этот test binary. После executable checks изменены только комментарии/XML и документы; текст lifetime output возвращён к проверенной версии.

**Оставшиеся проверки и следующий шаг.** Согласовать Windows clipboard запись и безопасный test fixture; завершить native OS Unicode copy/cut/paste, отказ/cleanup/retry setter и Debug/published Release smoke. Реальный native decoder с CF_UNICODETEXT пока не проверен: текущий clipboard нетекстовый; headless parser Unicode проверен отдельно. Нет полного solution test run, новых backend/HUD/font/DPI/OS event injection/soak/GPU validation/native heap checks. Collection failure probes не повторялись в этом запуске. После clipboard — общая View1/model сцена для raster/OpenGL/Vulkan/HUD5.2–5.3 и alpha проход. 5.1c/alpha не закрыты, Git index пуст; коммит не создавался.

## Взаимодействия 5.1c /4.1–4.7 — предыдущий запуск 2026-10-07

**Реализация.** `UiProperties.Padding`/`Spacing` и Get/Set/Clear на [Element](../../TrueMoon.Argentis/Element.cs)/[StackBase](../../TrueMoon.Argentis/StackBase.cs), [Theme](../../TrueMoon.Argentis/Style.cs) с валидируемыми ButtonPadding/EditorPadding/StackSpacing. Local → style → theme priority применяется к новым spacing properties; default theme сохраняет прежние padding button12/8, checkbox36/8, editor8 и stack0. Button/CheckBox/TextBox получают theme padding без constructor local override; disabled CheckBox/ProgressBar используют Theme.Disabled. ChildClipBounds согласует drawing/hit testing, ScrollViewer исключает padding; BringIntoView и UiSession.Focus раскрывают focused content во вложенных viewport с поправкой на actual delta. Исправлены secondary pointer Slider gesture и очистка focus только от primary unhandled click. Повторный Save/Clip нужен только когда child viewport отличается от Bounds, обычные контейнеры сохраняют прежний путь.

[View1](../../ManualTests/AlloyTest/View1.cs)/[SettingsModel](../../ManualTests/AlloyTest/SettingsModel.cs): Dark/Light и Compact toggle, ControlsEnabled для группы формы, постоянные существующие nodes, inherited theme для generated rows/conditional branches. [VolumeMeter](../../ManualTests/AlloyTest/VolumeMeter.cs) использует IDrawingContext и нормализованное ProgressBar.Value; readonly Bind показывает Volume модели. Image48×48 показывает доставленный [PNG32×32](../../ManualTests/AlloyTest/Assets/alloy-mark.png); source borrowed у Image, decoded Skia source принадлежит View1.Own и освобождается после детей. PNG создан программно как checker двух цветов, external assets не использованы. Build/publish Content PreserveNewest; SHA256 исходного/Debug/published PNG совпал: `BB07D1AC6AC509E052F45F2304980DCCBB42B3089DA49BE75C52DA99A3089B3E`. Окно900×960. Sample sources Compile-linked в существующий UI xUnit проект без manual executable/App/Silk reference или новых packages.

Точное evidence **33 methods /78 cases** из [ThemeSpacingTests](../../TrueMoon.Alloy.Tests/ThemeSpacingTests.cs) (7/26), [ControlInteractionTests](../../TrueMoon.Alloy.Tests/ControlInteractionTests.cs) (20/41), [DemoInteractionTests](../../TrueMoon.Alloy.Tests/DemoInteractionTests.cs) (6/11):

| Требование | Evidence |
| --- | --- |
| Theme defaults, invalid padding/spacing, zero/adjacent positive | `DefaultTokens_PreserveExistingControlPaddingAndMeasuredSizes`, `InvalidPaddingOnEveryEdge_RejectsLocalStyleAndThemeTokensBeforeChanges`, `InvalidSpacing_RejectsLocalStyleAndThemeTokenBeforeChanges`, `ZeroAndNearestPositiveTokens_AreAcceptedAndInherited` |
| Local/style/theme/Clear, inherited children и layout/equality | `TypedPaddingAndSpacing_LocalStyleThemeClearFollowEffectivePriority`, `TypedSetAndClear_InvalidateLayoutOnceAndEqualAssignmentsKeepFrameStatic`, `ThemeTokens_UpdateExistingAndNewControlsWithoutOverridingLocalSpacing` |
| Button/CheckBox repeat, press/cancel, secondary/half-open boundaries | `Button_KeyboardRepeatActivatesOnceAndFocusLossCancelsRelease`, `ButtonAndCheckBox_DisablingDuringPressCancelsInputWithoutActivation`, `Button_NonprimaryPointerAndHalfOpenReleaseEdgeDoNotActivate` |
| Slider bounds/secondary/arrow/no-redraw/disabled cancellation | `Slider_DragOutsideBoundsClampsAndNonprimaryButtonsCannotChangeOrEndGesture`, `Slider_ArrowAtEndpointDoesNotChangeValueOrRedrawAndCancelledDragStaysStopped`, `Slider_DisabledAncestorCancelsCapturedDragBeforeFurtherValueChanges` |
| Progress/disabled visuals/caret/selection/passive focus | `ProgressBar_DrawsExactNormalizedExtentAndDoesNotTakeKeyboardFocus`, `ProgressBarAndSlider_InvalidValuesPreservePriorValueAndDoNotInvalidate`, `DisabledControls_DrawDisabledTextCheckedMarkAndProgressFill`, `TextBox_SelectionAndCaretUseDistinctDrawingGeometryAndDisabledInputCannotEdit` |
| Tab/ShiftTab + demo keyboard/button/checkbox/slider/disabled fields | `TabAndShiftTab_WrapEligibleInteractiveNodesAndSkipHiddenDisabledAndPassiveNodes`, `DemoKeyboard_ThemeCheckboxSliderAndTabDriveModelAndDisabledFieldsStayInert` |
| Wheel bubbling/boundaries/extent shrink/clipped hits | `NestedScroll_WheelBubblesFromChildAndThenFromInnerBoundaryToOuter`, `ScrollClipping_PreventsOverflowingButtonFromStealingSiblingHits`, `ScrollExtentShrinkAndHiddenContent_ClampCurrentOffsetAtEveryRemainingRange`, `PaddedScroll_ClipsDrawingAndHitTestingToSameInnerViewport` |
| BringIntoView validation/minimal delta/clamp/oversized/nested focus | `BringIntoView_UsesPaddedViewportMinimalDeltaAndExtentClamp`, `BringIntoView_InvalidRectanglePreservesOffsetAndDoesNotRedraw`, `FocusNestedOffscreenControl_RevealsItFromInnerToOuterUsingActualScrollDelta` |
| Borrowed images, real decode/Skia pixels/packaged image/background | `Image_SourceReplacementAndControlDisposalKeepBorrowedImagesAlive`, `Image_RealSkiaDecodeDrawAndBorrowedReuseProduceExactPixels`, `RealDemoIcon_RendersPackagedCheckerColorsAndThemeBackgroundThroughSkia` |
| Demo palette/density preserves nodes/focus/graphemes/capture/scroll | `AppearanceAndDensity_ChangeExistingTreeWhilePreservingEditorGraphemesFocusCaptureAndScroll` |
| Latin/Cyrillic/emoji/combining editing и injected clipboard | `DemoEditor_LatinCyrillicEmojiAndCombiningClustersRespectClipboardAndEditingBoundaries` |
| Custom painted meter и once-only/static lifecycle | `CustomMeter_UsesSharedVolumeBindingExactFillAndLocalizedDrawing`, `StaticDemo_DoesNotRedrawAndDisposesEveryRetainedNodeAndOwnedResourceOnce` |

**Фактические финальные проверки**, следующие команды exit0:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --filter 'FullyQualifiedName~ThemeSpacingTests|FullyQualifiedName~ControlInteractionTests|FullyQualifiedName~DemoInteractionTests' --logger 'trx;LogFileName=focused.trx' --results-directory TestResults/AlloyInteractions
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyInteractions
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore --verbosity quiet -o TestResults/AlloyInteractions/publish
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
./TestResults/AlloyInteractions/publish/AlloyTest.exe --smoke
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --collection-failure
./TestResults/AlloyInteractions/publish/AlloyTest.exe --collection-failure
```

Focused **78 passed/0 failed/0 skipped**, UI **342 passed/0 failed/0 skipped** (264 прежних +78). Финальный solution build **0 errors/1339 warnings**, publish exit0. Native smoke по **3 последовательных запуска**: Debug40/40/41 frames, published Release40/40/40; editing/form/list/regions, theme/density retention, disabled group/re-enable, Tab/ShiftTab/Space/Enter, Latin/Cyrillic/ZWJ/Delete/Backspace/Home/End, Slider capture/drag outside/clamp/release, wheel Offset36→72, auto-scroll focused last editor, FocusLost, image/meter, static redraw и generated branch/row Dispose/detach прошли. `--smoke` явно сообщает `OS clipboard: not requested`. В обоих final `--collection-failure` initial/update ошибки дошли до Completion/StopAsync, registry/subscriptions0 и drafts+tree disposed once. UI suite запущен после финального production clip/input fix; subsequent executable edits — только nullable annotations и разделение smoke flags, после чего solution build/publish пересобраны и focused78 повторён. Логи/TRX/publish — ignored `TestResults/AlloyInteractions`.

**Отдельная неуспешная проверка OS clipboard:**

```powershell
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke-clipboard
./TestResults/AlloyInteractions/publish/AlloyTest.exe --smoke-clipboard
```

Обе final команды имеют child exit **-532462766**: `Silk.NET.GLFW.GlfwException`, PlatformError/Win32 Failed to open clipboard/AccessDenied в SilkWindowHost.GetText при сохранении clipboard перед сценарием. Copy/cut/paste и restore до этого не дошли; исходное содержимое clipboard не менялось и не выводилось. Подготовленные probes используют UiSession.Get/SetClipboardText и должны сохранить/восстановить прежний текст при успешном доступе. Clipboard через injected IUiClipboard полностью прошёл в actual-demo headless tests; отдельный host PowerShell Get-Clipboard завершился успешно без вывода содержимого. Это **не доказательство общей недоступности Windows clipboard или ошибки модели/TextBox**; причина различия GLFW/host пока не установлена. Аналогичные две preliminary native попытки также не прошли. Попытка IDE terminal launch не вернула result и была отменена, успешным запуском не считается. [GLFW Win32 source](https://github.com/glfw/glfw/blob/3.4/src/win32_window.c) документирует ограниченные OpenClipboard retries, но точная revision текущей native GLFW и причина отказа ещё не сопоставлены; это контекст диагностики, не подтверждённый root cause. Ошибка передана неизменённым Hosting callback boundary, unwind через managed application completion; native crash не заявляется.

**Review/промежуточные результаты.** Assertion-quality и статический pseudo-mutation review завершены; coverage/empirical mutation не запускались. Once narrow Roslyn pairing Argentis44 sources/0 tests: sibling UI tests вне scan root, это не coverage. Internal research/plan/status и pairing.json находятся в temp non-stageable каталоге. First focused run49/51: один ошибочный transparent pixel expectation исправлен в новом test, другой выявил secondary PointerDown focus cancellation в runtime — production исправлена. Первый full run341/342: лишний child Save/Clip нарушил существующий restoration test; production путь исправлен без изменения прежних264 tests. Предварительный solution build имел1341 warnings из-за двух новых nullable предупреждений smoke; они исправлены, финальный build1339. Эти attempts не подменяют final passing results.

Финальная статическая проверка: `git diff --check` exit0; 32 changed/new text files без whitespace/conflict/final-newline ошибок, отдельный PNG проверен decode/pixels/hash delivery (всего33 files). Fences четырёх документов парны, все113 локальные ссылки/anchors существуют, все33 текущих exact test method names сопоставлены со свежим focused TRX. Логи/скрипт в ignored `TestResults/AlloyInteractions`, internal research/plan/status/pairing отсутствуют среди changes, Git index пуст. Последние изменения после исполняемых checks — документация.

**Границы и следующий шаг.** 4.5/4.6 spacing contract и функциональная standalone сцена реализованы/проверены, но **4.3/5.1c не закрыты полностью из-за GLFW OS clipboard**. Следующий конкретный шаг — установить причину AccessDenied на owner thread с точной native GLFW revision/window/thread/desktop evidence, затем повторить `--smoke-clipboard` Debug/published Release. После этого адаптировать ту же View1/model сцену к shared raster/OpenGL/Vulkan comparison/HUD (5.2–5.3). Не запускались полный solution test suite, new Vulkan/HUD/backend comparison, OS event injection/font golden/DPI migration, long soak/native debugger/profiling/package consumer; alpha не завершена. Packages/native ABI/Hosting code/Platform code/Git index не менялись.

## Условные области 3.5d и завершение 5.1b — предыдущий запуск 2026-10-07

**Реализация.** [LoadStatus](../../ManualTests/AlloyTest/LoadStatus.cs) — immutable phase/message snapshot; [LoadStatusRegion](../../ManualTests/AlloyTest/LoadStatusRegion.cs) — внутренний виджет примера на обычных Bind/ContentControl.SetContent. Фабрика готовит ветвь до замены. Ошибка подготовки сохраняет старый child и displayed status; desired property/model уже могут содержать новое состояние, явный RefreshContent позволяет повторить попытку. Виджет очищает принятые unowned drafts и отсоединённую старую ветвь, сохраняет чужое владение, не освобождает accepted child при postcommit notification error. Одиночная ошибка сохраняет тип; notification/cleanup errors агрегируются. Очередь owner thread, attachment guards, coalescing и equality исключают stale updates и лишние rebuild/redraw. Общие ownership/API библиотеки не менялись.

[SettingsModel](../../ManualTests/AlloyTest/SettingsModel.cs)/[View1](../../ManualTests/AlloyTest/View1.cs) показывают loading/error/ready, ProgressBar и действие «Повторить»; кнопки управляют состоянием модели. Реальный сетевой запрос и async cancellation не реализуются в этом подэтапе. Форма и список остаются соседними ветвями. [SettingsFormSmoke](../../ManualTests/AlloyTest/SettingsFormSmoke.cs) расширен transitions/retry, сохранением строк/focus/grapheme selection/scroll и Dispose всех замеченных ветвей. Точные исходники виджета Compile-linked в существующий xUnit проект; новых package/ProjectReference на manual executable/App/Silk нет.

Точное headless evidence из [ConditionalRegionTests](../../TrueMoon.Alloy.Tests/ConditionalRegionTests.cs), **25 methods /35 cases**:

| Требование | Evidence |
| --- | --- |
| Initial Loading/Error до layout | `InitialNondefaultBinding_ReplacesDefaultBranchDuringUpdateBeforeLayout` (2 cases) |
| Все phases/messages, coalescing и retry input | `BoundTransitions_LoadingErrorReadyAndMessageReplaceOnlyTheirBranch`, `Coalescing_SkipsIntermediateBranchesAndFactoryReadsLatestSnapshot`, `EmptyMessage_IsValidForEveryDefinedPhase` (3), `ErrorBranchRetryButton_UpdatesModelAndReplacesBranchOnNextUpdate` |
| Factory failure, retained neighbor state и recovery | `FactoryFailure_KeepsOldBranchAndNeighborInputScrollAndSubscriptionsUntilRefreshRecovers`, `DetachedFactoryFailure_LeavesDesiredStatusAndOldBranchAvailableForExplicitRefresh` |
| Invalid results/foreign ownership/ancestors и cleanup drafts | `InvalidFactoryResult_PreservesBranchAndNeverDisposesForeignOrAncestor` (6), `InvalidCandidateSubtree_IsDisposedWithItsResourcesAfterValidationFailure`, `FactoryThrowBeforeReturn_CleansFactoryOwnedAllocationAndPreservesAcceptedBranch` |
| Once-only old subtree/input/subscriptions cleanup | `AcceptedReplacement_DisposesOldSubtreeSubscriptionsAndInputExactlyOnce` |
| Postcommit observers/accepted child и error aggregation | `OldDetachObserverFailure_CommitsNewBranchNotifiesOthersAndCleansOldWithoutFactoryRetry`, `CandidateAttachmentObserverFailure_KeepsAcceptedLiveChildAndDisplayedSnapshot`, `NotificationAndOldCleanupErrors_AggregateAfterCommitAndFinishAllResources`, `RejectedDraftCleanupFailure_ReportsValidationAndCleanupWhilePreservingOldBranch` |
| Equality/static redraw | `EqualSnapshotOrExplicitRefresh_PreservesBranchAndDoesNotRedraw` |
| Detach/reattach/transfer/background stale work | `DetachReattach_DropsPendingRefreshAndRereadsChangesMadeWhileDetached`, `ReattachWithEqualStatus_PreservesOldChildAndRestoresOneModelSubscription`, `BackgroundNotification_OnlyReadsAndCreatesBranchDuringOwnerUpdate`, `TransferToWorker_DropsOldQueuedAndInflightWorkAndRefreshesOnNewOwner` |
| Detached immediate application/same child reuse | `DetachedStatusChange_AppliesImmediatelyAndSamePreviousNodeCanBeReused` |
| Validation/access/dispatcher retry | `InvalidStatus_RejectsBeforePropertyOrBranchChanges` (3), `InvalidBoundStatus_ReportsDuringUpdateAndNextNotificationRecovers`, `NullFactoryDisposedRegionAndForeignThreadAccess_AreRejected`, `DispatchFailure_RefreshCanRetryWithoutReplacingUnchangedBranch` |

**Фактические проверки**, все exit0:

```powershell
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --filter 'FullyQualifiedName~ConditionalRegionTests' --logger 'trx;LogFileName=conditional-regions.trx' --results-directory TestResults/AlloyRegions
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyRegions
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore --verbosity quiet -o TestResults/AlloyRegions/publish
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
./TestResults/AlloyRegions/publish/AlloyTest.exe --smoke
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --collection-failure
./TestResults/AlloyRegions/publish/AlloyTest.exe --collection-failure
```

Focused **35 passed/0 failed/0 skipped**, UI **264 passed/0 failed/0 skipped** (229 прежних +35), build **0 errors/1339 warnings**, publish exit0. Финальные smoke выполнены по **3 раза последовательно**: Debug30/31/32 frames, published Release31/31/30. Loading/Error/Ready сменяются при сохранении списка, focus/grapheme selection и Offset36; статические кнопки и retry проходят через UiSession input. Focus удалённой retry ветви снимается; все замеченные branch/row nodes Dispose/detach. Оба текущих collection-failure запуска повторили initial/update ошибки через неизменённый HostedUiWindow: точная ошибка Completion/StopAsync, registry/subscriptions0, drafts/committed nodes disposed once. Ошибки фабрики **условной области** проверены headless; native probe относится к коллекционной фабрике. Логи/TRX/publish: ignored `TestResults/AlloyRegions`. Предварительные demo build/smoke32 и промежуточные focused30 не подменяют финальный набор. Финальный focused запуск пересобрал тестовый проект после добавления последних тестов; production не менялась после non-incremental solution build/publish.

**Review и границы.** Assertion-quality и статический pseudo-mutation review выполнены; coverage/mutation runner не запускались. Narrow Roslyn pairing analyzer для manual demo exit0; отсутствие tests внутри demo directory не является метрикой coverage: реальные тесты находятся в соседнем UI проекте и Compile-link целевые sources. Internal research/plan/status — во временном non-stageable каталоге. Полный solution test suite, новые Vulkan/backend/DPI/font/clipboard comparisons, debugger/long soak, real async loading/cancellation, consumer/package/profiling не запускались. Произвольные некорректные custom Children с чужими owned descendants не являются поддерживаемыми factory drafts. Блокеров3.5d не выявлено; 3.5d/5.1b завершены в заявленных границах, общий этап3/alpha остаётся частичным.

Финальная статическая проверка: `git diff --check` exit0; все18 changed/new files прошли whitespace/conflict-marker/final-newline checks, fences четырёх документов парны, все101 локальная ссылка/anchor существуют, все25 точных test evidence имён текущего раздела присутствуют в свежем focused TRX. Первое выполнение check script остановилось до проверок из-за вложенного массива путей PowerShell; исправленное перечисление прошло. Лог/скрипт — ignored `TestResults/AlloyRegions/static-check.log`/`verify.ps1`, internal scratch не попал в рабочие изменения, Git index пуст. Последние изменения после исполняемых проверок — документация.

**Следующий конкретный шаг:** 5.1c /4.1–4.7 — сверить заявленные controls и дополнить ту же сцену прокруткой/темами/изображениями и полноценными взаимодействиями; затем shared backend/HUD и итоговые alpha проверки.

## Коллекции 3.5c и динамический список AlloyTest — предыдущий запуск 2026-10-07

**Реализация.** [CollectionBinding](../../TrueMoon.Argentis/CollectionBinding.cs) и [ElementExtensions](../../TrueMoon.Argentis/ElementExtensions.cs) предоставляют BindItems к mutable/read-only ObservableCollection и RefreshItems без новых dependencies. [ElementCollection](../../TrueMoon.Argentis/ElementList.cs) резервирует Items и выполняет внутренний batch commit до notifications; прежние публичные mutations unbound коллекций сохраняют ownership policy. Сопоставление по ReferenceEquals, null/duplicate rejection, snapshot coalescing, deferred initial sync, attachment guards, staged factory cleanup, committed mapping и best-effort cleanup реализованы. Передача single/AggregateException и recovery проверены отдельно от наличия кода. После review Request также сбрасывает pending marker при ошибке custom dispatcher, позволяя следующему Refresh снова поставить работу в очередь.

[SettingsModel](../../ManualTests/AlloyTest/SettingsModel.cs)/[SettingsRow](../../ManualTests/AlloyTest/SettingsRow.cs)/[View1](../../ManualTests/AlloyTest/View1.cs) сохраняют прежнюю форму и добавляют редактируемый список: Add/Remove/Replace/Move и один Reset с обратным порядком прежних model objects. Row factory смешивает constructors/factories и использует BindTwoWay. ScrollViewer ограничивает высоту списка, окно700×720. [SettingsFormSmoke](../../ManualTests/AlloyTest/SettingsFormSmoke.cs) проверяет form/list input/order/retained state/disposal; [CollectionFailureProbe](../../ManualTests/AlloyTest/CollectionFailureProbe.cs) проверяет ошибки factory в initial/update реального OpenGL/Silk window через неизменённый HostedUiWindow callback boundary. 3.5d/conditional regions не включены в эту реализацию.

Точное headless evidence из [CollectionBindingTests](../../TrueMoon.Alloy.Tests/CollectionBindingTests.cs), 31 methods /41 cases:

| Требование | Evidence |
| --- | --- |
| Initial empty/single/multiple и Update до layout | `InitialAttach_DefersFactoryUntilUpdateAndLayoutsEveryRow` (0/1/3) |
| Read-only source и Bind уже attached контейнера | `ReadOnlySource_AndRegistrationOnAttachedContainer_SynchronizeNextUpdate` |
| Add/Remove/Replace/Move/Reset и range events | `AddRemoveReplaceMoveReset_PreserveOnlySurvivingReferences`, `RangeNotifications_ReconcileFinalOrderForAllActions` |
| Singleton → empty, Reset с remove/retain/add | `RemoveLastItem_LeavesEmptyTreeAndReleasesFocusCaptureAndSubscription`, `ResetMixedItems_RemovesMissingRetainsSurvivorAndCreatesOnlyNewRows` |
| Reference identity/Equals trap/новый объект с прежним Id | `Identity_UsesReferencesEvenWhenEqualsAndIdsMatch` |
| Null/duplicate rejection до factory и coalescing | `DuplicateOrNullItems_RejectSnapshotBeforeFactoryAndPreserveTree` (2 cases), `CoalescedEvents_SkipTransientItemsAndRetainRemovedThenReaddedRow` |
| Retained focus/selection/capture/scroll/subscriptions | `MoveAndReset_KeepFocusSelectionCaptureScrollAndPropertySubscriptions` |
| Caller-owned models, removed subtree и once-only Dispose | `Removal_DisposesGeneratedSubtreeOnceAndDisconnectsModel` |
| Invalid factory results, ancestors, foreign ownership, throw и drafts | `FactoryFailure_PreservesOldTreeCleansDraftsAndNeverDisposesForeignNodes` (8 cases), `FactoryThrowsBeforeReturning_FactoryOwnsItsUnreturnedResources`, `FailedPreparation_CleanupErrorsStillDisposeAllDrafts` |
| Snapshot/source observer/subscribe failure и recovery | `SnapshotFailure_PreservesTreeAndRefreshRecoversWithoutNewFactory`, `EarlierSourceSubscriberThrows_RefreshRecoversCommittedSourceChange`, `SubscribeFailure_ReleasesReservationAndAllowsRetry`, `InitialSubscribeFailure_SessionAttachRollsBackAndReattachesOnceOnRetry` |
| Coherent postcommit observers/mapping/attachment failures | `CommitObservers_SeeFinalOrderParentsAndAttachmentsDespiteEarlierFailure`, `NewRowAttachmentFailure_IsPostcommitAndRefreshDoesNotRecreateOrDisposeIt` |
| Cleanup errors после commit не пропускают siblings/не повторяют factory | `RemovalCleanupErrors_CommitMappingAndReleaseAllRowsWithoutRetryingFactory` |
| Factory source mutation и observer queued changes | `FactoryChangesSource_AbortPreparedSnapshotAndNextUpdateUsesLatestItems`, `SourceMutationDuringPreparation_PreservesExistingFocusAndOwnershipThenRecovers`, `ObserverChangesSource_QueuesAnotherCoherentReconciliation` |
| Detach/reattach/transfer и stale queued/in-flight/gap events | `DetachReattach_RetainsRowsReconnectsAndDropsOldQueuedAndInflightEvents`, `TransferToWorker_EnumeratesAndCreatesOnlyOnNewOwnerAndIgnoresOldWork`, `DetachBeforeUnsubscribe_BackgroundInflightEventCannotEnumerateOrQueueStaleWork` |
| Background events/read/factory только на UI owner | `BackgroundEvents_QueueEnumerationAndFactoryOnUiOwner` |
| Items exclusive/registration validation/custom dispatcher recovery | `BoundItems_RejectEveryManualMutationAndDuplicateRegistrationWithoutChangingRows`, `RegistrationValidation_RejectsNullNonemptyDisposedUnboundRefreshAndForeignThread`, `DispatchFailure_RefreshCanQueueAgainWithoutLosingBinding` |

**Фактические финальные команды и результаты**, все exit0:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --filter 'FullyQualifiedName~CollectionBindingTests' --logger 'trx;LogFileName=collection-bindings.trx' --results-directory TestResults/AlloyCollections
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyCollections
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore --verbosity quiet -o TestResults/AlloyCollections/publish
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --collection-failure
./TestResults/AlloyCollections/publish/AlloyTest.exe --smoke
./TestResults/AlloyCollections/publish/AlloyTest.exe --collection-failure
```

Focused **41 passed/0 failed/0 skipped**, UI suite **229 passed/0 failed/0 skipped** (прежние188 +41), build **0 errors/1339 warnings**, publish exit0. Каждый form/list smoke выполнен **3 раза последовательно**: Debug31/30/30 frames, published Release31/31/31. Проверены form input/reset/summary, row input/model/order, retained row focus/grapheme selection при Add/Move/Reset/замене соседа, Remove cleanup/cancel focus, actual Add/Remove buttons, static no-redraw и disposal всех замеченных generated nodes. Каждый `--collection-failure` выполнил **2 сценария**: ошибка в initial Update до первого presentation и ошибка после одного кадра. Completion/StopAsync сохранили точную factory error, registry/subscriptions0, drafts/committed tree disposed once; это bounded managed failure probe через native callback boundary, не графическая device-loss проверка. Логи/TRX/publish — ignored `TestResults/AlloyCollections`; первый предварительный smoke и demo build также прошли, их результаты не подменяют финальный набор.

**Review и ограничения.** Assertion-quality и статический pseudo-mutation review: нет assertion-free/skipped/self-referential тестов, factory error assertions используют точные типы. Mutation runner/coverage metrics не запускались. Internal research/plan/status находятся во временном non-stageable каталоге, не среди commit changes. Статический Roslyn pairing analyzer выполнен один раз, exit0; его repository-wide output включает ignored vendor/TestResults и не является coverage или основанием тестировать vendor. Для целевого binding evidence приведён выше. Блокеров3.5c не выявлено. Не запускались полный solution test suite, новые Vulkan/HUD/backend comparisons, DPI/OS clipboard/font golden, long soak/native debugger heap runs, device-loss, NuGet/отдельный consumer и profiling. Нет нового rollback обещания для notification failures; arbitrary throwing event accessors/бесконечно самоменяющиеся callbacks остаются вне полного stress покрытия. Packages/native DLL/backend/Hosting/Platform и Git index не менялись.

Финальная статическая проверка: полный `git diff --check` — exit0; все14 changed/new files прошли whitespace/conflict-marker/final-newline проверки; fences четырёх Markdown документов парны, все91 локальная ссылка/heading anchor существуют; все31 точное имя test evidence текущего раздела сопоставлено со свежим focused TRX. Первое перечисление changed paths в check script ошибочно продублировало `src` и остановилось до проверок; повторный check использует `git diff --name-only --relative` и прошёл. Это ошибка проверки путей, не build/test failure. Промежуточные internal state файлы отсутствуют в git status. Последние изменения после исполняемых проверок — только документация.

**Точка продолжения того запуска:** 3.5d — загрузка/ошибка/содержимое через SetContent. Этот шаг выполнен и проверен в новом разделе выше; теперь очередь5.1c.

## Предложение контракта коллекций 3.5c — предыдущая документационная работа 2026-10-07, после 93a5cae

История подготовленного до реализации предложения. В следующем сообщении пользователь разрешил выполнение; контракт перенесён в PLAN, реализован и проверен в текущем подэтапе выше. Следующие записи о неначатых проверках относятся только к предыдущей документационной работе.

- **API и границы.** `container.BindItems(source, factory)` в Argentis возвращает конкретный тип `ElementList`; начальные перегрузки принимают `ObservableCollection<TItem>` и `ReadOnlyObservableCollection<TItem>`, `TItem : class`, `Func<TItem, Element>`. Источник фиксирован до Dispose контейнера; замена свойства модели с коллекцией автоматически не наблюдается. Один binding на первоначально пустой `Items`; структура этой коллекции после регистрации управляется только binding, включая detached состояние. Прямые Add/Remove/Clear/Move/index replacement отклоняются до mutation. Статические соседние controls размещаются во внешнем контейнере. `RefreshItems()` запрашивает новую синхронизацию через dispatcher; detached registration прочитает источник при следующем attach. Публичный Unbind пока не предлагается.
- **Соответствие и Reset.** Один уникальный ненулевой объект модели соответствует одному generated subtree; сравнение только ReferenceEquals. Повтор одной ссылки и null в source snapshot — ошибки до изменения дерева; одинаковые по Equals разные объекты допустимы. Изменения свойств item обрабатываются существующими Bind/BindTwoWay на строке. Reset/reattach/Refresh сохраняют nodes для оставшихся тех же объектов, переставляют их без detach, создают только новые и удаляют отсутствующие. Новый объект с прежним Id — новая строка; keys, retargeting и повторяющиеся occurrences отложены. Add/Remove/Replace/Move/Reset запрашивают сверку с актуальным составом, без replay всех промежуточных состояний: Add+Remove до Update может не вызвать фабрику; Remove+Add той же ссылки до Update может сохранить строку. Replace той же ссылкой — no-op, Replace новым объектом создаёт строку. Range events используют ту же сверку.
- **Ownership.** Source и items остаются caller-owned. Фабрика возвращает новый live unowned/unattached subtree; уже принадлежащие дереву, disposed, повторно возвращённые nodes и циклы отклоняются. Принятые результаты до commit принадлежат binding, после commit — контейнеру. При удалении/замене binding выступает caller существующего Remove и обязан Dispose отсоединённой строки; передачи generated nodes внешнему caller нет. Detach всего контейнера сохраняет строки и отключает connection; Dispose контейнера освобождает текущих детей обычным путём, binding не освобождает их повторно. При rollback подготовки binding освобождает все принятые новые subtrees best-effort; чужой owned node не освобождается. Если фабрика выделила ресурсы и бросила до возврата, очистить их обязана фабрика.
- **Подготовка и commit.** Сначала получить/проверить snapshot и полностью подготовить новые строки, затем одним внутренним TreeChange согласованно изменить child order, parent/attachment связи и item/node mapping до внешних notifications. Сохранённые строки не отсоединяются, их focus/selection/subscriptions сохраняются; scroll offset сохраняется в пределах обычного layout clamp. Ошибка snapshot/фабрики/предварительной проверки сохраняет прежнее дерево и освобождает только drafts; исходная модель не откатывается. Source mutation из factory считается ошибкой подготовки, без вложенной синхронизации; source version проверяется до commit. Изменения source из observers откладываются до следующей синхронизации. Ошибки notifications/attachment callbacks/cleanup после commit не откатывают дерево: продолжить остальных observers и cleanup всех удалённых строк, затем передать одну исходную ошибку либо AggregateException. Mapping уже соответствует committed дереву, повторное применение mutation не допускается. Следующий корректный event или RefreshItems допускает recovery.
- **Attachment и потоки.** Registration живёт через Own, connection через OwnAttachment с captured dispatcher/active guard. До attach нет source subscription/чтения/вызовов фабрики. Attach/Bind уже attached контейнера подписывает source и ставит initial sync в очередь; заполнение выполняется в следующем Update до layout, поскольку структурные mutations внутри AttachmentChanged сейчас запрещены. Detach/Dispose отключают subscription; старые queued/in-flight события после reattach/transfer ничего не читают и не меняют. Фоновые notifications только запрашивают sync; перечисление source, factory и tree mutations выполняются на owner thread. ObservableCollection не становится потокобезопасной: владелец source обязан сериализовать mutation/notifications и исключить конкурентное перечисление (например, завершить worker batch до owner Update); для AlloyTest mutations идут на UI-потоке, фоновые результаты доставляются через dispatcher. Это тот же принцип caller responsibility за безопасное чтение source, что у property bindings.
- **Ошибки и Hosting.** Factory failure при initial Update оставляет живую session с прежним/пустым списком для direct caller; регистрация сохраняется для recovery. Ошибка getter/subscription при самом attach следует текущему UiSession attachment rollback. В HostedUiWindow исключение из Update остаётся в существующей callback boundary и приводит к закрытию и ошибке Completion/StopAsync; inline error row автоматически не создаётся. Демонстрация состояний загрузка/ошибка/содержимое остаётся отдельным 3.5d через SetContent.

Предстоящие проверки на net10.0/xUnit: empty/single/multiple и все пять actions/range events; ReferenceEquals/duplicates/null/новый объект с прежним Id; сохранение экземпляров/focus/selection/subscriptions при Move/Reset и нормальный scroll clamp; snapshot/factory validation и partial draft cleanup; throw-before-return responsibility; notification/cleanup errors после batch commit; recovery/Refresh; detach/reattach/transfer и stale queued/in-flight/background events; отсутствие повторных subscriptions/double Dispose; запрет ручных Items mutations и factory reentrancy. Затем расширить прежнюю SettingsModel/View1 динамическим списком с добавлением, удалением, перемещением и редактированием, сохранив существующую форму; оконный smoke выполнять последовательно в Debug/published Release.

**Фактически выполнено:** прочитаны AGENTS/PLAN/STATUS, Element/ElementCollection/TreeChange/PropertyBinding, UiSession/HostedUiWindow и View1/SettingsModel; подтверждены `main`, HEAD 93a5cae и первоначально чистое рабочее дерево. Найдено ограничение tree mutations в AttachmentChanged, учтено отложенным initial sync. Изменён только STATUS; исполняемый код, PLAN, packages/native assets и Git index не менялись. Сборка/tests/GPU/publish не запускались; прежние188/188 — исторический результат. Блокеров чтения после обхода ошибки sandbox launcher не выявлено; реализация и проверки 3.5c ещё предстоят. Следующий конкретный шаг — согласовать предложенные identity/duplicates/Reset/ownership/failure/lifetime правила, перенести принятый контракт в PLAN и реализовать binding до расширения AlloyTest.

Проверки документационной правки: `git diff --check -- docs/alloy/STATUS.md` — exit0; Markdown fences парны, conflict markers отсутствуют; `git status --short` показывает только STATUS. Git сообщает обычную нормализацию LF → CRLF. Проверки поведения коллекций не выполнялись.

## Исправление window lifetime — 2026-10-07, после фабрик/формы

**Причина и реализация.** Явный цикл SilkWindowHost.Run сохраняет окно до Dispose вместо вызова parameterless Silk Run с автоматическим Reset. Dispose сначала освобождает input, затем NativeWindow в finally; Run после Dispose отклоняется. Renderer/session успевают освободиться до окна; OpenGL Closing handler сохраняется. [SilkWindowHost](../../TrueMoon.Alloy.Platform.Silk/SilkWindowHost.cs), [WindowLifetimeProbe](../../ManualTests/AlloyTest/WindowLifetimeProbe.cs), [запуск](../../ManualTests/AlloyTest/README.md).

Runtime evidence до правки: временный Win32 debugger (DEBUG_ONLY_THIS_PROCESS, DbgHelp/MiniDumpWriteDump, timeout45s) дважды воспроизвёл second-chance0xE0434352 / System.OutOfMemoryException. Анализ dotnet-dump: Marshal.GetDelegateForFunctionPointer → Glfw.SetKeyCallback → GlfwEvents.Dispose → GlfwInputContext.Dispose → SilkWindowHost.Dispose → HostedUiWindow.Run. Памяти системы было достаточно. В Silk2.23.0 [Run extension](https://github.com/dotnet/Silk.NET/blob/v2.23.0/src/Windowing/Silk.NET.Windowing.Common/WindowExtensions.cs) вызывает Reset, а [GlfwEvents.Dispose](https://github.com/dotnet/Silk.NET/blob/v2.23.0/src/Input/Silk.NET.Input.Glfw/GlfwEvents.cs) снимает callbacks с сохранённого handle. Это доказывает неверный порядок использования GLFW window. До изменения новый --window-lifetime также завершился ошибкой «Run destroyed the window before its input context could be released».

Исходный0xC0000374 не перехвачен, поэтому совпадение причины с ним не заявляется как доказанный native stack. До правки5 запусков debugger с process-only _NO_DEBUG_HEAP=1 и10 обычных прямых запусков проходили; это были контрольные запуски, а не исправление. Rider attach дал managed UI stack и live handle во время работы, но значение handle в Dispose не получено. Наши два breakpoint удалены,21 исходный breakpoint сохранён; собственный процесс закрыт. Run configuration, системные настройки и Git index не менялись. dotnet-dump установлен только во временный tool-path; helper находится во временном каталоге, не является поставляемым диагностическим инструментом.

**Фактические проверки после правки:**

- `dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet`: exit0, **0 errors/1339 warnings**.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyNativeCrash`: **Passed:188, Failed:0, Skipped:0**, exit0.
- Publish AlloyTest и AlloyVulkanTest в Release с --no-restore: оба exit0, каталоги `TestResults/AlloyNativeCrash/publish-form` и `publish-gpu`.
- Win32 debugger с обычной отладочной кучей (_NO_DEBUG_HEAP не задан): Debug **10/10**, published Release **10/10** последовательных `--smoke`, каждый30–31 frames, exit0/captured0. По одному `--window-lifetime` в обоих вариантах: каждый **6 OpenGL/Vulkan сценариев**, exit0/captured0. Проверяются закрытие после render, закрытие до Run, перехваченная render failure, Closing/live handle, доступность input после Run, уничтожение окна и повторный Dispose.
- Исходная форма запуска `dotnet run --project ManualTests/AlloyTest/AlloyTest.csproj --no-build --no-restore -- --smoke`: **3/3**,30/31/31 frames. Прямой published Release:32 frames, exit0.
- AlloyVulkanTest Debug и published Release: `--opengl-window`, `--opengl-failure`, `--window --validation`, все **6 запусков exit0**. OpenGL resize/minimize/restore30/31 frames и GL NoError; draw failure передана в Completion/StopAsync, registry0/tree disposed. Vulkan30 frames/2 swapchains и validation **0 errors/0 warnings**, включая disposal. VK_LAYER_PATH задавался только процессу на прежний manifest и восстановлен.

Логи/TRX/дампы: `TestResults/AlloyNativeCrash` (ignored). Финальный Release набор — `fixed-release-serial-heap-*.log`; ранний параллельный Release запуск failed с managed assertion о потерянном focus, пока работало другое оконное probe. Assertions не ослаблялись; оконные проверки теперь запускаются последовательно. Первоначальный probe с неперехваченным render throw также failed через GLFW boundary; финальный сценарий перехватывает callback error как Hosting. Ни один из этих ранних запусков не засчитан успешным.

После финального переноса timeout/Closing assertions за native boundary probe пересобран и опубликован (оба exit0); Debug/published Release --window-lifetime с отладочной кучей повторно прошли все6 сценариев, exit0/captured0 (`final-*-lifetime-heap.log`). Последние production изменения после основного набора — XML remarks/комментарий и final newline, без изменения исполняемого кода. Проверка8 изменённых файлов: whitespace/conflict markers/final newline, Markdown fences и77 локальных ссылок/anchors прошли; scoped tracked git diff --check exit0.20 финальных native smoke логов отдельно сверены на exit0/captured0. Rider breakpoint list полностью совпал с baseline:21 total/18 enabled, agent breakpoints отсутствуют.

**Ограничения и продолжение.** Найденный lifetime defect исправлен и проверен воспроизводимым до/после probe и bounded native runs. Связь исходного heap corruption остаётся гипотезой; новые нативные сбои требуют нового дампа. Это не long soak или итоговый alpha. Не повторялись полный solution test suite, HUD/backend comparison, fonts/OS clipboard/golden, DPI matrix, device-loss, NuGet consumer и retirement soak. Native DLL/packages/renderer/runtime/Argentis bindings не менялись; в Hosting изменён только устаревший комментарий. Следующий конкретный шаг — контракт коллекций3.5c (correspondence/duplicates/Reset/ownership/failures), затем реализация и список/условные области5.1b.

## Фабрики 4.8 и первая форма 5.1a — 2026-10-07, предыдущий запуск

Реализация:

- Button.Simple(string text = "") и Text.Plain(string value = ""); собственные Create у TextBox, CheckBox(string text = ""), ProgressBar, Slider, Image, Panel, ContentControl, Border, ScrollViewer, VStack, HStack, Line и Rectagle. Методы в Argentis вызывают публичный конструктор и возвращают новый конкретный тип. Slider/Border/ScrollViewer явно скрывают базовый Create. Constructors и Shapes helpers сохраняются; Line остаётся прежним пустым примитивом. Создание не требует App/DI/backend и не подключает элемент к сессии.
- [View1](../../ManualTests/AlloyTest/View1.cs) получает [SettingsModel](../../ManualTests/AlloyTest/SettingsModel.cs) через DI. Name/Enabled/Volume редактируются TextBox/CheckBox/Slider BindTwoWay, Summary наблюдается через BindText. LoadExample/Reset меняют модель без перестройки дерева. Форма смешивает factories/constructors; старый View2 в DI/дереве не участвует, файл сохранён.
- [SettingsFormSmoke](../../ManualTests/AlloyTest/SettingsFormSmoke.cs) работает в FramePresented на UI-потоке реального OpenGL/Silk окна: initial model → UI, input → model, queued model → UI/Summary, сохранение экземпляров/focus/выделения графемы при изменении соседнего свойства, preset/reset, отсутствие постоянной invalidation и Dispose/detach дерева после Completion/StopAsync. Ввод синтетический через UiSession.HandleInput; OS input/clipboard этим не проверяются.

Проверки:

| Требование | Точное evidence |
| --- | --- |
| Фабрика объявлена на типе и возвращает конкретный тип | `Factories_DeclareConcreteReturnTypes` — 15 cases |
| Constructor defaults/layout, независимые экземпляры, attach/theme/Dispose и создание после Dispose | `Factories_MatchConstructorsAndKeepIndependentLifetime` — 15 cases |
| Empty/unicode/literal markup, compile-time Fluent chain | `TextFactories_PreserveLiteralContent` — 2 cases |
| Constructor validation string arguments | `TextFactories_NullLabels_KeepConstructorValidation` |
| Mixed tree, ввод и container ownership | `FactoriesAndConstructors_MixedTreeRoutesInputAndOwnsChildren` |
| Form editing/model notifications/retained focus/disposal | Отдельные Debug/direct Debug/published Release `--smoke`; SettingsFormSmoke.Frame/VerifyValues/VerifyDisposed |

Команды, завершившиеся exit 0:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --filter 'FullyQualifiedName~ControlFactoryTests' --logger 'trx;LogFileName=control-factories.trx' --results-directory TestResults/AlloyFactories
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyFactories
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
dotnet run --project ManualTests/AlloyTest/AlloyTest.csproj --no-restore -- --smoke
./ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.exe --smoke
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj -c Release --no-restore --verbosity quiet -o TestResults/AlloyFactories/publish
./TestResults/AlloyFactories/publish/AlloyTest.exe --smoke
```

Focused **34 passed/0 failed/0 skipped**, UI suite **188 passed/0 failed/0 skipped** (прежние154 +34); solution build **0 errors/1339 warnings**. Первый Debug smoke — **30 frames** до финального усиления Summary assertion; прямой Debug exe после финальной сборки — **31**, published Release — **30**, включая освобождение формы; publish exit 0. TRX/логи — `TestResults/AlloyFactories` (ignored).

Финальная статическая проверка: whitespace/conflict markers 18 изменённых файлов, Markdown fences и все72 локальные ссылки/heading anchors четырёх документов прошли; scoped tracked git diff --check exit0. Review нового ControlFactoryTests:5 test methods /54 assertion call sites /0 assertion-free methods; это не coverage score. Последние изменения после code runs — документация и удаление прежних trailing spaces в VStack/Line, без изменения исполняемого кода.

**Blocker первоначального запуска window 5.1a:** повторный `dotnet run --project ManualTests/AlloyTest/AlloyTest.csproj --no-build --no-restore -- --smoke` после окончательной сборки завершился exit **-1073740940 / 0xC0000374 (heap corruption)**. `window-debug.log` содержит Starting/Started без managed exception, stack trace или successful smoke. На момент этого запуска сбой не был исправлен; успешные отдельные запуски не доказывали устойчивость. Последующий прямой exe (`window-debug-direct.log`) и published Release (`window-release.log`) прошли. В Application log соответствующего Event1000 не найдено; cdb/windbg/procdump через PATH недоступны. Конфигурация AlloyTest сообщает supportsDynamicLaunchOverrides=false. В том запуске настройки/breakpoints не менялись, debugger session не запускалась; диагностика и исправление lifetime последующего запуска описаны выше.

Broad review по code-testing-agent/test-gap-analysis/assertion-quality проверил defaults, type, aliasing/cache/disposed reuse, text forwarding и independent ownership; добавлен null validation case. Assertions проверяют значения, типы, identities, layout и side effects. Это статический review без coverage percentages/actual mutation runner. Research/plan/status находятся вне repository. Core binding/runtime/renderer/platform/native assets/packages/Git index не менялись. Не выполнялись полный solution test suite, Vulkan/HUD/backend comparison/validation, OS clipboard/fonts golden, device-loss, package consumer, DPI/resize/long soak. Factory API 4.8 готова в этих границах; весь5.1/alpha не завершены.

## Двусторонние property bindings 3.5b — предыдущий подэтап 2026-10-06

- [ElementExtensions](../../TrueMoon.Argentis/ElementExtensions.cs) предоставляет `BindTwoWay(uiProperty, source, x => x.Property)` с concrete Fluent return type. [PropertyBinding](../../TrueMoon.Argentis/PropertyBinding.cs) теперь общий для обоих направлений: direct public readable/writable property точно того же TValue, без conversion/private-set/init-only. One-way контракт сохранён; один binding любого направления на UiProperty. Initial attach/reattach читает source без write-back, detached local edits не пишут модель.
- UI edits записываются немедленно на owner thread при отличии от source, затем читается canonical value, даже без Notify. Только same-thread echo внутри source setter подавляется; остальные события остаются queued. Connection захватывает dispatcher/generation текущего attach, чтобы race с detach не мог переключить source callback на immediate unattached Dispatch. Busy guard запрещает вложенные setter вызовы; active/generation guards и Own/OwnAttachment освобождают source и UI handlers при detach/Dispose и пропускают stale queued/in-flight события после transfer.
- Setter failure пытается восстановить UI из фактического source value, включая partial commit. Setter/readback/validation/observer errors передаются после попытки восстановления: одиночный сохраняет тип, несколько AggregateException. Недоступное/невалидное source value не объявляется откатом модели; последнее committed UI value сохраняется, новое корректное изменение допускает recovery. Direct Set/HandleInput/Update caller получает ошибку. Hosting callback catch прочитан и не менялся; native/window failure probe здесь не выполнялся.
- [Element](../../TrueMoon.Argentis/Element.cs) после property commit вызывает protected OnPropertyChanged invariant hook, invalidation и всех observers с best-effort error collection. Это явное уточнение alpha semantics: ранний callback exception больше не подавляет binding/later observers. [TextBox](../../TrueMoon.Argentis/TextBox.cs) clamps generic Set и normalized editing selection/caret на границы графем до observers; [Slider](../../TrueMoon.Argentis/Widgets.cs) освобождает capture при failed drag. Renderer/platform/native/packages/index не менялись.
- [TwoWayBindingTests](../../TrueMoon.Alloy.Tests/TwoWayBindingTests.cs) — **41 cases**, [PropertyNotificationTests](../../TrueMoon.Alloy.Tests/PropertyNotificationTests.cs) — **3 cases**, все passed. Проверены actual routed input/clipboard, canonical/equality/feedback/reentrancy/failures, selectors, attach/detach/Move/transfer, worker notifications и stale events. Broad research/plan/test-gap/assertion review выполнены inline во внешнем OS scratch (не в рабочем дереве); Roslyn static pairing запущен один раз, это heuristic, не coverage metric.

| Требование 3.5b | Точные test evidence текущего clean run |
| --- | --- |
| Initial attach без записи; concrete Fluent API | `BindTwoWay_InitialAttach_SourceWinsWithoutWriteBack` (2 cases) |
| TextBox input, canonical normalization, caret | `TextInput_Normalization_ImmediatelyWritesCanonicalTextAndClampsCaret` |
| Clipboard/латиница/кириллица/emoji selection | `ClipboardAndGraphemeEditing_WritesModelAndKeepsValidSelection` |
| CheckBox pointer/keyboard без feedback | `CheckBox_PointerOrKeyboardActivation_WritesOnceWithoutSourceFeedback` (2 cases) |
| Slider drag/keys и normalization без Notify | `Slider_DragAndArrowKey_WriteModelAndReleaseCapture`, `Slider_NormalizingModelWithoutNotify_AppliesCanonicalValueImmediately` |
| Equality, reentrant setter и независимые события | `UiEdit_AlreadyEqualToSource_DoesNotInvokeSetterOrRedrawAgain`, `ReentrantUiChange_InSourceSetter_DoesNotReenterSetterAndEndsCanonical`, `SourceChange_FromUiObserverDuringSync_IsQueuedWithoutWriteBack`, `BackgroundEvent_DuringUiWrite_IsStillQueuedForOwnerThread` |
| Setter rejection/partial commit/recovery; readback failure | `SetterFailure_RestoresActualModelStateAndLaterInputRecovers` (2 cases), `SetterAndReadbackFailure_AggregatesBothErrorsWithoutLosingConnection`, `CanonicalValue_FailsUiValidation_ReportsErrorAndRecoversOnValidSourceEvent` |
| Validation до write-back и ошибочный source getter | `LocalUiValidation_RejectsBeforeWriteBackAndAcceptsEndpoints` (4 cases), `SourceGetterFailure_QueuedSync_DoesNotWriteAndNextEventRecovers` |
| Property errors после commit не пропускают observers | `SetOrClear_ThrowingInvalidationAndObserver_StillNotifiesLaterObserver` (2 cases), `InvariantHookFailure_StillInvalidatesAndNotifiesAfterCommit`, `EarlierThrowingObservers_StillRunBindingAndLaterPropertyObservers` |
| Generic Set TextBox invariant / failed Slider capture | `GenericSet_TextBoxSelection_ClampsToGraphemeBeforeObservers`, `Slider_FailedDrag_ReleasesCaptureAndNextDragRecovers` (2 cases, bound/unbound) |
| Detach/reattach/Move и foreign-thread lifetime | `DetachReattachAndMove_KeepExactlyOneBidirectionalConnection`, `Transfer_ToNewUiThread_SkipsOldQueuedAndInFlightSourceHandlers`, `BackgroundSourceEvent_OnlyReadsAndMutatesDuringOwnerUpdate` |
| Stale queue/in-flight и detach-before-unsubscribe gap | `QueuedOldSourceEvent_ReattachSameSession_CannotOverwriteCurrentUi`, `Notification_DuringDetachBeforeUnsubscribe_CannotReadOrWriteSource` |
| Failed construction rollback/slot retry | `InitialGetterFailure_SessionRollsBackBothDirectionsAndRetryWorks`, `InitialGetterFailure_AttachedBind_ReleasesSlotAndUiHandlerBeforeRetry` |
| Selector/null/duplicate rejection до подключения | `BindTwoWay_UnsupportedSelector_IsRejectedBeforeSubscription` (6 cases), `BindTwoWay_ConvertedOrNullSelectorsAndArguments_AreRejected`, `Bind_DuplicateDirection_IsRejectedWithoutReplacingOriginal` (2 cases) |

Фактические команды текущего запуска, все exit 0:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --filter 'FullyQualifiedName~TwoWayBindingTests|FullyQualifiedName~PropertyNotificationTests' --logger 'trx;LogFileName=two-way-bindings.trx' --results-directory TestResults/AlloyTwoWay
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyTwoWay
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
```

Focused **44 passed/0 failed/0 skipped**, UI suite **154 passed/0 failed/0 skipped** (прежние 110 +44), build **0 errors/1341 warnings**. TRX/build log — `TestResults/AlloyTwoWay` (ignored). PLAN/Hosting README фиксируют API и error/invariant semantics. Блокеров этого подэтапа не выявлено; 3.5b завершён в этих границах, весь 3.5/3.6 и alpha — нет.

После финального усиления captured attachment dispatcher focused 44/44, UI suite 154/154 и non-incremental solution build повторно прошли на окончательном коде с теми же результатами. Выполнены scoped tracked git diff --check, проверки whitespace/conflict markers 10 изменённых файлов, fences трёх Markdown документов, 60 локальных ссылок/heading anchors и всех имён current test evidence по свежему TRX — успешно. Broad review: 30 test methods, 199 статически найденных assertions, ни одного assertion-free метода; это review, не coverage/mutation score. Внутренние research/plan/status находятся вне repository и не входят в commit changes; Git index не менялся.

Не запускались GPU/manual/window/publish, полный solution suite, coverage metrics/actual mutation runner, новые external/package consumers и long concurrent stress; arbitrary throwing event accessors и бесконечно самоменяющиеся user callbacks не покрыты. Полные interactions остальных контролов, collections/dynamic regions и новая demo остаются по PLAN. Следующий конкретный шаг — фабрики 4.8 + первая форма AlloyTest 5.1a.

## Согласованная корректировка плана — предыдущая документационная работа 2026-10-06

- Архитектура, retained tree, net10.0/xUnit, standalone/HUD и K1–K9 сохраняются. Номера исходных пунктов сохранены; добавлены 3.5a (one-way), 3.5b (two-way), 3.5c (collections), 3.5d (условные области), 5.1a/b/c (постепенное развитие одного AlloyTest). Функциональные подэтапы отделены от итогового alpha прохода. Это согласованный план, не наличие будущих API или новых проверок поведения.
- Для 3.5b приняты общий механизм TextBox.Value/CheckBox.IsChecked/Slider.Value и запись при каждом изменении редактируемого значения. До реализации уточнить typed API, setter normalization/rejection, состояние контрола после ошибки и feedback/reentrancy guards. Сохраняются owner-thread dispatch, attachment lifetime и инварианты контролов. Commit по потере фокуса — дальнейшее расширение.
- Фабрики 4.8 и форма 5.1a выполняются сразу после 3.5b, до collections: model editing → dynamic list/условные ветви → scrolling/themes/все control interactions. Ближайший сквозной результат — небольшое приложение с редактируемой моделью, динамическим списком и сохранением состояния незатронутых элементов. Сценарий затем используется на общих backend и адаптируется к HUD.
- Для 3.5c заранее определить item/node correspondence, Reset/duplicates и владение generated nodes, включая factory/notification failure. 3.5d сначала использует существующий SetContent для загрузки/ошибки/содержимого; BindContent только по фактической потребности, не обязательная API alpha. Это не изменение caller ownership при Remove/SetContent.
- Итоговый alpha проход привязан к фиксированной Windows x64/GPU/driver/native конфигурации: реальные interactions, fonts/backend comparisons, resize/DPI, lifetime/validation, графическая ошибка и новая сессия из сохраняемой модели, measurements baseline и отдельный consumer/publish/package. K8 не обещает бесшовное восстановление; K9 не обещает dirty-subtree layout до измерений. Текущий layout при соответствующей invalidation начинается от root.
- Исправлены устаревшие summary о 86 тестах и отсутствующем binding lifetime: one-way уже проверен 2026-10-06, 86/86 остаются датированным ownership результатом 2026-10-05. Исторические записи и команды сохранены. Блокеров документационной корректировки не выявлено; реализация следующих подэтапов и итоговые alpha checks остаются впереди.
- Фактически выполнены чтение PLAN/STATUS/AGENTS, сверка новых подэтапов и порядка, scoped git diff --check, проверки whitespace/conflict markers и парности Markdown fences в обоих документах, всех 38 локальных ссылок и их heading anchors — успешно. Изменены только PLAN/STATUS; build/tests/GPU/publish не выполнялись, код/packages/native assets/Git index не менялись. Следующий конкретный шаг — контракт и реализация 3.5b, описанные ниже.

## Односторонние property bindings — предыдущий подэтап кода 2026-10-06

- [ElementExtensions](../../TrueMoon.Argentis/ElementExtensions.cs) предоставляет `Bind(uiProperty, source, selector)` и `BindText(source, selector)`, возвращающие конкретный тип контрола. [PropertyBinding](../../TrueMoon.Argentis/PropertyBinding.cs) реализует lifetime без новых package/project dependencies. Source — reference type с INotifyPropertyChanged; прямое instance property со стандартным приведением типа. Nested/computed/field selectors отклоняются. Одно UiProperty — одна registration до Dispose; повторный Bind отклоняется. Unbind, DataContext auto-binding и замена регистрации не добавлены.
- [Element](../../TrueMoon.Argentis/Element.cs) резервирует slot регистрации, хранит её через Own и возвращает slot при неуспешном создании. Source connection хранится через OwnAttachment: initial sync только на attach или при Bind уже attached элемента, отключение на detach и новая subscription на reattach; Move её сохраняет. Connection имеет отдельный active guard для in-flight source handlers, включая промежуток между отсоединением дерева и unsubscribe. После transfer старые callbacks не читают source и не меняют контрол.
- Notify выбранного property/null/empty name отправляет чтение в attachment-scoped Dispatch. Чтение и Element.Set происходят на owner thread во время следующего Update; getter читает последнее состояние и должен быть безопасен на UI-потоке. Прямой записи UI → source нет. Equality/validation/layout invalidation сохраняют обычную семантику Element.Set. Initial/queued getter failure и invalid destination value проверены с cleanup/retry. Ошибки queued sync передаются из Update, восстановление — после нового корректного notification. Не обещается rollback committed UI property при observer failure.
- Focused scope — один новый binding mechanism, его Fluent entry points и существующий UiSession lifecycle. [PropertyBindingTests](../../TrueMoon.Alloy.Tests/PropertyBindingTests.cs): **24 passed/0 failed/0 skipped**. Основные требования сопоставлены с точными именами ниже; остальные cases проверяют selectors/null/duplicate/validation/getter failure/numeric conversion/owner-thread guard/equality.

| Требование подэтапа 3.5/3.6 | Проверка |
| --- | --- |
| Первичная синхронизация при attach и layout invalidation | `Bind_BeforeAttach_SynchronizesOnAttachAndInvalidatesLayout` |
| Выбранное свойство, null/empty и игнорирование соседнего | `Notification_MatchingOrAllProperties_OnlyReadsExpectedSource` (4 cases) |
| Односторонность, без feedback из TextBox | `Bind_AttachedTextBox_SynchronizesImmediatelyWithoutWritingBack` |
| Detach/reattach/Move без дублирования подписки; Dispose отключает source | `Detach_ReattachAndMove_RestoresExactlyOneSubscription` |
| Фоновый getter и запись выполняются на owner thread | `BackgroundNotification_ReadsAndMutatesOnlyDuringOwnerUpdate` |
| Прежняя очередь после reattach в ту же сессию | `QueuedUpdate_ReattachSameSession_SkipsOldAttachment` |
| Transfer на другой UI-поток, прежняя очередь и in-flight handler | `Transfer_ToDifferentOwnerThread_DropsOldWorkAndInFlightHandlers` |
| Уведомление до unsubscribe при detach не читает модель на worker | `Notification_DuringDetachBeforeUnsubscribe_DoesNotReadOnWorker` |
| Failed attach откатывает connection, registration работает при retry | `InitialGetterFailure_SessionAttach_RollsBackAndReconnectsOnRetry` |

**Команды предыдущего binding code run 2026-10-06, все exit 0:**

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --filter 'FullyQualifiedName~PropertyBindingTests' --logger 'trx;LogFileName=property-bindings.trx' --results-directory TestResults/AlloyBindings
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyBindings
dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet
```

Focused **24/24**, вся UI suite **110/110** (прежние 86 +24), build **0 errors/1341 warnings**. TRX и полный build log — `TestResults/AlloyBindings` (игнорируемые артефакты). xUnit/net10.0 и существующие packages сохранены. PLAN и Hosting README фиксируют API, lifecycle и ограничения; решение о фабриках 4.8 сохранено. Git index, renderer/platform/native assets и пакеты не менялись.

Дополнительно успешно выполнены scoped tracked git diff --check, проверки whitespace/conflict markers семи изменённых файлов, парности Markdown fences и сверка всех имён test evidence текущего подэтапа со свежим focused TRX. Assertions перечитаны по lifecycle/dispatch/error веткам; отдельные промежуточные research/plan/status файлы для focused scope не создавались.

Блокеров одностороннего подэтапа не выявлено. **Не выполнены в code run:** двусторонние/collection bindings, nested/computed dependency tracking, dynamic AlloyTest demo, GPU/manual/publish, полный solution suite, coverage metrics, arbitrary throwing/reentrant source event accessors и долгий concurrent stress. Это не завершение всего 3.5/3.6 или alpha. Последовательность дальнейшей работы уточнена в согласованной корректировке выше и в разделе «Следующий конкретный шаг».

## Согласованное решение о фабриках — предыдущая документационная правка 2026-10-06

- Конструкторы и фабрики поддерживаются вместе и могут смешиваться в одном дереве. Начальные имена — Button.Simple и Text.Plain; Create предусмотрен для обычного создания без отдельного варианта.
- Фабрика объявляется на типе контрола Argentis, создаёт новый независимый экземпляр и возвращает конкретный тип для дальнейшей Fluent-цепочки. Публичные конструкторы сохраняются. Ownership, lifetime, динамическое обновление и независимость от backend не меняются.
- В PLAN 4.8 зафиксированы требования и будущие проверки; в README — целевой пример со смешанным созданием и явная отметка отсутствующей реализации. Блокеров фиксации решения нет. Код контролов, packages/native assets и Git index не изменялись; исторические build/tests/GPU результаты сохранены отдельно.
- Фактически выполнены чтение PLAN/STATUS/README, scoped tracked git diff --check, проверки whitespace/conflict markers и парности Markdown code fences в трёх изменённых документах — успешно. Поиск в Button.cs/Text.cs подтвердил отсутствие реализации Simple/Plain; build/tests/GPU/publish не выполнялись.

## Где остановилась работа

Актуально после сверки **2026-10-09**: реализованы общая Settings-сцена raster/OpenGL/Vulkan/HUD, controlled failure/recreate2.4/K8, K9 baseline/profile/reuse и Windows transparency/custom chrome/native Snap4.9b/c/d. Последняя запись запуска2026-10-08 — UI451/451 и bounded Debug/published Release window/input/alpha regression. **Следующий шаг — native DPI → UiViewport.Scale/input/client min-max contract**, затем реальные100/150/200% и переходы между мониторами. Clipboard positive fixture checks и shared scene уже выполнены в датированных предыдущих запусках; это больше не следующие задачи. Полнота4.9 и итоговый alpha открыты.

Ownership foundation сохраняется: [Element](../../TrueMoon.Argentis/Element.cs), [ElementCollection](../../TrueMoon.Argentis/ElementList.cs) и [ContentControl](../../TrueMoon.Argentis/Containers.cs) возвращают старое поддерево вызывающему коду без Dispose. Move сохраняет attachment и ввод; Remove/замена/перенос отменяют transient input. UiSession освобождает ссылки focus/capture/hover до передачи другой сессии, в том числе на другой поток. OwnAttachment, generation guard queued Dispatch и общий TreeChange обеспечивают notifications/cleanup после commit; [публичные правила](../../TrueMoon.Alloy.Hosting/README.md#владение-динамическим-деревом).

Предыдущий **2.1b** сохраняется: VisualTree/Visual, IGraphicsPlatform, ViewHandle/ViewManager, presentation initializer/configuration, presenters/factories и архивные прототипы перенесены в `Hosting/Compatibility`, namespace `TrueMoon.Alloy.Hosting.Compatibility` и `.Compatibility.Presenters`. No-options UsePresentation остался только opt-in compatibility API. Alloy лишён PackageReference Silk/Skia/Topten и ProjectReference Core/Contracts; Hosting объявляет необходимые зависимости явно. [AlloyTest](../../ManualTests/AlloyTest/README.md) использует explicit OpenGL/Silk и ограниченный `--smoke`; его отдельный smoke в текущем ownership подэтапе не повторялся.

Перенос 2.1b — **breaking alpha assembly/namespace migration без type forwarders**: legacy consumers обновляют references/imports/callers и пересобираются. Во время того переноса новый explicit Hosting API, Runtime и GPU алгоритмы не менялись; текущий ownership подэтап меняет retained runtime lifetime. `Visual.GetEnumerator` и старый compatibility window/lifetime/disposal порядок не исправлены. Проверка регистрации compatibility не является проверкой старого оконного пути.

Предыдущий 2.1a сохраняется: [VulkanWindowPresenter](../../TrueMoon.Alloy.Hosting/VulkanWindowPresenter.cs)/counters и [SilkVulkanHost](../../TrueMoon.Alloy.Hosting/SilkVulkanHost.cs) находятся в Hosting. Renderer принимает только `VulkanHostContext`; Silk overloads/Device удалены. Прямой renderer→Platform reference и транзитивные legacy dependencies через Alloy теперь отсутствуют.

Предыдущий OpenGL шаг сохраняется: [SkiaOpenGLRenderBackend/OpenGLUiTarget/SkiaOpenGLSurface](../../TrueMoon.Alloy.Rendering.Skia/SkiaOpenGLRenderBackend.cs), `UseSkiaOpenGL` и OpenGL standalone ветка HostedUiWindow/SilkWindowHost используют тот же UiSession/Argentis/Skia drawing/text adapter, что raster/Vulkan. UI owns offscreen RGBA/Premul GPU frame; host owns native GL context, destination RGBA8 FBO/attachments, window и frame loop. `PresentOpenGL(...clear: false)` композитит UI поверх сцены без CPU transfer, `ReadbackOpenGLImage` — caller-owned независимая CPU копия для diagnostics/export.

OpenGL host передаёт procedure resolver и current-context guard, сохраняет context/callbacks до закрытия UI; операции сериализованы на creator thread. Skia changes GL state, host заново binds свой state перед дальнейшей работой. Zero viewport suspended; stale/unrendered export/presentation запрещены. Resize/scale/input/invalidation выполняет общий runtime. [Примеры и владение](../../TrueMoon.Alloy.Hosting/README.md).

Standalone создаёт GL window на UI thread и явно swaps buffers. После исправления2026-10-07 SilkWindowHost.Run сохраняет window/context/input до host.Dispose; session закрывается в Closing, renderer и input освобождаются до уничтожения окна. Render/input/posted window operation exceptions перехватываются внутри GLFW callbacks, после безопасного закрытия становятся Completion/StopAsync failure. В текущем запуске это проверено также для collection factory failure. Legacy SkiaGlViewPresenter очищен от круга/time text/CreateVulkan/empty catch, Visual API сохранён для совместимости.

**Функциональные подэтапы отделены от готовности alpha.** Графический прототип/пути, границы2.1a/b, ownership retained дерева, bindings3.5a/b/c, условные области3.5d и форма/список5.1a/b имеют реализацию и проверки в своих датированных запусках. Общие этапы не объявлены завершёнными: итоговые alpha проверки, полные control interactions, font golden fixtures, legacy2.3/structured diagnostics2.4 и failure/performance сценарии остаются. Alloy→Argentis/BCL; Rendering.Skia→Alloy + Skia/Vulkan bindings; Platform.Silk→Alloy + Silk, без Skia; Hosting связывает adapters/App/compatibility.

## Выполненные проверки ownership — предыдущий подэтап 2026-10-05

Windows x64, SDK **10.0.401**, прежние packages/native DLL/renderer/platform алгоритмы. Реализация проверена отдельно от результатов выполнения:

- Remove/Clear/SetContent/замена коллекции отсоединяют subtree без Dispose. Прямые Detach/Dispose ребёнка с Parent отклоняются до изменения; автоматический virtual child disposal контейнера сохранён. Own действует до Dispose; OwnAttachment освобождается при detach и создаётся заново при reattach. Root живой UiSession вручную не отсоединяют/не передают.
- TreeChange проверяет входные ownership/thread условия до изменения, фиксирует все связи до notifications и блокирует reentrant tree mutations. Callback/cleanup exception не откатывает commit: остальные observers/cleanup продолжаются, затем одиночная ошибка или AggregateException передаётся caller. Invalidation доходит до session/ancestors даже после observer error. Не повторять Add/SetContent автоматически после такой ошибки. Failed UiSession construction откатывает attachment всех узлов; root остаётся caller.
- UiSession очищает focus/capture/hover references при detach; input state не восстанавливается при reattach. Queued Element.Dispatch пропускается после конца attachment. Неизменённые editor selection/focus/capture и ScrollViewer offset сохраняются. Session disposal продолжает tree/surface/registry cleanup после ошибок подписок; повторный Dispose не повторяет освобождение.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --filter 'FullyQualifiedName~OwnershipTests' --logger 'trx;LogFileName=ownership.trx' --results-directory TestResults/AlloyOwnership`: **Passed: 27, Failed: 0, Skipped: 0**, exit 0. Headless surface, без native/GPU calls. [OwnershipTests](../../TrueMoon.Alloy.Tests/OwnershipTests.cs): actual pointer activation/reinsert, focused/captured nested replacement, sibling editor/scroll state, transfer между сессиями и разными UI-потоками, Move, реальный publisher subscribe/unsubscribe/reattach, Clear/null/identity/index/disposed/thread validation, stale queued work, reentrancy, rollback и cleanup failures.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet`: **0 errors/1341 warnings**, exit 0. Прежние nullable/XML/NU1507 warnings остаются. Финальная `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger 'trx;LogFileName=ui-suite.trx' --results-directory TestResults/AlloyOwnership`: **Passed: 86, Failed: 0, Skipped: 0**, exit 0: прежние 59 cases +27 ownership. Assembly boundary assertions по-прежнему проходят.
- Девять manual probes: `--raster`, `--runtime --validation`, `--raw-hud-window --validation`, `--backend-compare --validation`, `--opengl-window`, `--opengl-failure`, `--window --validation`, `--retirement-soak --soak-cycles 5 --validation` и тот же soak с `--legacy-presentation`: каждый **exit 0** в Debug и published Release. VK_LAYER_PATH задавался только процессу на существующий validation manifest.
- Raw HUD каждый раз: **90 presentations/90 scene compositions/12 UI redraws/2 sessions/3 swapchains/6 readbacks**; unchanged view на raster/OpenGL/Vulkan, scale 1/1.5/2, layout/input/selected RGBA passed. Vulkan standalone **30 frames/2 swapchains**; OpenGL standalone **31 Debug/30 published frames**, GL checks passed. Intentional OpenGL draw failure дошёл до Completion/StopAsync, registry/tree освобождены.
- Retirement KHR/forced legacy каждый в Debug/published: **5 sessions/50 frames/10 created = destroyed swapchains/1 minimize**, peak 2 generations, owned Vulkan objects/subscriptions/retained UI references **0**. Vulkan core/synchronization validation во всех validation probes **0 errors/0 warnings**, включая teardown. Это короткий soak, не повтор длительного 200-session результата и не VRAM/driver profile.
- `dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore --configuration Release --verbosity quiet --output TestResults/AlloyOwnership/publish`: exit 0. Published probes загружают bundled native DLL из нового output.
- Scoped tracked diff --check, whitespace/conflict checks 10 затронутых source/docs файлов и существование новых documentation link targets проверены; финальный TRX подтвердил 86 passed/0 failed/0 skipped. TestResults/AlloyOwnership/RunProbes.ps1 игнорируется Git. Предыдущие изменения ElementList.Add1 и остальные пользовательские правки сохранены; Git index не изменялся.

Логи/TRX/RunProbes.ps1/publish — `TestResults/AlloyOwnership` (игнорируемые артефакты). Блокеров текущей policy не выявлено. **Не выполнялись в этом подэтапе:** полный solution test suite, отдельные core-only/renderer-only/NuGet/compatibility consumers, AlloyTest smoke, raw-host и standalone interop-compose probes, legacy window, long soak, EXT-only/другие GPU, monitor DPI migration, device/context loss, fixed-font golden и timing/allocation/driver profiling. Их прежние результаты не засчитываются текущими. Bindings и полные lifetime/race сценарии будущих bindings остаются следующим объёмом; legacy 2.3 и alpha не объявлены завершёнными.

## Выполненные проверки 2.1b — предыдущий подэтап 2026-10-05

Рабочий каталог — `src`, Windows x64, SDK **10.0.401**, bundled Skia **4.153.1**, desktop OpenGL3.3/NVIDIA RTX5070Ti, driver616.92. Реализация переноса найдена в исходниках; следующие результаты — фактически новые запуски **после 2.1b**, не перенос результатов 2.1a.

- `dotnet restore TrueMoon.slnx --ignore-failed-sources --verbosity quiet` и `dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet`: exit0, **0 errors/1341 warnings**. Версии существующих пакетов не менялись; Hosting явно подключает Silk.NET/SkiaSharp/Topten/Core/Contracts. Прежние nullable/XML/NU1507 warnings сохраняются; local consumer restore также показал прежние NU1506 дубли CodeAnalysis. Sources/дубли не исправлялись.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger trx --results-directory TestResults/AlloyCoreSplit`: exit0, **Passed:59, Failed:0, Skipped:0**. Все прежние56cases +3новых `CoreBoundaryTests`: Alloy references только Argentis/BCL, Argentis references только BCL, legacy exports отсутствуют в Alloy. Runtime/GPU production-код не менялся.
- Отдельный свежий **CoreOnly** consumer с единственным reference на Alloy прошёл direct UiSession с headless surface: retained layout/update/focus/Post/disposal. В output только consumer/Alloy/Argentis DLL, без App/Skia/Silk/native assets. Это проверка независимости ядра, не pixel rendering.
- Отдельный свежий **RendererOnly** consumer с единственным reference на Rendering.Skia прошёл direct raster и raw Vulkan session/texture lease с самостоятельно созданным host device. В output нет Platform.Silk/Hosting/Core/Contracts/Topten/Windowing DLL. Device после UI disposal остаётся рабочим. Этот дополнительный raw smoke — без validation; validation отдельно ниже.
- Отдельный **CompatibilityConsumer** с opt-in no-options UsePresentation прошёл build/App/DI: graphics factory, tree builder и startup IView разрешаются, legacy типы принадлежат Hosting; новый HostedUiWindow не регистрируется. Старое окно **не запускалось**, lifetime/GetEnumerator bugs этим не закрыты.
- Debug и published Release: `--raster`, `--raw-host --validation`, `--runtime --validation`, `--raw-hud-window --validation`, `--backend-compare --validation`, `--opengl`, `--opengl-window`, `--opengl-failure`, `--window --validation`, `--retirement-soak --soak-cycles 5 --validation`, тот же soak с `--legacy-presentation`, `--interop-compose --validation`: **все12сценариев в каждом варианте — exit0**. Process-only VK_LAYER_PATH указывает на существующий validation manifest в TestResults/VulkanInterop; runtime/SDK не менялись.
- Raw host: **3engine-owned devices/6hosted +3direct sessions/54readbacks**; raw HUD: **90presentations/90scene compositions/12UI redraws/2sessions/3swapchains/6readbacks**, каждый Debug/published. Один unchanged view на raster/OpenGL/Vulkan совпал по layout/input/selected pixels при scales1/1.5/2. Vulkan core/synchronization validation **0errors/0warnings**, включая teardown.
- OpenGL external: **3GPU compositions**, alpha/ownership/guards/retry/independent readback; standalone **30Debug/31published frames**, GL checks passed; intentional draw failure доходит до Completion/StopAsync, registry/tree освобождены. Vulkan standalone **30frames/2swapchains**, validation0/0.
- Короткий retirement, каждый KHR/forced legacy в Debug/published: **5sessions/50frames/10created = destroyed swapchains/1minimize**, peak2generations, owned objects/subscriptions/retained roots0, validation0/0. External composition: **36compositions/18leases/2contexts**, validation0/0. Длительный200-session soak/VRAM profile не повторялся.
- `dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore --configuration Release --verbosity quiet --output TestResults/AlloyCoreSplit/publish` и соответствующий publish AlloyTest в `publish-alloytest`: exit0. Все published probes загружают bundled native DLL из нового output. Native asset/ABI, lease/retirement алгоритмы не пересобирались/не менялись.
- Новый **AlloyTest --smoke** через actual View1/View2/App/DI/explicit OpenGL/Silk прошёл: **31frames Debug/32frames published**, автоматическое закрытие и App.Stop/Dispose. Это минимальный оконный smoke, не демонстрация dynamic controls5.1 и не screenshot golden.

Логи/TRX, RunProbes.ps1, три локальных consumer проекта и publish — `TestResults/AlloyCoreSplit` (игнорируемые артефакты). Дополнительный read-only review не выявил блокирующих замечаний; 30legacy-файлов сопоставлены с прежним tracked содержимым после нормализации namespace, предыдущие пользовательские изменения SkiaGlViewPresenter сохранены. Scoped tracked diff --check и whitespace/conflict checks10новых/редактированных source/docs файлов прошли;30legacy-файлов совпали после нормализации namespace/BOM/EOL, без массового whitespace cleanup. ProjectReference граф7достижимых проектов — без циклов. Свежие project.assets.json подтвердили Alloy→толькоArgentis/zero packages, renderer безCore/Contracts/Hosting/Windowing и platform безSkia. Проверка сравнения сначала остановилась из-за неверного декодирования UTF-8 BOM вывода git в PowerShell; process-only OutputEncoding исправлен, повторная проверка прошла. Production-код ради проверки не менялся.

**Не запускались:** полный test suite решения, NuGet-consumer, старый compatibility window, long soak, EXT-only/другие GPU, real monitor DPI migration, device/context loss, fixed-font golden и allocation/driver profiling. Исторические AppCreate/IAppLifetime и пустой Mithril.Tests остаются отдельными вопросами. Блокеров2.1b не выявлено; ownership/bindings/controls и оставшиеся K1–K9 — следующий объём, не объявление alpha готовой.

## Выполненные проверки 2.1a — предыдущий подэтап 2026-10-05

Рабочий каталог — `src`, Windows x64, SDK **10.0.401**, bundled Skia **4.153.1**, desktop OpenGL 3.3/NVIDIA RTX 5070 Ti, driver 616.92. Результаты ниже относятся к предыдущему подэтапу2.1a; они не засчитываются вместо новых запусков2.1b.

- `dotnet restore TrueMoon.slnx --ignore-failed-sources --verbosity quiet`: exit 0. Добавлена явная backend-specific `Silk.NET.Vulkan` dependency **2.23.0** вместо renderer→platform; версия уже используемых bindings не менялась. Существующие NU1507 сохраняются; renderer-only restore также показал прежние NU1506 дубли CodeAnalysis. Настройки sources и дубли не исправлялись.
- `dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet`: exit 0, **0 errors/1341 warnings**. Hosting разрешает unsafe для перенесённого presenter; прямой renderer ProjectReference — только Alloy, прямой Platform.Silk ProjectReference — только Alloy. Обратной ссылки platform→renderer нет, циклов сборки не возникло.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --verbosity quiet --logger trx --results-directory TestResults/AlloyDependencySplit`: exit 0, **Passed:56, Failed:0, Skipped:0**. Все прежние 53 cases и 3 новых `RendererBoundaryTests`: фактические assembly references без Platform.Silk/Hosting/Windowing, raw-only Vulkan public constructors и отсутствие presenter/counters в renderer. Они не утверждают отсутствие транзитивных legacy dependencies через Alloy.
- Отдельный локальный `RendererOnly.csproj` с единственным ProjectReference на Rendering.Skia собран и запущен: **direct CPU raster и raw Vulkan session/texture lease прошли**, Platform.Silk/Hosting DLL отсутствуют в output. Сам consumer создаёт instance/device/queue через Vulkan bindings, передаёт raw descriptor, закрывает UI и проверяет живое host device после disposal. App, Silk device wrapper и окно не используются. Этот дополнительный smoke запускался без validation и не заменяет отдельные validation probes.
- Debug и published Release: `--raster`, `--raw-host --validation`, `--runtime --validation`, `--raw-hud-window --validation`, `--backend-compare --validation`, `--opengl`, `--opengl-window`, `--opengl-failure`, `--window --validation`, `--retirement-soak --soak-cycles 5 --validation`, тот же soak с `--legacy-presentation`, `--interop-compose --validation`: **все 12 сценариев в каждом варианте — exit 0**.
- Raw host: **3 engine-owned devices/6 hosted +3 direct sessions/54 readbacks**. Raw HUD: **90 presentations/90 scene compositions/12 UI redraws/2 sessions/3 swapchains/6 scene readbacks** в каждом варианте. Triple backend: один unchanged view, scales **1/1.5/2**, matching layout/input/selected pixels. Vulkan core/synchronization validation **0 errors/0 warnings**, включая teardown.
- OpenGL external: **3 GPU compositions**, premultiplied alpha, borrowed FBO/context ownership и guards/retry/readback. Standalone: **30 Debug/31 published frames**, resize/minimize/restore, GL checks passed. Intentional draw failure дошёл до Completion/StopAsync, registry/tree освобождены. Vulkan standalone: **30 frames/2 swapchains**, validation **0/0**.
- Каждый короткий retirement KHR и forced legacy: **5 sessions/50 frames/10 created = destroyed swapchains/1 minimize**, peak 2 generations, owned objects/subscriptions/retained roots 0; validation **0/0**, Debug и published. Это smoke, не повторение исторического 200-session soak и не VRAM profile.
- External interop composition: **36 compositions/18 leases/2 Skia contexts**, validation **0/0** в обоих вариантах; проверена и перенесённая Silk surface factory.
- `dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore --configuration Release --verbosity quiet --output TestResults/AlloyDependencySplit/publish`: exit 0; все published сценарии выше использовали bundled DLL из нового output. Native DLL/ABI не пересобирались.

Первый raw-host validation запуск без настройки окружения остановился на отсутствии `VK_LAYER_KHRONOS_validation`; это не успешная GPU-проверка. Затем process-only `VK_LAYER_PATH` установлен на существующий `TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin`, и весь Debug/Release набор выше прошёл. Системный runtime/SDK не устанавливался и не менялся.

Логи/TRX, повторяемый локальный `RunProbes.ps1`, renderer-only consumer и publish — `TestResults/AlloyDependencySplit` (игнорируемые локальные артефакты). Статический дополнительный review не выявил блокирующих замечаний. Scoped tracked `git diff --check`, whitespace/conflict check всех22изменённых UI файлов и обход ProjectReference графа (7 достижимых проектов, без циклов) прошли. Полный test suite решения, NuGet-consumer, long soak, EXT-only/другие GPU, device/context loss, fixed-font golden и allocation/driver profiling **не выполнялись**. Блокеров завершения 2.1a не выявлено; эти ограничения и legacy Alloy migration остаются отдельными задачами.

## Проверки предыдущего OpenGL шага — исторические результаты

- `dotnet build TrueMoon.slnx --no-restore --no-incremental --verbosity quiet`: exit0, **0 errors/1341 warnings**. Scoped manual build: exit0, 0errors/14warnings. NU1507/XML и прежний VulkanDevice nullable warning остаются; пакеты не менялись.
- `dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet --logger trx --results-directory TestResults/AlloyOpenGL`: exit0, **Passed:53, Failed:0, Skipped:0**, включая существующие24raster cases. Новые GL проверки — manual GPU probes, не новые xUnit tests.
- `--opengl`: Debug и published Release прошли App/DI/external host, retained input/redraw/Post, guards target/viewport/loader/thread/stale/reentrant, draw failure/retry, suspend/restore, неизменный CPU readback после redraw/resize/disposal, registry/tree disposal и borrowed context reuse. 3 shared-view GPU FBO compositions подтвердили premultiplied alpha, scene/background/button pixels, bottom-left origin и host texture/FBO ownership. GL GetError — NoError.
- `--opengl-window`: Debug и published Release **30 frames**, actual resize/minimize/restore/dynamic update/App disposal. GL error checks прошли; GL не имеет Vulkan swapchain generations.
- `--opengl-failure`: Debug/Release intentional DrawCore error дошёл до Completion/StopAsync после закрытия; registry0, process exit0. Это проверка одной render failure, не всех возможных cleanup failures.
- `--backend-compare --validation`: Debug/Release один неизменный BackendHudView на **raster/OpenGL/Vulkan**, scales1/1.5/2; matching bounds/input/selected RGBA pixels (допуск1), retained redraw. Vulkan core/synchronization validation **0 errors/0 warnings**, включая teardown; GL composition GetError NoError. Полного glyph/screenshot golden сравнения нет.
- Debug regressions: `--raster` App/DI/input/snapshot/lifecycle; `--raw-hud-window --validation` **90 presented frames/90 compositions/12 UI draws/2 sessions/3 swapchains/6 readbacks**; `--window --validation` **30 frames/2 swapchains**, resize/minimize/restore. Vulkan validation0/0 включая teardown.
- Release publish exit0; bundled native DLL загружена из publish/truemoon-native/win-x64. Native asset/ABI не пересобирались. Scoped tracked git diff --check и whitespace check всех изменённых untracked UI files прошли; полный diff не используется из-за прежнего missing blob индекса.

Логи/TRX: `TestResults/AlloyOpenGL/{build,solution-build,all-ui-tests,opengl,opengl-window,opengl-failure,backend-compare-validation,raw-hud-validation,raster,vulkan-window-validation,publish,published-opengl,published-opengl-window,published-opengl-failure,published-backend-compare-validation}.log`. Артефакты локальные/игнорируются Git. Первые оконные probes выявили release-after-context-destruction и managed exception unwind через GLFW refresh callback; обе причины исправлены и финальные сценарии выше прошли. Текущие успешные результаты отделены от первых неудачных запусков.

Проверено Windows x64 desktop OpenGL3.3 NVIDIA RTX5070Ti/driver616.92 и bundled Skia4.153.1. GLES/ANGLE/другие GL drivers, cross-context texture handoff, async GPU exchange/context loss не добавлены. GL GetError не является полноценным GL debug/driver memory profiling. Raw Vulkan остаётся последовательным WaitIdle на одной graphics queue; maintenance1 legacy shutdown/EXT-only/hardware/failure/VRAM ограничения сохраняются.

Предыдущие проверки: raster filtered24/0/0, PNG inspection и discovery24 — TestResults/AlloyRaster; raw host3 devices/54readbacks — AlloyRawHost; retirement KHR/forced legacy200sessions/2000frames/400swapchains/10minimize — AlloyRetirement. Эти full-load/discovery/PNG сценарии не повторялись в текущем OpenGL шаге. Full solution tests, NuGet-consumer, длительный soak и device-loss не выполнялись.

В историческом полном test run 2026-09-27 `TrueMoon.Tests.AppTests.AppCreate` падал из-за IAppLifetime/Cobalt; общий DI не исправлялся. Пустой Mithril.Tests остаётся отдельным вопросом. Старый missing blob/Enerite AD устранён при подготовке общего коммита2026-10-07 обычным согласованием индекса с текущими файлами; подробности ниже.

## Как читать статусы

- **Написано** — реализация найдена и прочитана; успешная текущая проверка поведения этим не утверждается.
- **Проверено** — указанный сценарий фактически прошёл; это не распространяется на остальные требования этапа.
- **Частично** — есть часть реализации, но не весь требуемый сценарий.
- **Не реализовано** — соответствующей рабочей реализации в проверенных UI-модулях нет.
- **Заблокировано** — текущая проверка не может дойти до выполнения из-за указанной ошибки.
- **Исторический результат** — сообщение из предоставленного лога, без подтверждения повторным запуском в этой сессии.

## Этап 1: графический стек и встраивание — частично

Функциональный графический прототип реализован; датированные проверки2026-10-04–08 приведены выше. Общая Settings-сцена на трёх backend/HUD проверялась2026-10-07 и в regression2026-10-08. Таблицы ниже — сводка по этим записям после статической сверки2026-10-09, а не новый успешный запуск. Последняя записанная UI suite —451/451 от2026-10-08.

| Пункт плана | Состояние и доказательства | Что остаётся |
| --- | --- | --- |
| 1.1. Версии пакетов | Silk.NET 2.23.0, SkiaSharp/NativeAssets.Win32 4.153.1: build/publish/runtime/оконный HUD прошли в подэтапах 2026-10-04/05. Bundled DLL имеет pinned revisions/hash; SkiaNativeLibrary публичный. | CI/release automation и итоговый NuGet-consumer; native поставка Windows x64. |
| 1.2. Жизненный цикл | Vulkan window/lease/retirement реализованы; raw HUD90, standalone30 и backend comparison3 прошли в подэтапах 2026-10-04/05. Raw-host 3 devices/54 readbacks и 200-session soak — их отдельные предыдущие запуски. CPU resize/suspend/restore/snapshot lifetime проверены 24 raster cases, повторно в UI suite 110/110 от 2026-10-06. | Итоговый lifetime/failure/device-loss проход; EXT-only/другие GPU и driver memory profiling по рискам. |
| 1.3. Сцена с текстом и панелью | Retained Argentis HUD и независимая Vulkan-сцена теперь композитятся и выводятся в окно; 6 scene readbacks подтверждают фон, alpha, кнопку и текст. | Расширение демонстрации и длительные сценарии. |
| 1.4. GPU-текстура HUD | UiSession отдаёт lease; scene/HUD pipelines используют sampling и premultiplied blending, после completion возвращают ShaderReadOnlyOptimal. Scene Output передаётся PresentImage без CPU-копии; readback только для assertions. | Async handoff/frames-in-flight за пределами текущего последовательного пути. |
| 1.5. Владение | UI owns tree/Skia; raw descriptor не owns handles/feature memory. CPU snapshot после App/session Dispose и registry count 0 проверялись raster tests; raw HUD сохраняет host device по GPU probes 2026-10-04/05. Raw devices/soak — отдельные предыдущие проверки. | Итоговый внешний consumer и lifetime проход; конкретный сторонний engine и allocations вне counters по рискам. |
| 1.6. Синхронизация | GPU sequential lease/layout callback; comparison/raw HUD/standalone прошли validation 0/0 в подэтапах 2026-10-04/05. CPU snapshot независим и не требует Return/borrow блокировки. Maintenance1/legacy retirement проверены в тех отдельных запусках. | Итоговый supported-path validation и device loss; legacy shutdown limitation сохраняется, EXT-only hardware по рискам, async handoff/разные queues вне последовательного режима. |

Файл `Compatibility/SkiaVulkanViewPresenter.cs` был целиком закомментирован и не являлся рабочим Vulkan-рендерером.

## Этап 2: независимые слои — частично

| Пункт плана | Состояние и доказательства | Что остаётся |
| --- | --- | --- |
| 2.1. Зависимости | **2.1a/b реализованы и проверены 2026-10-05:** Alloy→Argentis/BCL; renderer→Alloy + Skia/Vulkan bindings, без Platform.Silk/Hosting/Core/Contracts/Windowing; Platform→Alloy + Silk, без Skia; Hosting→Alloy/renderer/platform/Core/Contracts + Silk/Skia/Topten.31legacy-файл в Hosting.Compatibility. Build, boundary tests и core-only/renderer-only consumers прошли тогда; boundary tests повторно прошли в UI suite 110/110 от 2026-10-06. | Функциональный 2.1 закрыт; финальный внешний/package consumer ещё впереди. Compatibility — переходный API, не исправление legacy2.3/2.4. |
| 2.2. Контракты | Общие UiSession/IRenderBackend/IWindowHost используются Vulkan, OpenGL и raster. Explicit UseSkiaOpenGL работает для внешнего host и standalone Silk; один view прошёл все3 backend. | Legacy IGraphicsPlatform/no-options UsePresentation изолированы в opt-in Hosting.Compatibility; async GPU handoff отдельным контрактом. |
| 2.3. Дерево и время жизни | Retained ownership Remove/SetContent/transfer и property/collection/conditional attachment lifetime реализованы; rollback/reattach/transfer/stale/cleanup cases имеют датированные проверки2026-10-05–08. Последняя записанная UI suite451/451 —2026-10-08. | Long lifecycle stress; Legacy Visual.GetEnumerator в Hosting.Compatibility остаётся отдельной проверкой/исправлением. |
| 2.4. Диагностика | **Контракт реализован:** UiRenderingException/RenderingFailed/ReportRenderingFailure, terminal stop, cleanup и новая сессия из прежней модели. Controlled failure probe raster/GL/Vulkan и hosting прошёл2026-10-07; regression после reuse2026-10-08. | Реальная потеря device/context и teardown после неё не индуцировались; controlled BackendFailure не закрывает полный K8. |
| 2.5. OpenGL и raster | Миграция реализована: SkiaOpenGLRenderBackend/OpenGLUiTarget, shared drawing/text adapter, external/standalone Hosting и CPU raster. Shared Settings3scales×3backend×40steps проверялся2026-10-07, regression2026-10-08. | Fixed-font/full golden и финальная поддержанная конфигурация. Другие драйверы/GLES/ANGLE — по рискам; старый compatibility window/lifetime отдельно. |

В [TrueMoon.slnx](../../TrueMoon.slnx) зарегистрированы UI-проекты, Hosting и manual probes. Последняя записанная non-incremental solution build2026-10-08:0errors/1341warnings; UI451/451. Последний полный запуск тестов решения —2026-09-27, его результат не заменяется UI suite. Новый build/test run в сверке2026-10-09 не выполнялся.

## Этап 3: дерево, layout и динамический контент — частично

| Пункт плана | Состояние и доказательства | Что остаётся |
| --- | --- | --- |
| 3.1. Свойства | UiProperty/invalidation, property/collection bindings и conditional replacement реализованы. Shared Settings script и static no-redraw проверены2026-10-07; baseline/profile2026-10-07/08 подтверждают static0 layout/draw/Update allocations. | Сохранить эти инварианты в итоговом alpha проходе. |
| 3.2. Layout | Measure/Arrange/min/max/margin/padding реализованы; shared Settings сравнивал все logical bounds при scale1/1.5/2 на raster/GL/Vulkan2026-10-07. K9 baseline/profile выполнены2026-10-07/08. Layout invalidation обходит root. | Реальная native DPI-модель и monitor transitions, fixed-font fixtures. Оптимизация ветвей — после нового profile по необходимости. |
| 3.3. Контейнеры | Panel/Border/VStack/HStack/ScrollViewer/ContentControl используются общей Settings-сценой; scrolling, clipping, replacement и retained state проверены interaction suite/shared script2026-10-07. | Итоговые font/DPI/long lifecycle проверки. |
| 3.4. Динамическое дерево | Ownership Remove/SetContent/transfer реализован2026-10-05; generated list/conditional regions и failure/lifetime semantics реализованы2026-10-07. Общая сцена сохраняет неизменённые controls/focus/selection/scroll, HUD пересоздаёт UI из прежней модели. | Long lifecycle/concurrent stress и итоговая поставка. |
| 3.5a. Односторонние свойства | **Завершён в заявленных границах API:** Bind/BindText к INotifyPropertyChanged; initial sync, detach/reattach/Move/transfer, unsubscribe, stale callbacks и failure/retry проверены 24 cases 2026-10-06. Прямое instance property; один binding на UiProperty. | Nested/computed tracking и Unbind вне этого подэтапа; весь 3.5 не завершён. |
| 3.5b. Двустороннее редактирование | **Реализовано в контрактных границах2026-10-06:** BindTwoWay TextBox/CheckBox/Slider. Editing/normalization/recovery используются общей Settings-сценой и проверялись2026-10-07/08. | Long concurrent stress и итоговые alpha проверки; conversions/commit-on-focus-loss вне подэтапа. |
| 3.5c. Наблюдаемые коллекции | **Реализовано и проверено2026-10-07:** BindItems/RefreshItems, mutable/read-only source, unique reference identity, snapshot coalescing и Reset reuse, attachment dispatch, batch commit/ownership/factory/notification cleanup. Focused41/41, UI229/229, Debug/published form/list и factory-failure probes прошли. | Keys/повторяющиеся occurrences/Unbind вне подэтапа; long concurrent stress и итоговые alpha interactions ещё предстоят. |
| 3.5d. Условные области | **Реализовано и проверено2026-10-07:** LoadStatusRegion на Bind/SetContent, loading/error/ready/retry, staged factory/old cleanup/postcommit errors, coalescing/equality и attachment lifetime. Focused35/35, UI264/264, Debug/published regions smoke прошли. | Реальные async loading/cancellation вне подэтапа; BindContent не понадобился. Итоговые alpha interactions остаются. |
| 3.6. Потоки | UiSession/Post, hosted UI thread, binding getter/write-back, collection snapshot/factory и conditional preparation работают на owner thread. Background/stale/reattach/transfer/cleanup guards проверялись в датированных UI suites2026-10-06–08. | Long concurrent/cancellation/race stress; source serialization и прямой Post остаются ответственностью caller. |

## Этап 4: ввод, контролы и оформление — частично

| Пункт плана | Состояние и доказательства | Что остаётся |
| --- | --- | --- |
| 4.1. Набор контролов | Заявленные controls, packaged Image и VolumeMeter используются общей Settings-сценой. Headless interactions и script на raster/GL/Vulkan/HUD проверялись2026-10-07/08. | Итоговые fixed-font/DPI/поставка проверки. |
| 4.2. Ввод и фокус | Gestures/cancel/disabled/Tab/scrolling и сохранение состояния реализованы. Shared script2026-10-07 и real window input/Snap2026-10-08 имеют отдельные датированные результаты. | Native DPI/monitor transitions, settings off/Aero Shake, physical release-outside/cancel прозрачных областей. |
| 4.3. TextBox | Win32 clipboard Get/Set с owner-thread/lifetime/error recovery реализован; **positive OS fixture smoke Debug/Release прошёл2026-10-07**, блокер positive checks снят. Unicode/graphemes, bindings и controlled failures проверялись отдельно. | Причина прежнего OpenClipboard/error5 не установлена; real OS отказ записи/recovery не индуцирован. IME/font/итоговые OS проверки отдельно. |
| 4.4. HUD-ввод | UiInputResult сообщает Handled/PointerCaptured/KeyboardFocused. Общая Settings-сцена HUD проверила outside passthrough, scene capture, focus, динамическое дерево и routing после пересоздания UI2026-10-07; regression2026-10-08. | Дополнительные edge cases и game-specific policy; итоговый alpha проход. |
| 4.5. Тема и состояния | Typed spacing/palette/density/disabled и theme precedence реализованы. Общий Settings script сравнил model/UI state и selected pixels на трёх backend/HUD2026-10-07; regression2026-10-08. | Fixed-font/full golden и итоговые DPI/OS проверки. |
| 4.6. Приоритеты | **Реализовано/проверено:** local → style → theme → default для typography/foreground и typed Padding/Spacing, Clear/layout/equality/validation. Button/editor theme roles и checkbox indicator allowance определены в PLAN. | Дополнительные будущие style properties вводить явно; текущий spacing набор проверен. |
| 4.7. Пользовательские виджеты | LoadStatusRegion и VolumeMeter входят в shared View1 standalone/raster/GL/Vulkan/HUD; dynamic state/drawing/lifecycle проверялись2026-10-07/08. | Итоговые golden/DPI/поставка проверки. |
| 4.8. Статические фабрики | **Реализовано и проверено 2026-10-07:**15 собственных фабрик; focused34/34, mixed input tree и форма. Constructors сохраняются. | Дальнейшие проверки самих контролов; фабрики не добавляют отсутствующее поведение Line. |
| 4.9. Прозрачность/custom frame/Snap | Production4.9b/c/d и native Windows DPI contract реализованы. Текущий2026-10-09:HWND DPI144/UiScale1.5, Debug/Release DPI/chrome/Snap/desktop alpha/real input150% прошли, hooks0/validation0. | Physical100/200% и разные DPI мониторов, settings off/Aero Shake, physical cancel/release outside, callback fault injection, long lifecycle и отдельный повтор старых opacity/legacy capture failures. Полный4.9 не закрыт. |

## Этап 5: демонстрации и alpha — не завершён

| Пункт плана | Состояние |
| --- | --- |
| 5.1. Базовый запуск | AlloyTest запускает shared Settings View1 через explicit Hosting/OpenGL или Vulkan/Silk. Форма/список/regions/themes/image/widget проверялись в Debug/published Release2026-10-07/08. |
| 5.1a. Форма и фабрики | **Реализовано и проверено в bounded наборе 2026-10-07:** editing/summary/retained focus/selection/disposal; исправлен window lifetime, UI188/188, по10 Debug/published Release form smoke с отладочной кучей и по6 lifecycle сценариев. Исходный0xC0000374 отдельно не перехвачен; long soak/alpha впереди. |
| 5.1b. Динамический список и области | **Завершено в заявленных границах2026-10-07:** editable rows Add/Remove/Replace/Move/Reset, loading/error/ready/retry, retained neighbor focus/selection/scroll и generated-node cleanup. Headless41 collection +35 conditional cases, UI264/264 и по3 Debug/published smoke прошли. Real async loading не входит в сцену. |
| 5.1c. Полные взаимодействия | Функциональная сцена реализована: controls/input/scroll/themes/image/widget, native clipboard fixture и shared script raster/GL/Vulkan/HUD проверялись2026-10-07. Regression2026-10-08 пройден в ограниченном наборе. Fixed fonts/full golden и итоговые OS/DPI проверки открыты. |
| 5.2. Vulkan HUD | `--settings-hud` использует ту же Settings View1/model/40-step script:2026-10-07 Debug/Release90 compositions/36UI draws/2sessions/5readbacks. Passthrough/alpha/resize/borrowed host/registry0 проверены, regression2026-10-08. |
| 5.3. Обновление по необходимости | UiSession.Update пропускает неизменённый UI. Общий HUD2026-10-07 —36UI draws/90compositions; static baseline/profile2026-10-07/08 —0Measure/Arrange/Draw/Update allocations и stable resources. Presentation/composition учитываются отдельно, GPU путь последовательный. |
| 5.4. Документация | Есть raster/Vulkan runtime/Hosting ownership examples, CPU PNG export, shared-view comparison, native rebuild и shader/window инструкции. |
| 5.5. Выпуск | Критерии alpha не пройдены. Общая версия `0.2.2.7-alpha` в Directory.Build.props не доказывает готовность этой UI-версии. |

## Проверки готовности

| Критерий | Состояние на дату сверки |
| --- | --- |
| K1. Ядро без GPU | Текущая UI suite **2026-10-09:463passed/0failed/0skipped**, focused DPI12/12. Реализация/тесты включают clipboard/rendering failure/drawing resources/window/DPI contracts. CPU raster/PNG требуют native Skia; это не полный solution test suite. |
| K2. Raster и GPU | Shared View1 повторно проверен2026-10-09 Debug/Release на raster/GL/Vulkan:3scales×40steps, logical bounds/states и selected RGBA samples с допуском1. **Fixed-font assets/full golden fixtures отсутствуют**; smoke их не заменяет. |
| K3. Windows и DPI | Native DPI contract реализован2026-10-09:HWND DPI144/UiScale1.5, logical resize/input/min-max, minimize/zero-size/restore и Debug/Release alpha/Snap/physical input проверены. Pure/directed100/150/200% и headless Scale-only state tests прошли. Реальные100/200%/разные DPI мониторов недоступны в текущем окружении, settings off/Aero Shake и часть physical cancel проверок впереди. |
| K4. Одинаковое поведение бекендов | Общие runtime/drawing/text и тот же Settings script raster/GL/Vulkan сравнили bounds/model/input/selected pixels в Debug/Release2026-10-09. Полное сравнение текста с доставляемыми fixed fonts ещё не выполнено. |
| K5. HUD-ввод и ресурсы | Shared Settings HUD2026-10-09 Debug/Release:90compositions/36draws/2sessions/5readbacks, outside passthrough/capture/focus/alpha/dynamic content, resize/minimize/restore, новая UI-сессия из модели и host-owned device проверены при native Scale1.5. Итоговый supported configuration проход остаётся. |
| K6. Vulkan validation | Текущие DPI/window/Snap/alpha/shared Settings/HUD/controlled failure/standalone/physical input probes2026-10-09 Debug/Release сообщили0errors/0warnings, включая teardown. Другие physical DPI/OS/GPU configurations и итоговый supported configuration проход остаются. |
| K7. Повторные сессии | Последний записанный short retirement после reuse2026-10-08:KHR/legacy каждый5sessions/50frames/10swapchains, counters/subscriptions/roots0. Текущие window/DPI probes2026-10-09 проверили новые hooks0. Long200sessions2026-10-04 — исторический run; новые window hooks требуют длительного lifecycle/resize soak, VRAM/driver profiling отдельно. |
| K8. Потеря устройства | **Контракт и controlled failure/recreate повторно проверены2026-10-09 Debug/Release**: error→host, terminal stop, cleanup, новая session/tree из прежней модели на здоровом device. **Physical device/context loss**, accepted DeviceLost abandonment и реальный lost-device teardown не индуцировались; полный K8 не закрыт. |
| K9. Производительность | **Baseline, allocation/CPU profile и одна подтверждённая reuse оптимизация выполнены2026-10-07/08.** Shared Settings static/property/list; cached paint/FIFO16fonts, до/после24000rawframes. Static0layout/draw/Update allocations. Managed Update allocations уменьшились~120→46KB/property и~140→66KB/list. Native/VRAM/GPU timestamps не измерены; performance budget не согласован. |

Итоговый alpha проход **не выполнен**: fixed-font/full golden, native DPI/monitor transitions и оставшаяся4.9matrix, long lifecycle/VRAM, real device/context loss, final correctness/measurements, отдельный/package consumer/native delivery. Требования — [PLAN](PLAN.md#воспроизводимый-итоговый-проход-alpha). Сверка2026-10-09 обновляет сводку, не превращает предыдущие results в новый успешный запуск.

## Выполненная проверка 2026-09-27

Рабочий каталог команд — `src`. Windows, фактический SDK `10.0.401`; [global.json](../../global.json) задаёт `10.0.100` с `rollForward: latestMinor`. Проект тестов использует xUnit `2.9.3`, Microsoft.NET.Test.Sdk `18.10.1`, xunit.runner.visualstudio `4.0.0`; режим запуска — VSTest.

Первичная сверка до исправления остановилась на `CS0030` в `ElementList.Add1<TElement>`. В продолжении исправлено преобразование generic-параметра через интерфейс `IElement` к фактическому базовому классу `Element`; публичные сигнатуры не менялись. Затем выполнены следующие проверки.

Отдельный проект Alloy:

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --verbosity quiet /clp:ErrorsOnly --logger 'trx;LogFileName=alloy-resume.trx' --results-directory TestResults/AlloyResume
```

Код **0**, **Passed: 29, Failed: 0, Skipped: 0**. TRX: `src/TestResults/AlloyResume/alloy-resume.trx` (локальный артефакт, игнорируется Git).

Регистрация и проверка точного решения:

```powershell
dotnet sln E:\source\my\TrueMoon\src\TrueMoon.slnx add TrueMoon.Alloy.Platform.Silk/TrueMoon.Alloy.Platform.Silk.csproj TrueMoon.Alloy.Rendering.Skia/TrueMoon.Alloy.Rendering.Skia.csproj TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj
dotnet sln E:\source\my\TrueMoon\src\TrueMoon.slnx list
dotnet test E:\source\my\TrueMoon\src\TrueMoon.slnx --verbosity quiet /clp:ErrorsOnly --logger trx --results-directory TestResults/AlloyResume/Solution
```

Все четыре записи присутствуют в листинге. Запуск решения обнаружил Alloy.Tests: **Passed: 29, Failed: 0, Skipped: 0**. По всему решению суммарно **Passed: 51, Failed: 1, Skipped: 0**; в Mithril.Tests тесты не обнаружены. Общий код завершения **1**, поэтому решение целиком не отмечено зелёным.

Единственное падение — `TrueMoon.Tests.AppTests.AppCreate`: `TrueMoon.Cobalt.ServiceResolvingException<IAppLifetime>`, сообщение `Could not resolve service for type: TrueMoon.IAppLifetime`; стек ведёт через сгенерированный `LifeTimeExecutorResolver` к `DefaultApp.StartAsync`. Эта проблема находится в общем DI/запуске приложения и требует отдельного разбора. TRX-файлы сохранены в `src/TestResults/AlloyResume/Solution`.

GPU-прототип из текущих исходников, после его расширения:

```powershell
dotnet run --project ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --no-restore --verbosity quiet
```

Код **0**. Вывод: `Vulkan / Skia smoke passed: 12 GPU compositions, premultiplied alpha, text, surface recreation and 2 Skia sessions on one host-owned device verified.`

На первом запуске расширенного smoke сравнение полностью прозрачного пикселя учитывало RGB, что некорректно для premultiplied alpha (`SKColors.Transparent` — прозрачный белый, readback дал прозрачный чёрный). Проверка исправлена на alpha == 0; alpha blending цветной панели проверяется отдельно с погрешностью один уровень канала. Финальный запуск выше прошёл.

Инспекция фактической managed-сборки из `bin/Debug/net10.0` также завершилась с кодом 0:

```powershell
pwsh -NoProfile -File ManualTests/AlloyVulkanTest/InspectVulkanApi.ps1
```

Assembly version: `4.152.0.0`, NuGet version: `4.152.1`. Нативная PE-таблица exports также прочитана; результат и ограничения проверок записаны в [VULKAN-INTEROP.md](VULKAN-INTEROP.md).

Дополнительно замечены предупреждения restore:

- `NU1506`: повторяющиеся версии Microsoft.CodeAnalysis.Analyzers (`5.9.0`/`3.3.2`) и Microsoft.CodeAnalysis.CSharp (`5.9.0`/`4.0.1`) в Directory.Packages.props.
- `NU1507`: несколько источников NuGet без package source mapping в текущем окружении.

Они не помешали текущему запуску UI-тестов и GPU smoke; настройки пакетов не менялись.

## Следующий конкретный шаг

Актуализировано **2026-10-09** после реализации native Windows DPI и текущих build/tests/GPU/publish. Native DPI144 теперь соответствует UiScale1.5, текущая регрессия32/32 и physical input Debug/Release150% прошли; alpha не завершён.

1. **4.9d — физические100/200% и разные DPI мониторов:** native DPI/Scale/input/min-max contract реализован и проверен на доступном150%. Следующий проход — подготовленное окружение100/150/200%, туда/обратно между разными DPI, оба backend ×3modes ×standard/custom, logical size/focus/selection/capture/regions/input/desktop alpha/minimize/restore/cleanup. Directed96/144/192 не заменяет physical переход. Затем settings off/Aero Shake и физические release-outside/cancel для прозрачных областей; пользовательские настройки не менять. Alt+Space без PowerToys interception остаётся отдельной physical проверкой. Старые4.9b opacity/legacy capture failures требуют отдельного повторения и root-cause анализа; текущий успех не закрывает их. Прежний CPU layered-window prototype заменён production GPU/DWM adapter в4.9a.1/b; полнота4.9 ещё открыта.
2. **Нерегулярный standalone Vulkan smoke:** при повторе Name binding mismatch фиксировать actual model/editor/stage, call order и native input; retry/final success не является root-cause fix. До итогового alpha учесть воспроизводимость сценария. Текущую ограниченную reuse оптимизацию не расширять text blobs/dirty-subtree без нового profile.
3. **K2/K3/K7/реальный K8:** fixed fonts/full golden, физические DPI transitions, long lifecycle/resize soak и отдельный реальный device/context loss. Controlled failure/recreation и short5soak не закрывают эти требования; counters не заменяют driver/VRAM profiling.
4. **Итоговый K1–K9 /5.4–5.5:** финальная конфигурация/correctness/publish, отдельный/package consumer/native assets, документация/alpha migration; сохранять binding/collection/tree ownership. Legacy Visual.GetEnumerator и historical AppCreate/Mithril.Tests учитывать отдельно; текущие UI463/463 не объявлять результатом полного solution suite.

## Фактическая сверка планов 2026-10-04

Прочитаны PLAN/STATUS, четыре UI csproj, Runtime контракты, места Silk Vulkan overloads и старый запуск AlloyTest. Сопоставлены найденные callers в Hosting/manual probes; source search excludes bin/obj/TestResults. План 2.5 соответствует реализации; цель2.1 ещё не достигнута. Уточнено размещение renderer/platform bridge в Hosting, чтобы сохранить независимость обеих интеграций и избежать cycle; новые проекты для этого шага не запланированы. Основные цели, Windows/net10.0/xUnit и K1–K9 не изменены.

Текущие проверки ограничены чтением исходников/ссылок и scoped diff --check документации. Код, пакеты, native DLL и Git index не менялись; build, unit/GPU/publish не запускались. Их предыдущие результаты сохранены отдельно выше. Блокер начала 2.1a не выявлен; legacy API migration и dependency cleanup являются предстоящей работой, device-loss/полный suite/driver profiling — отдельными оставшимися ограничениями.

## Состояние рабочего дерева, не относящееся к UI-плану

До сверки в Git уже присутствовали четыре записи `AD` для проектов с именем `TrueMoon.Enerite*`; рабочее решение использует `TrueMoon.Enerit*`. Ранее чтение staged diff завершилось сообщением `unable to read 4cbcfe0b22416771b0356eb9e669c7252ad0bcee`. Эти записи не доказывают наличие задачи переименования и не изменялись в этой сессии. Диагностику индекса при необходимости вести отдельно от UI-работы.

Подготовка общего коммита2026-10-07 по прямому запросу пользователя включить все изменения/untracked: проверены157 status paths, все относятся к документированной UI-работе; у31 legacy deletion есть Compatibility destination. Четыре Enerite AD отсутствуют и в HEAD, и на диске: при staging явно проверенных путей их незавершённые добавления убраны из индекса, существующие Enerit проекты не менялись. Полный staged diff теперь читается, `git fsck --connectivity-only --no-dangling` прошёл exit0. Снимки первоначальных status/index сохранены в ignored TestResults/AlloyCommit. HostedUiWindow, native asset со совпадающим SHA256 и shaders включены; ignored build/log/dump файлы не добавлялись. Убран один лишний пустой EOF в NativeInterop README для полного diff --check; новые build/tests в рамках подготовки Git не запускались, результаты реализации выше остаются датированными.

## Журнал обновлений

- **2026-10-07, сверка по запросу пользователя:** работа соответствует согласованному порядку PLAN:3.5a/b/c/d,4.8,5.1a/b завершены в границах подэтапов;5.1c functional standalone реализован/проверен, nativeOSclipboard остаётся блокером. Следом sharedscene5.2–5.3, error/recreate2.4/K8, затем финальныеK1–K9/5.4–5.5. Старые BackendHudView/Vulkan/HUD results не перенесены на новую View1; новые цели/архитектура/net10/xUnit не менялись.

- **2026-10-07, функциональная часть5.1c /4.1–4.7:** typed Padding/Spacing и Theme tokens/roles, local/style/theme priority, disabled visuals; ChildClipBounds+BringIntoView/nested focus, primary-only Slider gesture/focus clearing. AlloyTest light/dark/compact/disabled,image,VolumeMeter, keyboard/wheel/static lifecycle smoke. Focused78/78, UI342/342, solutionbuild0errors/1339warnings, Releasepublish0; по3 Debug/published smoke40–41 и collection failure probes passed. **FinalOSclipboard probes failed в обеих сборках:** GLFW AccessDenied, host PowerShell read succeeded; root cause не установлен,5.1c не закрыт полностью. Review/static pseudo-mutation и narrow pairing выполнены; coverage/mutationrunner/fullsolution/GPUmatrix/longsoak не запускались. Next — clipboarddiagnostics, затем sharedscene/HUD.

- **2026-10-07, условные области3.5d / завершение5.1b:** LoadStatusRegion на Bind/SetContent, immutable phase/message, loading/error/ready/retry, staged replacement/cleanup, displayed/desired recovery, coalescing/equality/attachment lifetime. Focused35/35, UI264/264, solution build0errors/1339warnings, Release publish exit0; по3 последовательных Debug/published form/list/regions smoke и оба collection failure probes прошли. Factory errors условной области проверены headless на Compile-linked sources; новый library API/пакеты/native/Hosting code/index не менялись. Реальный async loader и итоговая alpha вне подэтапа. Next —5.1c полные interactions/scroll/themes в той же сцене.

- **2026-10-07, коллекции3.5c после93a5cae:** пользователь согласовал proposal, контракт перенесён в PLAN. BindItems/RefreshItems, mutable/read-only sources, unique ReferenceEquals/null/duplicate policy, Reset reuse/coalescing, deferred initial sync, attachment-scoped dispatcher, batch commit и factory/notification cleanup реализованы. AlloyTest дополнен editable rows/Add/Remove/Replace/Move/Reset. Focused41/41, UI229/229, solution build0errors/1339warnings, Release publish exit0; по3 последовательных Debug/published form/list smoke (30–31 frames) и по2 initial/update factory failures прошли, registry/subscriptions0/drafts+tree disposed once. Assertion/pseudo-mutation review выполнен, actual mutation/coverage/full solution/GPU matrix/long soak не запускались. Packages/native/backend/Hosting/Platform/index не менялись. Next —3.5d условные области в той же demo; полный5.1b/alpha не завершены.

- **2026-10-07, диагностика и window lifetime:** два pre-fix дампа показали GLFW input cleanup после window Reset; новый --window-lifetime failed до правки. SilkWindowHost теперь сохраняет окно после Run, Dispose освобождает input до окна через try/finally. UI188/188, solution build0errors/1339warnings, оба Release publish exit0; по10 Debug/published Release form smoke с отладочной кучей, по6 lifecycle cases,3 dotnet-run и direct Release прошли. По3 OpenGL/window/failure/Vulkan сценария Debug/Release прошли, validation0/0. Ранние callback-unwind/focus-interference probe failures не засчитаны. Исходный0xC0000374 отдельно не перехвачен; native DLL/packages/runtime/bindings/index/config/user breakpoints не менялись. Next —3.5c контракт/реализация, затем dynamic demo5.1b; не alpha готовность.

- **2026-10-07, фабрики4.8 / форма5.1a:**15 static factories с конкретными типами, public constructors, SettingsModel/View1 с BindTwoWay/Summary и preset/reset, mixed fluent markup. Focused34/34, UI188/188, non-incremental solution build0errors/1339warnings, publish exit0. Первый Debug30/direct Debug31/published Release30 smoke passed; повторный Debug native0xC0000374 без стека, причина не установлена. Настройки/debugger/native/packages/index не менялись. PLAN/README/STATUS различают API и частичную оконную проверку. Next — native stack/reproduction, затем collections/условные области; не alpha готовность.

- **2026-10-06, двусторонние bindings 3.5b:** BindTwoWay в общем PropertyBinding, exact readable/writable selector, immediate UI write/canonical readback, error recovery и echo/reentrancy guards реализованы для TextBox/CheckBox/Slider. Element best-effort property notifications + invariant hook, TextBox grapheme clamp и Slider failed drag capture cleanup. Fresh focused 44/44, UI suite 154/154, non-incremental solution build 0 errors/1341 warnings. Broad test review выявил избыточное подавление source events во время sync; guard сужен до собственного setter, два race/reentrancy cases подтвердили независимые события. PLAN/Hosting README обновлены; GPU/manual/window/publish/full solution suite/coverage не запускались, native/packages/index не менялись. Next — factories 4.8 и первая форма AlloyTest 5.1a.

- **2026-10-06, согласованная корректировка плана:** применены принятые пользователем замечания: раздельные 3.5a/b/c/d и 5.1a/b/c, общий two-way TextBox/CheckBox/Slider с immediate write-back, ранние фабрики/форма до collections, условные области через SetContent, конкретный итоговый alpha проход и measurements до layout оптимизаций. Архитектура/net10/xUnit/ownership/K1–K9 сохранены. Исправлены устаревшие summary; результаты code runs 2026-10-05/06 остались датированными. Только PLAN/STATUS: code/build/tests/GPU/publish/packages/native/index не менялись/не запускались. Следующий шаг кода — контракт и реализация 3.5b; будущие API и alpha готовность не объявлены.

- **2026-10-06, односторонние bindings:** Argentis Bind/BindText + lifetime registration/attachment connection, UI-thread getter/Set, direct selector validation и duplicate guard реализованы. Focused 24/24, вся UI suite 110/110, non-incremental solution build 0 errors/1341 warnings. Проверены detach/reattach/Move, different-thread transfer, stale queued/in-flight notifications, detach-before-unsubscribe gap, one-way TextBox без feedback и getter/validation retry. PLAN/Hosting README фиксируют ограничения; фабрики 4.8 остаются будущими. GPU/manual/publish, полный solution suite и coverage не запускались; packages/native/index не менялись. Next — two-way TextBox, затем observable collections.

- **2026-10-06, согласование фабрик контролов:** по запросу пользователя в PLAN добавлены решение о равноправии конструкторов/статических фабрик и пункт 4.8 с требованиями и будущими проверками; Hosting README получил целевой пример Button.Simple/Text.Plain рядом с new Button. Factory возвращает новый конкретный control; публичные constructors, ownership и backend boundaries сохраняются. STATUS отделяет согласование от реализации и прошлые проверки 2026-10-05 от текущей документационной правки. Код, packages/native DLL и Git index не менялись; build/tests/GPU/publish не запускались. Следующий шаг реализации остаётся typed bindings 3.5/3.6, фабрики включены в controls/demo этап.

- **2026-10-05, ownership после 2.1b:** Element/collections/ContentControl возвращают старое subtree caller без Dispose; прямой child Detach/Dispose требует Remove. OwnAttachment, attachment generation queued Dispatch, UiSession input reference cleanup, TreeChange commit/notifications/reentrancy и best-effort element/session cleanup реализованы. Button сохраняет Click при отклонённом Dispose и очищает при реальном освобождении. 27 новых headless cases passed, вся UI suite 86/86; solution build 0 errors/1341 warnings. Девять probes каждый Debug/published Release passed, validation 0/0; raw HUD 90/90/12/2/3/6, GL window 31/30, Vulkan 30/2; KHR/legacy soak каждый 5 sessions/50 frames/10 swapchains, subscriptions/resources/retained roots 0. PLAN/Hosting README явно фиксируют caller ownership, attachment vs lifetime resources и notification errors после commit. Native/renderer/platform/packages/index не менялись. Полный solution test suite/AlloyTest/NuGet/legacy window/long soak/golden/device-loss/profiling не повторялись. Следующий шаг — typed property binding с attach/detach/reattach, затем two-way и collection bindings; legacy 2.3/alpha не объявлены завершёнными.

- **2026-10-05, разделение2.1b:**31legacy-файл перенесён в Hosting.Compatibility[.Presenters], no-options UsePresentation стал opt-in; Alloy оставлен только Runtime/Argentis/BCL, необходимые Silk/Skia/Topten/Core/Contracts references явно объявлены в Hosting. AlloyTest обновлён на explicitOpenGL/Silk, View1/View2не менялись, добавлен ограниченный --smoke. Breaking alpha migration без typeforwarders описана. Solution build0errors/1341warnings, UI59/59(+3coreboundary), core-only/renderer-only и compatibility-registration consumers прошли. Все12manualGPUсценариев повторены Debug/published, Vulkanvalidation0/0; AlloyTest31/32frames. Retirement только5sessions/50frames/10swapchains каждый KHR/legacy, не long200. Native/runtime/GPU/legacy algorithms и Gitindex не менялись; прежние SkiaGlViewPresenter изменения сохранены. Fullsolutiontests/legacywindow/NuGet/device-loss/golden/profiling не запускались. Следующий шаг —ownership Remove/SetContent/transfer, затемbindings; этапы2.3/2.4/alpha не объявлены завершёнными.

- **2026-10-05, разделение2.1a:** VulkanWindowPresenter/counters перенесены в Hosting, SilkVulkanHost factories заменили renderer Silk overloads/FromSilkDevice/Device. Прямой renderer→Platform reference удалён; explicit Silk.NET.Vulkan2.23.0 сохраняет Vulkan bindings. HostedUiWindow/manual callers/README обновлены, alpha assembly/API migration описана. Solution build0errors/1341warnings, UI56/56 (3 новых boundary tests), отдельный renderer-only raster/raw consumer прошли; все12GPU/manual сценариев прошли Debug и published Release, Vulkan validation0/0. KHR и forced legacy retirement — только5sessions/50frames/10swapchains каждый; long200 не повторялся. Первичный validation запуск без VK_LAYER_PATH был неуспешен, после process-only настройки финальные сценарии прошли. Native/retirement/lifetime алгоритмы и Git index не менялись. Scoped tracked diff --check и whitespace check изменённых UI файлов прошли; полный diff не использовался из-за прежнего missing blob. Следующий шаг —2.1b, не объявление всех этапов alpha завершёнными.

- **2026-10-04, сверка после OpenGL:** статически подтверждены dependency graph и единственный найденный no-options consumer AlloyTest; план2.1 разбит на2.1a (renderer/platform bridge и VulkanWindowPresenter в Hosting, без обратной ссылки) и2.1b (legacy compatibility/Alloy cleanup). Уточнены assembly/API migration и проверки каждого переноса; исправлена устаревшая raster Vulkan-only формулировка. Цели/net10/xUnit/K1–K9 сохранены. Код/native/packages/index не менялись; сборка/tests/GPU/publish не выполнялись. Следующий конкретный шаг — реализовать2.1a.

- **2026-10-04, OpenGL migration:** добавлены borrowed OpenGLUiTarget, SkiaOpenGLRenderBackend/Surface, GPU retained RGBA/Premul framebuffer composition и независимый diagnostic CPU readback; общий UiSession/Skia drawing/text adapter. UseSkiaOpenGL external/standalone, explicit swap, Skia disposal в Closing до уничтожения context. Managed render/input/window command errors перехватываются внутри callbacks и становятся Completion/StopAsync failure после закрытия. Legacy presenter очищен без удаления compatibility API. Debug/Release OpenGL App/GPU3, standalone30 frames resize/minimize/restore, draw failure registry0 и triple backend3scales прошли; GL checks NoError/Vulkan validation0/0. Debug raster/raw HUD90/90/12/2/3/6/Vulkan standalone30/2 прошли, UI xUnit53/53. Solution build --no-incremental0errors/1341warnings; full solution tests не выполнялись. Native/packages/index не менялись. Первые оконные probes выявили lifetime-after-Run и native callback unwind, обе причины исправлены и успешно перепроверены. Next — dependency split2.1, не объявление всех этапов alpha завершёнными.

- **2026-10-04, CPU raster:** добавлены SkiaRasterRenderBackend/RasterUiTarget/SkiaRasterSurface, immutable caller-owned SnapshotRasterImage и UseSkiaRaster. Thread affinity, stale/unrendered export guards, zero viewport, resize/scale change и balanced draw failure/retry реализованы. 24 новых focused raster xUnit cases прошли; вся UI suite 53/53 и solution discovery24. Manual --raster прошёл App/DI/input/invalidation/PNG/lifecycle без window/device; --backend-compare подтвердил unchanged view при scale1/1.5/2, layout/input/selected pixels, validation0/0 в Debug и published Release. Raw HUD90/90/12/2/3/6 и standalone30/2 прошли0/0. Full solution build --no-incremental: 0 errors/1351 warnings; full solution tests не выполнялись. PNG просмотрен; native asset/ABI/packages/index не менялись. Fixed-font golden/OpenGL/driver profiling остаются; следующий шаг — migration legacy OpenGL к общим контрактам.

- **2026-10-04, raw Vulkan host:** добавлен borrowed VulkanHostContext с plain handles, immutable enabled extensions, API version, enabled feature pointers/pNext и host loader/DeviceWaitIdle callbacks. Renderer/interop surface работают через descriptor, Silk overloads сохранены; Dispose устройства хоста не вызывается. Native boundary защищён от callback exceptions; extension enumeration pointers preflight/cache; disposed VulkanDevice guarded. Новые --raw-host и --raw-hud-window прошли Debug и published Release: 3 engine-owned devices/6 hosted +3 direct sessions/54 readbacks и HUD90/90/12/2/3/6, validation 0/0. Existing xUnit29 passed, convenience HUD/runtime/standalone/composition и retirement smoke5 в обоих режимах прошли. Build 0 errors/14 warnings; native ABI/asset/index не менялись. Первый probe был исправлен: Resize идентичного viewport является допустимым no-op, lease guard теперь проверяет изменённый размер. Длительный 200-cycle soak этого шага не запускался. Next — raster backend/детерминированные UI checks, далее миграция legacy OpenGL.

- **2026-10-04, retirement и ресурсный soak:** включение KHR/EXT maintenance1/dependencies/feature в VulkanDevice, present fences per image и retirement всех generation resources после completion proof; fallback по replacement-image reacquisition. Добавлены ownership Resources/ActiveSessionCount и --retirement-soak с publisher Own/WeakReference. KHR и forced legacy: каждый 200 sessions/2000 frames/400 swapchains/10 minimize; peak 2, steady 1/4/3 и 1/4/0, after-dispose counters/subscriptions/roots 0, validation 0/0. HUD90, standalone30, runtime, composition36/18, xUnit29 passed; publish и published KHR smoke5/50/10 passed. Native ABI не менялся; raw handles следующий шаг. Legacy shutdown и driver profiling limitations явно сохранены в PLAN/README.

- **2026-10-04, сквозной оконный HUD и сверка плана:** проверена сборка после переименования Hosting. PresentImage принимает host-owned scene texture и сообщает фактический layout после completion; UiSession Present сохранён. Добавлены --hud-window/--hud-demo, общий retained HUD + scene + swapchain pipeline без CPU-копии для presentation. Текущий HUD: 90 frames/compositions, 12 UI draws, 2 sessions, 3 swapchains, 6 GPU assertions; validation 0/0. Runtime, standalone 30/2, offscreen 36/18 и 29 xUnit прошли; Release publish и published HUD повторили 90/90/12/2/3/6 и validation 0/0. Таблицы статуса актуализированы вместо устаревших отметок отсутствующего runtime/hosting. Цели/архитектура/K1–K9 плана сохранены. Следующий конкретный шаг — retirement swapchain semaphores и ресурсный soak.

- **2026-10-04, имя hosting-модуля:** удалён повторный суффикс TrueMoon из имени проекта, каталога, namespace и ссылок. Новое имя — TrueMoon.Alloy.Hosting. Semantic refactoring IDE успешен; листинг решения подтверждает новый путь. Сборка и тесты после переименования не запускались; предыдущие результаты не засчитываются как проверки этого изменения.

- **2026-10-04, единое подключение UI:** введён UiSession runtime для Argentis, публичный Skia Vulkan renderer/loader/lease и Hosting с UseAlloy/UsePresentation. Добавлены оконный host/presenter, resize/minimize/restore, UI thread и App lifecycle; Hosting включён в решение. Существующие 29 xUnit прошли повторно; новые manual probes проверили external App registration, retained GPU pixels/input/жизненный цикл и standalone 30 кадров/2 swapchains. Vulkan validation 0/0, включая disposal. Повторная внешняя композиция: 36/18, validation 0/0. Publish и запуск опубликованного runtime прошли. Архитектурные уточнения переходного API и ограничение VulkanDevice зафиксированы в PLAN; примеры и native loader описаны в README. Следующий шаг — retained HUD + сцена + presentation в одном сценарии, затем raw handles/soak и завершение разделения legacy/backend.

- **2026-10-04, сверка плана и внешняя композиция:** подтверждена последовательность этапа 1: handoff/native assets уже есть, следующий незакрытый пункт — GPU sampling/композиция 1.4. Добавлен VulkanHostCompositor с host-owned target/render pass/framebuffer, scene/HUD graphics pipelines, image view/sampler/descriptor и повторным использованием command buffer. UI-текстура переводится в ShaderReadOnlyOptimal, premultiplied alpha смешивается на GPU, фактическое состояние возвращается Skia; native DLL не менялась. Shaders GLSL/SPIR-V хранятся в ManualTests/Shaders и встроены в assembly, добавлена инструкция пересборки и --interop-compose. Текущие проверки: build exit 0 (7 NU1507 warnings/0 errors), 3 shaders прошли spirv-val; 36 внешних композиций/18 leases, raw 18 чтений и Skia 12 композиций прошли validation 0 errors/0 warnings после teardown. Publish и published GPU-композиция прошли (36, validation 0/0). Логи: TestResults/VulkanInterop/{composition-build,interop-compose-current-validation,interop-current-validation,smoke-current-validation,composition-publish,composition-published-validation}.log. UI unit tests/всё решение не запускались. Этап 1 ещё частичный: swapchain/оконный resize/presentation, DPI и длительные проверки не реализованы. Архитектура/критерии PLAN.md сохраняются; следующий конкретный шаг — оконный хост.

- **2026-10-04, хранение native asset:** проверены существующие проекты; выбран TrueMoon.Alloy.Rendering.Skia без нового проекта. Проверенная DLL (около 9 MB) и build.json с revisions/ABI/SHA-256 помещены в NativeAssets/win-x64 для хранения в Git. MSBuild копирует DLL в truemoon-native/win-x64 через ProjectReference при build/publish и включает contentFiles с copyToOutput в пакет; штатный asset не перезаписывается. AlloyVulkanTest автоматически загружает bundled DLL на Windows x64 для обоих bindings, сохраняя явный --native-skia. Добавлены [README renderer](../../TrueMoon.Alloy.Rendering.Skia/README.md) и -InstallToRenderer в native build script; реальная повторная сборка/установка прошла (exit 0). Managed build: 0 ошибок/7 предупреждений. ABI и 18 handoffs без явного пути прошли; validation: 0 ошибок/0 предупреждений. Publish прошёл, hash DLL совпал, ABI published-примера прошёл. Pack прошёл, hash внутри nupkg и copyToOutput/flatten metadata проверены; есть NU1507 и NU5100 (native DLL content не является managed reference). Восстановление пакета в отдельном потребителе не проверялось. Логи: TestResults/VulkanInterop/{managed-build-bundled,interop-bundled-validation,publish-bundled,pack-renderer,native-install-renderer}.log. UI-тесты/всё решение не запускались. Решение поставки явно записано в PLAN.md; следующий графический шаг остаётся внешней GPU-композицией.

- **2026-10-04:** установлен MSVC Build Tools/Windows SDK/Spectre toolchain; native extension собран для pinned 4.152.1 и текущей 4.153.1. Добавлены таблица source pins, локальный Ninja и process-only Git longpaths; preflight проверяет официальную совместимость managed/native перед ABI. В VulkanDevice добавлены opt-in validation layer, rooted debug callback, synchronization validation и счётчики результатов после teardown. ABI preflight и 18 внешних чтений прошли; исходный smoke прошёл 12 композиций со штатной DLL и с patched DLL. Оба patched GPU-сценария с validation: 0 ошибок/0 предупреждений. Отрицательные случаи несовместимой DLL и отсутствующего слоя: код 2. PowerShell parser для Apply/Build/SourcePins, повторный native build preflight и scoped git diff --check прошли. Managed build: 0 ошибок, финальный incremental — 7 предупреждений. Логи и команды: [README](../../ManualTests/AlloyVulkanTest/NativeInterop/README.md). Validation DLL/manifest извлечены из подписанного LunarG SDK 1.4.363.0 в локальный каталог; системный Vulkan runtime не менялся. UI-тесты и всё решение не запускались. GPU-композиция внешней сцены, оконный swapchain и длительные проверки остаются. Архитектура/критерии плана не изменены.


- **2026-10-02:** подготовлены pinned C ABI extension, применение/source-build scripts, managed `LibraryImport`/SafeHandle lease и внешний raw Vulkan readback probe. Managed build прошёл (код 0, ошибок 0); исходный GPU smoke повторно прошёл 12 композиций. Проверены PowerShell syntax, применение extension и отсутствие exports в штатной DLL. Native build preflight остановился на отсутствии MSVC; внешний handoff и validation не запускались. UI-тесты/всё решение не запускались. Общий `git diff --check`/`--stat` остановился на прежнем missing blob `4cbcfe0b22416771b0356eb9e669c7252ad0bcee`; scoped `git diff --check` для изменённых Program/STATUS/VULKAN-INTEROP и native insertion прошёл с кодом 0. Индекс не исправлялся. Архитектура/критерии плана не изменены.

- **2026-09-27:** восстановлен и сохранён полный план; прочитаны UI-модули, примеры и существующие тесты; зафиксированы частично написанные этапы и отсутствующие интеграции; запуск тестов остановлен ошибкой CS0030; добавлен указатель в `src/AGENTS.md` для следующих сессий.
- **2026-09-27, продолжение:** исправлена CS0030; подключены четыре UI-проекта к решению; 29 тестов Alloy прошли напрямую и через решение. GPU-пример расширен до 12 композиций с alpha/text/пересозданием поверхностей и повторным использованием устройства хоста; финальный запуск прошёл. Добавлены скрипт инвентаризации API и отчёт об ограничении внешнего Vulkan interop, проверены native exports. Зафиксировано отдельное падение общего AppCreate-теста.

## 4.9 / K7 callback fault boundary и cleanup, 2026-10-10

Параллельная работа отдельно от Enerit: `E:/source/my/TrueMoon-worktrees/alloy/src`, branch `codex/alloy-next`, base origin/main `b15d85f095b6fb1cbe00c4439d11d7bac71e6dc8`. Общие contracts/build/solution/plans не менялись, merge/push не выполнялись. Проход ограничен callback fault handling и bounded teardown/recreation; alpha и физические DPI требования сохраняются.

### Реализация и найденный дефект

Win32 DPI/Chrome/transparent framebuffer subclasses уже сохраняли managed errors в ExceptionDispatchInfo. Однако GLFW mouse handler вызывал `_dpi.PixelScale` до входа в защищённый Hosting Input handler. После native DPI fault этот accessor мог бросить через native callback boundary. Direct SilkWindowHost subscribers Render/Input также не имели собственной защиты.

Добавлен internal WindowCallbackBoundary: Execute возвращает нормально, сохраняет первый exception/stack и подавляет последующие operations. Внутри защищённого Execute перед user callback проверяется VerifyWindowAccess, включая pending Win32 hook fault; поэтому следующий keyboard/text/focus callback после DPI fault тоже не вызывает user code. Все native-origin mouse/wheel/keyboard/text/focus/render handlers подключены через boundary. Render delegate создаётся один раз; input closures остаются, их allocations не измерялись этим проходом. VerifyWindowAccess передаёт ошибку на owner thread вне dispatch; Run выполняет также финальную Verify после завершающего DoEvents. Existing Hosting Completion/StopAsync и UiCleanup best-effort teardown сохраняют исходную причину и cleanup errors. Public API, thread/window/device ownership, renderer/Argentis, net10.0/xUnit/native ABI не изменены.

### Новые проверки

WindowCallbackBoundaryTests — focused xUnit proof, **Passed:6, Failed:0, Skipped:0**. Требования:

| Требование | Evidence |
| --- | --- |
| Successful callbacks и Verify без повторного dispatch | SuccessfulCallbacksContinueAndVerificationDoesNotDispatch |
| Deferred failure без native unwind, original identity/stack | FailureReturnsNormallyThenVerificationPreservesCauseAndStack |
| Последующие user handlers не выполняются и не заменяют причину | LaterCallbacksCannotRunUserCodeOrReplaceFirstCause |
| Reentrant first captured cause | ReentrantFailurePreservesFirstCapturedCause |
| Независимая здоровая новая boundary | FreshBoundaryIsIndependentOfFaultedWindow |
| Pending hook fault до user handler | PendingHookFailureIsCapturedBeforeUserHandlerAndLaterVerification |

Новый `--window-callback-failure` probe посылает directed сообщения только собственным HWND. DPI injection — WM_GETDPISCALEDSIZE с dpi0 и валидным SIZE: настоящий Win32WindowDpi.Dispatch вызывает SetScaledSize→WindowPixelScale error, возвращает normally и сохраняет исключение. Это не физический DPI переход. Mouse/key/text/focus failures — реальные directed Win32→GLFW→Silk handlers; Render case — managed DoRender dispatch, не выдаётся за native WM_PAINT. После первого fault повторяются key/text/focus/render/mouse/DPI callbacks; subscriber counter не меняется, первая причина сохраняется. Dispose дважды освобождает HWND и DPI/chrome/transparency hooks.

Hosted cases — OpenGL/Vulkan×Opaque/Opacity/PerPixel×subscriber/DPI =12. Перед fault сохраняются editor focus/capture, закрытие намеренно бросает cleanup error. Проверены ordered original+cleanup causes, Completion/StopAsync exception identity, root/editor disposal, focus reset, registry0, HWND0 и hooks0. Затем на том же HostedUiSessionFactory запускается новая здоровая window/session с3frames, после закрытия registry/hooks0. Каждый финальный Debug и published Release run: **6direct +12hosted failures +12healthy recreations**, validation **0errors/0warnings** включая teardown. Оба выполнены после последнего semantic change с pending-hook guard.

### Фактически выполненные команды

PowerShell cwd всегда этот worktree src; SDK10.0.401, Windows x64, net10.0, xUnit2.9.3/VSTest. No full solution baseline.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --filter FullyQualifiedName~WindowCallbackBoundaryTests --no-restore --logger 'trx;LogFileName=boundary.trx' --results-directory TestResults/AlloyCallbacks --verbosity minimal
# Passed:6, Failed:0, Skipped:0, exit0

dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --verbosity minimal
# Initial consumer build exit0, 728warnings/0errors (включая один исправленный CS8778 probe warning).
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --no-restore -o TestResults/AlloyCallbacks/publish --verbosity minimal
# exit0, native/assets доставлены в publish.

$env:VK_LAYER_PATH=(Resolve-Path TestResults/AlloyCallbacks/tools/validation-1.4.363.0/Bin).Path
dotnet run --no-restore --project ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -- --window-callback-failure --validation --callback-output TestResults/AlloyCallbacks/callbacks-debug.json
dotnet TestResults/AlloyCallbacks/publish/AlloyVulkanTest.dll --window-callback-failure --validation --callback-output TestResults/AlloyCallbacks/callbacks-release.json
# Each exit0;6direct +12hosted failures +12healthy recreations; registry/HWND/hooks0; validation0/0.

# Existing regression, each Debug and published Release:
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-chrome --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --settings-failure --validation
dotnet TestResults/AlloyCallbacks/publish/AlloyVulkanTest.dll --window-chrome --validation
dotnet TestResults/AlloyCallbacks/publish/AlloyVulkanTest.dll --settings-failure --validation
#4probe runs exit0, actual scenario summaries in logs, validation0/0 including teardown.

dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger 'trx;LogFileName=ui-debug.trx' --results-directory TestResults/AlloyCallbacks --verbosity minimal
# Final UI run: Passed:469, Failed:0, Skipped:0, exit0.
```

Первый callback probe attempt без VK_LAYER_PATH завершился exit-532462766 на unavailable VK_LAYER_KHRONOS_validation при первом Vulkan window startup после6direct+6OpenGL successes. Это не passing полный запуск. `callbacks-debug.log` сохраняет попытку; финальные полные logs — callbacks-debug-final.log и callbacks-release.log. Validation tooling1.4.363.0 скопирован из существующей ignored tool dependency в локальный TestResults этого worktree; VK_LAYER_PATH задан только процессу shell/probe, глобальная среда и Windows settings не менялись. SDK/native/binary/tooling SHA256 — provenance.json.

Артефакты ignored `TestResults/AlloyCallbacks`: boundary/ui-debug TRX/logs, build-debug.log, publish-release.log, callback JSON/logs,4existing-regression logs, provenance.json, published consumer, tools/validation copy. Intermediate artifacts не включены в commit; git diff --check проверен отдельно.

### Границы результата и продолжение

Этот проход доказывает bounded error/teardown/recreate на указанной машине. Native window hooks сняты после каждой сессии, но длительный lifecycle/resize soak, WeakReference retention/VRAM profiling не выполнялись. Natural DPI callback fault не заменяет отдельную fault injection Chrome/GDI/RemoveWindowSubclass failure. Synthetic/direct messages не доказывают physical input/settings/Shell Snap, physical100/200%/mixed-monitor DPI или device/context loss. Font/full golden, package/independent consumer и final supported alpha matrix остаются. Приоритет следующего шага4.9d/K3 — подготовленное физическое DPI окружение; доступный ограниченный независимый шаг — долгий lifecycle новых hooks без глобальных settings изменений.

## Интеграция в main — 2026-10-10

Коммит агента `cbae35403fb09487acf1ffed87d34974fd0121dd` объединён через `d56f217a0e918623c8dd4eb2036c813d85c2a5b8`, после merge Enerit `0a65e2e`. Проверяемые исходники: main `d56f217`, cwd `E:/source/my/TrueMoon/src`. Windows x64, Debug/net10.0, SDK10.0.401, xUnit2.9.3/VSTest. При интеграции не менялись UI source/public API, contracts/build/package настройки.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --logger 'trx;LogFileName=alloy-ui.trx' --results-directory TestResults/AgentMerge --verbosity minimal
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --verbosity minimal
$env:VK_LAYER_PATH=(Resolve-Path TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin).Path
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-callback-failure --validation --callback-output TestResults/AgentMerge/alloy-callbacks-debug.json
```

Все три команды exit0. UI suite **469passed/0failed/0skipped**, TRX counters прочитаны отдельно. Consumer build **0errors/227warnings**; это локальная incremental Debug сборка, не повтор full solution baseline. Callback probe: **6direct cases +12hosted failures +12healthy recreations**, OpenGL/Vulkan×3appearance×subscriber/DPI. Проверены original cause/stack, ordered cleanup error, Completion/StopAsync identity, disposed tree/focus, registry/HWND и DPI/chrome/transparency hooks0; Vulkan validation **0errors/0warnings**. JSON содержит12 hosted results и zero hook counters. VK_LAYER_PATH задан только для процесса shell/probe и восстановлен в finally; глобальные настройки не менялись.

Ignored evidence в основном checkout: `TestResults/AgentMerge/alloy-ui.log/.trx`, `alloy-consumer-build.log`, `alloy-callbacks-debug.log/.json`. Published Release,4previous chrome/rendering-failure probes, physical DPI/settings/device loss, long soak/VRAM и consumer packaging при интеграции не повторялись. Их агентные/исторические результаты сохраняют прежний scope. Не подтверждается readiness остальных модулей или full alpha.

## TextBox control-text и Name smoke — 2026-10-10

Работа в основном checkout `E:/source/my/TrueMoon/src` поверх `9d7090a`, без commit/push этого прохода. Цель — расследовать исторический нерегулярный Release/Vulkan SettingsFormSmoke.Frame stage2 Name binding mismatch из K9 profile run. Старый `TestResults/AlloyPerformanceProfile/release-standalone-vulkan-first-failure.log` содержит exception/stack, но не actual model/editor или native input. Поэтому историческая причина остаётся неизвестной.

### Детерминированный дефект и исправление

TextBox.HandleInput фильтровал char.IsControl, затем вызывал ReplaceSelection даже при пустом результате. На выделенном emoji это удаляло grapheme и немедленно записывало изменённое значение через two-way binding. Минимальное исправление: после фильтра вернуть unhandled при отсутствии видимого текста. Явные Backspace/Delete/Cut и clipboard policy не менялись; mixed visible/control text сохраняет обычное замещение после фильтра.

Focused red regression:11cases, **7failed/4passed**, command exit1, expected «Ирина 🧑‍💻», actual «Ирина ». Null/empty input и mixed text уже проходили. После fix **11passed/0failed/0skipped**, exit0. Полная UI suite **480passed/0failed/0skipped**, exit0. SDK10.0.401/net10.0, Windows, xUnit2.9.3/VSTest; run-tests и focused code-testing guidance применены.

| Проверяемое поведение | Exact test evidence |
| --- | --- |
| Control-only/empty text не удаляет bound grapheme, не создаёт notifications/redraw и сохраняет focus/selection после unrelated Enabled update | DemoInteractionTests.ControlOnlyText_PreservesBoundNameGraphemeSelectionAndUnrelatedModelUpdate (9cases) |
| Mixed visible/control text заменяет выбранный grapheme, обновляет модель/summary и завершает selection | DemoInteractionTests.MixedControlAndVisibleText_ReplacesSelectedGraphemeAndWritesFilteredName (2cases) |

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --filter 'FullyQualifiedName~ControlOnlyText_PreservesBoundNameGraphemeSelectionAndUnrelatedModelUpdate|FullyQualifiedName~MixedControlAndVisibleText_ReplacesSelectedGraphemeAndWritesFilteredName' --logger 'trx;LogFileName=control-text-before.trx' --results-directory TestResults/AlloyNameBinding --verbosity minimal
# Before fix: exit1,7failed/4passed.
# After fix: same scope with --no-restore and LogFileName=control-text-after.trx; exit0,11passed.
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --no-restore --logger 'trx;LogFileName=ui-final.trx' --results-directory TestResults/AlloyNameBinding --verbosity minimal
# exit0,480passed/0failed/0skipped.
```

### Bounded диагностика и фактический native scope

`--smoke-trace <path.json>` сохраняет последние128 frame/native-input snapshots: stage/frame, model/editor, enabled/focus/caret/selection и нормализованный UiInput после Hosting routing. Input routing не меняется. При Name failure error включает expected/model/editor и reason=unexpected-value либо binding-out-of-sync. Если trace не удалось записать после primary failure, ошибка логируется и не маскирует первую причину. Наблюдатель включается до запуска оконного цикла, snapshots записываются на UI owner thread, JSON сохраняется после завершения/отказа. Без trace snapshots не создаются.

Сборки: Debug standalone build и Release publish exit0, initial Debug build728warnings/0errors; final incremental build/publish также exit0. Compile-linked AlloyVulkanTest build exit0.20repeat runs (5×Debug/Release×OpenGL/Vulkan) прошли до финального уточнения reason и защиты trace-write failure; TextBox fix, frame/native snapshots и основной interaction script в них уже присутствовали. Каждый40–41frames и completed stage40–41, stage2 model/editor «Ирина 🧑‍💻», snapshots80–82≤128. **Native input в этих20runs не наблюдался.** Vulkan successful runs сообщали validation0errors/0warnings включая teardown. Повторная успешность не закрывает historical failure.

Финальный диагностический код отдельно проверен ignored `verify-native-trace.ps1`. Script запускает только собственный published Release/Vulkan child, сверяет PID через GetWindowThreadProcessId перед каждым PostMessageW и посылает WM_CHAR исключительно его HWND. P/Invoke declarations используют pointer-sized HWND/WPARAM/LPARAM и Win32 BOOL/int. Нет global input injection/hooks/settings. Child ограничен10s, освобождается только собственный process tree; VK_LAYER_PATH process-local и восстановлен в finally.

- Character88/X: child ожидаемо exit−532462766,18recorded native text events, completed=false/stage1, model/editor оба изменились одинаково, reason=unexpected-value. Это воспроизводит похожий smoke failure из обычного изменения значения, **не доказывает historical cause**.
- Character13/CR: child exit0, completed=true/stage40,80snapshots, **0native text events**. Текущий GLFW отфильтровал control WM_CHAR до UiInput. Поэтому найденный control-only TextBox defect не объявляется root-cause исторического native Vulkan сбоя.
- Character88 плюс trace path существующей directory: child ожидаемо exit−532462766, stderr содержит trace-write error и исходный Name InvalidOperationException. Первичная причина сохранена. Эти2negative children не считаются passing smoke; все3outer proof commands exit0.

```powershell
dotnet build ManualTests/AlloyTest/AlloyTest.csproj --configuration Debug --no-restore --verbosity minimal
dotnet publish ManualTests/AlloyTest/AlloyTest.csproj --configuration Release --no-restore --output TestResults/AlloyNameBinding/publish --verbosity minimal
$env:VK_LAYER_PATH=(Resolve-Path TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin).Path
# Repeat each Debug/Release and OpenGL/Vulkan combination five times; every run used a distinct --smoke-trace path.
dotnet ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.dll --smoke --smoke-trace TestResults/AlloyNameBinding/Debug-OpenGL-1.json
dotnet TestResults/AlloyNameBinding/publish/AlloyTest.dll --smoke --vulkan --validation --smoke-trace TestResults/AlloyNameBinding/Release-Vulkan-1.json
pwsh -NoProfile -File TestResults/AlloyNameBinding/verify-native-trace.ps1 -Character 88
pwsh -NoProfile -File TestResults/AlloyNameBinding/verify-native-trace.ps1 -Character 13 -ExpectSuccess
pwsh -NoProfile -File TestResults/AlloyNameBinding/verify-native-trace.ps1 -Character 88 -RejectTraceWrite
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --no-restore --verbosity minimal
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --settings-compare --validation
```

Последний comparison exit0:3logical scales1/1.5/2×40interaction steps, raster/OpenGL/Vulkan bounds/model/input/selected RGBA согласованы,29draws/backend/scale, static/suspend/restore/disposal passed; Vulkan validation0/0. Это synthetic scale и selected-pixel functional proof, не physical DPI/full golden. Shared sample constructors/compile links остаются совместимыми.

Артефакты ignored `TestResults/AlloyNameBinding`: before/after/final TRX/logs,20run JSON/logs, standalone-runs.json, native proof script/logs/trace, build/publish/compare logs, published consumer, provenance.json. Provenance хранит base HEAD и hashes окончательных source files; в20repeat runs финальный reason/catch refinement ещё отсутствовал, final native proofs выполнялись после него. Полный solution, Enerit/другие модули, physical DPI/device loss, long lifecycle/VRAM, independent package consumer и performance rebaseline не запускались. При естественном повторе Name failure сохранять trace и actual scope; retry не подменяет расследование.

## Lifecycle resize soak и native resource growth — 2026-10-10

Рабочие изменения в основном checkout поверх9d7090a после TextBox/Name шага; commit/push не выполнялись. Scope: Platform.Silk callback lifetime и ManualTests/AlloyVulkanTest probes, без изменений общих contracts/build/package/TFM. net10.0, SDK10.0.401, Windows10.0.26300 x64, native window scale1.5. Inventory adapters: NVIDIA GeForce RTX5070Ti driver32.0.16.1742 и AMD Radeon Graphics32.0.21043.5001; inventory не означает, что конкретный GL/native allocation уже атрибутирован одному из них. Validation1.4.363.0 через process-local VK_LAYER_PATH; native Skia из собственных build/publish artifacts. OS settings не менялись.

### Воспроизведение и исправления callback roots

Первый12-window probe (`short-debug.json/.log`) failed после GC: все6Vulkan host/window/session/tree/controls оставались rooted; GL references освободились. VulkanDevice создавал PfnDebugUtilsMessengerCallbackEXT и терял IDisposable wrapper. Silk.NET2.23.0 закрепляет delegate через GCHandle, освобождаемый wrapper.Dispose; добавлено сохранение wrapper и Dispose после DestroyInstance, включая cleanup failed initialization. KeepAlive сохраняет callback до последнего native teardown вызова. Источники: [Pfn wrapper](https://raw.githubusercontent.com/dotnet/Silk.NET/v2.23.0/src/Vulkan/Silk.NET.Vulkan/PfnDebugUtilsMessengerCallbackEXT.cs), [SilkMarshal](https://raw.githubusercontent.com/dotnet/Silk.NET/v2.23.0/src/Core/Silk.NET.Core/Native/SilkMarshal.cs).

После первого fix освободились5Vulkan graphs; последний оставался и без validation. Это не оказалось async/JIT retention: NoInlining synchronous caller не изменил результат. CLRMD3.1.512801 из уже установленного package, read-only snapshot собственного child, выявил root chain (`roots-detail.log`): StrongHandle/Stack Object[] →WindowPlatforms →GlfwPlatform →последнийGlfwWindow →Update delegate probe →HostedUiWindow. После снятия owned probe Update subscription через root.Own остался только `11:host`. SilkWindowHost дополнительно держался через свои anonymous Render/Focus handlers. Они теперь сохранены в fields и снимаются при constructor failure/Dispose до освобождения input/hooks/HWND. Короткая matrix после обоих production fixes освободила все references.

Automatic heap dump попытка по временным DOTNET_Dbg* process env vars не удалась: createdump сообщил MiniDumpWriteDump/ReadProcessMemory failure. `retention_43252.dmp` — неполный, не считается usable dump/evidence. Env восстановлены. Временные diagnostic wait/resource logging branches в probe удалены; ignored inspect-roots.ps1 относится к исторической instrumented binary, не к final CLI. Root-chain log остаётся свидетельством snapshot, не анализом повреждённого dump.

### Длительный window resource result — FAILED

Новый `--window-lifecycle-soak` задаёт240windows:20повторов каждой GL/Vulkan×Opaque/Opacity/PerPixel×standard/custom комбинации. Каждый цикл:3logical client resize, проверка editor value/emoji grapheme selection/focus, native minimize/restore, explicit zero-size UI suspension и active pointer capture при close/cancel. Publisher и registry живут через все циклы. После каждого HWND: IsWindow0, registry/subscriptions/3hooks0; каждые12окон/в конце GC/WeakReference host/window/session/root/content/editor/button. Собственная Update subscription probe имеет явного owner. JSON также сохраняется при ошибке без маскировки первичной причины.

До запуска приняты warm checkpoint12 и USER/GDI tolerances+2/+4. Первый240-window attempt остановился на24:USER17→23,GDI15. Threshold не менялся. Final bounded run продолжает заранее заданные240cycles ради полного trend, но превышение любого checkpoint сохраняет failure; retry-success вместо failure не использован.

| Configuration | Windows / frames / resize / minimize | Retained refs / hooks / registry / subscriptions | Warm12 →240 USER / GDI | Handles | Private memory | Result |
| --- | --- | --- | --- | --- | --- | --- |
| Debug | 240 /4782 /720 /240 | 0 из1680 tracked; остальные0 после каждого окна | 16→128 /15→15 | 551→896 | 200.9→638.8MiB | failed, exit−532462766 |
| Published Release | 240 /4779 /720 /240 | 0 из1680 tracked; остальные0 после каждого окна | 16→130 /15→15 | 551→894 | 196.7→638.0MiB | failed, exit−532462766 |

Elapsed108.30s/107.45s. Vulkan validation messages0errors/0warnings including teardown проверены в каждом из240cycle отдельно. Report.Completed=false/GuiLimitExceeded=true в обоих files; выполнение всех windows не называется passing resource soak. Managed bytes~0.28→0.94MiB(Debug)/~0.27→0.88MiB(Release) включают растущие metadata lists/WeakReferences самого probe; целевые UI объекты собраны. Process private/working-set/handles не являются VRAM counters, а причину их роста только USER controls не устанавливают.

Full reports получены до последних изменений bounded failure-cleanup и уточнения сообщения validation-not-requested; production cleanup, cycle operations и thresholds те же. Финальные short/callback и actual legacy checks выполнены после этих refinements. provenance.json hashes описывают final source, а не приписываются всем intermediate artifacts.

### Native controls — локализация USER growth

`--native-window-resource-control` выполняет24windows без загрузки native Skia/UiSession/VulkanDevice. Это observational diagnostic control, его exit0 не означает passing UI/resource proof. Native wrapper и direct Silk варианты используют3native render iterations/window; каждый child имеет собственный process.

| Scope | Debug USER/GDI first→last | Published Release USER/GDI first→last |
| --- | --- | --- |
| TrueMoon Silk host, GL, new thread/window | 9→32 /15→15 | отдельный repeat не запускался |
| Direct Silk Window, GL, new thread/window; без TrueMoon host/adapters/input | 9→32 /15→15 | 9→32 /15→15 |
| TrueMoon Silk host, GL, один thread | 24→24 /17→17 | 24→24 /17→17 |
| TrueMoon Silk host, Vulkan window без GL context, new thread/window | 3→3 /12→12 | 3→3 /12→12 |

USER рост воспроизводится на native OpenGL/new-thread пути до UI/Skia/TrueMoon adapters. Точный native allocator/owner (WGL/GLFW/driver/другая native integration) пока не установлен; driver виновником не объявлен. Dedicated UI thread reuse — возможное отдельное архитектурное решение, сейчас не внедрялось; требуется concurrent windows/owner-thread/shutdown proof. Глобальная GLFW termination и замена USER threshold не приняты. Для Win32 counters сверены primary signatures: [GetGuiResources](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getguiresources), [IsWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-iswindow).

### Passing regression и точный retirement scope

- Final Debug build exit0,0errors/15warnings (incremental); published Release exit0 с существующими warning families. Ни build/publish, ни UI suite не являются full solution baseline.
- UI suite после production fixes:480passed/0failed/0skipped, xUnit2.9.3/VSTest; ui-lifecycle.trx/log.
- Final short matrix:12Debug windows/235frames и12published Release/239frames; в каждом36resize/12minimize,84tracked refs/retained0, hooks/registry/subscriptions0, validation0/0. Это короткий warm checkpoint, он не заменяет long failure.
- Final callback regression в каждом configuration:6direct+12hosted failures+12healthy recreations; original cause/cleanup errors, Completion/StopAsync identity, session/tree/HWND/hooks/registry cleanup, validation0/0. Native faults expected; outer probes exit0.
- Actual retirement matrix:Debug/published Release×KHR present fences/forced legacy, каждый200sessions/2000frames/400created=destroyed swapchains/10minimize, peak2generations. Fence proofs2000/case, legacy reacquisition399/case. Owned swapchains/semaphores/fences/command pools/retired generations0, registry/subscriptions/400tracked UI refs0, validation0/0 включая device teardown; новая post-window проверка всех3hooks0.
- First runner ошибочно передал scalar flag: файлы retirement-debug-legacy.log и retirement-release-legacy.log сообщаютKHR, а неlegacy. Они были extra fence runs, не засчитаны в forced-legacy coverage. Literal --legacy-presentation повторил оба configurations; evidence только retirement-*-legacy-actual.log. Проверялся log negotiation/actual counters, не название case.
- Legacy WaitIdle shutdown limitation сохраняется; поддержанный KHR и forced legacy на текущем устройстве не проверяют EXT-only hardware, physical device loss или полный driver/VRAM lifecycle.

Команды (VK_LAYER_PATH установлен только для собственного process и восстановлен):

```powershell
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --no-restore --verbosity minimal
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Release --no-restore --output TestResults/AlloyLifecycle/publish --verbosity minimal
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --no-restore --logger 'trx;LogFileName=ui-lifecycle.trx' --results-directory TestResults/AlloyLifecycle --verbosity minimal
# Both following commands intentionally return a failed resource result; retain their JSON/logs.
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --soak-cycles 240 --soak-output TestResults/AlloyLifecycle/lifecycle-debug-full.json --validation
dotnet TestResults/AlloyLifecycle/publish/AlloyVulkanTest.dll --window-lifecycle-soak --soak-cycles 240 --soak-output TestResults/AlloyLifecycle/lifecycle-release-full.json --validation
# For each of the two DLLs above; keep configuration-specific paths.
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --soak-cycles 12 --soak-output TestResults/AlloyLifecycle/short-final-debug.json --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-callback-failure --callback-output TestResults/AlloyLifecycle/callback-debug.json --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --retirement-soak --soak-cycles 200 --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --retirement-soak --soak-cycles 200 --legacy-presentation --validation
dotnet TestResults/AlloyLifecycle/publish/AlloyVulkanTest.dll --retirement-soak --soak-cycles 200 --legacy-presentation --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --soak-output TestResults/AlloyLifecycle/native-gl-new-thread.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-direct-silk --soak-output TestResults/AlloyLifecycle/native-direct-gl.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --soak-output TestResults/AlloyLifecycle/native-gl-single-thread.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-vulkan-window --soak-output TestResults/AlloyLifecycle/native-vk-new-thread.json
```

Артефакты ignored TestResults/AlloyLifecycle содержат logs/TRX/JSON, partial dump, snapshot root chain, published consumer и final source/native provenance. Общий solution/другие модули, physical DPI/монитор transitions, Settings pixel comparison, fixed fonts/full golden, actual device loss, independent package consumer, native VRAM/driver profiling и K9 rebaseline не запускались. Исторический Name failure не объявлен исправленным. K7/alpha остаются открыты; следующий доступный шаг — owner/native allocation/thread lifetime исследование с неизменным resource check, independent delivery остаётся отдельным шагом.

## WGL thread lifetime и shared owner loop — 2026-10-10

Работа в основном checkout `main`, base HEAD `9d7090a`, поверх предыдущих незакоммиченных TextBox/lifecycle fixes. Изменены только manual diagnostics, CLI и UI planning docs; production Hosting/thread/session contracts и общие build/package настройки этим шагом не менялись. Commit/push не выполнялись.

### Реализация и область доказательства

- `NativeWindowDiagnostics` добавляет own top-level/message-only HWND census с class/native owner ID и active GL vendor/renderer/version. Handles census borrowed; оно не перечисляет все USER objects либо child HWND и не устанавливает exact allocator.
- Raw WGL control: OS STATIC hidden HWND, owned DC, PIXELFORMATDESCRIPTOR40bytes, legacy context,3swaps, unbind→delete context→release DC→destroy HWND на том же owner thread; все cleanup actions выполняются с сохранением original failure. Raw window control не создаёт DC/context. Нет GLFW initialization, Silk window, Skia или UI. Legacy WGL profile отличается от GLFW, оба активных renderer записаны в JSON.
- Native control:1–10000fixed cycles, default24; fresh Thread/window либо current thread либо1–8serial round-robin workers. После каждого окна GC/GUI/private/managed/handles/thread IDs; до/после window disposal HWND census. После worker join дополнительная fixed1s quiescence observation. Exit0 означает завершённую диагностику, а не соблюдение resource budget. Worker reuse здесь не выполняет concurrent windows.
- Optional UI control создаёт прямой `HostedUiSessionFactory`/SkiaOpenGL session с editor, не менее12frames/3logical resizes, focus/selection/value verification; disposal при alive context, registry и4WeakReferences/window. Финальный source дополнительно проверяет zero native hooks после каждого окна. Это не `HostedUiWindow` scheduling и не полная appearance/chrome/minimize/Vulkan matrix.
- Shared-loop prototype работает на вызывающем owner thread:20rounds; два live независимых HWND/session, закрытие первого на12frames и replacement при продолжающемся sibling до36frames. Replacement12frames; context/current/owner guard при input/update/render/dispose. Registry/DPI hooks2→1→2→0, HWND destruction, text/selection,5WeakReferences/window, USER/GDI warm round4+2/+4. Нет одновременно двух native focus promises, cross-platform/fault/cancellation/VRAM proof.

### Изолированные24-cycle controls

Debug, каждый отдельным процессом; `*.json/log` в ignored `TestResults/AlloyNativeThreads`. Fresh-thread случаи полностью join каждый Thread перед sample.

| Control | USER after first window → quiescence | GDI | Private MiB first → quiescence | Итоговый top/message-only HWND census |
| --- | --- | --- | --- | --- |
| Direct Silk GL/new-thread |9→32|15→15|58.5→67.4|2|
| Direct Silk GL/current thread |24→23|17→17|58.5→59.0|9; caller остаётся живым|
| Direct Silk GL/2reused workers |25→10|17→15|59.8→90.2|2; before join USER32|
| Raw WGL/new-thread |7→30|7→7|53.9→63.4|2|
| Raw WGL/current thread |11→11|8→8|53.8→55.6|4; caller остаётся живым|
| Raw Win32/no GL/new-thread |1→1|0→0|8.5→8.6|0|
| Direct Silk Vulkan-window/new-thread |3→3|12→12|26.0→27.4|0; no VulkanDevice|

Фактический GL renderer raw/GLFW — `NVIDIA GeForce RTX 5070 Ti/PCIe/SSE2`; JSON содержит version/vendor. Среди оставшихся top-level classes — NVOpenGLPbuffer/IME. Их count не растёт пропорционально USER, поэтому рост не объяснён retained top-level HWND census. Exact USER object type/allocator остаётся неизвестным: это WGL/Windows/active ICD path correlation, не доказанная конкретная driver bug. Private bytes этого control не объясняют целиком прежний mixed GL/Vulkan~640MiB результат.

### Фиксированная240-cycle матрица

Все10процессов завершились exit0/Completed=true; **это observational completion**, не passing full K7. Warm sample — после12window/context, end —240, last — после join/fixed quiescence. Raw new-thread USER growth сохраняется после quiescence; reused owners ограничивают наблюдаемый рост.

| Configuration/control | USER warm→end→quiescence | GDI warm→end | Private MiB warm→end→quiescence | Handles warm→end |
| --- | --- | --- | --- | --- |
| Debug raw WGL/new |18→246→246|7→7|83.2→113.1→113.0|381→382|
| Release raw WGL/new |18→246→246|7→7|84.9→107.5→107.5|386→387|
| Debug raw WGL/2workers |18→18→8|9→9|87.5→87.2→87.1|460→461|
| Release raw WGL/2workers |18→18→8|9→9|87.8→88.4→89.3|461→462|
| Debug UI/new |21→246→246|15→15|102.5→151.5→150.1|489→489|
| Release UI/new |21→234→234|15→15|99.6→147.6→147.1|487→487|
| Debug UI/1worker |26→26→10|17→17|98.1→103.4→79.0|555→555|
| Release UI/1worker |26→26→11|17→17|99.9→104.9→75.5|556→559|
| Debug UI/2workers |32→32→11|18→18|133.9→142.0→113.8|585→585|
| Release UI/2workers |32→33→12|18→18|134.2→140.8→115.6|586→588|

Raw/new240distinct native owner IDs; UI/new Debug237distinct, Release225distinct из240новых Thread. Native OS IDs могут переиспользоваться; один новый managed Thread не равен одному новому native ID. Рост USER отwarm кend в этих runs совпадает с ростом числа distinct owner IDs — корреляция с thread identity, exact allocator этим не установлен. UI cases по960WeakReferences retained0; process memory includes growing diagnostic metadata/native allocator caches, не VRAM measurement. Serial reused2workers не объявляются GLFW-supported multi-threaded scheduler.

`runs.json` содержит exact arguments/exit/time; `matrix-provenance.json` сохраняет source/debug/published DLL hashes **до** дополнительного hook assertion/error-report refinement, whitespace format и подключения shared-loop CLI. Основные window/session/resize операции матрицы после этого не менялись. Первые24-cycle controls и UI-short12 относятся к промежуточной diagnostic версии. Современные passing controls ниже выполнялись на финальном source.

### Финальная проверка source

- Debug consumer build exit0,15warnings/0errors; Release publish exit0. Existing warnings — NU1507/CS8602/CS1591; общие настройки не менялись.
- Shared loop Debug/published Release: каждый20rounds/60HWNDs/1200frames/180resizes,300WeakReferences retained0, registry/hooks0; sibling продолжал рендериться после teardown/replacement. Warm round4→20 USER25→25/24→24, GDI17→17; private120.2→125.0MiB/119.2→120.9MiB, handles526→528/524→526. Fixed warm+2/+4 assertions passed. Глобальная GLFW termination не выполнялась.
- Финальный serial UI/2workers повторён Debug/published Release по240windows,3resizes/window,960WeakReferences retained0, registry/hooks0. Warm12→240→quiescence USER32→31→11/32→32→11, GDI18→18. Private133.2→137.3→137.5MiB/133.3→138.8→139.9MiB, handles585→582/586→583. Counts/memory не объявляются абсолютным zero native resources или новым memory budget.
- UI unit suite, original full mixed lifecycle/chrome/alpha/minimize matrix, callback/retirement validation, другие modules/solution, physical DPI, fonts/golden, real loss/package consumer и VRAM profile **не повторялись**. Предыдущие480UI tests и failed mixed lifecycle results сохраняют прежний scope; K7/alpha открыты.

Воспроизведение из `src` (configuration/binary выбирается явно):

```powershell
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --no-restore --verbosity minimal
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Release --no-restore --output TestResults/AlloyNativeThreads/publish --verbosity minimal
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-raw-wgl --soak-cycles 240 --soak-output TestResults/AlloyNativeThreads/raw-new.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-ui-control --native-workers 2 --soak-cycles 240 --soak-output TestResults/AlloyNativeThreads/ui-reuse.json
dotnet TestResults/AlloyNativeThreads/publish/AlloyVulkanTest.dll --window-shared-loop-control --soak-output TestResults/AlloyNativeThreads/shared-release.json
```

SDK10.0.401/Windows10.0.26300.0, active renderer NVIDIA RTX5070Ti; установленный driver inventory предыдущего provenance32.0.16.1742 (это inventory, не allocator attribution). Никакие user OS settings не менялись. Артефакты включают reports/logs/publish, intermediate matrix и final source/binary provenance.

### Решение для следующего этапа

GLFW документирует [window/context creation/destruction и event processing на main thread](https://www.glfw.org/docs/latest/intro.html#thread_safety). Поэтому worker reuse принят только как diagnostic comparison. Предлагаемый следующий шаг — app-lifetime owner dispatcher/event loop для standalone Hosting: несколько live окон, отдельные window commands/completion/first-fault, current-context switch и session cleanup-before-context/HWND. Shared loop prototype проверяет только Windows/OpenGL normal path; production API/lifetime/cancellation/shutdown/failure policy и Vulkan integration предстоит реализовать и проверить. Dedicated-thread-per-window контракт ещё не заменён. После замены повторить исходный full240-window matrix и callback/shutdown regressions в Debug/Release с неизменными thresholds. Exact WGL/OS/ICD allocation и mixed private/handles growth продолжают учитываться; доказанной общей resource stability/VRAM readiness нет.

## Hosting owner dispatcher и Vulkan WSI lifetime — 2026-10-10

Работа начата по запросу «давай приступим к задачам» с ближайшего доступного UI шага: production dispatcher вместо отдельного owner thread на каждое HostedUiWindow. Checkout `69223dd`, Windows, .NET SDK10.0.401/net10.0/xUnit2.9.3/VSTest. Изменены Hosting scheduling, manual pump/refresh в Platform.Silk, focused tests и manual diagnostics. HUD ownership и существующий четырёхпараметрический constructor ABI сохранены. Архитектурное уточнение явно записано в PLAN: окна/devices/sessions принадлежат app scope, единый background owner loop — process lifetime. Scope shutdown не завершает global GLFW; Windows-only контракт не обещает portable main-thread scheduling, concurrent direct Silk hosts на другом потоке не поддержаны.

### Реализация и lifecycle

- UiOwnerLoop запускается лениво, обрабатывает не более32startup works за iteration, pump/commands продолжают обслуживать siblings; idle ждёт signal. HostedUiWindow выполняет до64FIFO commands за tick. Startup, commands, input/render и cleanup проходят на одном owner thread с выбором нужного GL context; VulkanDevice/presenter/session остаются отдельными для каждого окна.
- HostedUiDispatcher регистрируется singleton в AppConfiguration и IStoppable. Shutdown app scope закрывает его окна, ждёт cleanup и отклоняет новые starts; отдельный scope продолжает работу. Cancellation отменяет только ожидание Start/Stop, принятое окно/shutdown продолжаются. Start идемпотентен; Close-before-Start не создаёт HWND/session, readiness cancelled, Completion successful. Posts после close rejected.
- First fault принадлежит отдельному окну; cleanup сохраняет primary cause и добавляет cleanup failures. Completion публикуется после очистки, callback `_closed` вызывается один раз, здоровые siblings продолжаются. Await незавершённого shutdown на owner thread отклоняется после инициирования Close, чтобы не блокировать loop.
- Pump заменяет блокирующий Run только для hosted path. Native WM_PAINT refresh на существующем DPI subclass вызывает guarded RenderRequested после default handler; current context выбирается и для sibling callbacks. Reentrant render/native refresh подавляется. Window Closing notification сохранён; session→presenter→device уничтожаются до HWND/context. Существующие borrowed-frame/fence teardown guards не ослаблены.
- Первый короткий native attempt выявил retention последнего окна/UI graph в idle owner frame. Исправлены lifetime stack boundary (bounded no-inline processing) и очистка callbacks/finished callback/Ready/Completion task references после cleanup. Тест проверяет последний work, без подмены новым. Ошибочное первоначальное ожидание8thread samples исправлено на фактические7 callbacks; это test expectation correction, не доказательство изменения scheduling.
- Финальная ревизия воспроизвела ещё один defect: sibling WM_PAINT меняет current GL context, следующая FIFO command в том же batch получала чужой context. Native regression сравнивает actual `wglGetCurrentContext` с context своего окна. До fix `command-context-red.log` failed с `Next FIFO command inherited a sibling GL context`; после выбора context перед каждой command итоговые Debug/Release dispatcher probes passed. Это red/green proof, не скрытый retry.

### CPU/build evidence

| Требование | Фактическая проверка |
| --- | --- |
| Один owner, sibling работает после close/recreate | `UiOwnerLoopTests.SiblingContinuesAcrossCloseAndRecreationOnSameOwner` |
| Startup/tick primary cause и cleanup fault isolation | `ParticipantFaultPreservesCauseAndCleanupWithoutStoppingSibling`:4theory cases, startup/tick × cleanup success/failure |
| Close до startup без allocation | `CloseBeforeStartupSkipsAllocationAndCancelsReadiness` |
| Shutdown нескольких startup batches; новые работы rejected | `StopDrainsAcceptedWorkAcrossStartupBatchesAndRejectsNewWork` |
| Idle owner не держит последний target | `IdleLoopDoesNotRetainClosedCallbackTargets` |

Focused8cases passed; итоговая UI suite **488passed/0failed/0skipped**, повторена после constructor compatibility shim и per-command context fix. `TrueMoon.slnx` non-incremental Debug build **exit0/errors0/warnings1271**; Release AlloyVulkanTest publish exit0. Tests Core/Cobalt/Enerit/Mithril не повторялись, full solution test pass не заявлен. CPU loop Compile-linked в UI tests; native dispatcher proof отдельно ниже.

```powershell
dotnet build TrueMoon.slnx --configuration Debug --no-incremental --no-restore --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --no-build --no-restore --logger 'trx;LogFileName=ui-debug.trx' --results-directory TestResults/AlloyDispatcher
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Release --no-restore --output TestResults/AlloyDispatcher/publish --verbosity quiet
```

Артефакты: `solution-build.log`, `ui-debug.trx`, `owner-loop.trx`, `publish.log` в ignored `TestResults/AlloyDispatcher`. Финальные source/binary hashes отдельно в `provenance.json`; их нельзя ретроспективно приписывать более ранним probe stages.

### Native functional proof

Последовательные Debug и published Release `--hosted-dispatcher --validation` прошли для GL/GL, Vulkan/Vulkan и GL/Vulkan. Проверены distinct HWND/same owner, resize/editor selection, own и sibling directed WM_PAINT refresh, GL context следующей FIFO command, close/recreate при продолжающемся sibling, command/startup fault identity, независимые app scopes. Cancellation проверяет отмену startup wait при продолжающемся accepted window, repeated Start без второго root, canceled shutdown wait при продолжающемся shutdown, rejected starts/posts и Close-before-Start. Native focus не может принадлежать обоим окнам одновременно и такого proof не заявлено. После scope cleanup registry/hooks0, Vulkan validation0errors/0warnings. После constructor shim оба configurations повторены (`abi-final-debug/release.log`), после per-command context fix ещё раз (`final-debug/release---hosted-dispatcher.log`).

После финального per-command context fix повторены Debug/published Release:

- Callback regression — в каждом6direct+12hosted failures+12healthy recreations; first cause/stack/cleanup/Completion identity, HWND/tree/registry/hooks0; validation0/0. Итоговые reports — `callback-final-debug/release.json`, logs `final-debug/release---window-callback-failure.log`. В предыдущем run default JSON был перезаписан Release, его отдельный Debug JSON не заявлен.
- `--window-chrome --validation` и `--settings-failure --validation`:4runs exit0/validation0/0. Failure/recreate — controlled на здоровом device, не physical device loss.
- Short lifecycle12windows в каждом:220frames Debug/219Release, по36resize/12minimize,84tracked WeakReferences/retained0, hooks/registry/subscriptions0, validation0/0 (`short-debug/release.json` и logs). Предыдущая короткая matrix до per-command fix давала218frames в каждом; текущие reports перезаписаны финальным run. Один warm checkpoint не проверяет длительную resource stability.
- App/DI AlloyTest Debug `--smoke` OpenGL и `--vulkan --validation`:по40frames, model/editor smoke passed, успешный App shutdown; Vulkan validation0/0. `app-smoke-gl/vk.json` и logs.

Воспроизведение native checks (выбирать один binary/configuration; не запускать окна параллельно из разных processes):

```powershell
$env:VK_LAYER_PATH=(Resolve-Path TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin).Path
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --hosted-dispatcher --validation
dotnet TestResults/AlloyDispatcher/publish/AlloyVulkanTest.dll --hosted-dispatcher --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-callback-failure --validation --callback-output TestResults/AlloyDispatcher/callback-debug.json
dotnet TestResults/AlloyDispatcher/publish/AlloyVulkanTest.dll --window-callback-failure --validation --callback-output TestResults/AlloyDispatcher/callback-release.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-chrome --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --settings-failure --validation
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --validation --soak-cycles 12 --soak-output TestResults/AlloyDispatcher/short-debug.json
dotnet ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.dll --smoke --smoke-trace TestResults/AlloyDispatcher/app-smoke-gl.json
dotnet ManualTests/AlloyTest/bin/Debug/net10.0/AlloyTest.dll --smoke --vulkan --validation --smoke-trace TestResults/AlloyDispatcher/app-smoke-vk.json
```

VK_LAYER_PATH задан только в shell процесса проверки; OS settings не менялись. Итоговый callback run использует explicit output `callback-final-debug/release.json`; команды выше воспроизводят тот же scope с новыми раздельными filenames.

### Full240-window resource check — failed

Full runs включают native refresh/Closing cleanup, но **предшествуют финальным Close-before-Start, rendering reentrancy, completed-task reference guards, constructor ABI shim и per-command GL context fix**. Суффикс `-final` в имени report относится к тому stage, не означает итоговый passing K7 и не доказывает запуск на последних hashes. Первоначальный `lifecycle-debug.json` до refresh также failed на том же GDI trend. Последние guards подтверждены unit/short/functional runs; полный финальный K7 остаётся required.

| Configuration | Scope | USER warm12→240 | GDI warm12→240 | Handles | Private bytes |
| --- | --- | --- | --- | --- | --- |
| Debug |240HWND/4332frames/720resize/240minimize |26→26 |23→137 |601→942 |227491840→635473920 |
| Published Release |240HWND/4342frames/720resize/240minimize |26→26 |23→137 |601→944 |224841728→640741376 |

Оба failed на неизменных warm USER+2/GDI+4 limits, `Completed=false`, `GuiLimitExceeded=true`. По1680tracked WeakReferences/retained0; после каждого окна registry/subscriptions/3hooks0; Vulkan validation0errors/0warnings включая teardown. Managed/private/handles observations не являются VRAM измерением. USER thread-per-window trend отсутствует в текущих shared-owner full runs, но общая native resource stability не достигнута.

```powershell
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --validation --soak-cycles 240 --soak-output TestResults/AlloyDispatcher/lifecycle-debug-final.json
dotnet TestResults/AlloyDispatcher/publish/AlloyVulkanTest.dll --window-lifecycle-soak --validation --soak-cycles 240 --soak-output TestResults/AlloyDispatcher/lifecycle-release-final.json
```

### Native Vulkan isolation

24-cycle Debug controls на одном owner без validation, cleanup и fixed quiescence между windows. Mixed per-window trace показывает GDI+1 после Vulkan, unchanged после GL; warm12→24 GDI23→29/USER26→26. Retained loader handle не изменил результат (`retained-loader.json`).

| Control | GDI after1→quiescent24 | USER | Handles | Scope |
| --- | --- | --- | --- | --- |
| VulkanDevice |14→14 |15→15 |492→608 |Без Skia/presenter/swapchain |
| Vulkan Skia session |14→14 |15→15 |499→615 |Без export/presentation |
| Raw presentation |15→38 |15→15 |616→778 |Existing presenter, clear raw GPU image; без Skia/UI |
| Native swapchain control |15→38 |15→15 |505→667 |Capabilities/formats queries, swapchain create/destroy; без acquire/submit/present/Skia/TrueMoon presenter |

Native reports `Completed=true` означают завершение диагностической последовательности, **не resource acceptance pass**. Device-only handles/private observations также растут; отсутствие GDI trend не объявляет эти controls полностью стабильными. WSI GDI trend воспроизводится без Skia/TrueMoon presenter, но query vs create ещё не разделены. Не доказаны exact allocator, конкретный driver defect или принадлежность неизвестного GDI handle; произвольное удаление native handles не выполнялось. Loader retention не является решением.

```powershell
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --soak-cycles 24 --soak-resource-trace --soak-output TestResults/AlloyDispatcher/resource-trace.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --window-lifecycle-soak --soak-cycles 24 --retain-vulkan-loader-control --soak-resource-trace --soak-output TestResults/AlloyDispatcher/retained-loader.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-vulkan-window --native-single-thread --native-vulkan-device --soak-cycles 24 --soak-output TestResults/AlloyDispatcher/vulkan-device.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-vulkan-window --native-single-thread --native-vulkan-device --native-vulkan-skia --soak-cycles 24 --soak-output TestResults/AlloyDispatcher/vulkan-skia.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-vulkan-window --native-single-thread --native-vulkan-device --native-vulkan-presenter --soak-cycles 24 --soak-output TestResults/AlloyDispatcher/vulkan-presenter.json
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-vulkan-window --native-single-thread --native-vulkan-device --native-vulkan-swapchain --soak-cycles 24 --soak-output TestResults/AlloyDispatcher/vulkan-swapchain.json
```

Следующий доступный шаг: разделить WSI queries/create controls, установить allocation/lifetime/owner, проверить безопасное освобождение; затем полный240-window Debug/published Release на финальном source с прежними limits и callback/shutdown regression. Device cache/global GLFW termination/ослабление thresholds не приняты как workaround. Physical100/200%/mixed-DPI, fixed fonts/full golden, real device loss, long VRAM и independent package consumer этим шагом не проверялись. K7/alpha остаются открытыми; исторический Name mismatch не объявлен исправленным.

## WSI stages, raw Win32 и driver screen DC — 2026-10-10

По запросу «приступай к следующей задаче» выполнен следующий K7 investigation: разделение surface queries и swapchain create/destroy, независимый raw Win32/Vulkan repro, сравнение lifetime orders/повторных generations/thread exit, native allocation stacks и второй установленный GPU. Production Hosting/renderer/ownership в этом шаге не менялись. Предыдущие dispatcher изменения остаются в рабочем дереве; текущий code diff добавляет только manual diagnostics и документы.

### Реализация diagnostic

- `--native-vulkan-wsi-stage capabilities|formats-count|formats|present-modes|swapchain` с `--native-vulkan-window --native-vulkan-device`: queries разделены, samples после каждого stage и device/host disposal. `--native-wsi-repeat 1..32` повторяет stage на одном HWND/surface, default1. Старый `--native-vulkan-swapchain` сохранён через overload без новых checkpoints.
- `--native-raw-vulkan`: hidden Win32 STATIC HWND с valid HINSTANCE, raw Vk instance с KHR_surface/Win32_surface, device с KHR_swapchain. Нет GLFW/Silk Window/production VulkanDevice/Skia или acquisition/GPU submit/presentation. Silk raw Vulkan bindings и общий `VulkanDevice.Check` используются только для ABI/result handling. Native handles принадлежат probe; HWND уничтожается на создавшем потоке после Vulkan cleanup.
- `--native-surface-first` переключает только raw teardown; default device→surface, alternative surface→device. Swapchain всегда уничтожен заранее; затем instance и HWND. При ошибке primary cause сохраняется, cleanup выполняется best-effort. Vulkan [требует уничтожить связанные swapchains до surface](https://docs.vulkan.org/refpages/latest/refpages/source/vkDestroySurfaceKHR.html); surface lifetime не является child logical device. No acquisition/submission/presentation означает отсутствие work/completion, требующего drain в этом control.
- `--native-vulkan-vendor 0x10DE|0x1002` выбирает matching graphics/present GPU только в raw control, без изменений system preferences/driver. Requested vendor/repeat/stage/host/order отражены в JSON; actual Vulkan GPU name/vendor/device/driver property — в log. Malformed/incompatible flags отвергаются до native allocation.
- Scope report явно говорит: `Completed=true` — diagnostic завершён, **не USER/GDI acceptance или K7 pass**. Queries controls не включают validation, graphics frames, full alpha/chrome/DPI или VRAM. Неизвестные/native ICD-owned HDC не удаляются приложением.

### Build и проверенная конфигурация

Windows, .NET SDK10.0.401/net10.0. Текущий non-incremental Debug `AlloyVulkanTest.csproj` consumer build **exit0/errors0/warnings780**; Release publish exit0. Это consumer+transitive dependencies, не полный solution build. Unit tests/другие модульные tests/full solution/full240-window check этим diagnostic шагом не запускались. Предыдущие UI488/488 и solution0errors/1271warnings остаются результатом dispatcher stage.

```powershell
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Debug --no-incremental --no-restore --verbosity quiet
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj --configuration Release --no-restore --output TestResults/AlloyWsi/publish --verbosity quiet
```

Первый raw build failed на ambiguous target-typed constructor overload; исправлено explicit `WsiContext`. Nullable extension guards добавлены, новые raw warnings устранены. Этот failed build не засчитан как passing run.

### Stage/raw/repeat matrix

18основных controls (9Debug+9published Release), по198windows/configuration:8×24cycles +6windows с4create/destroy repeats. Дополнительно raw new-thread control по24windows/configuration. Все diagnostic sequences завершены, но растущие resource counters не объявлены исправленными. После окна sample выполняет bounded GC observation; после worker join фиксированная1s quiescence, без retry-until-pass.

| Control | Cycles/configuration | GDI after1→quiescent last, Debug/Release | USER | Interpretation |
| --- | --- | --- | --- | --- |
| Capabilities |24 |14→14 /14→14 |15→15 |Нет GDI trend |
| Formats count |24 |14→14 /14→14 |15→15 |Нет GDI trend |
| Formats count+data |24 |14→14 /14→14 |15→15 |Нет GDI trend |
| Present modes count+data |24 |14→14 /14→14 |15→15 |Нет GDI trend |
| Native swapchain stage |24 |15→38 /15→38 |15→15 |Trend появляется при create |
| Raw Win32 formats |24 |5→5 /5→5 |2→2 |Без GLFW/production VulkanDevice |
| Raw Win32 swapchain device-first |24 |6→29 /6→29 |2→2 |Trend остаётся после device/surface/instance/HWND cleanup |
| Raw Win32 swapchain surface-first |24 |6→29 /6→29 |2→2 |Перестановка не освобождает retained resource |
| Raw4generations/surface |6 |6→11 /6→11 |2→2 |Растёт только при первом create на каждой новой surface/window |
| Raw new-thread-per-window |24 |5→5 /5→5 |2→2 |Thread exit очищает GDI trend; production scheduling не меняется |

Raw repeat phases подтверждают: cycle1 GDI5→6 при первом create,2/3/4create/destroy остаются6; cycle2 first create6→7, repeats остаются7. New-thread control использует24distinct recorded owner thread IDs, join до after-window sample. Это serial raw control, не concurrent HWND/GLFW scheduling и не общее исправление WGL/new-thread USER issue предыдущего этапа.

Handles/private также меняются в queries/raw controls: например queries с production VulkanDevice492→609handles Debug (Release493→610), raw formats387→504 (Release388→505); raw swapchain400→563 (Release401→564). Эти kernel/private trends **не объяснены** только найденным HDC; отсутствие GDI trend не равно общей resource/VRAM stability.

Артефакты `final-debug/release-<case>.json/.log`, `final-matrix.json`, отдельные `final-debug/release-raw-new-thread.json/.log`. Их source/binary hashes сохранены **до** добавления optional vendor selector в `pre-vendor-provenance.json`; они не переименовываются в runs на последнем source. Начальные exploratory stage/raw reports также сохранены, без переноса их passing completion на K7.

Воспроизведение (один configuration/binary за раз):

```powershell
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --native-vulkan-window --native-vulkan-device --native-vulkan-wsi-stage capabilities --soak-cycles 24 --soak-output TestResults/AlloyWsi/capabilities.json
# Повторить stage formats-count / formats / present-modes / swapchain.
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --native-vulkan-window --native-vulkan-device --native-vulkan-wsi-stage swapchain --native-raw-vulkan --soak-cycles 24 --soak-output TestResults/AlloyWsi/raw-device-first.json
# Добавить --native-surface-first для alternative order.
# Добавить --native-wsi-repeat 4 --soak-cycles 6 для4generations/surface (оставить только один --soak-cycles).
# Убрать --native-single-thread для serial new-thread control; это не production workaround.
# Для Release заменить binary на TestResults/AlloyWsi/publish/AlloyVulkanTest.dll.
```

### Native allocator/lifetime evidence

Локально скачан [официальный Microsoft WinDbg bundle](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/)1.2610.1001.0. Извлечён только amd64 toolset в ignored `TestResults/AlloyWsi/debugger`, CDB10.0.29661.1004, Authenticode signer Microsoft Corporation/Valid. Системная установка, driver changes, OS settings, global symbol/environment configuration не выполнялись. Compressed archives после hash capture удалены; manifest/URI/hashes/toolset сохранены.

Broad2-cycle trace на GetDC/GetDCEx/GetWindowDC/ReleaseDC/DeleteDC и GDI allocation exports выявил конкретный callsite во время raw vkCreateSwapchain. Targeted return trace на3cycles фиксирует три HDC из `USER32!GetDC(NULL)`, caller `nvoglv64.dll+0xDE1BCA`, затем driver вызывает `wglDescribePixelFormat`. Стек включает raw KhrSwapchain.CreateSwapchain, Vulkan loader и текущий NVIDIA ICD. Private NVIDIA PDB не использовался; имена nearby exports в stack не выдаются за точные имена внутренних функций, module+RVA/version/hash — точное основание.

ICD: RTX5070Ti, vendor0x10DE/device0x2C05; `nvoglv64.dll` file version32.0.16.1742, SHA256 `ADDA6DC8054888D5C52E3F97CF33B742952D16B3F145CED74CFB1012556BD696`. RVA относится только к этому binary. Для HDC `750116d6`, `74011370`, `4f011384` в bounded trace **после их return** не наблюдается ReleaseDC/DeleteDC; GDI6→8, after HWND cleanup census0. Проверка order существенна: handle values могут повторно использоваться, ранний ReleaseDC того же numeric value не является release поздней allocation. Temporal match summary записан в provenance.

Formats-only3cycles negative control: target driver callsite0hits, GDI5→5. Анализ связывает retained screen HDC с первым swapchain create на новом HWND/surface в **текущем ICD**, а не с TrueMoon session ownership. [GetDC(NULL) получает screen DC](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getdc); [common DC освобождает вызывающий через ReleaseDC на том же потоке](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-releasedc). Vulkan surface/swapchain API не передаёт этот HDC приложению; освобождение driver-held handles через hooks/scanning/debugger не принято как production fix.

Артефакты: `gdi-breakpoints.txt`, `gdi-allocation.log`, `cdb-console.log` (combined child stdout+debugger); `gdi-return-breakpoints.txt`, `final-cdb-swapchain/formats-console.log`, debugger logs и reports. Initial broad trace имел warning отсутствующего local symbol directory; директория создана, targeted runs выполнены без этой ошибки. Warning checksum managed assembly не считается private native symbol proof. Decoder/driver module paths и hashes — в provenance.

```powershell
$dotnetPath=(Get-Command dotnet).Source
& TestResults/AlloyWsi/debugger/amd64/cdb.exe -G -cf TestResults/AlloyWsi/gdi-return-breakpoints.txt -logo TestResults/AlloyWsi/repro-cdb.log $dotnetPath ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --native-vulkan-window --native-vulkan-device --native-raw-vulkan --native-vulkan-wsi-stage swapchain --soak-cycles 3 --soak-output TestResults/AlloyWsi/repro-cdb.json
```

### Второй GPU и итоговая verification

Read-only inventory обнаружил AMD Radeon(TM) Graphics, установленный driver32.0.21043.5001; raw Vulkan properties vendor0x1002/device0x13C0. Добавлен optional selector и тот же raw24-cycle swapchain control повторён на обоих GPUs в Debug/published Release: **NVIDIA GDI6→29, AMD GDI5→5**, USER2→2 в обоих. Source/binary hashes этого stage отдельно в `provenance.json`, exact reports `gpu-debug/release-nvidia/amd.json/.log`, compact `gpu-matrix.json`. GPU selection меняет только созданный probe device, system setting не изменялся.

```powershell
dotnet ManualTests/AlloyVulkanTest/bin/Debug/net10.0/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --native-vulkan-window --native-vulkan-device --native-raw-vulkan --native-vulkan-wsi-stage swapchain --native-vulkan-vendor 0x10DE --soak-cycles 24 --soak-output TestResults/AlloyWsi/gpu-debug-nvidia.json
dotnet TestResults/AlloyWsi/publish/AlloyVulkanTest.dll --native-window-resource-control --native-single-thread --native-vulkan-window --native-vulkan-device --native-raw-vulkan --native-vulkan-wsi-stage swapchain --native-vulkan-vendor 0x1002 --soak-cycles 24 --soak-output TestResults/AlloyWsi/gpu-release-amd.json
```

Это подтверждает зависимость **GDI trend** от выбранного текущего ICD; не доказывает исправление всех NVIDIA versions, всех drivers, kernel/private/VRAM stability или complete UI rendering на AMD. AMD raw control не содержит Skia/Present/alpha/resize/minimize и не считается full consumer/K7 pass. Default production GPU policy не менялась.

Production `--hosted-dispatcher --validation` повторён в Debug/published Release: GL/GL, Vulkan/Vulkan, mixed pairs, WM_PAINT/следующий command context, cancellation/fault/scope shutdown прошли, registry/hooks0 и validation0errors/0warnings (`hosted-debug/release.log`). Этот functional run предшествует raw-only optional GPU selector, production binary/code не менялся. Callback/chrome/controlled rendering failure и UI unit suite не повторялись.

Этап локализации query/create/native owner выполнен; **safe app-side fix не получен**. K7 GDI acceptance на текущем default NVIDIA остаётся blocker. Для его снятия нужен supported driver/ICD fix или отдельно согласованная и полностью проверенная alternate GPU configuration; другая NVIDIA версия не установлена и не проверена. Private/handles growth расследовать отдельно. После решения — full240-window Debug/published Release на финальном source с прежними warm+2/+4 limits, callback/shutdown regressions и VRAM evidence. Independent package consumer5.4–5.5 остаётся ближайшим независимым UI code deliverable; physical DPI/fixed fonts/real loss/итоговый alpha не сокращены.

## K2/K4 fixed-font golden — 2026-10-11

Scope: explicit font snapshots in Rendering.Skia, backend/Hosting opt-in overloads,
shared Settings scene symbol alias, full screenshot manual comparison and xUnit
regressions. net10.0/xUnit preserved; native ABI/device/WSI ownership unchanged.
No commits/push/package publication in this task.

SkiaFontCatalog.Load validates and snapshots managed bytes. Ordinal aliases and
explicit default face avoid system lookup; surface owns native fonts/cache16.
Noto Sans/Symbols/Mono at ffebf8c1ee449e544955a7e813c54f9b73848eac with complete OFL
are delivered to test/manual outputs; Mono is the independent metrics test face.
Only Noto Sans/Symbols participate in golden fonts fingerprint.
30CPU raster PNG:10frames×scales1/1.5/2, view720×1000/viewport900×1100logical,
text/clipping/alpha/images/themes/disabled/rows/selection/scroll. All pixels tested,
no masks/outlier percentage. [Method and exact tolerance](GOLDEN_TESTS.md).

Preliminary strict2 failed on thousands of AA edge pixels, max channel156. Symmetric
radius1 envelope+8/+12 still rejected glyph coverage extrema (e.g. CPU R50 against
GPU neighborhood minimumR70). Final edge allowance24 is only for local contrast≥8;
flat/low contrast remains2. Raster/golden and full GL/Vulkan remain strict2. This
allows bounded edge coverage/position differences, not pixel-identical CPU/GPU.
Default API/system-font behavior preserved, emoji shaping/fallback not introduced.

After the user-reported OS failure, two new source files had incomplete tails;
they were restored and rebuilt. No complete result was claimed for the interrupted
edge attempt (its log/manifest were absent). Font SHA256 stayed intact. Symbols2
candidate did not contain U+2191: explicit glyph test failed; replaced with Noto
Sans Symbols and reran glyph/full UI/golden checks. Failed intermediate artifacts
are retained separately and never counted as final passing runs.

### Final checks

Windows x64/.NET10/SDK10.0.401, NVIDIA GeForce RTX5070Ti, OpenGL3.3/NVIDIA617.42;
Vulkan vendor4318/device11269/DriverVersion2588573696/API4211039. Native Skia
SHA25696525E8EFC1E3BB4B9C64000307D4D11C378FEDAEEB7C1E62D518EF84CDD1ABE.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore --filter "FullyQualifiedName~SkiaFontCatalogTests|FullyQualifiedName~PixelDifferenceTests" --logger "trx;LogFileName=focused-reviewed.trx" --results-directory TestResults/AlloyGolden/tests --verbosity quiet
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-build --no-restore --logger "trx;LogFileName=ui-reviewed.trx" --results-directory TestResults/AlloyGolden/tests --verbosity quiet
pwsh -NoProfile -File ManualTests/AlloyVulkanTest/RunSettingsGolden.ps1 -OutputDirectory E:/source/my/TrueMoon/src/TestResults/AlloyGolden/final-normal -ValidationLayerPath E:/source/my/TrueMoon/src/TestResults/VulkanInterop/tools/validation-1.4.363.0/Bin
```

- Final focused suite **44 passed / 0 failed / 0 skipped**; final UI suite
  **532 passed / 0 failed / 0 skipped**, discovery532, including44new cases.
  Review added4Hosting cases for all3renderer selectors and null-catalog atomicity;
  actual AlloyOptions is compile-linked into tests without new host dependencies.
  Earlier focused33/39, failed528-symbol and passing528 `ui-final-verified.trx`
  runs are separate records; `ui-reviewed.trx` is the final full green evidence.
- Final candidate record90/90 cross-backend comparisons, validation0/0.30PNG
  (2269518bytes) visually reviewed via contact sheet plus full-size samples,
  including confirmed arrow glyph; copied into source fixtures explicitly.
- **Normal Debug180/180 +published Release180/180**, exit0/0:90golden,
  60current-raster/GPU and30strict GL/Vulkan comparisons/configuration.
 40script steps×3backend×3scales, selected RGBA tolerance1, static/no redraw,
 zero-size suspend, restore/disposal/model unsubscribe pass. Full GL/Vulkan max
 channel delta2, raster/golden0; GPU/raster raw max156 fits documented AA envelope.
 All comparisons OutsideTolerancePixels0. Vulkan validation0errors/0warnings
 including device teardown. Source fixtures SHA256 unchanged by runner.
- Incremental Debug build exit0/0warnings/0errors. Release publish exit0 with
 780warning entries (existing warnings retained); not a zero-warning fresh build.
 Fonts/manifest/reference PNG native assets present and read from build/publish.
- Original `--settings-compare --validation` repeated Debug/published Release:
 3scales×40steps with system font path, selected pixels/layout/state/disposal pass;
 validation0/0. This confirms the arrow alias change did not break the old scene.
- `VerifyNegativeControls.ps1` uses ignored copies only: one baseline flat pixel
 changed by20 at600,900, with updated PNG SHA. Release normal matrix produces
 3expected golden failures (one perbackend), each exactly1outside pixel at600,900
 and3diff PNG. Bad font fingerprint and attempted recording into source baseline
 are also rejected.3expected child failures/overall script exit0; source fixtures
  unchanged. This is negative proof, not3passing native golden runs.
- Final static verification:29changed/new text files contain no NUL/conflict
  markers; source files have a final newline, project XML is valid. All30reference
  PNG hashes match the manifest.28documents/358local links/79heading links have
  no errors; `git diff --check` passed with repository line-ending settings.
  Original endings of unchanged lines restored without changing normalized
  content. After normal native verification, only Hosting tests, documentation
  and line-ending restoration changed; focused44/full532 reruns cover the tests.

Artifacts ignored TestResults/AlloyGolden: candidate/failed/final PNG/report/logs,
final-normal summary/build/publish/debug/release reports, tests/TRX, contact sheet,
negative summary and controls. Reports preserve source/binary/native/font/asset
fingerprints and hardware/runtime/configuration. Internal test matrix/review under
.git/testagent/alloy-golden, never stageable.

| Outcome | Concrete regression evidence |
| --- | --- |
| Snapshots, aliases, no system lookup | SkiaFontCatalogTests.Catalog_SnapshotsFilesAndAliasDictionaryBeforeLaterMutation; Catalog_UsesRegisteredFacesAndExplicitDefaultForUnknownOrdinalAliases |
| Native font lifetime/thread ownership | SkiaFontCatalogTests.FontCache_EvictionAndDisposalReleaseNativeFontsWithoutInvalidatingCatalog; Catalog_SharedAcrossThreadsCreatesIndependentOwnedNativeFonts; RasterBackend_UsesCatalogForMeasureAcrossResizeAndIndependentSessions |
| Real arrow glyph | SkiaFontCatalogTests.Catalog_ExplicitSymbolAliasContainsSharedSceneArrowGlyph |
| Hosting renderer selection and failed-call state | SkiaFontCatalogTests.HostingSelectors_KeepRendererAndStandaloneHostSelectionWithCatalog; HostingSelectors_NullCatalogCannotReplacePreviouslySelectedRenderer |
| RGBA/alpha and tolerance bounds | PixelDifferenceTests.Compare_ChecksEveryChannelIncludingAlphaAndLastPixel; Compare_ChannelToleranceIncludesBoundaryButRejectsNextValue; Compare_EdgeCoverageToleranceHasAnExactBound |
| No dropped edge/flat failure | PixelDifferenceTests.Compare_SymmetricEnvelopeRejectsDisappearedEdgeAndShiftBeyondOnePixel; Compare_LowContrastNeighborhoodKeepsStrictTolerance; Compare_EdgeEnvelopeAcceptsAntialiasCoverageButRejectsChangedFlatRegion |
| Diagnostic diff pixels | PixelDifferenceTests.Diff_MagnifiesMaximumDifferenceIncludingAlphaAndClampsWithoutWrapping; negative3PNG |

Full solution, other modules, NuGet consumer/new overload package delivery,
standalone physical input/HUD/WSI soak, physical DPI100/200%, real device loss,
private/handles/VRAM were not rerun. UI K2/K4 checked on the stated configuration;
NVIDIA K7/final alpha acceptance stay open. Next independent general task is
CORE5/COB4 headless PackageReference consumer with both providers/analyzer delivery;
UI remaining4.9physical/K8/VRAM/final matrix keep their existing requirements.

## Сводка качества и следующий scope — 2026-10-15

Документационная сверка локального UI PLAN/STATUS, общего roadmap и текущих
AlloyPackageConsumer Program/csproj/runner показала раздельные прежние package
и font golden proofs. Consumer выбирает только UseDI и backend setup без explicit
SkiaFontCatalog; runner сохраняет source SHA без итогового сравнения. Новый runtime
failure не воспроизводился. [Общая сводка](../QUALITY.md),
[следующий bounded scope/acceptance](PLAN.md#проход-качества-ui-после-headless-модулей--2026-10-15).

Следом fresh package/Hosting proof на Cobalt/DI и explicit fonts, с existing direct
renderer boundary, analyzer/native/font provenance и bounded cleanup. K1–K9,
PA1–PA10, net10.0/xUnit, driver/Windows settings и остановка NVIDIA workaround
search сохранены. Full alpha/physical DPI/real loss/VRAM не объявлены закрытыми.
Code/build/tests/pack/process/GPU/performance в этой сверке не запускались;
проверки документов описаны в общей HISTORY, новые passing module results отсутствуют.

## ENG2 owned pixel image — 2026-10-17

Для engine CPU viewport добавлен `SkiaImageSource.CopyBgraPixels(width,height,pixels)`:
checked positive shape/exact tight length, BGRA8 premultiplied/sRGB/top-left,
SKImage.FromPixelCopy владеет собственной копией. Caller может сразу переиспользовать
buffer, UI owner освобождает image после drawing use. Argentis.Image продолжает
заимствовать source. Новых renderer-neutral/GPU borrowing contracts не вводилось.

UI570/570 Debug/Release, failed/skipped0;7новых cases в SkiaPixelImageTests:
ownership после source clear, channels/origin/premultiplied alpha и invalid/overflow shape.
Full Debug solution1368/1368; два native engine viewport runs на финальном source,
OpenGL readback corners/enlarged frame+tick counters, resize/first-frame/cleanup.
[Commands/reports/failures](../engine/HISTORY.md#eng2-cpu-frame-viewport--2026-10-17).
Это не новый packaged image API proof: pack/package consumer/golden и RichTextEditor
native matrix в этом шаге не запускались. K3 physical DPI/K7/K8/VRAM/final alpha
сохраняются. RTE improvements остаются отложенными, следующий общий шаг ENG3.

## SkiaPixelImageTests: отдельный запуск — 2026-10-17

По запросу пользователя класс запущен отдельно после commit/push26045ae.
VSTest/xUnit2.9.3, Windows x64/.NET10.0.13; Debug/net10.0.
Passed:7, Failed:0, Skipped:0; TRX подтверждает ровно7cases запрошенного класса:
CopyBgraPixels_OwnsPixelsPreservesChannelsOriginAndPremultipliedAlpha и6rows
CopyBgraPixels_RejectsInvalidShapeBeforeNativeAllocation.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --configuration Debug --filter "FullyQualifiedName~TrueMoon.Alloy.Tests.SkiaPixelImageTests" --logger "console;verbosity=normal" --logger "trx;LogFileName=SkiaPixelImageTests.Debug.trx" --results-directory TestResults/SkiaPixelImageTests/isolated-Debug
```

Exit0; report:TestResults/SkiaPixelImageTests/isolated-Debug/SkiaPixelImageTests.Debug.trx.
Исходники/тесты не редактировались. Compile warnings existing Argentis CS1591/CS9113
не являются test failures. Полный UI suite/Release/native/packages/golden в этом
точечном запуске не повторялись; прежний ENG2 scope и следующие задачи сохраняются.

## Аудит инфраструктуры Alloy — 2026-10-17

По запросу пользователя просмотрены project boundaries Argentis/Alloy/Rendering.Skia/
Platform.Silk/Hosting, UiSession/owner loop, registry cleanup, backend options,
property/collection dispatch, image lifetime, Compatibility и test wiring.
Production APIs/код в рамках аудита не менялись; предложения не утверждают новую
очередность вместо ENG3 и не закрывают UI alpha/K3/K7/K8/VRAM.

### Подтверждённые наблюдения

1. **Cleanup retry, высокий приоритет.** HostedUiSessionFactory.Dispose устанавливает
   _stopped=true до session.Dispose. Вызов из posted action во время Update проходит
   factory prevalidation, но UiSession.Dispose запрещает disposal во время Update.
   Первый вызов сообщает InvalidOperationException, registry содержит1session;
   повторный factory.Dispose возвращается по _stopped и оставляет1live session.
   Требуется direct session.Dispose для освобождения. Это дефект восстановления
   после запрещённого shutdown, а не предложение разрешить disposal внутри Update.
   Основание: HostedUiSessionFactory.cs:39–41, UiSession.cs:239–249.
2. **Нет бюджета posted work.** UiSession.Update drains queue до полного опустошения.
   Bounded harness из20000self-posted actions выполнил все20000за один Update.
   Неограниченный producer может задержать layout/render/input и sibling windows.
   Это proof отсутствия batch limit, не измерение CPU/GPU performance.
   Основание: UiSession.cs:62–65/121. Native command batch уже ограничен64, startup
   batch32; CollectionBinding уже coalesces, PropertyBinding Changed — каждый dispatch.
3. **Frame scheduling.** UiOwnerLoop ждёт1ms при active windows; Pump вызывает
   DoUpdate/DoRender, HostedUiWindow.PresentFrame представляет frame после
   SynchronizeViewport независимо от того, изменилось ли дерево. UiSession.Update
   уже пропускает clean redraw, но это не приостанавливает presentation/polling.
   Реальные idle CPU/GPU/power costs в этом аудите не измерялись.
4. **Application-level close.** ENG2 probe вручную перехватывает NativeWindow.Closing,
   откладывает close, ждёт session/controller shutdown и затем закрывает окно.
   Это полезный lifecycle contract для Hosting: unsaved document cancel/save и async
   drain должны иметь owner-safe API; closing и already-closed notification различны.
5. **Extensibility/testing.** Standalone options жёстко выбирают GL/Vulkan bool flags;
   UseRenderer сбрасывает flags и не допускается standalone Validate. UsePresentation
   регистрирует generic TView, а Cobalt consumer требует явной concrete registration;
   root factory overload убрал бы эту ловушку. Часть Hosting/Platform checks сейчас
   Compile-links production source в UI test assembly; existing native/package proofs
   сохраняют свою ценность, но assembly-level tests полезны для новых lifecycle APIs.

### Приоритеты предлагаемых улучшений

| Приоритет | Направление | Ограниченный первый результат |
| --- | --- | --- |
|1 | Retry-safe session registry | Запрет новых Create после начала Stop; повторный cleanup оставшихся sessions после failed attempt; stopped только при отсутствии owned sessions, исходная ошибка наблюдаема |
|2 | Dispatcher/posted work | Бюджет actions или time slice на Update, явная policy переполнения, atomic accept/close, InvokeAsync/cancellation, optional keyed coalescing без silent drop произвольных commands |
|3 | Frame scheduling | RequestFrame/wake на invalidation и pending work, idle/continuous режимы, отдельные Update/Render/Present cadence; сохранить expose/resize/animations/external HUD и существующие FramePresented consumers |
|4 | Hosting close/root factories | RequestCloseAsync с cancel/save/drain, safe owner callbacks, explicit root factory без скрытой Cobalt-specialization зависимости |
|5 | Unified diagnostics | Session/window IDs, pending depth/high-water/processed work, measure/arrange/render/present timings и lifecycle state; bounded opt-in snapshots; existing Vulkan counters не дублировать |
|6 | Реальные assembly tests | Hosting/Platform project references для новых contract checks, portable fake surfaces/window seams, отдельные native/package suites; не считать linked source единственным delivery proof |
|Позже | Backend/resources/legacy | Explicit presenter/target compatibility, scoped image/font resources и dynamic image reuse после baseline; обозначить границу старой PropertiesBase/IView/Compatibility API без удаления совместимости в этом аудите |

Dirty-subtree layout/virtualization рассматривать после diagnostics и реального
large-tree workload: сейчас Layout invalidation делает Root.Measure/Arrange;
выигрыш и корректность partial layout не измерялись. Boundaries проектов удачны:
Argentis не зависит от graphics/platform, Alloy зависит только от Argentis;
перестройка этих пяти проектов не требуется для первых двух исправлений.

### Проверка и границы

Временный ignored harness TestResults/AlloyInfrastructureAudit/Audit.csproj с
ProjectReference на реальную TrueMoon.Alloy.Hosting; fake backend/surface, без native
окна/Skia/GPU. Команда:

```powershell
dotnet run --project TestResults/AlloyInfrastructureAudit/Audit.csproj --verbosity quiet
```

Final exit0; log TestResults/AlloyInfrastructureAudit/factory-retry.log:
Reproduced=true, AfterFailure1/AfterRetry1/SessionDisposedAfterRetry=false,
AfterManualCleanup0; PostedActionsInOneUpdate20000/NoBatchLimitObserved=true.
После наблюдения session освобождена напрямую. Initial harness ошибочно ожидал
AggregateException; UiCleanup при единственной ошибке сохраняет исходный
InvalidOperationException — assertion harness уточнён, production не менялся.

Это два targeted probes, не запуск xUnit suite или новый UI native/performance pass.
Предыдущая отдельная SkiaPixelImageTests Debug7/7 и ENG2 evidence сохраняют свои scopes.
Предлагаемый следующий UI fix — factory cleanup retry, затем dispatcher budget;
общая очередность engine/RTE backlog остаётся отдельным решением пользователя.

## План инфраструктурных улучшений INF0–INF7 — 2026-10-18

По прямому запросу пользователя [аудит2026-10-17](#аудит-инфраструктуры-alloy--2026-10-17)
переведён из предложений в сохранённый дополнительный
[UI roadmap](PLAN.md#дополнительный-план-улучшения-инфраструктуры-alloy--2026-10-18).
Детальные задачи/acceptance ведутся в существующем docs/alloy/PLAN.md, отдельный
дублирующий план не создавался. INF0 — свежая сверка, INF1 — retry-safe registry,
INF2 — bounded dispatch, INF3 — frame scheduling, INF4 — async close, INF5 —
bounded diagnostics, INF6 — root factories/integration compatibility,
INF7 — real assembly/package/native checks по затронутому contract.

Первый UI порядок INF0→INF1→INF2. INF7 сопровождает изменения с первого этапа,
минимальный INF5 нужен до INF3. Queue limits, API names и compatibility policy
уточняются перед реализацией, не объявлены уже согласованным public API.
Поздние image/font reuse, dirty-subtree/virtualization и legacy boundary записаны
как исследования с измерениями/consumer checks, без обещания performance gain
или удаления Compatibility. Слои/net10.0/xUnit/owner-thread/borrowed GPU contracts,
этапы1–5/K1–K9/PA1–PA10 сохранены. ENG3 остаётся общим следующим engine этапом,
RTE backlog отдельно отложен; NVIDIA workaround search не возобновляется.

Обновлены UI STATUS и одна ссылка в общем PLAN; исправлены устаревшие текущие
ENG2 pointers в PA7a вводной UI плана на реализованный ENG2/следующий ENG3.
Production/test code в этом шаге не редактировался. Предыдущая независимая правка
RichTextEditor.cs и незакоммиченные audit/test записи сохранены.
Все INF этапы имеют статус запланировано; новых build/xUnit/native/performance
запусков нет. Проверки этого шага: local links/heading anchors, fences,
whitespace/conflicts/NUL, INF identifiers/acceptance и scoped git diff --check.
Artifact ignored TestResults/AlloyInfrastructurePlanning/verification.json.

## INF0/INF1: повторяемый cleanup registry — 2026-10-18

По запросу пользователя начат рекомендуемый UI этап INF0→INF1.
[Contract/acceptance](PLAN.md#inf1-registry-shutdown-после-отказа), [статус](STATUS.md).
Первоначальные audit/planning records выше сохранены с исходными датами.

### INF0 и изменение поведения

До правки повторён ignored TestResults/AlloyInfrastructureAudit/Audit.csproj:
cleanup Reproduced=true/AfterFailure1/AfterRetry1, manual release0;
self-posting20000actions прошли за один Update. Собственный baseline scope — эти
два targeted fake-surface probes и сверка contracts, не performance baseline.
Log TestResults/AlloyInfrastructureAudit/inf0-baseline.log, exit0.

HostedUiSessionFactory теперь разделяет shutdown requested и активную попытку
cleanup. Первый принятый Stop/Dispose закрывает новые Create даже при failed
preflight; owner/borrow guards проверяются до destruction sessions. После Update/
tree mutation/возврата lease или на owner thread retry пытается закрыть оставшихся.
Ошибки отдельных Dispose не отменяют остальных попыток; UiCleanup сохраняет
исходную единственную ошибку либо aggregates causes. Завершённые sessions удаляются
через existing Disposed registry hook и повторно не освобождаются. Реентрантный
cleanup возвращается к внешней попытке; finally всегда снимает attempt guard.

Shutdown во время backend/attachment callback создания session отклоняется до
принятия request. Это сохраняет IUiSessionFactory contract root ownership on success:
failed Create не уничтожает caller root; constructor rollback очищает только
созданные renderer resources. StopAsync остаётся synchronous owner cleanup,
не прерываемым cancellation token посередине; async close — будущий INF4.
Новых public signatures/native ABI/package dependencies нет.

### Real assembly regression project

Создан TrueMoon.Alloy.Hosting.Tests: net10.0/xUnit2.9.3/VSTest, central package versions,
один ProjectReference на production Hosting. Зарегистрирован в точном TrueMoon.slnx
через dotnet sln add; dotnet sln TrueMoon.slnx list подтвердил регистрацию.
Existing UI tests намеренно сохраняют neutral/source-linked Hosting helpers;
их проекты/исходники не мигрировались массово. Новый project проверяет реальный
factory/UiSession с portable fake renderer, без HWND/Skia/GPU allocation.
Это частичное выполнение INF7 для INF1, не завершение всего INF7.

IDE findTests через execute_tool вернул Tool not found; fallback сверил existing
UI/engine tests и соседние ownership conventions. Focused code-testing workflow —
один factory class, без sub-agents. Перед fix новый
Dispose_DuringUpdateCanBeRetriedAfterUpdateEnds упал:1failed/0passed,
artifact TestResults/AlloyInfrastructure/INF1/red. На финальном source14cases passed.

| Requirement | Exact evidence: HostedUiSessionFactoryTests |
| --- | --- |
| Guarded Update failure и owner retry, Create fence | Dispose_DuringUpdateCanBeRetriedAfterUpdateEnds |
| Продолжение cleanup других sessions/без double-dispose | Dispose_PartialFailureCleansOtherSessionsAndRetryOnlyCleansRemaining (2rows) |
| Несколько live sessions, aggregate errors и progress2→1→0 | Dispose_MultipleBusySessionsPreserveErrorsAndMakeProgressAcrossRetries |
| Borrowed preflight не уничтожает ни одну session | StopAsync_BorrowedFramePreflightRetainsAllSessionsUntilOwnerRetries |
| Wrong-thread отказ и последующий owner retry | Dispose_ForeignThreadFailureRetainsOwnershipAndOwnerCanRetry |
| Tree mutation guard и retry после завершения изменения | Dispose_TreeMutationGuardRetainsSessionUntilMutationCompletes |
| Реентрантный cleanup не повторяет disposal | Dispose_ReentrantCleanupReturnsToOuterAttemptWithoutRepeatingDisposal |
| Первичные root/renderer error objects наблюдаемы | Dispose_PreservesCleanupCausesAndDoesNotRepeatAlreadyDisposedSessions |
| Preflight cause сохраняется, guard recovery допускает retry | Dispose_PreflightExceptionIsPreservedAndRetryAfterGuardRecoveryWorks |
| Empty/repeated Stop закрывает создание без allocations | StopAsync_EmptyRegistryRejectsNewCreationAndRemainsIdempotent |
| Независимый session.Dispose не останавливает factory | SessionDisposal_RemovesRegistryEntryWithoutStoppingFactory |
| Failed Create сохраняет root caller ownership | Create_ReentrantStopIsRejectedWithoutTakingRootOwnership (2rows) |

Exact commands Windows x64/SDK10.0.402/.NET10.0.13:

```powershell
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF1/focused-final --verbosity quiet
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj --configuration Release --logger trx --results-directory TestResults/AlloyInfrastructure/INF1/final-checks/hosting-Release --verbosity quiet
dotnet test TrueMoon.slnx --configuration Debug --logger trx --results-directory TestResults/AlloyInfrastructure/INF1/final-checks/solution-Debug --verbosity quiet
dotnet build TrueMoon.slnx --configuration Debug --no-incremental --verbosity quiet
& ./ManualTests/EngineSessionProbe/RunProbe.ps1 -RunDirectory ./TestResults/EngineSessions/inf1-final-native -IncludeViewport -Scenarios @()
```

Focused Hosting Debug14/14 и Release14/14, failed/skipped0. Exact solution entry
point discovered новый project: full Debug1382/1382,9TRX/failed0/skipped0;
Core107/Cobalt179/generator91/Enerit126/generator114/Mithril94/UI570/Hosting14/engine87.
Nonincremental Debug build0errors/1211warnings, warnings не подавлены.
Final helper TestResults/AlloyInfrastructure/INF1/RunFinal.ps1:3dotnet commands exit0
и2native viewport cases; summary final-checks/summary.json Completed=true,
10TRX/1396passed суммарно (full Debug +Hosting Release, не1396unique tests).

### Bounded native и исходный detector после fix

TestResults/EngineSessions/inf1-final-native/summary.json Completed=true:
2/2 Debug apphost/published framework-dependent Release viewport runs,14scenarios
и25child launches каждый, по20Start/Stop, resize/slow UI/actual GL corners+counter
pixels, live-child EOF, deadline/cancel/native close. PixelChecks48Debug/47Release,
children released, UI sessions0/mappings0, Editor state сохранён. Source323/binary76
fingerprints сохранены. Это только два viewport runs:32ENG1 headless scenarios,
Vulkan/physical DPI/K7/loss/VRAM/full alpha/golden/packages в этом шаге не повторялись.

После fix исходный audit detector сообщает Reproduced=false/AfterRetry0/
SessionDisposedAfterRetry=true. Его exit1 ожидаем: программа возвращает0 только
при наличии старого дефекта. Postfix log TestResults/AlloyInfrastructure/INF1/postfix-audit.log.
Его второй record остаётся PostedActionsInOneUpdate20000: INF2 ещё не реализован.
Новый code/testing acceptance — отдельные passing xUnit/native reports выше.

Следующий инфраструктурный UI этап INF2; общий engine шаг ENG3, отложенный RTE
backlog и hardware blockers сохраняются. Существующая пользовательская style-правка
RichTextEditor.cs не изменялась. Commit/push не выполнялись.
Final documentation/provenance/wiring guard — ignored
TestResults/AlloyInfrastructure/INF1/completion.json.

## ENG4b: borrowed GL owner и live import cleanup — 2026-10-20

Engine one-frame probe добавлен в Aether, UI production APIs не менялись.
App owns GPU resources; GL callbacks/context заимствованы из существующего окна.
Native WM_CLOSE с actual live imports ждёт GPU cleanup до view/window disposal.
Обычный CPU viewport и20Replace Editor proof повторены в Debug/published Release:
classic17cases/27children/145и141pixel checks; Editor20cycles/20failure cases/
53children/777и783pixel checks, MaxLive1. Новый import run:14checks/8children,
3whole-image roundtrips/923904pixels,7cooperative producer teardown reports,
core/synchronization validation errors0/warnings0, local NT/GPU/UI resources0.

Full Debug: UI613/Hosting79 passing (всего1769,9TRX). Это engine regression;
own UI Release/golden/RTE/UI packages/performance/hardware acceptance не повторялись.
K3/K7/K8/VRAM/final alpha и отложенный RTE backlog прежние. Validation layer
извлечён локально, drivers/Windows settings не менялись, K7 workaround search
не возобновлялся. Следующий общий code шаг ENG4c slots/surface lifecycle;
ordinary GPU viewport/compositing остаётся ENG4d. Точные commands/raw evidence:
[engine HISTORY](../engine/HISTORY.md#eng4b-one-frame-import-и-retirement--2026-10-20).

## ENG4c: GPU slots/surface lifecycle regression — 2026-10-20

UI production API не менялся. Aether App owns3persistent slots/shared device и
borrowed GL owner;21checks/80frames/12children в Debug и published Release
проверяют reuse/resize/queued resize/suspend/Stop/crash/restart/retry и WM_CLOSE с
accepted pending Produce/live import.9cooperative teardown reports/configuration:
15devices/45slots created/released, core/sync validation errors0/warnings0,
parent GPU/NT/UI resources0.3deliberate crashes имеют owned reap без native
cooperative teardown claim. Ordinary viewport остаётся CPU; далее ENG4d actual
GPU presentation/compositing/first-present.

Full Debug UI613/Hosting79 passing; всего1847/9TRX/failed0/skipped0.
Old classic viewport17cases/27children/140и145pixel checks, Editor20cycles/
20failure cases/53children/779и788pixel checks, MaxLive1. Existing Editor deadline
helper публиковал PID marker до закрытия writer; sharing violation воспроизведена,
helper исправлен на write-temp/close/atomic Move, вся native matrix повторена.
Final50aggregate cases/52commands/exit0,394source/76binary fingerprints.
Own UI Release/golden/RTE/UI packages/performance/hardware не повторялись;
K3/K7/K8/VRAM/final alpha и RTE backlog прежние. Drivers/Windows settings прежние,
K7 workaround search не возобновлялся. [Exact evidence](../engine/HISTORY.md#eng4c-reusable-slots-и-surface-lifecycle--2026-10-20).

## Сводки до PA8a — 2026-10-22

Последняя интеграционная работа — **2026-10-22, ENG5c.2 object interaction**:
UI production код не менялся. RoomGame меняет цвет только выбранного объекта,
App/Editor/IPC/GPU/retained UI pipeline и прежний input sender сохранены.
Full solution Debug/Release2186/configuration, UI615/Hosting79, failed0/skipped0.
[Scope/evidence](../engine/HISTORY.md#eng5c2-reachraycast-и-interaction--2026-10-22).
Новый interaction proof Debug/published Release: по10cases/9PNG, visible target
toggle/Replace/off/occlusion/disabled; core/sync0/0, zero ownership/imported readback.
Local pack только Aether; UI package drawing consumer не запускался.
Fresh full engine native60/60cases прошёл, включая прежние CPU/GPU/Editor/input/
Replace/failure regressions после исправления diagnostic JSON state deserialization.
Собственная full UI/golden/RTE/hardware/performance matrix не повторялась;
PA8a/RTE/K3/K7/K8/VRAM/final alpha прежние. Далее engine collisions, затем HUD.

Предыдущая интеграционная работа — **2026-10-22, ENG5c.1 authoring-комната**:
UI production код не менялся. App/ViewportView/Skia retained GPU image/input sender
используются новым `--room` consumer с несколькими примитивами из отдельного
runtime. Full solution Debug/Release2134/2134/configuration, UI615/Hosting79,
failed0/skipped0. [Scope/evidence](../engine/HISTORY.md#eng5c1-scene-consumers-и-несколько-примитивов--2026-10-22).
Engine native58/58cases Debug/published Release: room по5PNG, прежние CPU/GPU/
input/Editor Replace/failure regressions, core/sync0/0, zero resources/handles/
mappings/UI sessions/imported ReadPixels. Local pack только Aether; отдельный
UI package drawing consumer не запускался.
Own full UI/golden/RTE/hardware/performance matrix этим не повторяется;
PA8a/RTE/K3/K7/K8/VRAM/final alpha прежние. Далее engine ENG5c.2 reach/interaction,
затем нужные collisions/Alloy HUD.

Предыдущая интеграционная работа — **2026-10-21, ENG5b gameplay input**:
Argentis UiKey дополнен W/S/D/E с сохранением старых enum values; Silk mapping
дополнен. Sample viewport реализует focus/pointer capture, coalescing и30Hz sender,
Escape/FocusLost/capture transfer/resize/suspend/Replace сбрасывают input до teardown.
Full Debug/Release1968/1968 в каждой configuration, UI615/Hosting79.
Engine native regression56/56; отдельный Debug/published Release proof по15cases/
5PNG проходит через Silk key callback и реальный UiSession/GPU output; validation0/0,
zero ownership/imported ReadPixels0. Local Argentis/Platform.Silk pack payload
совпал с published proof; package rendering consumer не запускался.
Это не OS keyboard/mouse injection/physical focus acceptance и не raw cursor lock.
Own full UI/golden/RTE/performance/hardware matrix не повторена.
[Подробный scope и evidence](../engine/HISTORY.md#eng5b-gameplay-input-и-камера--2026-10-21).
Далее ENG5c комната/HUD; PA8a/RTE и K3/K7/K8/VRAM/final alpha прежние.

Предыдущая интеграционная работа — **2026-10-21, ENG5a Vulkan3D viewport**:
UI production код не менялся. Новый scene proof использует существующие
App/ViewportView/GPU transport/retained Skia copy: Debug/published Release,
по5PNG с depth/material/camera, resize/suspend/resume и checkpoint Replace.
Core/sync validation0/0; owned resources/handles/mappings/UI sessions0,
imported ReadPixels0. Full solution Debug/Release1926/1926 в каждой конфигурации,
UI615/Hosting79. Own full UI package/native/golden/RTE/hardware acceptance
этим не повторён. [Evidence и scope](../engine/HISTORY.md#eng5a-первый-vulkan-3d-frame--2026-10-21).
Отдельная engine native matrix12/12: scene и прежние GPU import/surface/viewport/
ordinary Editor/repeat, Debug/published Release; UI production код прежний.
Далее ENG5b input/camera; PA8a/RTE/K3/K7/K8/VRAM/final alpha сохраняются.

Предыдущая интеграционная работа — **2026-10-21, ENG4e viewport baseline**:
UI production код не менялся. Новый native consumer использует существующий
ViewportView/Skia retained images:12CPU/GPU cases/36intervals,3pixel checks на case,
zero owned resources после teardown. UI615/Hosting79 Debug/Release в full
solution1907/1907. Отдельный6-case GPU correctness run с validation0/0 прошёл;
собственный full UI package/native/golden/RTE/hardware acceptance этим не повторён.
[Метрики/ограничения и Mithril fix](../engine/HISTORY.md#eng4e-cpugpu-baseline--2026-10-21).
Далее общий ENG5; PA8a/RTE запланированы, K3/K7/K8/VRAM/final alpha открыты.

Документационная работа — **2026-10-21, планирование оформления UI**: в
[PA8a](PLAN.md#pa8a-дефолтный-стиль-контролов-и-оформление-окна--2026-10-21)
сохранены минималистичный цветной стиль с прямыми углами, тема/состояния контролов,
бордер и заголовок borderless-окна, кнопки minimize/maximize/restore/close и нижний
resize grip. Состояние — запланировано; при выборе направления начать с PA8a0
(визуальная спецификация и сверка API). На момент планирования приоритетом был ENG4e.
Изменены только планы/статус; code/build/test/native проверки не выполнялись,
прежние результаты ниже сохраняют свои даты и scope.
Проверки документации:3файла,150локальных ссылок/86якорей, ошибок0;
`git diff --check` для этих документов прошёл.

Исправление структуры — **2026-10-21**:12Runtime files используют namespace
TrueMoon.Alloy.Runtime. Imports, qualified references, package templates, README
и manual consumer namespaces обновлены. UI615/615 и Hosting79/79 Debug/Release;
UI source16/package8 native runs, дополнительная package matrix36+4cases прошли.
Native engine CPU/GPU editor consumers проверены в Debug/published Release.
Public namespace изменён; внешним consumers нужны новые using и пересборка.
K3/K7/K8/VRAM/final alpha остаются открытыми. [Команды, промежуточный отказ и границы](../HISTORY.md#исправление-структуры-проектов--2026-10-21).

Предыдущая работа над реализацией — **2026-10-20, ENG4d2 GPU GameEditor integration**. UI production
APIs прежние; обычный ManualTests Editor View использует explicit GPU transport,
retained Skia image и neutral first-present ticket. CPU mode/default сохранён.
Start ждёт borrowed GL binding ready, availability использует neutral surface;
background transport errors доступны в статусе. Engine lifecycle drains до UI.
UI615/615 Debug/Release, Hosting79 Debug; full Debug1898/1898. Свежие package
consumers проверяют managed transport API/App ownership и Skia native delivery.
Debug/published Release: per GPU Editor20Replace/20failures/53children; validation0/0, imported readback0,47devices/141slots balanced. GPU copies815/800, pixel checks791/783.
[Engine evidence/границы](../engine/HISTORY.md#eng4d2-ordinary-gpu-gameeditor--2026-10-20).
Далее ENG4e CPU/GPU baseline до 3D. Golden/RTE/full own UI package/native/performance/
hardware matrix не повторялись; K3/K7/K8/VRAM/final alpha прежние.

Предыдущая работа — **2026-10-20, ENG4d retained GPU image bridge**:
`SkiaOpenGLSurface.CopyTexture` копирует borrowed RGBA8 premul/stored-sRGB/top-left
texture в независимое GPU image и submits source use до return/throw. Image draw/
dispose требует исходный surface/context owner; raster/foreign draw отвергается.
Actual reference viewport Debug/published Release:17checks/14captures/
3,051,552independently checked interior-canvas pixels при150% DPI, imported
readback0; validation0errors/0warnings, resources/handles/UI sessions0.
UI615/615 Debug/Release; full Debug1858/1858 повторён после draw-path test review,
Hosting79 Debug. Fresh Rendering.Skia package API/native delivery проверен в4App
consumers вместе с Aether. Это не полный собственный UI package/native matrix.
[Команды и границы](../engine/HISTORY.md#eng4d-gpu-viewport-bridge--2026-10-20),
[UI запись](HISTORY.md#eng4d-retained-gpu-image-bridge--2026-10-20).
Далее ENG4d2 ordinary GameEditor GPU transport; CPU default сохранён. Golden/RTE/
performance/hardware/final alpha не повторялись; K3/K7/K8/VRAM прежние.

Предыдущая engine regression — **2026-10-20, ENG4c**: reusable GPU slots/surface lifecycle,
resize/queued resize/suspend/Stop/crash/restart/retry проверены в Debug/published
Release.21checks/80frames/12children в surface run; core/sync validation0/0,
GPU resources/NT handles/UI sessions0. Native WM_CLOSE drains pending Produce и
live imports до borrowed UI owner disposal. UI production APIs прежние, viewport
CPU default. Old Editor proof получил atomic worker marker fix; final run passing.
Full Debug повторил UI613/Hosting79. Далее ENG4d. Own Release UI/golden/RTE/UI package/performance/
hardware не повторялись; K3/K7/K8/VRAM/final alpha и отложенный RTE backlog прежние.
[Подробные engine команды/evidence](../engine/HISTORY.md#eng4c-reusable-slots-и-surface-lifecycle--2026-10-20).
Предыдущие regressions сохранены в [HISTORY](HISTORY.md).

App entry-point audit — **2026-10-19**: UseAlloy/UsePresentation находятся в
Alloy.Hosting; Argentis/Alloy/renderer/platform остаются самостоятельными слоями.
Focused Debug AlloyIntegrationTests/HostedUiSessionFactoryTests:38passed/failed0/
skipped0. UI code не менялся; full UI/Release/native GPU/package/golden/RTE/
performance/hardware matrix не повторялись. K3/K7/K8/VRAM/final alpha прежние.
[Общая таблица API и команды](../HISTORY.md#аудит-точек-подключения-модулей-к-app--2026-10-19).

Integration regression — **2026-10-19, Aether App integration**: viewport example
получает Supervisor/Frames из AetherHost, сохраняет UI close/drain порядок.
Полный Debug повторил UI613/Hosting79; Debug apphost/published Release viewport
прошли с actual GL pixels, по20Start/Stop, native-close-before-UI-disposal и
mappings/sessions0/childrenreleased. UI production code не менялся. Own Release
UI/golden/RTE/package/performance/hardware matrix не повторялись; K3/K7/K8/VRAM
и final alpha остаются открыты.
[Единственные подробные engine команды/evidence](../engine/HISTORY.md#app-integration-реализация--2026-10-19).

Package metadata check — **2026-10-19**: Argentis/Alloy/Silk получили descriptions
и собственные PACKAGE.md; все5UI packages — тематические tags и общие repository/
project metadata. Release pack/nuspec/README/license/icon/XML и Skia native/targets
payloads проверены. UI runtime code, own unit/native/golden/RTE/hardware matrix
в этом metadata шаге не менялись/не повторялись.
[Общие команды/evidence](../HISTORY.md#nuget-package-metadata--2026-10-19).

Последняя интеграционная проверка — **2026-10-19, выделение TrueMoon.Aether**:
пример EngineSessionProbe теперь использует engine library. Full Debug solution
повторил UI613/Hosting79; два native OpenGL viewport runs Debug/published Release
прошли с actual pixels, по20Start/Stop, native-close drain и cleanup. UI production
code не менялся; own Release UI/golden/RTE/package/hardware matrix не повторялись.
[Единственные подробные engine команды/evidence](../engine/HISTORY.md#truemoonaether--2026-10-19).

Предыдущая работа — **2026-10-19, документальная сверка roadmap**: исправлена
устаревшая ссылка на ENG1 в отложенном RTE плане. Bounded INF завершён;
следующий общий шаг ENG3a в [engine плане](../engine/PLAN.md#eng3-уточнение-плана-перед-реализацией--2026-10-19).
RTE/full INF5 остаются отложенными по потребности UI; K3/K7/K8/VRAM/final alpha
не закрыты. Новых code/build/tests/native/performance runs в этой сверке нет.

Последняя реализация — **2026-10-19, INF7**: tracked integration runner с профилями
Assembly/Source/Package/All, bounded owned processes, fresh output directories,
partial manifest и отдельный read-only verifier. Runner больше не зависит от
временных scripts в TestResults. Production API и test-project wiring не менялись.
[Запуск/профили](../../ManualTests/AlloyFactoryConsumer/README.md#inf7-воспроизводимый-integration-runner),
[контракт](PLAN.md#inf7-общая-проверка-изменений),
[команды/guards/evidence](HISTORY.md#inf7-воспроизводимый-integration-runner--2026-10-19).

Текущий All: Hosting79/UI613 Debug/Release,4TRX/1384passed/failed0/skipped0;
8source consumers/48App cases,8native scheduling/close/dispatcher/HUD processes,
10fresh nupkgs/8independent native consumers без analyzer/view registration.
Всего24native processes,46commands,4required analyzer/native payloads; validation,
ownership/registry и cleanup checks прошли в своих scopes.21runner guard checks,
standalone Assembly и повторная read-only verification прошли.394source inputs/
840artifact fingerprints сверены; directory/timeout/discovery/drift failures не
превращаются в passing proof. Existing linked UI checks сохранены; Hosting guard
требует actual ProjectReference. Нового full-solution/nonincremental build/golden/
native RTE/engine viewport/performance запуска нет; full Debug1490 относится к INF6.
Bounded INF0–INF4/INF6/INF7 и минимальный INF5 завершены. Далее общий ENG3;
full INF5/RTE/K3/K7/K8/VRAM/final alpha сохраняются.

Предыдущий [INF6 root factory/compatibility и full Debug1490](HISTORY.md#inf6-явные-factories-и-совместимость--2026-10-19)
проверен2026-10-19 в указанном там scope; API/migration contract сохранён.

Предыдущий [INF4 async close и engine drain](HISTORY.md#inf4-асинхронное-закрытие--2026-10-18)
реализован и проверен2026-10-18 в своём scope; его native engine evidence исторический.

Предыдущая работа — **2026-10-18, INF3**: Automatic/OnDemand/Continuous frame policy,
coalesced thread-safe RequestFrame, monotonic cadence, work/close wake и bounded
shared wait. Native expose использует cached output; resize/minimize/zero/resume,
pending commands и requests во время draw сохраняются. NeedsRender отделён от
NeedsUpdate для output под bounded queue. [Контракт](PLAN.md#inf3inf6-условия-интеграции),
[матрица/команды/failures/evidence](HISTORY.md#inf3-запросы-кадров-и-scheduling--2026-10-18).

22новых cases; UI613/613 и real Hosting39/39 Debug/Release. Повторный full Debug
solution1450/1450,9TRX/failed0/skipped0; nonincremental build0errors/1211warnings.
Первый full run1449/1450: независимая Mithril readiness-file sharing race; targeted20
и повторный full94Mithril прошли, race не исправлялась и не скрыта.
Fresh7packages/2independent consumers прошли. Debug apphost/published Release:
новый scheduling2pairs, legacy dispatcher3pairs, external HUD90frames/36draws/
2sessions/5readbacks, read-only golden180/config с validation включая teardown;
два ENG2 viewport smoke с явным Continuous/RequestFrame прошли. Все10native
processes завершились, registry/hooks/mappings0; source/binary fingerprints сверены.
Это functional proof; idle CPU/GPU и новый BDN overhead не измерялись. Full INF5
частичен; далее INF4. Full Release solution,32headless ENG1, прежняя full10package/
40consumer и native RTE matrix не повторялись. ENG3/RTE/K3/K7/K8/VRAM сохраняются.

Предыдущая работа — **2026-10-18, документация**: результаты аудита включены в
[дополнительный план инфраструктуры INF0–INF7](PLAN.md#дополнительный-план-улучшения-инфраструктуры-alloy--2026-10-18).
Зафиксированы приоритеты, зависимости, границы и acceptance registry/dispatcher/
scheduling/close/diagnostics/factories/assembly tests. Все этапы запланированы;
реализация не начиналась, build/tests/native/performance runs в этом шаге не было.
Проверены Markdown links/anchors, структура и whitespace;
[запись изменения](HISTORY.md#план-инфраструктурных-улучшений-inf0inf7--2026-10-18).

Предыдущая работа — **2026-10-17, аудит инфраструктуры Alloy**.
Воспроизведены unretryable factory cleanup после Dispose во время Update и
выполнение20000posted actions за один Update. Предложены приоритеты registry/
dispatcher/scheduling/close/diagnostics; production код в аудите не менялся.
[Findings, proof и границы](HISTORY.md#аудит-инфраструктуры-alloy--2026-10-17).
Это targeted fake-surface probes, не новый full UI/native/performance run;
ENG3 очередность, hardware blockers и отложенный RTE backlog сохраняются.

Точечная перепроверка — **2026-10-17, SkiaPixelImageTests отдельно**:
Debug/net10.0, Passed7/Failed0/Skipped0; проверены ownership/BGRA/origin/alpha
и6invalid shape cases. Исходники не менялись; полный UI suite/Release/native
в этом запуске не повторялись. [Команда и TRX](HISTORY.md#skiapixelimagetests-отдельный-запуск--2026-10-17).

Предыдущая реализация — **2026-10-17, ENG2 viewport image adapter**.
Добавлен owned `SkiaImageSource.CopyBgraPixels`: tight BGRA8 premultiplied/sRGB,
checked shape/length и независимая копия pixels. Owner-thread upload/disposal
проверены новым engine Alloy/OpenGL окном. [UI запись](HISTORY.md#eng2-owned-pixel-image--2026-10-17),
[точный engine scope/evidence](../engine/HISTORY.md#eng2-cpu-frame-viewport--2026-10-17).
UI570/570 Debug/Release; два native engine viewport runs (Debug apphost/published
Release) с actual GL pixels и cleanup. Full Debug solution1368/1368. Это отдельный
bounded engine proof; package/golden/native RichTextEditor matrix в этом шаге
не повторялись, K3/K7/K8/VRAM/final alpha не закрыты. Следующий общий этап ENG3.

Отдельный [план улучшений RichTextEditor](RICH_TEXT_EDITOR_PLAN.md) по решению
пользователя остаётся отложенным; implementation улучшений не начиналась.

Предыдущая UI реализация и запуски — **2026-10-17, RichTextEditor перед ENG1**.
Реализованы immutable document/style/options, editing/selection/clipboard/history
в Argentis и Topten.RichTextKit0.6.170 adapter в Rendering.Skia; raster/OpenGL/Vulkan
используют один layout/painting path. [Контракт PA7a](PLAN.md#pa7a-richtexteditor-перед-eng1--2026-10-17),
[API/options/fonts/binding](RICH_TEXT_EDITOR.md),
[команды/failures/evidence](HISTORY.md#richtexteditor--2026-10-17).

Предыдущие проверки реализации2026-10-17, Windows x64/net10.0/SDK10.0.402: UI suite **563/563 отдельно
Debug и Release**, failed/skipped0;31новый case. Demo: **6/6** Debug/published
Release ×raster/OpenGL/Vulkan с formatting/edit/history/options/cleanup.
Fresh **10nupkgs,36App +4direct processes** проверили rich editor и transitive
Topten/HarfBuzz delivery, fonts/native/analyzer provenance и final fingerprints;
negative control без analyzer — ожидаемый CS0246. Read-only прежний Settings golden
**360/360**, validation включая teardown0errors/0warnings, fixtures unchanged.
Nonincremental Debug solution build: **0errors/1200warnings**; это не full-solution
test pass. Own Core/Cobalt/Enerit/Mithril suites в этом шаге не повторялись.

RichTextEditor: plain clipboard и logical grapheme navigation; IME/accessibility,
full bidi caret affinity, HTML/RTF, lists/tables и long native-memory trend вне scope.
RichTextKit process-wide shaper caches не объявляются очищенными при Dispose.

Предыдущие проверки2026-10-11: fonts/golden/package — в
[истории](HISTORY.md#k2k4-fixed-font-golden--2026-10-11).
K3 physical DPI, NVIDIA K7, K8 real loss, VRAM и final matrix сохраняются.
Driver/Windows settings не менялись; workaround search не возобновлялся.

Область: Argentis, Alloy, Rendering.Skia, Platform.Silk, Alloy.Hosting,
UI tests и consumers. [План](PLAN.md), [история](HISTORY.md), [общий статус](../STATUS.md).

<a id="status-before-planning-revision-2026-11-05"></a>
## Архив STATUS перед ревизией — 2026-11-05

Полный снимок до ревизии очереди после db5ea97. Даты и scope внутри принадлежат прежним работам; это не новые запуски. SHA256 исходного текста: `7601E37CD85431C6F6721E036778C10485443FEBC71F782652C668EDA2A4DE3B`.

<details>
<summary>Прежний STATUS целиком</summary>

# Alloy / Argentis: текущее состояние и точка продолжения

Последняя работа — **2026-11-05, UIA3c native input follow-up**.
Platform.Silk button/wheel input использует последнее ordered cursor event вместо
live cursor query; быстрый drag теперь сохраняет стартовую точку. Pointer events
передают Shift/Ctrl. Шесть новых regression cases проверяют snapshots, wheel и
actual NumberBox drag с четырьмя комбинациями modifiers. Свежие full Alloy
**1101/1101**, Hosting **154/154** каждый Debug/Release; focused6/6 Debug.
Отдельно Editor **1295/1295 D/R**. Четыре native OpenGL runs source Debug/published
Release × standard/Cobalt и embedded/MS DI прошли; Windows linked drag/Esc draft/
Ctrl+Enter/Undo — в двух standard. UI/GPU/handles0, runtime children0.
[Evidence](HISTORY.md#uia3c-native-numeric-2026-11-05).
Открыты physical arrows/modifiers, Esc при удерживаемой кнопке и pointer modifiers;
automation arrows поступают как UiKey.None. Затем group reset/angle units.
Fresh NuGet/Vulkan/device-loss/full-solution gates этим запуском не закрываются.


Предыдущая работа — **2026-11-05, UIA3c numeric step/drag**.
NumberBox opt-in adjustment: typed Int64/Real, ↑/↓, Shift/Ctrl, prefix/marker drag,
capture и terminal outcomes с exact rollback/consumer identity fence. Cleanup при
callback failures, style/hide/readonly/disable/detach проверен; idle timers нет.
Full Alloy **1095/1095 Debug/Release**, Hosting **154/154 D/R**, failed/skipped0;
40новых UI cases. После assertions-only усиления invalid pointer-start final focused
controls **40/40 Debug** прошли. Editor **1295/1295 D/R** отдельно, focused180/180
Debug;24новых Editor cases. Итоговая nonincremental Debug сборка0errors/1555warnings;
full solution tests не выполнялись.11Skia CPU PNG проверены с actual drag/cancel/
linked Apply/Undo; native/GPU/package/physical acceptance отдельно.
[Дизайн-код](DESIGN.md#numeric-gestures), [evidence](HISTORY.md#uia3c-numeric-gestures-2026-11-05).
Следующий конкретный proof — source/published native numeric gesture/cancel smoke;
затем отдельные group reset/angle units. UIA/PA/INF/release gates прежние.


Предыдущая работа — **2026-11-05, UIA3b остальные редакторы и состояния**.
Общий PropertyEditorRow, auto-height bounds RichTextEditor и themed CheckBox
indicator/read-only реализованы. Числа capped120, boolean96 с «Да»/«Нет», строки
автоматически26–78; nullable показывает retained compact placeholder. Цвета и
приоритеты состояний едины с Transform, explicit border overrides сохраняются.
Full Alloy **1055/1055**, Hosting **154/154** Debug/Release прошли;35новых UI cases.
Отдельно Editor **1271/1271** в обеих конфигурациях и focused156/156 Debug;
failed/skipped0. Общая nonincremental Debug сборка0errors/1555warnings, full solution
tests не выполнялись.14CPU-raster PNG проверены, native/GPU/package/physical gates
не повторялись. [Дизайн-код](DESIGN.md), [evidence](HISTORY.md#uia3b-generic-editors-2026-11-05).
Следом числовые gestures/step/linked scale с явным commit/cancel contract;
остальные UIA/PA/INF/hardware/release gates прежние.


Предыдущая работа — **2026-11-05, UIA3 компактные редакторы и цветовые состояния**.
NumberBox/Vector3Editor, inherited ColorRole, Theme palette и IsModified реализованы;
TextBox центрирует текст/выделение/caret по общей строке. Themed border priority:
disabled → error → focus → modified → hover → role; явные local/Style overrides
сохранены вместе с независимыми маркерами и focus ring. [Дизайн-код](DESIGN.md)
подключён из AGENTS и UI-плана. Full Alloy **1020/1020 Debug/Release**, Hosting
**154/154 Debug/Release** прошли, failed/skipped0;44новых UI cases.
Прикладной Transform/diagnostics/history — [ED4g](../engine/EDITOR_PLAN.md#ed4g-compact-transform),
full Editor1256/1256 Debug/Release прошёл отдельно. CPU raster preview проверяет
тёмную/светлую тему, narrow layout и состояния; native/GPU/package/physical acceptance
не повторялась. Далее numeric gestures/step и linked scale с отдельным контрактом;
UIA2/PA/INF/K7/release gates прежние.


Предыдущая связанная работа — **2026-11-04, Editor Window consumer ED4f.3**.
Standard Editor использует EditorMainWindow : Window<EditorViewModel> с одним
nested EditorView; App factories, snapshots, header callback и close/Ready owners
проверены. Embedded View contract сохранён. Собственные full Alloy976/976 и
Hosting154/154 прошли Debug/Release; отдельно full Editor1126/1126 с64новыми cases.
Fresh15packages/headless8/8 и6native workflows (source Debug/published Release/
fresh NuGet Release ×standard/Cobalt и embedded/MS DI) прошли;84children released,
78graceful Vulkan validation0/0, maxLive1, final UI/GPU/handles0; startup12/12.
UIA2d independent Window App delivery подтверждён через fresh Editor consumer.
Временный official layer использован только в текущем OpenGL parent/Vulkan child
profile; прежний plain Window Vulkan UI-presenter run не становится validated.
[Scope/evidence](HISTORY.md#uia2-editor-window-consumer-2026-11-04).
Aether performance baseline10s/5s измерен в [ED6b.2e.4](../engine/EDITOR_PLAN.md#ed6b2e4-observer-performance);
ED6b.2e.4a подтвердил repeated ancestor checks; [ED6b.2e.4b](../engine/EDITOR_PLAN.md#ed6b2e4b-observer-directory-cache)
реализует bounded cache/native pins/final revalidation. Fresh Editor1174/1174
Debug/Release и6/6performance cases прошли; актуальные profiles/следующий шаг —
в engine STATUS/HISTORY. Follow-up [ED6b.2e.4c](../engine/EDITOR_PLAN.md#ed6b2e4c-observer-file-io)
добавляет native file reader/fresh metadata, full Editor1215/1215 Debug/Release
прошли; текущие повторные measurements/profile results принадлежат engine lane.
Последующий [ED6b.2e.4d](../engine/EDITOR_PLAN.md#ed6b2e4d-observer-native-open)
оптимизирует opened metadata/prepared path: Editor1223/1223 Debug/Release,
6performance cases/3profiles проверены, UI/renderer acceptance не расширена.
[ED6b.2e.4e](../engine/EDITOR_PLAN.md#ed6b2e4e-observer-open-batches) добавляет bounded
native open batch: Editor1244/1244 Debug/Release +final focused145/145 D/R,
6cases/3profiles проверены. UI controls/renderer/full GPU checks этим не повторены.
Alloy/Argentis controls и renderer в этих срезах не менялись.
UI/renderer tests этими performance/profile runs не повторены.
PA8c.0/physical/hardware/K7/release и
wider Window backend acceptance сохраняются отдельно.

Предыдущая работа — **2026-11-03, документальная сверка UIA2 и engine consumers**.
Сохранённые результаты Window сопоставлены с source hashes (16files, drift0),
PLAN получил состояния UIA2a–e. Стандартный Editor рекомендован отдельным consumer
[ED4f.3](../engine/EDITOR_PLAN.md#ed4f3-window-root); core/offscreen/HUD остаются без
Window, Player решает это в ENG7b.2. Миграция C# и новые build/test/native runs
в этой сверке не выполнялись. [Выводы](HISTORY.md#uia2-window-сверка-планов-и-consumers--2026-11-03).

Предыдущая code работа — **2026-11-03, UIA2 Window component**. Argentis Window/Window<TData>
предоставляют typed properties/content/style, observed state и borrowed host commands.
HostedUiWindow создаёт root до native allocation, связывает caption/size/close и
сохраняет одну рамку/retained content. Full Alloy976/976, Hosting154/154 и отдельно
Editor1062/1062 прошли Debug/Release, failed/skipped0;94новых component/adapter cases.
Solution Debug --no-restore --no-incremental прошёл;2producer packages проверены.
Native source Debug и published Release: OpenGL/Vulkan +App factory Cobalt/MS DI,
по4/4cases, sessions/hooks0; legacy async-close regression прошла в обеих конфигурациях.
Vulkan validation **не подтверждена**: layer отсутствует, directed attempt завершился
NotSupportedException. Fresh restore ограничен доступом к user NuGet.Config; cached
assets использованы явно. [Контракт/команды/границы](HISTORY.md#uia2-window-component--2026-11-03).
На дату того run следующим UIA2 proof был independent fresh NuGet Window App
consumer; текущий Editor profile выше проверяет этот путь. PA8c.0/physical/
hardware/K7/release gates прежние.

Предыдущая связанная работа — **2026-11-03, ED6b.2e.2–3 retained source status**.
Editor status bar получил отдельные source badge/details через current-owner pull
snapshot в Present/Refresh. Source errors/Changed не заменяют primary runtime/command
status; controls/focus/draft/history/theme сохраняются, worker не обращается к UI.
Общие Alloy/Argentis controls/renderer не менялись. Full Editor1062/1062 Debug/Release
и source/fresh package Release ×standard/Cobalt+embedded/MS DI4/4 прошли;
15packages/headless8/8,4children reaped/released и Vulkan validation0/0.
[Owner contract/checks](../engine/HISTORY.md#ed6b2e23-observer-и-source-ui--2026-11-03).
Следующий шаг — измерить source observer cost на большом local graph; прежние PA8c.0,
physical/hardware/performance/release gates этим срезом не закрыты.

Предыдущая связанная документационная работа — **2026-11-02, ED6b.2e source status contract**.
Для будущего Editor indicator определены owner-thread pull готового snapshot через
Present/Refresh, отдельные source/scene/runtime states и сохранение retained
focus/draft/history без filesystem IO в UI frame. Worker не удерживает View и не
вызывает PropertyChanged из background callbacks. [Contract](../engine/EDITOR_PLAN.md#ed6b2e-контракт-source-watcher-и-stale-build-status--2026-11-02).
Код/renderer/UI не менялись; source watcher/indicator ещё не реализованы, tests/
native/visual checks в этом шаге не запускались. Далее engine descriptor/observer,
затем UI integration; PA8c.0 и прежние physical/hardware/release gates сохраняются.

Предыдущая связанная работа — **2026-11-02, native package interrupts/preflight ED6b.2b.2c.1**.
Source/fresh NuGet Release ×standard/Cobalt и embedded/MS DI52/52cases:36interrupts
и16Start/Replace stale/corrupt package preflights.76Game children reaped/released,
76graceful validation0/0, maxLive1, final UI/GPU/handles0;4recoveries только
Restore+Cancel. Fresh15packages/headless8/8,2743hashes без drift. Родительский
document/history/selection сохранён; failed preflight не запускает child/checkpoint,
новый Build затем успешен с selected package DLL. Только acceptance harness/docs;
production UI/runtime API, unit/Alloy/Hosting/full solution и ordinary Workflow
не менялись/не повторялись. Скриншоты не создавались; visual acceptance не заявляется.
[Scope/evidence](../engine/HISTORY.md#ed6b2b2c1-native-package-interrupts-и-preflight--2026-11-02).
Далее engine source watcher/stale Build status; PA8c.0 и прежние gates сохраняются.

Предыдущая связанная работа — **2026-11-02, captured managed packages ED6b.2b.2c**.
Published source/fresh NuGet Release ×standard/Cobalt и embedded/MS DI4/4ordinary
Workflow с Game.Shared +locked Game.Packaged:56children reaped/released,52graceful
validation0/0,20Game с private DLL только из selected artifact; maxLive1, final UI/GPU/
handles0. Verified reuse/paused Replace/compiler failure/rollback и parent document
сохранены. Fresh15packages/headless8/8,2059hash checks без drift;2final PNG просмотрены.
Final package33/full Editor978 прошли Debug/Release; scoped293до последнего nuspec
guard отдельно отмечены в истории. UI/renderer API и production native paths не
менялись; Alloy/Hosting/full solution и physical/hardware/release gates не повторялись.
[Scope/commands/evidence](../engine/HISTORY.md#ed6b2b2c-captured-managed-packages--2026-11-02).
Далее directed native package interrupts/stale archive; PA8c.0 и прежние gates сохраняются.

Предыдущая связанная работа — **2026-11-02, native graph interrupts ED6b.2b.2b.1**.
Source/fresh NuGet published Release standard/Cobalt +embedded/MS DI36/36cases,
52Game children reaped/released,52graceful validation0/0, maxLive1, final UI/GPU/handles0.
Dependency SDK/graph verify/restore прерваны Cancel/Stop/Exit, parent state сохранён;
late/recovery child после Stop/Exit нет. Fresh15packages/headless8/8,2735hashes без drift.
Изменён acceptance harness; production UI/renderer API, unit/Alloy/Hosting/full solution
и ordinary Workflow matrix не менялись/не повторялись.
[Scope/evidence](../engine/HISTORY.md#ed6b2b2b1-native-graph-interrupts--2026-11-02).
Далее engine locked managed package closure; PA8c.0 и прежние physical/hardware/popup/
drain/release gates сохраняются. Предыдущие262/971 и graph workflow — в HISTORY.

Предыдущая связанная работа — **2026-11-01, code Replace ED6b.2d**.
Published source/NuGet standard/Cobalt +embedded/MS DI4/4workflows:56children reaped/
released,52graceful Vulkan validation0errors/0warnings, final UI/GPU/handles0;8new PNG
просмотрены. Replace/compile failure/rollback сохраняют parent state и runtime mode.
Fresh15packages/headless8/8; scoped Aether82/82+full Editor957/957 Debug/Release. Общие UI/renderer
APIs и Alloy/Hosting suites не менялись/не повторялись; full suites прежние.
Дальнейший directed native Cancel/Stop/exit внутри Replace принадлежит engine плану.
[Evidence/границы](../engine/HISTORY.md#ed6b2d-document-aware-code-replace--2026-11-01).
PA8c.0, physical/K3/K7/K8/VRAM, historical popup/drain и final alpha открыты.

Предыдущая связанная работа — **2026-10-31, Editor ED6b.2b.2a preparation freeze**.
Scene Start включает supported declarative Windows graph capture до SDK evaluation.
Общие UI/renderer APIs не менялись; Aether1704/Editor943 Debug/Release, failed/skipped0.
Alloy/Hosting suites не повторены; [контракт/findings](../engine/HISTORY.md#ed6b2b2a-declarative-preparation-closure--2026-10-31).
Fresh15packages/headless8/8, exit0, без window/GPU. Native Scene Start preparation
workflow этим headless lane не подтверждается.
Consumer acceptance нового профиля, physical/K3/K7/K8/VRAM и historical popup/drain
остаются отдельными. Собственная UI quality ветка начинается с PA8c.0.

Предыдущая связанная работа — **2026-10-31, Editor ED6b.2b.1 captured compiler inputs**.
Scene actions используют C# byte capture; общий UI API/renderer не менялся.
Editor943/Aether1683 отдельно Debug/Release, failed/skipped0. Fresh15packages/headless8;
published source/NuGet standard/Cobalt +embedded/MS DI4/4workflows:44children/40graceful
validation0/0, UI/GPU/handles0;4PNG просмотрены. Captured fingerprints стабильны,
188files/42105392bytes на compile, staging очищен до Start.
[Scope/commands/границы](../engine/HISTORY.md#ed6b2b1-захваченная-c-компиляция--2026-10-31).
Alloy/Hosting suites не повторялись; historical Preview popup/output-drain causes остаются
открытыми. Далее ED6b.2b.2 preparation closure; собственная UI quality ветка — PA8c.0.

Предыдущее планирование — **2026-10-31, PA8c качество рендеринга и текста**.
Добавлены этапы baseline → text AA/hinting → DPI/геометрия → font metrics/shaping/
fallback → image/color/alpha composition → performance → visual/package acceptance.
[Подробный план и критерии](PLAN.md#pa8c-качество-рендеринга-и-текста--2026-10-31).
Это документация: код и build/test/native проверки в этом шаге не выполнялись.
При возвращении к ветке первый шаг — PA8c.0; общий приоритет ED6b сохраняется.

Предыдущая реализация — **2026-10-31, UIA1e Bindable → ViewModel**.
Argentis содержит общую реализацию INotifyPropertyChanged с SetProperty/OnPropertyChanged.
Editor ViewModels и settings sample переиспользуют её; guards, dependent notifications
и cleanup сохранены. UI919/919 и Editor923/923 Debug/Release, failed/skipped0;
10новых direct/binding cases. [Команды/границы](HISTORY.md#uia1e-bindable-и-viewmodel--2026-10-31).
Hosting/Aether/другие suites, package/native/physical checks в этом шаге не запускались.
Следующий consumer — прежний ED6b; physical/release gates остаются открытыми.

Предыдущая связанная работа — **2026-10-31, Editor ED1b.2 project picker consumer**.
Использует существующие Menu/TextBox/View/Data/Style и retained path tools; scene/project/
save drafts разделены, focus/theme/command identity сохраняются. Header coalesce-ит
refresh без задержки Run enabled state. UI library/provider API не менялись.
Editor923/923 Debug/Release, failed/skipped0; Aether1631 проверен отдельно, Alloy/Hosting
suites в этом шаге не повторялись. [Scope/evidence](HISTORY.md#editor-ed1b2-project-picker-consumer--2026-10-31).
Published source/fresh NuGet standard/Cobalt +embedded/MS DI4/4workflows прошли:
14PNG просмотрены,32children reaped/released,28graceful validation0/0, UI/GPU/handles0.
Далее ED6b consumer; OS picker/recents, physical/DPI/device/K3/K7/K8/VRAM/final alpha
остаются отдельными.

Предыдущая работа — **2026-10-31, MenuPopup и ED4c.3 context commands**.
Общий bounded popup использует MenuAction/MenuItem/IUiCommand и OverlayHost ownership,
поддерживает navigation/Tab/disabled rows и dismiss-before-execute; Escape сохраняет focus
context trigger при expanded menu bar. Shift+F10 оставлен
context consumers; plain F10 прежний. Editor добавил semantic action row/search/context
menu и согласованную retained items/selection projection без feedback reset.
Alloy909/Hosting117/Editor883 отдельно Debug/Release, failed/skipped0. Final source/fresh
NuGet published standard/Cobalt workflows2/2,4PNG просмотрены, UI/GPU/handles0,
12graceful validation0/0. [Scope/evidence](HISTORY.md#pa4c-menupopup-и-ed4c3--2026-10-31).
Далее project/workflow consumer; физические input/DPI, nested/scrolling menu,
accessibility, device-loss/K3/K7/K8/VRAM/final alpha остаются отдельными.

Предыдущая работа — **2026-10-31, PA4c reorder и inline rename consumer ED4c.2**.
TreeView с optional ReorderEnabled запрашивает sibling Before/After по краям строки
и Ctrl+↑/↓; source items меняет consumer. Element.FocusChanged позволяет отменять
retained TextBox draft при transfer/FocusLost/detach. UiSession отменяет input до
закрытия dispatcher, затем отменяет pending work и освобождает дерево.
Alloy900/Hosting117/Editor866 отдельно Debug/Release, failed/skipped0.
[Audit/8TRX](../../TestResults/HierarchyMetadata-ED4c2-20261031-1/verification.json).
Final published source/fresh NuGet standard/Cobalt workflows2/2:4PNG просмотрены,
hint использует Up/Down вместо отсутствующих glyphs; UI/GPU/handles0,12validation0/0.
[Приёмка](../engine/HISTORY.md#ed4c2-имена-и-порядок-сущностей--2026-10-31).
Далее ED4c.3 у engine; multiselect/typeahead/drag autoscroll/virtualization и прежние
physical/device loss/K3/K7/K8/VRAM/final alpha gates остаются открытыми.

Предыдущая работа — **2026-10-31, INF5 cached device observation для Editor ED8a.2**.
Optional IUiRenderDiagnostics/UiRenderDeviceInfo передаёт host-captured device value
из OpenGL/Vulkan targets в surfaces; getter не делает native queries/waits. Model
получает только строки. Existing interfaces/constructors/ownership сохранены.
Alloy893/Hosting117/Editor847 отдельно Debug/Release, failed/skipped0. Source и
fresh NuGet published standard/Cobalt окна проверили actual OpenGL UI device и
Vulkan child report после crash;4PNG просмотрены,12graceful validation0/0, cleanup0.
[Контракт/границы](HISTORY.md#inf5-cached-device-observation-для-editor--2026-10-31).
Vulkan UI metadata/native extended backend/provider matrix, physical input/device
loss/K3/K7/K8/VRAM не проверялись этим срезом; INF5 и release частичны. Далее ED4c.2
у engine. Общие controls/layout не менялись.

Предыдущая связанная работа — **2026-10-30, Editor ED8a.1 report consumer**.
Typed retained View/Data/style использует существующие CheckBox/Button/UiSession,
показывает text/history policy и cancel. Model получает только value snapshot
backend/viewport; View заимствует UI session и снимает актуальные значения перед
export. Paused-follow initial observation исправлен, resize/scale regression есть.
Editor842/842 отдельно Debug/Release и published Release/Cobalt native Skia raster
с2просмотренными PNG прошли. [Evidence](../engine/HISTORY.md#ed8a1-архив-и-управляемый-экспорт--2026-10-30).
Общие UI APIs/renderer не менялись; UI/Hosting suites, окно/GPU и physical/K3/K7/K8/
VRAM не повторялись. Далее ED8a.2 window/game acceptance у engine, затем rename/reorder.

Предыдущая связанная работа — **2026-10-30, Editor compiler diagnostics consumer**.
Compiler mode использует существующие TreeView/RichTextEditor/Button и scoped
View/Data/style; новые общие UI APIs/renderer не добавлены. LF normalization
исправляет недопустимый CRLF в details. Editor833/833 Debug/Release, Cobalt/MS DI
hook route и SourceDebug/Cobalt/native Skia raster consumer с3просмотренными PNG
прошли; source failure→navigation→theme→successful retry и View/App cleanup.
[Evidence и ограничения](../engine/HISTORY.md#ed6a3-compiler-diagnostics-и-source-navigation--2026-10-30).
UI/Hosting suites, окно/GPU/published/package/physical/K3/K7/K8/VRAM не повторялись.
Далее полный ED8a и scoped window/published acceptance у engine, затем rename/reorder.

Предыдущая работа — **2026-10-29, ED6a.2 consumer и INF3 dirty-frame fix**.
Raw stdout/stderr/health остаются typed Editor View/Data/style consumer существующих
controls. Native mode cycle выявил presentation после Update с NeedsRender=true:
selection reveal меняет scroll при Arrange. UiFramePump сохраняет request и ждёт
следующего bounded tick; strict output guards/cadence/FIFO budget прежние.
Hosting117/117 Debug/Release, RED3→GREEN3; Editor823/823 Debug/Release.
Native SourceDebug/standard/Cobalt прошёл всю цепочку с4diagnostics PNG, raw stdout
534chars упавшей generation, empty stderr как available capture и parent health;
6graceful Vulkan reports0/0, UI/GPU/handles0. [Finding и scope](HISTORY.md#inf3-dirty-frame-после-update--2026-10-29).
Core387/Aether1556 проверены отдельно; UI893/full solution/packages/physical gates
не повторялись. Далее compiler navigation/full report у engine.

Предыдущая consumer-работа — **2026-10-29, ED6a structured diagnostics console**.
Editor использует существующие TreeView/ScrollViewer/RichTextEditor, typed
View/Data/style/IFactory; общие UI APIs и renderer не менялись. Editor808/808
Debug/Release; один SourceDebug/standard window/Cobalt native workflow проверяет
live child history, filter/group/inspect/reopen/partial export, actual OpenGL screenshot,
dirty document и cleanup. Visual QA исправила console-local padding полей и видимость
repeat counter. [Точный scope](../engine/HISTORY.md#ed6a-structured-console-и-первый-partial-export--2026-10-29).
UI893/Hosting114, package/published/provider matrix и hardware gates заново не
запускались. Далее ED6a.2 raw/health и compiler navigation/full report у engine.
Historical file-worker exact cause attribution сохранён отдельно у Core.

Предыдущая работа — **2026-10-29, native Editor consumers и Hosting callback fix**.
RegisterWindow захватывает borrowed IAppLifetime до startup: cleanup не делает
Resolve во время Dispose контейнера. Native cancellation RED → GREEN;
текущий полный Hosting114/114 и Editor763/763 отдельно Debug/Release, failed/skipped0.
24/24native cases проверили standard window/Cobalt и embedded View/MS DI в source
Debug/published Release и NuGet Debug/published Release. Actual extended native/
NotoSans loading, UI/GPU pixels/Theme/retained fields, View detach/recreate,
startup/close failure и owned child crash/recovery прошли; UI sessions0 после Dispose.
48graceful producer reports: core/sync validation0/0, native surfaces/slots/devices/
handles released.8killed children не включены в48; K3/K7/K8/physical/VRAM не закрыты.
[Scope и история](HISTORY.md#arch2e3-native-consumers-и-lifetime-callback--2026-10-29),
[audit/40PNG/loaded package hashes](../../TestResults/ARCH2e3-20261029-9/audit.json).
Fresh15packages/headless8/8 проверены отдельно. UI893/Aether1543/full solution
в этом шаге не перезапускались; Skia raw Vulkan copy proof ниже сохраняет дату28октября.
ARCH2e.3 native profile проверен; e.4 output drain остаётся у engine; ближайший Editor
consumer — ED6a/ED8a console/export. Общие UI и hardware/INF/PA gates прежние.

Предыдущая работа — **2026-10-29, планирование Runtime HUD на Alloy/Argentis**.
[UI integration boundaries](PLAN.md#runtime-hud-aether--2026-10-29) связаны с
[ENG5c.4](../engine/PLAN.md#eng5c4-runtime-hud-поверх-alloyargentis--2026-10-29):
HUD tree/session в Runtime, game + UI до frame export/present, existing external
host и owner-thread factory route, input arbitration и pause UI при frozen game.
Детальный game/Player checklist остаётся у engine; новые UI APIs не назначены.
Изменены только планы/статусы, build/tests/GPU/packages не запускались; Skia proof
ниже сохраняет дату28октября. Ближайший ARCH2e и hardware/GUI gates прежние.

Предыдущая работа — **2026-10-28, SkiaSharp4.154.0 и пересборка native interop**.
Managed/native версия обновлена согласованно, DLL/build.json и SourcePins заменены;
новый upstream больше не требует depot_tools, recipe учитывает .gitmodules.
C ABI v1/48bytes, extension source и ownership прежние. Raster smoke исправлен:
interface alias используется для Create, concrete registration — для registry inspection.

Source Debug/published Release прошли ABI,18VkImage readbacks,36GPU compositions
и12Skia compositions в каждом profile; core/sync validation0errors/0warnings после
teardown. Raster App/MS DI и raster/OpenGL/Vulkan comparison также прошли обе;
старый native153.x и stock154.x без exports отвергаются expected exit2.
Текущие tests: **UI893/893, Hosting114/114, Editor763/763 отдельно Debug/Release**,
6TRX/3540passed/failed0/skipped0. Solution nonincremental Debug build0errors/1541warnings.
Renderer Release nupkg содержит новую DLL с совпавшим hash и SkiaSharp4.154.0 dependency.
[Причины, exact commands, failures и evidence](HISTORY.md#skiasharp-41540-и-vulkan-interop--2026-10-28).

GPU: RTX5070Ti/driver32.0.16.2101, Windows26300/SDK10.0.403, локальный validation1.4.363.
Этот targeted проход выполнен по новому запросу; Editor GUI/WSI/K7/physical/VRAM,
golden/performance и independent NuGet не повторены. Полная ARCH2d/e native
acceptance остаётся открытой, следующий доступный этап — ARCH2e.1/2. Legacy manual
OpenGL App/raw-host/SettingsHud probes ещё имеют alias downcasts; их полный workflow
не считается проверенным новым backend comparison.

Последняя связанная сверка — **2026-10-28, рабочий diff и планы Aether**.
ARCH2d hosts/resources проверены в resource/headless scope; следующий доступный
шаг — [ARCH2e.1/2 independent NuGet](../engine/PLAN.md#arch2e-независимый-nuget-consumer--декомпозиция-2026-10-28).
GUI/native acceptance ARCH2d/e остаётся открытой, GPU runs отложены после BSOD.
UI code/API и критерии K/PA/INF не менялись. В этой сверке build/tests/native/
package/performance runs не выполнялись; результаты ниже сохраняют свои даты.

Связанная проверка — **2026-10-28, ARCH2d engine consumer**.
Тонкие examples и доставка font/OFL/managed styles/themes/shaders/native files
проверены source Debug/published Release без окна/GPU; Editor763/763 Debug/Release.
Код/API UI не менялись, собственные UI suites не повторены. Fonts не загружаются
из AlloyTest; native payload ownership остаётся у renderer/platform.
[Точный scope и следующая NuGet проверка](../engine/STATUS.md).
GUI/GPU acceptance отложена после BSOD; прежние K/PA/INF/hardware gates сохранены.

Связанная сверка планов — **2026-10-27, документация**.
ARCH2a–c реализованы; ARCH2d hosts/resources начат, его acceptance не завершена.
Текущие очередь и пауза GPU runs после BSOD — в [engine STATUS](../engine/STATUS.md).
Код и API UI не менялись; build/tests/native/package/performance проверки в этой сверке не запускались.

Последняя связанная работа — **2026-10-27, ARCH2b Editor library/App integration**.
Editor стал library/packable module; UseAetherEditorWindow использует прежний
Alloy.Hosting API, reusable View создаётся parent-owned factory. Executable
consumer — ManualTests/AetherEditorHost. Общие UI capabilities остаются здесь,
оставшийся runtime/assets/package transition и подробные критерии — в
[ARCH2](../engine/PLAN.md#arch2-aether-и-editor-как-пакеты--2026-10-27).
UI library API/code не менялись; текущие Editor763/Aether1347 Debug/Release и
native consumer workflows принадлежат engine scope. Собственные UI suites этим
шагом не повторены. Functional native GPU runs без Vulkan validation:
ErrorLayerNotPresent сохранён как неуспешная попытка; прежние K/PA/INF и hardware
blockers сохраняются. На дату ARCH2b следующим consumer шагом был ARCH2c explicit runtime;
UI rename/reorder и physical acceptance остаются в своей очереди.

Предыдущая реализация и проверка — **2026-10-25, PA8b.4 системный акцент границы / ED4f.2**.
Опциональный IWindowSystemColors передаёт cached accent в WindowFrame; Windows
читает UISettings3 через transient owned HSTRING/COM/apartment и обновляет cache
вне WndProc по color/theme/settings notifications. UseSystemAccentBorder opt-in:
accent → Theme.Border fallback, RGB60% inactive за160мс; style/local имеет приоритет.
7новых UI/8Hosting cases, narrow67/67. Related UI893/Hosting114/Editor741 Debug/Release:
3496passed/0failed/0skipped. Nonincremental Debug solution build0errors/1532warnings.
12native source Debug/published Release cases,206PNG/16reaped children,
validation0/0 и zero owned UI/GPU/mappings; actual border pixels/PNG проверены.
[Проверки и границы](HISTORY.md#pa8b4-системный-акцент-границы--2026-10-25).
Evidence: TestResults/AccentBorder-20261024/verification.json. Aether/full solution
tests/packages/physical/performance/VRAM/final alpha не повторены; реальные Windows
personalization settings не менялись. Прежние gates и очередь ED4c.2 → ED4c.3 остаются.

Предыдущая работа — **2026-10-24, ED4e group opacity и panel material**.
Argentis Element.Opacity/UiProperties.Opacity0..1 — render-only; optional
IOpacityDrawingContext применяет alpha ко всему subtree. Skia SaveLayer/Restore
балансируются, unsupported backend рисует fractional opacity opaque, zero не рисует.
Theme.PanelBackdrop отделён от menu; Editor использует content-height островки
над full viewport, shadow/fade/slide и прежний OverlayHost выше панелей.
67новыхcases (UI41/Editor26), narrow103/103. Related UI842/Hosting98/Editor699
Debug/Release =1639/configuration,3278всего,failed/skipped0; nonincremental Debug
solution build0errors/1532warnings.12native cases/158PNG/16reaped children,
validation0/0 и zero owned UI/GPU/mappings; итоговые PNG просмотрены.
[Проверки и границы](HISTORY.md#pa8b1-group-opacity-и-островки-editor--2026-10-24).
Evidence: TestResults/Islands-20261024/verification.json. Aether/full solution tests,
packages/physical/performance/VRAM/final alpha не повторены, прежние gates открыты.

Предыдущая работа — **2026-10-24, ED4d.1 icon actions и conditional inspector**.
Argentis UiSymbol расширен Add/Delete с сохранением прежних enum values.
Editor использует IconButton26/reset24, semantic names и общий OverlayHost для
Tooltip500мс/disabled/focus/opaque-theme/lifecycle; пустая колонка не резервируется.
Текущие UI801/Hosting98/Editor673 Debug/Release =1572/configuration,3144всего,
failed/skipped0;25новыхEditorcases, narrow181/181. Nonincremental Debug solution
build0errors/1532warnings;12native cases/152PNG/16reaped children,validation0/0
и zero owned UI/GPU/mappings. Финальные Dark/Light/hidden/Tooltip PNG просмотрены.
[Проверки и границы](HISTORY.md#ed4d1-иконки-и-условный-inspector--2026-10-24).
Evidence: TestResults/InspectorChrome-20261024/verification.json. Aether/full solution
tests/packages/physical/performance/final alpha не повторены; прежние gates открыты.
Далее consumer ED4c.2 names/order; создание — ED4c.3.

Предыдущая работа — **2026-10-24, ED4d Inspector consumer существующих controls**.
Retained schema-driven View/Data/Style использует CheckBox/TextBox/RichTextEditor,
ScrollViewer и typed dynamic roles. Generic UI contracts не расширялись; изменения
документа/компонентов остаются в Aether. Responsive scalar rows и null label,
two-way bindings, multiline shortcuts, theme/focus retention и parent ownership проверены.
Текущие UI801/Hosting98/Editor648 Debug/Release,failed/skipped0; Aether1142 отдельно:
2689/configuration,5378всего.163новых engine/editor cases. Nonincremental Debug
solution build0errors/1532warnings;12native source/published cases,146PNG/
16reaped children,validation0/0 и zero owned UI/GPU/mappings. Финальные PNG просмотрены.
[Проверки и границы](HISTORY.md#ed4d-inspector-consumer--2026-10-24).
Evidence: TestResults/Inspector-20261024/verification.json. Следующий consumer —
ED4c.2 names/order. Full solution tests/packages/physical/performance/final alpha
не повторены; прежние hardware/quality gates остаются открытыми.

Предыдущая работа — **2026-10-24, PA4c TreeView и ED4c.1**.
Общий TreeView/ITreeView: frozen forest до4096items, geometric icons, retained
expansion/selection, keyboard/reveal, clipped drawing и parent move requests.
Capture отменяется при смене snapshot, Esc/FocusLost/disable/detach; предметные
данные меняет consumer через общий authoring API. Editor использует отдельный
View/Data/Style и App/Cobalt factory; root style не обходит nested View.
UI801/Hosting98/Editor577 Debug/Release,failed/skipped0; Aether1050 отдельно,
всего2526/configuration.130новых cases включая41TreeView/47Editor/42engine.
Nonincremental Debug solution build0errors/1532warnings.10native source/published
cases,118PNG/14reaped children,validation0/0 и zero owned UI/GPU/mappings.
[Контракт](PLAN.md#pa4c-treeview--начат-2026-10-24),
[проверки и границы](HISTORY.md#pa4c-treeview-и-ed4c1--2026-10-24).
Evidence: TestResults/Hierarchy-20261024/verification.json. Следующий consumer —
rename/reorder ED4c.2 после persistent engine metadata. Full solution tests/packages/
physical/performance/final alpha не повторены; прежние hardware/quality gates открыты.

Предыдущая работа — **2026-10-24, PA4b выравнивание StatusBar по нижнему краю**.
WindowFrame больше не выделяет нижнюю строку16 под resize grip: виджет лежит
поверх правого нижнего угла content. StatusBar28 доходит до внутреннего бордера,
справа24 защищают actions; measure/arrange и maximize/restore согласованы.
Narrow57/57; текущие UI760/Hosting98/Editor530 Debug/Release =1388/configuration,
failed/skipped0.2native empty cases source Debug/published Release,20PNG,
zero owned UI/GPU/mappings; Dark/Light PNG просмотрены.
[Проверки и границы](HISTORY.md#pa4b-выравнивание-statusbar-по-нижней-границе--2026-10-24).
Evidence: TestResults/StatusBarAlignment-20261024/verification.json.
Full solution/headless/игровые native profiles/physical input не повторены;
прежние межмодульные failures открыты, далее create/delete consumer.

Предыдущая работа — **2026-10-24, PA4b компактный StatusBar и ED4b Editor**.
Общий StatusBar/IStatusBar сохраняет child bindings/ownership, скрывает secondary
slots по приоритету, исключает их из input/Tab и возвращает focus на details.
Editor:28/12/14/24logical, semantic icons/status/cancel, entity count, details и
Edit Preview popup над footer; прежние inspector preview controls скрыты.
Typed View/Data/Style, App/Cobalt/IFactory, оба DI providers и cleanup проверены.

80новых cases; текущие UI759/Hosting98/Editor527 Debug/Release =1384/configuration,
failed/skipped0,6TRX. Nonincremental Debug solution build:0errors/1532warnings.
Source Debug/published Release вне repo:6native empty/legacy/Transform cases,
68PNG/12reaped children,validation0/0 и zero UI/mapping/GPU ownership.
Dark/Light/details/Preview/Transform PNG просмотрены. Evidence:
TestResults/StatusBar-20261024/verification.json;
[контракт](PLAN.md#pa4b-statusbar--2026-10-24),
[точные тесты и границы](HISTORY.md#pa4b-statusbar-и-ed4b-editor--2026-10-24).
Full solution tests/Aether/headless/packages/physical/performance/final alpha
не повторены; прежние CPU receiver/Mithril fixture failures открыты.
Далее create/delete consumer; новые базовые prerequisites не добавлены.

Предыдущая работа — **2026-10-24, PA8b матовые поверхности и dropdown Editor**.
BackdropMaterial/Element.Backdrop/typed styles/Fluent и optional renderer capability
реализованы. Skia размывает предыдущий paint текущего frame, затем накладывает tint;
foreground остаётся чётким. Capture ограничен clip+halo/surface, ресурсы draw-local,
новых idle кадров нет. MenuBackdrop Dark/Light/null и opaque fallback подключены.
Rasters scale1/1.5/2, alpha/clip/paint order/fresh frame/fallback/theme retention
проверены. Текущие UI739/Hosting98/Editor467 Debug/Release =1304/configuration,
16новыхcases,failed/skipped0. Narrow44/44;4native source Debug/published Release
cases вне repo,28PNG/4reaped children, validation0/0 и zero owned UI/GPU/mappings.
Финальные File/View screenshots просмотрены. Evidence:
TestResults/Backdrop-20261024/verification.json;
[контракт](PLAN.md#pa8b-матовые-поверхности--2026-10-24),
[точные тесты и границы](HISTORY.md#pa8b-матовые-поверхности--2026-10-24).
Vulkan adapter компилируется с общим кодом; native Vulkan/HUD effect matrix,
performance/VRAM/physical/final alpha не повторены. Full solution/Aether/headless
не запускались; прежние CPU receiver/Mithril fixture issues открыты. Далее
create/delete consumer; OS window backdrop/effect graph/cache отдельно.

Предыдущая работа — **2026-10-24, знак TrueMoon и анимированная кнопка меню ED4a**.
MenuBar поворачивает точки ⋮→⋯ на общем reveal; click/Enter/Space после раскрытия
открывает первую группу, повторный click закрывает. Esc/Tab/outside/FocusLost/
detach отменяют pending open. Hover и F10 сохраняют выбор headings; hit bounds
неподвижны, idle кадры прекращаются. Геометрический UiSymbol.TrueMoon с прозрачным
вырезом используется в fixed brand части Editor View/Style.

Текущие UI723/Hosting98/Editor467 Debug/Release =1288/configuration,13новыхcases,
failed/skipped0. Source Debug/published Release вне repo:4native cases,28PNG,
4reaped children, validation0/0 и UI sessions/mappings/GPU resources/handles0.
Финальные collapsed/File screenshots просмотрены. Evidence:
TestResults/HeaderBrand-20261024/verification.json;
[контракт](PLAN.md#pa3apa4apa8b-меню-и-компактный-анимированный-заголовок--2026-10-23),
[точные проверки](../engine/HISTORY.md#ed4a-знак-truemoon-и-анимированное-раскрытие--2026-10-24).
Full solution/headless/остальные native profiles в этом уточнении не повторялись;
прежние CPU receiver/Mithril fixture failures не объявлены исправленными.
Далее capabilities для create/delete consumer; modal stack/long-menu scroll,
packages/HUD/physical/golden/performance/loss/VRAM/final alpha остаются открытыми.

Предыдущая работа — **2026-10-23, PA3a/PA4a/PA8b и ED4a menu/header**.
Общие IMenu/MenuBar/MenuItem, IUiCommand, OverlayHost и frame-driven reversible
ScalarTransition реализованы; default title header hook сохраняет native actions
и region metadata. Owner-thread clock/input observers, idle/detach/dispose,
focus/disabled/tooltip/theme/keyboard и типизированные DI factories проверены.
UI712/Hosting98/Editor465 Debug/Release =1275related/configuration,105новыхcases.
Source Debug/published Release:10native/header workflows,64PNG/12reaped children,
validation0/0 и zero UI/mapping/GPU ownership.10headless cases отдельно.
Последний full Debug3048/3049 с Mithril ready-file fixture failure; Release3049/3049.
Ранний CPU FrameReceiver null также записан отдельно; общий green не заявлен.
[Контракт](PLAN.md#pa3apa4apa8b-меню-и-компактный-анимированный-заголовок--2026-10-23),
[точные проверки/failures/границы](../engine/HISTORY.md#ed4a-компактный-заголовок-и-меню--2026-10-23).
Далее UI capabilities добавлять по следующему authoring consumer create/delete;
modal stack/long-menu scroll, packages/HUD/physical/golden/performance/loss/VRAM/
final alpha остаются открытыми.

Предыдущая интеграционная проверка — **2026-10-23, ED3a Transform/history/preview UI Editor**.
Nested Transform View/Data/Style, stable two-way numeric drafts, field validation,
shortcuts и scoped compact-input padding подключены без новых UI-library APIs.
Theme/refresh/commit сохраняют поля/focus/selection; stable Refresh не создаёт лишних
notifications. App/Cobalt/IFactory и Microsoft DI ownership проверены.
66новых cases; full2944/configuration Debug/Release,10TRX/failed0/skipped0,
включая UI661/Hosting85/Editor424. Source Debug/published Release: Transform workflow
по3PNG/4reaped preview children; actual revision/pixel checks, Save/reopen, validation0/0
и UI sessions/mappings/GPU resources/handles0. PNG обеих deliveries просмотрены.
Прежние empty/project/legacy/documents workflows повторены; текущий общий native
scope —10cases/24PNG/12reaped children. Headless scene/SDK10cases отдельно.
[Exact evidence](../engine/HISTORY.md#ed3a-transformhistorypreview-в-ui--2026-10-23).
Далее минимальные create/delete общего authoring API и их UI commands. Fresh packages/
golden/RTE/full performance/physical UI/K3/K7/K8/VRAM/final alpha не повторены.

Предыдущая интеграционная проверка — **2026-10-23, ED2b document UI Editor**.
Nested View/Data/Style + typed DI factories подключают path/actions/dirty/errors и
inline Save/Discard/Cancel. Общие UI-library APIs и PA3 overlay runtime не менялись.
Owner-thread notifications, stable tree/path/focus/style, detach/dispose и оба DI
providers проверены; readonly authoring properties не используют legacy64 projection.
74новых cases; full2878/configuration Debug/Release,10TRX/failed0/skipped0,
включая UI661/Hosting85/Editor358. Source Debug/published Release:8native cases/
18PNG/4reaped children; documents по19actions/4PNG/5saved files, legacy по8commands/
3PNG/2children. Validation0/0, UI sessions/mappings/GPU resources/handles0.
10headless scene/SDK cases отдельно. [Exact evidence](../engine/HISTORY.md#ed2b-документы-в-обычном-ui--2026-10-23).
Следом Transform inspector/Undo/Redo/preview. Fresh packages/golden/RTE/full
performance/physical UI/K3/K7/K8/VRAM/final alpha не повторены.

Предыдущая интеграционная проверка — **2026-10-23, ED2a document/persistence Editor**.
Общие UI APIs прежние. Bootstrap подключает document factories; window Close
сначала разрешает document policy, затем drains runtime commands. Normal UI пока
не вызывает Load/Save/edit APIs. Source Debug/published Release empty/project/
legacy:6native cases/10PNG/4reaped children, Vulkan0/0, UI sessions/mappings/GPU
resources/handles0. Full2804/configuration Debug/Release,10TRX/failed0/skipped0,
включая UI661/Hosting85/Editor284;10headless scene/SDK cases отдельно.
[Evidence/границы](../engine/HISTORY.md#ed2a-документ-сцены-и-persistence--2026-10-23).
Далее document UI commands/Save-Discard-Cancel, затем Transform/Undo/preview.
Fresh packages/golden/RTE/full performance/physical UI/K3/K7/K8/VRAM/final alpha
не повторялись. Общие controls/layout/input остаются в UI плане.

Предыдущая интеграционная проверка — **2026-10-23, ED1a project/session Editor**.
Общие UI APIs не менялись. Normal launch без demo, explicit .aetherproj и legacy
game workflow проверены в Debug/published Release:6native cases/10PNG; workspace
runs без compiler/child, legacy по2reaped children/3PNG, Vulkan0/0.
Все UI/project owners закрыты, mappings/GPU resources/handles/UI sessions0.
Current full2661/configuration Debug/Release включает UI661/Hosting85/Editor141,
failed/skipped0,10TRX/configuration. Published app/project вне repo;4headless SDK
cases проверены отдельно. [Evidence/границы](../engine/HISTORY.md#ed1a-projectsession-и-запуск-вне-repository--2026-10-23).
Scene documents/editable inspector/preview integration ещё нужны; следующий ED2.
Golden/RTE/full performance/physical UI/K3/K7/K8/VRAM/final alpha не повторялись.

Предыдущая интеграционная проверка — **2026-10-23, независимый Edit preview Aether**.
Общие production UI APIs не менялись. Native fixture использует прежний ViewportView:
preview Debug/published Release по6PNG/5reaped children; старый ordinary Editor
workflow по8commands/3PNG/2reaped children. Все4cases validation0/0, zero owned
resources; новый preview ещё не подключён к ordinary Editor UI.
Current full solution2569/2569 Debug/Release включает UI661/Hosting85/Editor49,
failed/skipped0,10TRX/configuration. Engine managed packages проверены отдельно;
новый full UI package/golden/performance/physical acceptance не заявлен.
[Exact evidence, failures и границы](../engine/HISTORY.md#edit-preview-независимый-engine-profile--2026-10-23).
Следом ED1a project/session и documents, затем подключение editable inspector к
готовым authoring/preview APIs; общие controls/input возможности остаются в UI плане.

Предыдущее планирование — **2026-10-23, уточнение порядка UI-зависимостей Editor**.
[ED1–ED8](../engine/EDITOR_PLAN.md) задают прикладные задачи; UI план остаётся
владельцем общих overlays/forms/tree/commands/input/focus и custom controls.
Поддержка первого Transform/preview/Undo/save среза вводится по реальным
потребителям: editable UI подключается после общего authoring API, headless proof
и Edit preview Aether; ED1a идёт параллельно. IPC Editor↔Runtime — Enerit.
Интерфейсы Editor extensions и generic widget capabilities имеют
разные границы; полная замена Element интерфейсным деревом не назначена.
Изменены только документы; build/tests/native/packages не запускались.

Последняя реализация — **2026-10-22, UIA1 View/Data/ViewModel и typed styles**.
Правила AGENTS и Argentis API задают Fluent View<TData>, optional plain Data либо
observable ViewModel и IViewStyle<TView>. Root/typed Part/typed Role scoped rules,
приоритет local/binding→direct Style→view style→Theme→default, replace/remove и
dynamic adopt/orphan реализованы. Nested View — отдельная граница, включая root.
Theme callbacks валидируются до commit/adoption; failures сохраняют прежнее
состояние. Обычные кадры не выполняют style callbacks. Editor использует отдельные
EditorViewModel/EditorViewStyle, explicit bindings и DI factory с constructor rollback.
[Контракт](PLAN.md#uia1-view-dataviewmodel-и-scoped-styles--2026-10-22),
[точные tests/commands/native/packages](HISTORY.md#uia1-view-viewmodel-и-typed-styles--2026-10-22).

Предыдущий UIA1 run: UI661/661, Hosting85/85 и Editor49/49 Debug/Release; full solution2321/2321
в каждой конфигурации,10TRX/failed0/skipped0.28новых cases и assertion/gap review.
Nonincremental Debug build0errors/1520warnings, Release publish exit0. Native
Debug/published Release: каждый8commands/3PNG/2reaped children, validation0/0,
zero owned resources. Fresh14packages/20commands/4Cobalt+DI consumers прошли,
включая фактический typed style API без source references. Packages не публиковались.
Проверки не повторяют полный golden/RTE/performance/hardware/K3/K7/K8/VRAM/final
alpha. DataContext остаётся explicit: его смена не перенаправляет ранее заданные
bindings автоматически. CSS cascade/templates/animations/mass migration отдельно.

Предыдущая интеграция — **2026-10-22, общие фабрики Aether/Hosting**:
Alloy зависит от provider-neutral Contracts; IUiSessionFactory реализует общий
typed factory через UiSessionCreation и сохраняет прежний Create. Hosting добавляет
UsePresentationFactory<TView>, borrowed session facade и non-owning lifecycle
adapters. Owner-thread/root/window/session ownership сохранены. Architectural
allowlist разрешает только Argentis/Contracts/BCL; concrete DI/renderers запрещены.
UI643/643 и Hosting85/85 Debug/Release (+6bridge cases), отдельные Aether.Editor39/39
и full solution2293/configuration прошли. Release publish и native Editor evidence
приведены в [истории](../engine/HISTORY.md#единые-фабрики-и-di--2026-10-22).
Golden/physical UI acceptance, K3/K7/K8/VRAM/final alpha этим не повторены.

Предыдущая работа — **2026-10-22, PA8a дефолтный квадратный стиль**:
Dark/Light semantic tokens, action tones, inside border/focus/error/read-only
markers, square icons/slider/check/progress и интерактивный scrollbar реализованы.
Стандартный WindowFrame подключается через App/Hosting при явном Chrome;
обычные окна сохраняют системную рамку. Native controls/capabilities/active state,
minimize/maximize/restore/Snap/grip и close veto/save/drain проверены.
[API/палитра/галерея](DEFAULT_STYLE.md), [подробный evidence](HISTORY.md#pa8a-дефолтный-квадратный-стиль--2026-10-22).

На этапе PA8a:28новых xUnit cases, UI643/Hosting79; full solution Debug/Release
**2214/configuration**,9TRX/failed0/skipped0. SettingsSquare360full-frame comparisons
Debug/published Release,12gallery PNG synthetic100/150/200%,8default-frame native
cases с validation0/0. Source integration16cases и fresh10packages/36App+4direct
renderer cases прошли. Прежние Settings fixtures сохранены, tolerances не менялись.
PA8a0–2/автоматическая часть PA8a3 выполнены; physical DPI/OS acceptance,
K3/K7/K8/VRAM/final alpha открыты. Aether native/3D/performance matrix этим
UI run не повторялась. Предыдущие подробные сводки перенесены
[в HISTORY](HISTORY.md#сводки-до-pa8a--2026-10-22); старые датированные таблицы ниже
сохраняют свой исторический scope.

## Состояние реализации

| Область | Реализация | Проверки и ограничение |
| --- | --- | --- |
| Независимые слои | Argentis без Alloy/Skia/Silk, Alloy→Argentis, отдельные renderer/platform/Hosting; legacy в Hosting.Compatibility | Разделение2.1a/b проверялось в датированных запусках; legacy window не приравнивается к современному пути |
| Дерево и динамический UI | Ownership, properties, one/two-way bindings, collections, conditional regions, retained focus/selection | Входит в последнюю UI suite; полного keyed tree reconciliation не обещается |
| Session dispatch/lifecycle | Bounded FIFO1024/64, InvokeAsync/cancellation, RequestFrame/wake и explicit overflow/close; INF1 retry cleanup |2026-10-18:UI613/Hosting39 Debug/Release; scheduling/flood/output regressions. Бюджет не прерывает медленный callback |
| Минимальный INF5 | Opt-in fixed-storage snapshots, session/window IDs, lifecycle/queue/phase counters и CPU timings; host output отдельно от Update |2026-10-18 pre-INF3:UI612/Hosting18 Debug/Release и4BDN cases. Эти overhead numbers не перенесены на INF3 source; full INF5/resource projection/Hosting queue впереди |
| INF3 scheduling | Automatic preserves observer polling; OnDemand/Continuous, frame deadline1–240fps, cached expose, suspended work/resume и bounded native polling |2026-10-18:UI613/Hosting39 Debug/Release; GL/GL+GL/Vulkan scheduling, legacy3pairs, external HUD/golden/engine viewport Debug/published Release. Реальный idle CPU/GPU budget не измерен |
| Controls/input/styles | Базовые controls, RichTextEditor/options, focus/capture/keyboard/wheel, themes/density, Win32 clipboard, фабрики4.8 |2026-10-17:UI563/563 Debug/Release; rich editor6native cases и прежний Settings golden; полный OS input scope открыт |
| Rendering/HUD | Raster/OpenGL/Vulkan, borrowed raw-handle HUD, retained composition, failure/recreate, resources reuse, explicit font faces и RichTextKit adapter |2026-10-17: прежний full golden/validation и rich editor smoke прошли Debug/published Release; real loss, long VRAM/lifecycle и итоговая matrix открыты |
| Windows4.9 | Appearance/custom frame/native Snap, native DPI Scale/resize/input/min-max | HWND DPI144/UiScale1.5 проверен; physical100/200%/разные DPI мониторов не проверены |
| Consumers | AlloyTest/AlloyVulkanTest, RichTextEditorTest и независимый AlloyPackageConsumer; native build/buildTransitive delivery, bundled Cobalt analyzer, explicit fonts и packaged README | **2026-10-17:**10nupkgs/36App +4direct renderer processes с rich text, Cobalt/DI/DI без analyzer, Debug/Release ×build/publish. Windows x64/net10.0/framework-dependent без RID; другие deployment modes и final alpha открыты |
| После alpha | PA1–PA10 в UI плане | Запланировано; beta API и расширения не входят в текущий alpha проход |

Наличие реализации не означает итоговую готовность этапа. Подробные изменения и точные commands/configuration находятся в HISTORY; общий solution build не является UI или full-solution test pass.

## Текущие проверки — WSI stages2026-10-10

[Полные результаты и команды](HISTORY.md#wsi-stages-raw-win32-и-driver-screen-dc--2026-10-10). Финальная matrix:по198windows в Debug/published Release (8×24cycles +6cycles с4swapchain repeats); controls без validation/acquire/submit/present, Completed означает только diagnostic completion.

- Capabilities, formats count/data, present-modes: GDI14→14/USER15→15; swapchain stage GDI15→38/USER15→15 в обоих configurations. Queries не воспроизводят GDI trend; handles/private всё ещё меняются и общей stability не доказано.
- Raw Win32/Vulkan без GLFW/production VulkanDevice/Skia: formats GDI5→5, swapchain GDI6→29 за24cycles. Surface-first и device-first дают одинаковый trend; USER2→2, после HWND cleanup census0. По4create/destroy на surface: GDI6→11 за6windows, растёт только при первом create на каждой новой surface/window.
- Native debugger на3raw cycles: GetDC(NULL) из `nvoglv64.dll+0xDE1BCA` в vkCreateSwapchain path;3distinct returned HDC, последующего ReleaseDC/DeleteDC для них в trace нет, GDI6→8. Formats-only negative control: этот callsite0hits/GDI5→5. Это локализованный ICD allocation/lifetime на RTX5070Ti/32.0.16.1742; не verdict для других drivers и не объяснение private/handles growth.
- Raw thread-exit control24cycles в Debug/Release: GDI5→5/USER2→2 после join; не production workaround, прежний WGL/new-thread USER и shared GLFW scheduling contract сохраняются. Второй установленный GPU AMD Radeon Graphics32.0.21043.5001 проверен optional raw vendor selector:по24cycles Debug/Release **AMD GDI5→5, NVIDIA6→29**. AMD raw stability не означает full Skia/presentation/K7 pass; production GPU selection не менялась.
- Production `--hosted-dispatcher --validation` повторён Debug/published Release: GL/GL, Vulkan/Vulkan, mixed pairs, native refresh/command context, cancellation/fault/shutdown/cleanup passed, registry/hooks0 и validation0errors/0warnings. Full240-window resource check, callback/chrome/controlled failure, physical DPI и unit suite не повторялись.

Артефакты ignored `TestResults/AlloyWsi`: финальная matrix/JSON/logs, Debug build/Release publish, raw repro source, CDB scripts/traces, source/binary/driver/tool provenance. Debugger извлечён из Microsoft-signed package локально; system install/settings/driver changes не выполнялись. HDC из ICD не освобождались приложением; supported Vulkan API не передаёт их ownership TrueMoon.

## Предыдущие проверки — Hosting dispatcher2026-10-10

[Команды, scope и артефакты](HISTORY.md#hosting-owner-dispatcher-и-vulkan-wsi-lifetime--2026-10-10). Process owner thread сохраняется idle; закрытие app scope освобождает его окна/сессии/devices, но не вызывает global GLFW termination. Контракт ограничен Windows Hosting; direct Silk hosts на другом потоке одновременно с ним не поддержаны.

- UI suite488/488; shared owner, sibling continuation, startup/tick/cleanup first-fault isolation, Close-before-Start, draining shutdown и отсутствие retention последнего callback target проверены8 cases. Последний native retention дефект idle frame исправлен; наличие только managed implementation не считается native proof.
- В Debug и published Release прошли GL/GL, Vulkan/Vulkan и GL/Vulkan concurrent windows: distinct HWND/same owner, own/sibling WM_PAINT refresh, close/recreate, независимые app scopes, cancellation только ожидания, fault isolation и cleanup. Callback regression в каждом configuration:6direct+12hosted failures+12healthy recreations. Chrome и controlled rendering failure также exit0; Vulkan validation0errors/0warnings. App/DI OpenGL/Vulkan Debug smoke прошёл по40frames.
- Полные240-window Debug/Release прогоны с прежними USER warm+2/GDI warm+4 лимитами **failed**. USER warm12→240 **26→26** в обоих; GDI **23→137** в обоих. По720resize/240minimize,1680tracked UI WeakReferences/retained0, registry/subscriptions/hooks0, validation0/0. Эти full runs предшествуют финальным Close-before-Start/reentrancy/task-reference guards; финальные short12-window Debug/Release checks подтвердили cleanup/validation, но не длительную resource stability.
- Native24-cycle controls без validation: Vulkan device и Skia session без WSI presentation GDI14→14; raw presenter и capabilities/formats/swapchain create/destroy без Skia GDI15→38. Retained Vulkan-loader control не убрал mixed trend. Локализован WSI путь, но точный вызов/allocator/owner не установлен; driver причиной не объявлен. Private/handles growth и VRAM остаются открытыми.

Артефакты ignored `TestResults/AlloyDispatcher`: TRX, build/publish, functional/short/full logs и JSON, stage-specific native controls. Full K7, physical DPI, fixed-font/full golden, real loss, VRAM и independent package consumer не объявлены завершёнными.

## Предыдущие проверки — WGL/thread lifetime2026-10-10

[Команды, таблицы и scope](HISTORY.md#wgl-thread-lifetime-и-shared-owner-loop--2026-10-10). Debug build и published Release exit0. Изменения этого шага относятся к manual diagnostics; unit suite и другие модули не запускались заново.

- Raw Win32/WGL на новых потоках, по240contexts Debug/Release: USER warm12 **18→246** в обоих, GDI7→7; после join и фиксированной1s quiescence USER246 сохраняется. Raw Win32 без GL24cycles USER1→1; Vulkan-window без device24cycles USER3→3. USER growth не требует GLFW/Silk/Skia/UI. Фактический GL renderer — NVIDIA RTX5070Ti; точный allocator/тип USER object ещё не установлен. Census top-level/message-only HWND не показывает сопоставимого роста, но не перечисляет все USER objects.
- Прямой Skia/OpenGL UI control, по240windows Debug/Release на новых потоках: USER21→246/234. При reuse одного worker26→26/26; двух32→32/33. Private bytes и handles — наблюдения, не VRAM proof и не утверждение об устранении прежнего GL/Vulkan mixed роста. Workers в этом control работают serial round-robin; это не multi-window concurrency proof.
- Финальный diagnostic source отдельно повторён с двумя workers по240UI windows Debug/Release; hooks/registry/UI WeakReferences проверяются после каждого окна. Shared owner loop отдельно прошёл по20rounds/60HWNDs/1200frames/180resize в каждой configuration: два live окна, close/recreate первого при продолжающемся sibling, корректные context/owner checks, registry/hooks/300tracked WeakReferences retained0. USER warm round4→20:25→25(Debug),24→24(Release), GDI17→17; прежний warm+2/+4 лимит сохранён.
- GLFW требует window creation/event processing на одном main thread. Serial worker reuse — диагностическая гипотеза; направление для Hosting — dispatcher с единым owner event loop на время жизни приложения. Его production lifecycle, command/cancellation/fault semantics и Vulkan integration ещё не реализованы. Shared-loop control не заменяет полный K7/chrome/alpha/minimize/VRAM проход.

Артефакты ignored `TestResults/AlloyNativeThreads`: isolated controls, 240-cycle matrix и source/binary provenance, final shared-loop/reuse reports, logs и publish. Старый failed полный window soak не объявлен исправленным.

## Предыдущие проверки — lifecycle/resize2026-10-10

[Команды, воспроизведения и ограничения](HISTORY.md#lifecycle-resize-soak-и-native-resource-growth--2026-10-10). UI suite повторена после production cleanup fixes: **480passed/0failed/0skipped**. Debug consumer build и Release publish exit0; общие contracts/build/package настройки не менялись.

- Полные Debug/published Release прогоны выполнили по **240HWNDs,720resize,240minimize/restore**:20повторов GL/Vulkan×Opaque/Opacity/PerPixel×standard/custom. После каждого окна registry/subscriptions/все3hooks0;1680tracked WeakReferences на прогон, retained0. Resize сохранил editor value/selection/focus; zero-size suspend и active capture cancellation прошли; validation0/0 включая teardown.
- **Оба полных прогона failed** на прежнем USER/GDI warm+2/+4 лимите: USER16→128(Debug)/130(Release), GDI15→15. Handles551→896/894; private memory~201→639MiB/~197→638MiB. Managed bytes включают metadata самого probe; private memory не является измерением VRAM. Нулевые UI references не доказывают общую resource stability.
- Native-only controls без Skia/UI/VulkanDevice воспроизвели USER рост в GL/new-thread, включая direct Silk без TrueMoon host/adapters/input; GL на одном потоке и Vulkan/new-thread стабильны. Точный native allocator/owner и причина роста private/handles ещё не установлены; GPU driver причиной не объявлен.
- Финальная короткая matrix **12windows Debug +12published Release**:235/239frames, по36resize/12minimize,84WeakReferences/retained0, validation0/0. Callback regression — в каждом configuration6direct+12hosted failures+12healthy recreations, first cause/cleanup/Completion identity и hooks/registry0.
- Actual Vulkan retirement — Debug/Release×KHR present fences/forced legacy:4×200sessions/2000frames/400created=destroyed swapchains/10minimize. Peak2generations, confirmed proofs2000(fences)/399(legacy); owned objects/registry/subscriptions/retained UI/hooks0, validation0/0. Два первоначально ошибочно помеченных legacy запуска фактически были KHR; они не засчитаны в legacy scope и повторены с literal flag. Passing retirement не заменяет failed длительный window resource check.

Артефакты ignored `TestResults/AlloyLifecycle`: исходные retention failures, root-chain evidence, short/full JSON/logs, native controls, retirement/callback logs, текущий TRX, publish и provenance. Physical DPI transitions, полный solution, VRAM/driver profile, real device loss и package consumer не проверялись.

## Предыдущие проверки — TextBox/Name smoke2026-10-10

[Команды и область вывода](HISTORY.md#textbox-control-text-и-name-smoke--2026-10-10). Focused regression до исправления:7failed/4passed; после: **11passed/0failed/0skipped**. UI suite **480passed/0failed/0skipped**. Debug build/Release publish standalone и compile-linked consumer build exit0.

- **20/20 standalone runs**:5×Debug/Release×OpenGL/Vulkan, по40–41frames, stage2 model/editor совпали, trace≤128. Native input в этих20runs не наблюдался; повторный успех не является root-cause fix исторического failure.
- Финальная диагностика проверена owned directed WM_CHAR: `X` вызвал ожидаемый negative smoke failure и trace с одинаковыми изменёнными model/editor (`reason=unexpected-value`); WM_CHAR13 не дошёл до UiInput в текущем GLFW, smoke завершился успешно. Отказ записи trace не маскирует первичную ошибку. Это3bounded proofs, включая2ожидаемых child failures, не3passing smoke runs.
- Debug shared raster/OpenGL/Vulkan сравнение:3logical scales×40steps, bounds/model/input и selected RGBA совпали; Vulkan validation0errors/0warnings. Это не physical DPI/full golden.

Артефакты — ignored `TestResults/AlloyNameBinding` в основном checkout: red/green/final TRX/logs, standalone trace JSON, run summary, owned native proof script/logs, provenance и publish. Полный solution, физическая DPI matrix и long soak/VRAM не запускались.

## Предыдущие проверки — интеграция в main2026-10-10

[Команды и scope](HISTORY.md#интеграция-в-main--2026-10-10): Windows/Debug/net10.0, SDK10.0.401. UI suite **469passed/0failed/0skipped**; AlloyVulkanTest build exit0, **0errors/227warnings**. Debug callback probe — **6direct +12hosted failures +12healthy recreations**, first cause/cleanup/Completion/StopAsync, HWND/tree/registry/все3hooks0, Vulkan validation0errors/0warnings. Артефакты — ignored `TestResults/AgentMerge` в основном checkout. Published Release, прежние chrome/rendering-failure probes и physical DPI matrix при интеграции не повторялись.

## Предыдущие проверки — агентный callback run2026-10-10

[Изменения, команды и scope](HISTORY.md#49--k7-callback-fault-boundary-и-cleanup-2026-10-10).

- Platform.Silk сохраняет первую ошибку native-origin mouse/key/text/focus/render handler, проверяет pending Win32 hook fault до пользовательского handler и передаёт причину через VerifyWindowAccess/Run вне native dispatch. Последующие handlers подавляются; ownership и teardown порядок сохранены.
- Focused WindowCallbackBoundaryTests **6passed/0failed/0skipped**; финальная UI suite **469passed/0failed/0skipped**, SDK10.0.401/net10.0/xUnit2.9.3/VSTest. Это локальная UI suite, не общий baseline.
- Native callback probe **Debug и published Release**, каждый: **6direct cases +12hosted failures +12healthy recreations**. Native mouse/key/text/focus, directed DPI subclass failure и managed Render dispatch; OpenGL/Vulkan×Opaque/Opacity/PerPixel. First cause/stack, original+cleanup errors, Completion/StopAsync identity, tree/focus/registry/HWND и все3hooks после каждой сессии проверены; Vulkan validation **0errors/0warnings**. Полный pending-hook guard включён в оба финальных запуска.
- Existing `--window-chrome` и `--settings-failure` повторены в Debug/published Release — **4probe runs exit0**, validation0/0 включая teardown. Локальный UI consumer build и Release publish exit0; другие модули и solution tests не запускались.
- Первый probe attempt без process VK_LAYER_PATH завершился missing validation layer после успешной direct/OpenGL части. Полные финальные проверки выполнены с копией установленного validation tooling в этом worktree, без глобальных environment/settings изменений.

Артефакты: ignored TestResults/AlloyCallbacks — TRX, logs, callbacks-debug/release.json, provenance hashes, локальная validation tooling copy и published consumer. Направленные сообщения не являются physical DPI/device loss; длительный soak/VRAM и принудительные failures RemoveWindowSubclass/GDI/Chrome hooks этим проходом не подтверждены.

## Предыдущие UI проверки — code run2026-10-09

Это предыдущий code run перед текущей callback правкой. [Полная запись DPI](HISTORY.md#49d--k3-native-windows-dpi--реализация-и-запуск-2026-10-09).

- Focused WindowDpiTests **12/12**, UI suite **463/463**, failed/skipped0, SDK10.0.401/net10.0/xUnit2.9.3/VSTest. Это не full solution suite.
- Final Debug/published Release regression **32/32 actual scenarios**: DPI/chrome/Snap/alpha/compare/HUD/controlled failure и16standalone smoke. Ошибка runner flags обнаружена и10cases повторены; evidence определяется actual scope reports, не одним exit0.
- Native DPI — по12samples/backend/appearance/custom combinations на **одном physical DPI144(150%)**, Scale1.5; по36directed96/144/192requests, **0physical DPI transitions**, unavailable96/192. Resize/client click/limits/retained focus/hooks прошли. Pure/directed tests100/200% не выдаются за physical matrix.
- Chrome — по8windows/116directed hits, limits/work area/negative/stale geometry/Hosting cleanup. Directed Snap — по8cases; validation0/0, hooks0.
- Physical input Debug/Release — по6cases/150checks, failed0,6skipped Alt+Space из-за PowerToys interception, settings unchanged/hooks0/validation0. Drag/resize/maximize/edges/corners/hover/Win+Z прошли;24context PNG визуально сверены. Snap bar последний раз проверялся2026-10-08, текущий DPI run его не повторяет.
- Desktop alpha: custom/native Snap — по6cases/80samples/48targets; standard decorated/borderless — по12cases/160samples/96targets. Matches/source/resource/validation checks прошли на двух фонах при150%.
- Shared raster/GL/Vulkan comparison —3scales×40steps; HUD по90compositions/36UI draws/2sessions/5readbacks. Controlled failure/recreate прошёл; physical device/context loss не индуцирован.
- Release publish обоих UI examples exit0. Общий solution build и ограничения всех модулей — в [общем статусе](../STATUS.md#общие-проверки--датированные-сведения); это не новый результат реорганизации.

Артефакты этого code run: ignored TestResults/AlloyDpi — TRX/logs/JSON/PNG и verification. Исторический K9 baseline/profile/reuse2026-10-07/08 — [PERFORMANCE_BASELINE](PERFORMANCE_BASELINE.md); измерения не повторялись при новой структуре документов.

## Проверки готовности

| Критерий | Состояние на дату сверки |
| --- | --- |
| K1. Ядро без GPU | **2026-10-22:UI643/Hosting79/Editor39 Debug и Release, failed/skipped0.** Current full solution2253/configuration,10TRX; отдельная Editor suite не прибавлена к UI643. Native raster cases используют bundled Skia. |
| K2. Raster и GPU | **2026-10-22:** SettingsSquare golden360/360 Debug/published Release,30PNG/3synthetic scales, прежние tolerances и Settings baseline сохранены. Gallery12PNG Dark/Light, native default frame8cases. Отдельный rich editor native smoke исторический2026-10-17. |
| K3. Windows и DPI | Native DPI contract реализован2026-10-09:HWND DPI144/UiScale1.5, logical resize/input/min-max, minimize/zero-size/restore и Debug/Release alpha/Snap/physical input проверены. Pure/directed100/150/200% и headless Scale-only state tests прошли. Реальные100/200%/разные DPI мониторов недоступны в текущем окружении, settings off/Aero Shake и часть physical cancel проверок впереди. |
| K4. Одинаковое поведение бекендов | **2026-10-22:** Settings40-step script raster/OpenGL/Vulkan ×3scales,180comparisons/configuration; bounds/model/input/focus/selection/scroll/redraw/full pixels прошли. Final physical matrix открыта. |
| K5. HUD-ввод и ресурсы | Shared Settings HUD2026-10-09 Debug/Release:90compositions/36draws/2sessions/5readbacks, outside passthrough/capture/focus/alpha/dynamic content, resize/minimize/restore, новая UI-сессия из модели и host-owned device проверены при native Scale1.5. Итоговый supported configuration проход остаётся. |
| K6. Vulkan validation | **2026-10-22:** SettingsSquare golden и default frame Debug/published Release, core/sync0errors/0warnings включая teardown. Отдельный WSI soak/physical DPI/real loss/final matrix не повторён. |
| K7. Повторные сессии | Shared owner реализован. Предыдущий full240-window Debug/Release **failed**: USER26→26/GDI23→137,1680WeakReferences/retained0. Текущие raw/stage Debug/Release controls и Debug stack локализуют screen HDC allocation до NVIDIA ICD32.0.16.1742; тот же raw control на AMD сохраняет GDI5→5. Safe app-side fix не установлен; другая NVIDIA версия, full UI на AMD, private/handles/VRAM и полный финальный K7 остаются. |
| K8. Потеря устройства | **Предыдущий controlled failure/recreate2026-10-10 Debug/published Release**: error→host, terminal stop, cleanup, новая session/tree из прежней модели на здоровом device. **Physical device/context loss**, accepted DeviceLost abandonment и lost-device teardown не индуцировались; полный K8 не закрыт. |
| K9. Производительность | **Baseline, allocation/CPU profile и одна подтверждённая reuse оптимизация выполнены2026-10-07/08.** Shared Settings static/property/list; cached paint/FIFO16fonts, до/после24000rawframes. Static0layout/draw/Update allocations. Managed Update allocations уменьшились~120→46KB/property и~140→66KB/list. Native/VRAM/GPU timestamps не измерены; performance budget не согласован. |
| 5.4/5.5. Подготовка поставки | **2026-10-22:**10fresh packages,36App Cobalt/DI/DI-without-analyzer +4direct renderer processes, новая рамка/appearance/theme state, native/fonts/analyzer/cleanup. Debug/Release ×build/publish, Windows x64/net10.0 framework-dependent без RID; пакеты не публиковались. |

Alpha K1–K9 не объявляется завершённой. Требования и окончательная matrix остаются в [плане](PLAN.md#воспроизводимый-итоговый-проход-alpha); readiness table содержит датированные результаты, а не запуск документационной правки.

## Блокеры и ограничения

1. Physical100/200% и разные DPI мониторов отсутствуют в текущем проверенном окружении. Native DPI contract реализован, полный K3/4.9d не закрыт.
2. Settings off/Aero Shake и часть physical cancel/release-outside ещё нужны. Длительный lifecycle4.9 с dispatcher failed на GDI росте Vulkan WSI при стабильном USER. Native-origin callback faults/DPI subclass error проверены2026-10-10; искусственные Chrome/GDI/RemoveWindowSubclass failures не проверены. Alt+Space без PowerToys interception — отдельная проверка. Старые opacity/legacy capture failures не объявлены исправленными текущей alpha matrix.
3. На прежнем NVIDIA ICD32.0.16.1742 K7 GDI trend локализован до screen HDC allocation внутри vkCreateSwapchain; safe app-side fix не установлен, поиск workaround пока прекращён по решению пользователя. AMD raw control стабилен по GDI, но full K7 UI configuration на AMD и текущем NVIDIA32.0.16.2101 не проверены; private/handles growth этим HDC trace не объясняется. Fixed-font full golden и package consumer повторены2026-10-17 в указанном bounded scope; VRAM и real loss остаются. Shared owner устраняет прежний USER trend в предыдущем full run; raw WGL allocator отдельно не установлен.
4. Исторический standalone Name binding mismatch остаётся без доказанной причины. Отдельный control-only TextBox defect исправлен, но текущий GLFW фильтрует WM_CHAR13 до UiInput, поэтому этот fix не объявляется объяснением старого Vulkan failure. В20повторах native input не наблюдался; новый trace различает unexpected-value от binding-out-of-sync. При повторе сохранять trace, не заменять failure retry-успехом.
5. Core/DI failures и full solution tests учитываются в общем и соответствующих модульных статусах, а не как самостоятельные UI задачи. При влиянии на UI Hosting указывать точный integration blocker.

## Следующий конкретный шаг

UIA2d targeted independent package delivery проверен через Editor. Следующие wider
Window backend/validation checks сохраняют отдельный scope с доступным layer;
hardware/general release gates отдельные.
Адресная интеграция [ED4f.3 Window root стандартного Editor](../engine/EDITOR_PLAN.md#ed4f3-window-root)
реализована; EditorView и existing custom/embedded hosts сохраняют свой contract.
Observer cost с default10s/5s измерена в [ED6b.2e.4](../engine/EDITOR_PLAN.md#ed6b2e4-observer-performance).
Текущий Aether шаг — bounded reuse общей ancestor validation после profiling ED6b.2e.4a;
ранее завершённые scoped reuse/Replace/graph profiles не назначаются заново.
UI capabilities добавляются по consumer; полная готовность ED1–ED8 этим не объявляется.
Для следующего прохода качества UI запланирован
[PA8c.0 baseline текста/геометрии/композиции](PLAN.md#pa8c-качество-рендеринга-и-текста--2026-10-31);
он предшествует выбору rendering options и оптимизаций в этой ветке.
Общие UI capabilities для ED4/ED5/ED7 развивать здесь по конкретному consumer;
готовность приложения не требует заранее закончить весь UI beta backlog.

PA8a0–2 и автоматическая часть PA8a3 выполнены. Для дальнейшей UI приёмки нужны
physical100/150/200%/разные DPI мониторов и оставшиеся OS input/chrome checks,
real device/context loss/K8, VRAM и итоговая alpha matrix после снятия K7.
Synthetic/native результаты PA8a эти пункты не закрывают; поиск NVIDIA workaround
остаётся остановленным. Full INF5/resource projection расширять под конкретного
consumer, отложенные PA1–PA10 и [RTE backlog](RICH_TEXT_EDITOR_PLAN.md) сохраняются.

При отдельном возврате к gameplay —
[ENG5c.3 collisions камеры](../engine/PLAN.md#eng5c3-следующий-шаг-collisions-камеры),
затем HUD. UI функциональность не добавлялась в Aether assembly.

## Последнее изменение формата — 2026-10-09

UI PLAN явно ограничен Alloy/Argentis и интеграциями, все согласованные цели/архитектура/этапы/K1–K9/PA1–PA10/net10.0/xUnit сохранены. Полный прежний STATUS перенесён без потери текста в HISTORY; здесь оставлена текущая сводка. Общие вопросы вынесены в общий/Core/Cobalt/Enerit/Mithril документы и точки входа AGENTS.

Проверки текущей работы прошли: чтение исходников/project references; полный прежний STATUS сохранён verbatim, K1–K9 table rows идентичны, PA1–PA10/net10.0/xUnit сохранены. Общая документальная сверка —17planning/AGENTS документов,270local links/21anchors, Markdown fences/whitespace/conflicts/NUL; scoped git diff --check прошёл. Source worktree status при финальной сверке не изменился, staged entries0. Артефакты — ignored TestResults/PlanningFormat. Новые code/build/tests/GPU/publish не выполнялись.

</details>

<a id="system-fonts-2026-11-07"></a>
## PA8c.3a: системные шрифты и веса — 2026-11-07

По прямому запросу пользователя добавлен opt-in выбор установленного семейства и
веса; параллельная работа Nom, shared package versions и solution не изменялись.
Работа поверх HEAD6dae16a; коммиты/публикация во внешний feed не выполнялись.
SkiaSharp/native4.155.0, ABI и зависимости сохранены.

Реализация:

- Argentis Element/Theme/UiProperties/view styles/Fluent: FontWeight100..900 и
  FontItalic, layout invalidation и прежний приоритет local→style→view style→theme.
  Все встроенные plain-text measure/draw/prefix/caret пути передают оба параметра.
  Новые interface overloads имеют normal-face fallback для прежних providers.
- SkiaFontCatalog.FromSystemFonts: requested family → ordered installed families →
  optional explicit file catalog → system default. Список snapshot-ится; вложенный
  system fallback запрещён. Load/LoadFaces остаются file-only; normal/bold/italic
  file variants теперь используются и plain text. Native fonts принадлежат surface.
- Ключ bounded FIFO16 font cache включает family/size/weight/italic. Rich mapper
  различает system fallback policies; rich FontWeight наследуется, explicit weight
  сильнее Bold. Bold-only patch заменяет weight; Ctrl+B/I учитывает inherited style,
  Undo сохраняет прежний weight и selection.
- Семейства на текущей машине: Segoe UI; Segoe UI Variable Small/Text/Display.
  MatchFamily("Segoe UI",600) даёт SegoeUI-Semibold; Variable Text400/600 —
  реальные named variable instances с2осями, opsz10.5. Голое имя Segoe UI Variable
  и Segoe UI Semibold не разрешаются как семейство этим font manager.

До правок: полный Alloy Debug1101/1101, failed/skipped0; исходные PNG и logical
layout обычного текста11/12/14/18при scales1/1.5/2 сохранены и просмотрены.
После правок эти3PNG byte-identical и layout JSON совпадает. Это bounded baseline
для opt-in capability; общий PA8c.0/1/2 и K3/K7/K8 не объявлены выполненными.

Фактические проверки этого запуска:

| Scope | Результат |
| --- | --- |
| Alloy Debug / Release |1122/1122в каждой конфигурации; failed0/skipped0,21новый case |
| Hosting Debug / Release |154/154в каждой; failed0/skipped0 |
| Source Debug / published Release typography |18dark/light captures и12full-frame raster↔OpenGL/Vulkan comparisons каждый; scales1/1.5/2, complete logical bounds equal; outside-tolerance pixels0 |
| Native lifecycle | Weight update, focused TextBox/RichText selection, idle и tree cleanup passed; Vulkan core/sync validation0errors/0warnings включая teardown |
| Fresh package consumer |4локальных nupkg 0.2.5.1-fonts.mw6pfnp5; verified package-only graph, Debug build/run и Release publish/run passed; fonts/license/native delivered, plain/rich/styled measure/selection/idle/dispose |
| Whitespace | scoped git diff --check passed |

Порог full-frame сравнения не ослаблялся: existing PixelDifference tolerance2,
symmetric edgeRadius1/edgeTolerance24; flat/low-contrast pixels strict2.
Raster dark100 и Vulkan light150 просмотрены визуально, без пропавших glyphs и
обрезания строк; pixel equivalence не означает полного physical visual acceptance.
Окружение: Windows10.0.26340.0 x64, .NET SDK10.0.403/runtime10.0.14,
NVIDIA GeForce RTX5070Ti; Vulkan DriverVersion2604892160/ApiVersion4211045.
Полные hardware/OS/font/native fingerprints находятся в report.json.

Матрица требований и точных регрессий:

| Требование | Проверка |
| --- | --- |
| Установленные семейства и порядок fallback | SystemChain_UsesRequestedFamilyBeforeOrderedFallbacksAndSnapshotsOptions; FileCatalog_IsExplicitAndSystemCatalogUsesFileFallbackOnlyAfterSystemCandidates; EmptySystemChain_UsesExplicitFileAliasOrSystemDefault |
| Segoe UI Semibold / Variable Text400/600 | VariableText_SelectsRealRegularAndSemiboldInstancesWithCyrillicGlyphs |
| Одинаковые measure/draw/контрол | StyledMeasureAndDraw_MatchNativeFaceMetricsAndPixels |
| Theme/style/local и состояния ввода | FontWeightAndItalic_RespectStylePrecedenceAndRecomputeWithTheme; ThemeWeight_RelayoutsTextAndPreservesFocusedTextBoxSelectionAndHitTesting |
| Вес100/900 и отклонение99/901 | BoundaryWeights_AreAcceptedAndInvalidateLayout; InvalidWeight_RejectsLocalStyleThemeAndRichFormattingWithoutInvalidation |
| Кэш и ownership | FontCache_SeparatesWeightAndItalicAndDisposesEvictedFonts; RichFontCache_DistinguishesSystemFallbackPoliciesAcrossSurfaces |
| Rich наследование/Bold/Undo | RichText_ResolvesInheritedWeightItalicAndLegacyBoldOverrides; RichFormatting_WeightAndBoldReplaceEachOtherAndUndoRetainsExplicitWeight; RichKeyboardFormatting_TogglesExplicitAndInheritedBoldItalicWithoutReplacingDocumentText |
| Прежние providers / file variants | LegacyTextProviders_StyledOverloadsForwardToMatchingNormalMeasurementAndDrawing; FileVariants_ApplyToPlainMeasurementAndDrawingAsWellAsRichText |

Воспроизведение (из src; уникальные пути не перезаписывают общие bin/obj):

~~~powershell
$run = 'TestResults/SystemFonts-mw6pfnp5'
$env:VK_LAYER_PATH = (Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Debug --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/alloy-debug-{}.binlog"
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c Release --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/alloy-release-{}.binlog"
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj -c Debug --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/hosting-debug-{}.binlog"
dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj -c Release --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/hosting-release-{}.binlog"
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path "$run/artifacts" "-bl:$run/probe-debug-{}.binlog"
dotnet "$run/artifacts/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll" --font-typography --font-output "$run/new-debug" --validation
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path "$run/artifacts" -o "$run/new-publish" "-bl:$run/probe-publish-{}.binlog"
dotnet "$run/new-publish/AlloyVulkanTest.dll" --font-typography --font-output "$run/new-release" --validation
~~~

Для package-only проверки Contracts/Argentis/Alloy/Rendering.Skia упакованы через
dotnet pack -c Release --no-build --no-restore --artifacts-path "$run/artifacts"
-p:Version=0.2.5.1-fonts.mw6pfnp5 -p:PackageVersion=0.2.5.1-fonts.mw6pfnp5 -o "$run/packages"
с отдельным -blдля каждого проекта. Consumer имеет единственный PackageReference
на Rendering.Skia этой версии и0ProjectReference; assets проверен на4expected
TrueMoon package libraries. Его NuGet.Config явно сопоставляет TrueMoon.* локальному
feed, остальные пакеты — nuget.org. Build/publish с отдельными binlogs; программа
проверяет600/native measurement, selection/idle/dispose и пишет PNG.

Артефакты: ignored TestResults/SystemFonts-mw6pfnp5: baseline/unchanged PNG+layout+hashes,
alloy-reviewed-Debug/Release.trx, hosting-debug/release.trx, binlogs/logs,
source-debug-verified/report.json, published-release/report.json,4nupkg,
consumer graph/source/build/run/publish. Хранение локальное, внешняя retention
не обещана; воспроизводимый fixture versioned в ManualTests/AlloyVulkanTest.
Исторические результаты других запусков не использованы как новые проверки.

Начальные попытки сохранены: sandbox restore не мог прочитать пользовательский
NuGet.Config; тесты затем выполнены с разрешённым чтением. Первый GPU запуск без
process-local VK_LAYER_PATH остановился на unavailable validation layer; final
matrix выполнена с найденным локальным layer. Package consumer сначала остановился
на inherited PackageSourceMapping, затем успешно восстановлен с явным mapping.
При review тест glyph pixels дополнен тем же bounds clip, который имеет Text;
не менялись production clipping/AA и допуски сравнения.
Rider findTests недоступен (tool not found); parse-only pairing analyzer также
остановился на sandbox NuGet.Config, это не coverage result. Существующие тесты
прочитаны; целевые assertions и пропуски проверены напрямую по исходникам.

Ограничения: автоматический opsz/arbitrary axes не добавлены; family fallback
не является посимвольным fallback/shaping/emoji для plain text. Системные fonts
не включались в nupkg. Default theme, hinting и AA не менялись. Fresh package
GPU/Hosting/Cobalt matrix, Editor/full solution tests, physical DPI/device loss,
performance/VRAM/long soak этим запуском не выполнялись; wider acceptance остаётся
отдельной работой. Следующий прикладной шаг — opt-in темы consumer с выбранными
ролями Regular/Semibold и сравнением Text/Small на его фактическом DPI.

<details>
<summary>Предыдущий STATUS перед задачей системных шрифтов</summary>

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-07 — SkiaSharp/native обновлены до4.155.0.**
DLL пересобрана из exact NuGet source commit с прежним Vulkan extension/ABI v1;
официальный version gate и TrueMoon exports проверены. Source Debug/published Release:
18readbacks/36GPU-композиций/backend comparison каждый, core+sync validation0/0.
Alloy1101/1101, Hosting154/154 и Editor1295/1295 каждый D/R. Fresh10pkg:36App+4direct processes
Debug/Release×build/publish на raster/OpenGL/Vulkan, native delivery/cleanup passed.
[Команды и scope](HISTORY.md#skiasharp-41550-2026-11-07).
[Текущая очередь](PLAN.md#current-ui-queue), [дизайн-код](DESIGN.md),
[прежний STATUS полностью](HISTORY.md#status-before-planning-revision-2026-11-05).

## Состояние реализации

UIA1 typed View/Data/scoped styles и App factories, UIA2 Window, UIA3 compact
NumberBox/Vector3Editor/PropertyEditorRow, RichText auto-height, themed CheckBox
и states реализованы. Numeric adjustment opt-in, draft/capture/cancel outcomes
и stable identity gates сохранены. Platform.Silk button/wheel использует ordered
cursor position и передаёт Shift/Ctrl. Прикладные Transform/history/units — Editor.

INF1–4/6/7 имеют реализацию и bounded checks; INF5 diagnostics остаётся частичным.
TreeView/menu/bindings/appearance/DPI существуют в указанных в HISTORY scopes;
наличие API не закрывает все beta/PA1–PA10, alpha/K1–K9 или физическую приёмку.

## Проверки готовности

Текущий run **2026-11-07**: native source build4.155.0 exit0, managed/native154→155
negative gate exit2, штатный native155 без extension exit2. Bundled DLL, source Debug
и published Release имеют совпадающий SHA; ABI48bytes, readback/layout return/redraw,
external composition и raster/OpenGL/Vulkan comparison прошли. All1101Alloy/154Hosting
cases прошли в каждой Debug/Release, failed/skipped0. Physical/K7/K8 scope не расширен.
Fresh NuGet matrix Completed=true:10packages,36App+4direct cases, exact package-only
graphs, new DLL SHA/delivery/fonts/behavior/cleanup и expected missing-analyzer control.
Initial failures stale direct graph guard и changed README сохранены, final source
hash audit прошёл на frozen snapshot. Это не новая physical Window/release matrix.
Editor1295/1295 D/R также passed; solution nonincremental Debug0errors/1555warnings,
1422distinct warning catalogue unchanged. Full solution/Aether tests не запускались.

Сохранённый run **2026-11-05**: full Alloy1101/1101 и Hosting154/154 каждый
Debug/Release, failed/skipped0,6новых pointer regression cases. Отдельно full
Editor1295/1295 D/R;4native OpenGL runs source Debug/published Release × standard/
Cobalt и embedded/MS DI. В standard Windows linked drag/release, Esc draft cancel,
Ctrl+Enter и Undo прошли; routed arrows/captured Esc — во всех. UI/GPU/handles0,
runtime children0. [Точное evidence](HISTORY.md#uia3c-native-numeric-2026-11-05).

Window delivery через fresh Editor NuGet consumer проверен4ноября; новые numeric
изменения не получили этим новый fresh-package proof. Прежние raster/OpenGL/Vulkan
goldens, Settings/scale/HUD и PA8a checks имеют собственные даты в архиве/HISTORY.
Они не являются текущим full hardware/release проходом.

## Блокеры и ограничения

- Numeric physical arrows/modifiers, Esc с удерживаемой кнопкой и OS pointer
  modifiers не подтверждены. Automation arrows поступали как UiKey.None; mixed
  down/key/up не предоставляется текущим automation API. Требования не отменены.
- K3: physical100/200% и разные DPI мониторов ещё требуют своего proof.
- K7: прежний240-window run failed, GDI23→137/USER26→26; trace локализовал screen
  HDC в NVIDIA ICD32.0.16.1742. Safe app-side fix не установлен, поиск workaround
  остановлен по решению пользователя. AMD raw control не равен full UI K7.
- K8 physical device/context loss, VRAM, resource trends и итоговая alpha matrix
  открыты. OS/driver settings и hardware при документационной ревизии не менялись.
- K9 имеет прежний managed baseline; новые rendering options требуют PA8c.0 и
  текущих измерений. Старые capture/Name-binding failures не объявлены объяснёнными.

## Следующий конкретный шаг

Для Editor — поддержать [ED4g.3/4](../engine/EDITOR_PLAN.md#current-editor-queue)
только теми общими UI capabilities, которые потребуются consumer. Numeric input
acceptance остаётся отдельным доступным proof при подходящем вводе.
Самостоятельная visual-quality задача — **PA8c.0 baseline текста/геометрии**,
затем выбор конкретных PA8c.1/2 исправлений по наблюдаемым дефектам.
Wider Window/backend/fresh package и hardware/release checks не назначаются
повторно как завершённая feature и не блокируют каждое новое поле инспектора.
Full INF5 и отложенный RichTextEditor backlog развивать по отдельному consumer.

<!-- Совместимость прежних ссылок STATUS; записи перенесены в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
Прежние датированные разделы — в [полном архиве](HISTORY.md#status-before-planning-revision-2026-11-05).

</details>

SHA256 проверенных font/native файлов:
- NotoSans-Regular.ttf: B85C38ECEA8A7CFB39C24E395A4007474FA5A4FC864F6EE33309EB4948D232D5
- libSkiaSharp.dll: 229C431C90DC69FFBC1F4C4864025297D33535E5AE73E2F8254756E011E86C0C
- segoeui.ttf: 704EADA12961A27FD271F7D3B09E2066520E758390C1776744EFF430FEE30F6E
- seguisb.ttf: 6C3FD894B19950B10C34BF64069EF821EAF2F58F959146306FEE5B367472E501
- SegUIVar.ttf: 27CA1AB4BD5AD3B0404EE6A9A03B143408DBD7E5A4C9E4B2054639C03FC0F682

<a id="default-fonts-2026-11-08"></a>
## PA8c.3b: default typography и Editor — 2026-11-08

Продолжение PA8c.3a по прямому запросу пользователя: подключить системный каталог
и custom text controls редактора, сделать Segoe UI Variable Text общим default.
Работа/проверки начаты7ноября и закончены8ноября по Asia/Yekaterinburg; raw logs
содержат собственные timestamps. Nom, package versions/dependencies, solution и
native Skia/ABI не менялись этой задачей; прежние незакоммиченные изменения сохранены.

Решение и реализация:

- FontDefaults в корне Argentis: Family=Segoe UI Variable Text,
  FallbackFamily=Segoe UI. Theme constructor/Dark/Light и UiProperties/new controls
  используют preferred family, weight400. Semibold600 назначен стилями заголовкам
  Editor caption/pane/scene/viewport title; local/style overrides сохраняются.
- SkiaFontCatalog.SystemDefault — immutable managed policy без native ownership:
  requested → preferred → Segoe UI → system default. Parameterless backends и
  plain/rich face mapper используют одну policy. Явный SystemDefault сохраняет
  прежний parameterless rich-text Unicode/glyph fallback и caret positions.
  Custom/file catalogs не подменяются; file snapshots сохраняют свой режим.
- EditorApplication и публичный Examples/AetherEditor подключают system chain
  с поставляемым Noto Sans/OFL как final file fallback. Явный --font примера
  остаётся file-only override. Объекты fonts — bootstrap data; App/Cobalt/IFactory,
  view/style ownership и startup/stop/dispose graph не менялись.
- Header caption/ellipsis, wrapped hint, status segments/hover/ellipsis и viewport
  передают weight/italic в measure/draw; viewport учитывает FontSize. Обе команды
  смены темы EditorHeaderView/EditorView сохраняют family/size/weight/italic.
- Исправлен существовавший до fonts дефект test host: Frame.Content теперь
  EditorMainWindow; извлечение view через FromRoot, native smoke проверяет wrapper.
  Это исправление проверочного host, не новый production Window contract.

Исходная проверка этого запуска: full Editor Debug1295/1295, failed0/skipped0.
Первый native baseline остановился на InvalidCastException EditorMainWindow→
EditorView до изменения шрифтов. После минимального исправления harness получены
baseline-editor-fixed PNG/JSON и успешные interaction/close/drain/cleanup.
После default change ожидаемо меняются glyph pixels/ширины; baseline не перезаписан.

Фактические итоговые проверки:

| Scope | Результат |
| --- | --- |
| Alloy Debug/Release |1126/1126каждый, failed0/skipped0;4новых case сверх предыдущего1122 |
| Editor Debug/Release |1300/1300каждый, failed0/skipped0;5новых custom-text/theme case сверх baseline1295 |
| Hosting Debug/Release |154/154каждый, failed0/skipped0 |
| Editor source Debug/published Release × dark/light |4final native runs; effective Segoe UI Variable Text/weight600 и native measurement подтверждены; scale1.5; menu/theme/tooltip/header/status/idle/close/drain прошли |
| Editor cleanup |Каждый final report: UiSessions/Mappings/GpuResources/GpuHandles/Children0, Reaped/ViewDisposed=true, project closed, validation0errors/0warnings |
| Parameterless backend matrix source Debug/published Release |По18dark/light captures и12full-frame raster↔OpenGL/Vulkan comparisons при synthetic1/1.5/2; outside-tolerance0; validation0/0 including teardown |
| Exact package-only consumer |4nupkg 0.2.5.1-defaultfonts.mw6qun5o.r1, graph всех4type=package/точная версия, Debug build/run и Release publish/run passed; default family600, plain/rich/selection/idle/cleanup и file override |
| Examples/AetherEditor |Debug build и Release publish прошли; новая system policy и поставка Noto/OFL; standalone example runtime/play не запускался |
| Source/package delivery |Managed Rendering.Skia Release SHA совпадает с final package consumer; bundled native SHA одинаковый в source/Editor publish/consumer; scoped diff --check passed |

Новые regression names:

| Требование | Проверка |
| --- | --- |
| «по умолчанию это семейство» | FrameworkDefaults_SelectVariableTextForThemesAndNewControls; DefaultSystemPolicy_PlainAndRichTextSelectTheSameAvailableFamilyAndWeight |
| Явный default/Unicode/caret | ExplicitSystemDefault_PreservesImplicitRichTextUnicodeAndCaretPositions |
| Header и подсказки | CaptionEllipsis_UsesTheStyledFaceForMeasurementAndDrawing; WrappedHint_UsesStyledAdvancesAndLineHeightForEachRenderedLine |
| Статус и viewport | StatusEllipsisAndHover_MeasureAndDrawTheSelectedWeightAndItalic; EmptyViewportText_UsesConfiguredTypographyIncludingSize |
| Theme retention | ThemeAction_PreservesTypographyAndRetainedReadOnlyDraftSelection; усилен ThemeAndStyleReplacement_PreserveRetainedHeaderAndInputFocus |

TypographyRecordingContext отвергает old overloads, задаёт независимые styled
advances и проверяет exact ellipsis/wrapped lines, hover bounds и font tuples.
Это реальное caller behavior, а не assertion на значение, только что присвоенное
контролу. В review проверены default/preferred/unavailable/file/explicit-default
branches, style precedence, Unicode caret, selection и ownership. Новых тестов
без assertions нет; broad test-agent state хранится только в OS temp.

Основные воспроизводимые команды из src (каждый output должен быть новым):

~~~powershell
$run = 'TestResults/DefaultFonts-mw6qun5o'
$env:VK_LAYER_PATH = (Resolve-Path TestResults/EditorWindow-20261104/tools/validation).Path
foreach ($configuration in @('Debug','Release')) {
  dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c $configuration --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/alloy-$configuration-{}.binlog"
  dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj -c $configuration --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/editor-$configuration-{}.binlog"
  dotnet test TrueMoon.Alloy.Hosting.Tests/TrueMoon.Alloy.Hosting.Tests.csproj -c $configuration --artifacts-path "$run/artifacts" --logger trx --results-directory $run "-bl:$run/hosting-$configuration-{}.binlog"
}
dotnet build ManualTests/AetherEditorHost/AetherEditorHost.csproj -c Debug --artifacts-path "$run/artifacts" "-bl:$run/host-build-{}.binlog"
dotnet "$run/artifacts/bin/AetherEditorHost/debug/AetherEditorHost.dll" --smoke "$run/new-editor-debug-dark" --validation
dotnet "$run/artifacts/bin/AetherEditorHost/debug/AetherEditorHost.dll" --smoke "$run/new-editor-debug-light" --light --validation
dotnet publish ManualTests/AetherEditorHost/AetherEditorHost.csproj -c Release --artifacts-path "$run/artifacts" -o "$run/new-editor-publish" "-bl:$run/host-publish-{}.binlog"
dotnet "$run/new-editor-publish/AetherEditorHost.dll" --smoke "$run/new-editor-release-dark" --validation
dotnet "$run/new-editor-publish/AetherEditorHost.dll" --smoke "$run/new-editor-release-light" --light --validation
dotnet build ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Debug --artifacts-path "$run/artifacts" "-bl:$run/fonts-build-{}.binlog"
dotnet "$run/artifacts/bin/AlloyVulkanTest/debug/AlloyVulkanTest.dll" --font-typography --font-defaults --font-output "$run/new-font-defaults-debug" --validation
dotnet publish ManualTests/AlloyVulkanTest/AlloyVulkanTest.csproj -c Release --artifacts-path "$run/artifacts" -o "$run/new-fonts-publish" "-bl:$run/fonts-publish-{}.binlog"
dotnet "$run/new-fonts-publish/AlloyVulkanTest.dll" --font-typography --font-defaults --font-output "$run/new-font-defaults-release" --validation
~~~

Final package verification: Contracts/Argentis/Alloy/Rendering.Skia pack Release
--no-build --no-restore --artifacts-path "$run/artifacts" с Version/PackageVersion=
0.2.5.1-defaultfonts.mw6qun5o.r1, каждый с отдельным binlog; consumer имеет один PackageReference на
Rendering.Skia с exact range [0.2.5.1-defaultfonts.mw6qun5o.r1] и0ProjectReference. NuGet.Config явно
сопоставляет TrueMoon.* локальному packages-final feed; assets проверен на4точные
library versions. Initial r1 attempt смотрел в прежний feed и получил NU1603/
старую сборку без FontDefaults; попытка сохранена как failed. Exact feed/range
исправлены, final build0errors/0warnings, оба run passed; старый пакет не принят
за финальную проверку.

Raw artifacts — ignored TestResults/DefaultFonts-mw6qun5o: baseline-editor-fixed,
editor-final-debug/release-dark/light PNG+header/status/report/project-cleanup JSON,
default-policy-final-debug/release reports и36PNG; TRX/log/binlogs,
packages-final/consumer exact graph/source/build/publish и source/native hashes.
Raw retention локальная, внешнего хранения не обещано; commands/outcomes/scope
сохранены здесь, runnable fixtures versioned в ManualTests. Dark/light Editor
workspace снимки просмотрены; типографика/кириллица/ellipsis помещаются в свои области.
Default-policy full-frame допуски прежние: channel2, symmetric edgeRadius1/
edgeTolerance24, без masked/outlier pixels. Наблюдаемые изменения glyph pixels
между Noto baseline и новым default являются ожидаемой сменой font family.

Ограничения: automatic opsz/arbitrary axes не добавлены. Family selection не
добавляет новый per-glyph fallback в plain text; прежний default RichTextKit
fallback сохранён. В текущей native Editor matrix пустой workspace, без Build/
Play/scene importer; full Aether/solution, fresh package GPU/Editor App/Cobalt
matrix, physical100/200/monitor transitions, performance/VRAM/long-soak не запускались.
Открытые K3/K7/K8 и diagnostics cleanup reliability не объявлены исправленными.
Следующий самостоятельный UI шаг — общий PA8c.0 baseline/PA8c.1/2; прикладная
очередь Editor ED4g.3/4 сохранена. Текущий выбор уже default, повторный opt-in
для обычных контролов/parameterless backends не требуется.

<a id="planning-after-default-fonts-2026-11-08"></a>
## Сверка планов после default typography — 2026-11-08

По запросу пользователя согласованы текущие очереди/таблицы общего PLAN/STATUS,
UI PLAN/STATUS и Editor PLAN/engine STATUS. PA8c.3a/3b явно завершены в собственном
проверенном scope; старое opt-in ограничение3a отмечено историческим. Текущий
framework default не назначен повторно как будущая задача.
Для нашего UI/Editor потока следующий предложенный срез — ED4g.3 group reset,
затем ED4g.4 units и ED5a camera/picking. Единственный детальный план прикладных
задач остаётся EDITOR_PLAN; отдельный visual-quality вариант — PA8c.0 на текущем
default. Engine f.3/f.4 и Nom queue не менялись. Studio ui.resizable-panes остаётся
proposed, Claim/Decision в этой актуализации не создавались.

Проверка только документационная: прочитаны сохранённые6TRX (Alloy1126,
Hosting154, Editor1300 в D/R, failed/skipped0),4native Editor JSON,2backend reports
(36captures/24comparisons), совпали21source SHA из final-source-hashes.json.
Даты тестов —07ноября23:45–23:57+05:00, native/publish завершались08ноября.
Эта сверка не является новым build/test/native запуском и не расширяет acceptance.
Артефакт сверки — ignored TestResults/PlanningRefresh-20261108-mw6scoyd/audit.json. Проверены scoped diff/links/anchors.

<a id="status-before-core75-2026-11-10"></a>
## Полный STATUS перед CORE7.5 — 2026-11-10

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-09 — UIA3e SplitView v1 реализован и проверен.** Две retained панели,
horizontal/vertical axis, logical preference/min/max, pointer capture/release,
cancel/interrupt и keyboard/accessible name; theme/resize сохраняют дерево и drafts.
Новые dependencies, DI сервисы и native/GPU пути не добавлены.
[Контракт](SPLIT_VIEW.md), [задача](PLAN.md#uia3e-split-view),
[результаты/команды/границы](HISTORY.md#split-view-2026-11-09).

## Состояние реализации

- SplitView владеет двумя pane hosts/divider и их content. Constraints заданы на
  hosts; shortage сжимает minima пропорционально, конечные maxima оставляют остаток.
  Preferred размер восстанавливается после расширения. Consumer владеет persistence.
- Drag освобождает capture до callbacks. Esc/focus/capture/context loss отменяют,
  внешняя preference (включая reentrant observer) прерывает без возврата старого значения.
  Tab/axis arrows/Shift/Home/End, Dark/Light и typed/local appearance работают.
- Cobalt App/IFactory demo с отдельными Data/View/Style и воспроизводимый fresh-package
  runner находятся в ManualTests/AlloyTest. Studio/Editor layouts автоматически не мигрированы.
- UIA1 View/Data/styles, UIA2 Window, UIA3 compact/numeric controls, UIA3d validation/
  shadows/frosted fix/TextBox line fit и PA8c.3a/b typography сохранены. SkiaSharp/native
  4.155.0, ABI, App/DI/lifecycle contracts не менялись; INF5 остаётся частичным.

## Проверки готовности

| 2026-11-09, scope | Фактический результат |
| --- | --- |
| UI xUnit | 1224/1224 каждый Debug/Release, failed0/skipped0; 40 новых SplitView cases |
| Hosting xUnit | 154/154 каждый Debug/Release, failed0/skipped0 |
| Editor xUnit | 1412/1412 каждый Debug/Release, failed0/skipped0 |
| Native demo | source Debug/published Release × OpenGL/Vulkan: 4 успешных profiles, nested axes/input/state/idle/disposal; sessions0, Vulkan warning/error0 |
| Independent package consumer | 3 fresh local nupkg, отдельный cache/feed, без ProjectReference; по21checks Debug/Release, build0errors/0warnings |

Native input программно routed в реально рисуемом окне. Screenshot OpenGL Light
просмотрен. Source demo build0errors/3 прежних warnings в View2/SettingsFormSmoke;
в новых C# файлах warnings не наблюдались. Общая рабочая версия0.2.5.2-alpha
не изменена этой сессией; delivery proof использует0.2.5.2-splitview.20261109.1.
Полные solution/Aether tests, actual Studio consumer и release matrix не запускались.

Прежние UI/TextBox/backdrop/fonts результаты сохраняют свои даты и scopes:
[line fit](HISTORY.md#textbox-line-fit-2026-11-08),
[Vulkan backdrop](HISTORY.md#vulkan-backdrop-2026-11-08),
[default fonts](HISTORY.md#default-fonts-2026-11-08).
[Полный предыдущий STATUS](HISTORY.md#ui-status-before-split-view-2026-11-09).

## Блокеры и ограничения

- SplitView: physical held-button/Esc/OS capture, release вне настоящего окна,
  multi-monitor DPI и системный accessibility не доказаны routed tests.
  Collapse/docking/cursor/persistence policy не входят в v1. Synthetic scale1/1.5/2
  проверена отдельно; local CPU package consumer не заменяет fresh-package GPU matrix.
- PA8c.0 current-font visual baseline, включая прежний дополнительный shadow-overlap
  2pixels delta3/255, остаётся. Automatic opsz/arbitrary axes/per-glyph fallback не добавлены.
- Numeric physical arrows/modifiers/captured Esc и K3 physical100/200%/multi-monitor
  по-прежнему требуют своего proof; UiKey.None в automation не считается дефектом контрола.
- K7: прежний240-window run failed, GDI23→137/USER26→26, screen HDC в NVIDIA
  ICD32.0.16.1742. Поиск workaround остановлен пользователем; этим срезом не возобновлён.
- K8 device/context loss, VRAM/resource trends и final alpha/release matrix открыты.
  K9 имеет прежний managed baseline; новые rendering options требуют измерений.

## Следующий конкретный шаг

Передать Studio готовый SplitView API и проверить его actual layout/popup/capture/
draft scenario у consumer. Независимые ветки: [ED5b](../engine/EDITOR_PLAN.md#ed5b-translation),
PA8c.0 по наблюдаемому visual дефекту, INF5 по реальному diagnostics consumer.
K3/K7/K8 и wider release остаются отдельной приёмкой.

<!-- Совместимость прежних ссылок STATUS; записи перенесены в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
Прежние датированные разделы — в [полном архиве](HISTORY.md#status-before-planning-revision-2026-11-05).

<a id="status-before-core76-2026-11-10"></a>
## Полный STATUS перед CORE7.6 — 2026-11-10

# Alloy / Argentis: текущее состояние и точка продолжения

**2026-11-10 — CORE7.5: общая конфигурация scalar window settings.**
Alloy:Window и Editor:Window schemas/deferred binding сохраняют explicit renderer,
fonts/chrome/view factories и прежний owner-thread lifecycle. Hosting171/171 D/R,
17newcases; Editor1496/1496 D/R. Combined source/published/fresh16package consumer:
76checks/profile на обоих DI, native window/GPU/child runtime не запускается.
[Guide](../core/CONFIGURATION_MODULES.md), [evidence](HISTORY.md#core75-2026-11-10).

UIA3e SplitView v1 и Studio handoff остаются в прежнем scope. Таблица native/UI
ниже относится к09ноября, это исторические результаты, не повтор текущей задачей.
[Предыдущий STATUS целиком](HISTORY.md#status-before-core75-2026-11-10).

## Состояние реализации

- SplitView владеет двумя pane hosts/divider и их content. Constraints заданы на
  hosts; shortage сжимает minima пропорционально, конечные maxima оставляют остаток.
  Preferred размер восстанавливается после расширения. Consumer владеет persistence.
- Drag освобождает capture до callbacks. Esc/focus/capture/context loss отменяют,
  внешняя preference (включая reentrant observer) прерывает без возврата старого значения.
  Tab/axis arrows/Shift/Home/End, Dark/Light и typed/local appearance работают.
- Cobalt App/IFactory demo с отдельными Data/View/Style и воспроизводимый fresh-package
  runner находятся в ManualTests/AlloyTest. Studio/Editor layouts автоматически не мигрированы.
- UIA1 View/Data/styles, UIA2 Window, UIA3 compact/numeric controls, UIA3d validation/
  shadows/frosted fix/TextBox line fit и PA8c.3a/b typography сохранены. SkiaSharp/native
  4.155.0, ABI, App/DI/lifecycle contracts не менялись; INF5 остаётся частичным.

## Проверки готовности

| 2026-11-09, scope | Фактический результат |
| --- | --- |
| UI xUnit | 1224/1224 каждый Debug/Release, failed0/skipped0; 40 новых SplitView cases |
| Hosting xUnit | 154/154 каждый Debug/Release, failed0/skipped0 |
| Editor xUnit | 1412/1412 каждый Debug/Release, failed0/skipped0 |
| Native demo | source Debug/published Release × OpenGL/Vulkan: 4 успешных profiles, nested axes/input/state/idle/disposal; sessions0, Vulkan warning/error0 |
| Independent package consumer | 3 fresh local nupkg, отдельный cache/feed, без ProjectReference; по21checks Debug/Release, build0errors/0warnings |

Native input программно routed в реально рисуемом окне. Screenshot OpenGL Light
просмотрен. Source demo build0errors/3 прежних warnings в View2/SettingsFormSmoke;
в новых C# файлах warnings не наблюдались. Общая рабочая версия0.2.5.2-alpha
не изменена этой сессией; delivery proof использует0.2.5.2-splitview.20261109.1.
Полные solution/Aether tests, actual Studio consumer и release matrix не запускались.

Прежние UI/TextBox/backdrop/fonts результаты сохраняют свои даты и scopes:
[line fit](HISTORY.md#textbox-line-fit-2026-11-08),
[Vulkan backdrop](HISTORY.md#vulkan-backdrop-2026-11-08),
[default fonts](HISTORY.md#default-fonts-2026-11-08).
[Полный предыдущий STATUS](HISTORY.md#ui-status-before-split-view-2026-11-09).

## Блокеры и ограничения

- SplitView: physical held-button/Esc/OS capture, release вне настоящего окна,
  multi-monitor DPI и системный accessibility не доказаны routed tests.
  Collapse/docking/cursor/persistence policy не входят в v1. Synthetic scale1/1.5/2
  проверена отдельно; local CPU package consumer не заменяет fresh-package GPU matrix.
- PA8c.0 current-font visual baseline, включая прежний дополнительный shadow-overlap
  2pixels delta3/255, остаётся. Automatic opsz/arbitrary axes/per-glyph fallback не добавлены.
- Numeric physical arrows/modifiers/captured Esc и K3 physical100/200%/multi-monitor
  по-прежнему требуют своего proof; UiKey.None в automation не считается дефектом контрола.
- K7: прежний240-window run failed, GDI23→137/USER26→26, screen HDC в NVIDIA
  ICD32.0.16.1742. Поиск workaround остановлен пользователем; этим срезом не возобновлён.
- K8 device/context loss, VRAM/resource trends и final alpha/release matrix открыты.
  K9 имеет прежний managed baseline; новые rendering options требуют измерений.

## Следующий конкретный шаг

Передать Studio готовый SplitView API и проверить его actual layout/popup/capture/
draft scenario у consumer. Независимые ветки: [ED5b](../engine/EDITOR_PLAN.md#ed5b-translation),
PA8c.0 по наблюдаемому visual дефекту, INF5 по реальному diagnostics consumer.
K3/K7/K8 и wider release остаются отдельной приёмкой.

<!-- Совместимость прежних ссылок STATUS; записи перенесены в HISTORY. -->
<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-проверки--агентный-callback-run2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
Прежние датированные разделы — в [полном архиве](HISTORY.md#status-before-planning-revision-2026-11-05).

<a id="alloy-status-before-dep1-2026-11-15"></a>
## Previous alloy STATUS before DEP1 — 2026-11-15

# Alloy / Argentis: состояние и точка продолжения

**2026-11-12 — SkiaSharp/native обновлены до4.156.0.**
Exact source build SkiaM156, bundled Windows x64 DLL9075712bytes и metadata
согласованы с уже выбранным managed package. ABI1/48bytes/ownership и C# API прежние.
GENERAL/HOST patch сохранён; explicit source pins, upstream NuGet isolation,
VS default MSVC/Spectre и installed SDK selection проверены.
[Native/delivery guide](../../TrueMoon.Alloy.Rendering.Skia/README.md),
[manifest/команды/SHA](SKIASHARP41560_RESULTS.json),
[история и предыдущий STATUS](HISTORY.md#skiasharp-41560-2026-11-12).

| Фактическая проверка | Результат |
| --- | --- |
| Native source build |1475steps/104.27s/exit0;5exports; actual ABI1/48bytes |
| Source Debug/published Release |по18readbacks,36GPU compositions,3backend compare и18shadow/typography captures/12comparisons; Vulkan validation0/0 |
| Alloy/Hosting/Editor Debug и Release |по1224/171/1496passed; failed/skipped0 |
| Solution non-incremental Debug |0errors/1556warnings |
| Fresh NuGet |10packages,36App+4direct cases; omitted-analyzer failure ожидаем;435source hashes stable |
| Negative gates |old native155 и stock156безexports exit2; unknown source rejected; patch idempotent155/156 |

Потребителям нужно пересобрать/перепубликовать outputs с matching native DLL.
Native producer использует upstream SDK10.0.404; consumers — общий net11/SDK11
profile. Исторические CORE8/Player результаты сохранены в HISTORY со своими датами;
нового native Player/full Aether acceptance здесь нет. UI functional queue прежняя:
PA8c.0 visual baseline, physical input/DPI/OS capture, K7 GDI soak,
K8/device-loss/VRAM и release matrix сохраняют отдельные критерии.

<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>

<a id="dep1-2026-11-15"></a>
## DEP1 dependency refresh — 2026-11-15

Новая полная D/R проверка, six-package version refresh и согласованная native Skia4.156.1 поставка выполнены в [единственной межмодульной записи](../core/HISTORY.md#dep1-2026-11-15). Прежние manifests и функциональные gates сохранены; точный scope нового запуска — в записи Core.

<a id="skiasharp-41570-2026-11-18"></a>
## 2026-11-18 — SkiaSharp 4.157.0 и расширенная Windows x64 DLL

Version 1.2611.18.9-alpha. Официальный nupkg и GitHub tag совпали по родительскому
commit `2a53a3c8641073bc914c63ee158bbf62b8a0bb92`, Skia gitlink
`51cb594d773b5383a45065ea3c8cbec398ad2c36`. SHA256 официального SkiaSharp nupkg
`EFD16D3F8FF965F6CDD1F66FBD422B9985B78B22DA3AB5D10C5EAB3B40CF3327`.
[NuGet](https://www.nuget.org/packages/SkiaSharp/4.157.0),
[релиз](https://github.com/mono/SkiaSharp/releases/tag/v4.157.0).

`BuildNativeInterop.ps1 -InstallToRenderer -WindowsSdkVersion 10.0.26100.0`
собрал 1479 целей из свежего checkout с MSVC 14.52.37025/Spectre, Python 3.13.18,
Ninja 1.13.2 и SDK .NET 10.0.404. Применены Vulkan GENERAL/HOST и экспорты TrueMoon,
ABI v1/48 байт. Процесс завершился с exit 0 за 163 с, с предупреждениями MSVC
и LNK4199 для отключённого Direct3D. DLL 9 207 808 байт.
[Ревизии, SHA DLL и патча](../../TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.build.json).

- Restore решения разрешил SkiaSharp и официальные NativeAssets 4.157.0.
  Сборки решения Debug и Release завершились с 0 ошибок и 1506 предупреждениями
  в каждой конфигурации. Полные suites Alloy 1224, Hosting 171, Aether Editor
  1507 и Player 17 прошли в обеих конфигурациях. Отчёт
  `TestResults/SkiaSharp41570-20261118/managed/verification.json`, SHA256
  `0F10B4F7A9FA76902EF5E57F82AD33576E13BC28C7FBD7ADB90779EA927DC5B9`.
- Source Debug и published Release проверили совпадение SHA загружаемой DLL.
  В каждом профиле пройдены ABI, 18 Vulkan readback, 36 внешних композиций,
  3 сравнения raster/OpenGL/Vulkan и frosted-shadow профиль с 18 кадрами
  и 12 сравнениями. Vulkan validation 0/0, включая teardown. DLL M156
  отклонена по версии, штатная M157 — по отсутствующим экспортам.
  Отчёт `TestResults/SkiaSharp41570-20261118/native-probes/native-probes.json`,
  SHA256 `078728ADBF923E01C3A1D46040D4F7535C8D9CE121A97E8BCA71A42CA2C8070B`.
- `ManualTests/AlloyPackageConsumer/RunPackageSmoke.ps1` проверил 10 свежих
  локальных архивов, 36 App и 4 прямых сценария, а также ожидаемый отказ
  без analyzer. SHA DLL совпал в архиве renderer и независимых потребителях.
  Отчёт `TestResults/AlloyPackages/skia-41570-20261118-01/summary.json`,
  SHA256 `A8DFE494C1CCFBB29406943C6CA1BB9AA6CAE4DD50625A5B11BE5FD092780820`.

<a id="alloy-status-before-review-2026-11-20"></a>

## Alloy STATUS до ревизии 20.11.2026

# Alloy / Argentis: состояние и точка продолжения

**2026-11-20 — Editor ARCH1f.5, переимпорт и сборка во время Playing.**
В реальном окне проверены переимпорт через панель статуса, Build через меню
и Replace через диалог с предложенным BuildId. Диалог ошибки устаревшего
импорта закрывается штатным действием. После этого Vulkan показывает прежний
кадр до подтверждения замены.
[Приёмка](../engine/HISTORY.md#arch1f5-editor-playing-texture-workflow-2026-11-20).

**2026-11-20 — Editor ARCH1f.5, горячая замена текстуры в Playing.**
Маршрутизованный ввод выбрал BuildId в меню проекта. После Replace в том же
окне показан кадр нового Runtime с новой ревизией текстуры. Кадры до замены
совпали побайтно после переимпорта PNG и публикации кандидата.
[Приёмка](../engine/HISTORY.md#arch1f5-editor-texture-replace-2026-11-20).

**2026-11-20 — Editor ARCH1f.5, переимпорт внешней PNG.**
Панель статуса в реальном окне показала «Импорт устарел» после правки файла.
Клавиша Enter активировала «Переимпортировать». Vulkan показал новый texel
с теми же остальными цветами и неизменным правым слотом.
[Приёмка](../engine/HISTORY.md#arch1f5-editor-texture-reimport-2026-11-20).

**2026-11-20 — Editor ARCH1f.5, текстурированная сцена после перезапуска.**
Маршрутизованный ввод в реальном окне прошёл путь от меню импорта и каталога
до сохранения сцены. После перезапуска показаны те же четыре texels и
одноцветный соседний слот. RGBA-хеш области viewport совпал в шести профилях.
[Приёмка](../engine/HISTORY.md#arch1f5-editor-texture-restart-2026-11-20).

**2026-11-19 — Editor ED4i, восстановление материала слота.** Нативные клики
выбрали белый материал левого слота и сохранили сцену. В новом процессе
инспектор показал белый слева и зелёный справа, Vulkan воспроизвёл кадр.
[Приёмка](../engine/HISTORY.md#ed4i-material-slot-restart-2026-11-19).

**2026-11-19 — Editor ARCH1g.2p.** Меню проекта и общий диалог пути проводят
первичный импорт, затем каталог показывает новую модель. Маршрутизованные
клики проверили отмену диалога, повтор импорта, размещение и сохранение.
[Приёмка](../engine/HISTORY.md#arch1g2p-2026-11-19).

**2026-11-19 — Editor ED4i, два слота материала.** Инспектор показывает
именованные строки выбора. Нативные клики подтвердили Apply одного материала
и сохранение пикселей соседнего слота. Чтобы изменить другой слот, сначала
нужно вернуть исходную привязку.
[Приёмка](../engine/HISTORY.md#ed4i-material-slots-2026-11-19).

**2026-11-19 — Editor ED4i, диагностика ссылок.** Панель инспектора показывает
ID отсутствующего меша или привязки. После возврата импорта диагностика
исчезает, Build снова показывает модель на Vulkan.
[Приёмка](../engine/HISTORY.md#ed4i-reference-diagnostics-2026-11-19).

**2026-11-19 — Editor ED4i, вернуть материал меша.** Кнопка рядом с выбором
материала открывает правку текущего экземпляра. Нативный сценарий подтвердил
Cancel, Apply, Undo и Redo через общий инспектор и меню.
[Приёмка](../engine/HISTORY.md#ed4i-material-reset-2026-11-19).

**2026-11-19 — Editor ED4i, перезапуск.** В новом процессе инспектор показал
те же меш и материал после открытия сохранённой сцены. Vulkan подтвердил
совпадение пикселей видимой геометрии из новой сборки.
[Приёмка](../engine/HISTORY.md#ed4i-render-binding-restart-2026-11-19).

**2026-11-19 — Editor ED4i, выбор ресурсов MeshRenderer.** Инспектор получил
строки выбора меша и материала с прокручиваемыми списками. Клики в нативном
host провели черновик через Apply и один Undo. Vulkan сравнил кадры трёх
сборок.
[План и приёмка](../engine/EDITOR_PLAN.md#ed4i-next).

**2026-11-19 — Editor ARCH1g.2o.** Строка каталога моделей получила действие
добавления в сцену. Маршрутизованные клики в нативном host подтвердили
добавление, Undo/Redo и Save. После повторного открытия сборка показала
сохранённую модель в Vulkan на Cobalt и Microsoft DI.
[Проверки Editor](../engine/HISTORY.md#arch1g2o-2026-11-19).

**2026-11-18 — SkiaSharp 4.157.0 и нативная Skia M157.**
Version **1.2611.18.9-alpha**. DLL пересобрана для Windows x64 с Vulkan
GENERAL/HOST и ABI v1. Решение собрано в Debug и Release. Пройдены
2919 тестов Alloy, Hosting, Aether Editor и Player в каждой конфигурации.
Проверены загрузка, Vulkan readback, композиция, raster/OpenGL/Vulkan и
размытие в Source Debug и published Release, validation 0/0. Независимые
потребители прошли 40 сценариев на свежих локальных пакетах.
[Ревизии и SHA](../../TrueMoon.Alloy.Rendering.Skia/NativeAssets/win-x64/libSkiaSharp.build.json),
[приёмка](HISTORY.md#skiasharp-41570-2026-11-18).

16.11.2026 — документационная фиксация [UIQA-DOC](PLAN.md#ui-testing-guidance):
добавлена [инструкция UI-проверок](UI_TESTING.md), ссылки из AGENTS/docs README и
GOLDEN_TESTS. API и ссылки сверены; новых build/test/native прогонов нет.
Виртуальный native backend/общий test driver не добавлены; physical/GPU gates
сохраняются. Общая Version не менялась: production и пакеты не изменены.

**2026-11-15 — SkiaSharp/native4.156.1 и RichTextKit0.6.173 проверены.**
Обновление входит в [DEP1](../core/PLAN.md#dep1-dependency-refresh);
[полные результаты](../core/HISTORY.md#dep1-2026-11-15), [manifest/SHA](../core/DEPENDENCY_REFRESH_20261115.json).

Extended Windows x64 DLL9076224bytes пересобрана из exact NuGet parent/Skia gitlink;
GENERAL/HOST patch, ABI1/48bytes/ownership и C# source/API прежние. Ревизии,
toolchain и native SHA 4.156.1 указаны в [отчёте DEP1](../core/HISTORY.md#dep1-2026-11-15).
[Рецепт и consumer delivery](../../TrueMoon.Alloy.Rendering.Skia/README.md).

| Проверка15ноября | Результат |
| --- | --- |
| Native source build |exit0,127.76s с setup, MSVC14.51.36231/SDK10.0.26100.0 |
| Source Debug/published Release |ABI1/48bytes,18readbacks/36compositions/3backend compare/18captures/12comparisons каждый, validation0/0 |
| Negative gates |old155/stock156 exit2; unknown pin rejected; patch idempotent |
| Полные suites D/R |Alloy1224/Hosting171/Editor1507passed/config, failed/skipped0 |
| Solution D/R |0errors/1570warnings, diagnostic location/ID sets прежние |
| Fresh NuGet |10packages,36App+4direct cases, omitted-analyzer failure expected;435source hashes stable |

Потребителям нужно rebuild/publish с matching native asset. [Предыдущий STATUS](HISTORY.md#alloy-status-before-dep1-2026-11-15)
и прежние manifests сохраняют свои даты. UI functional queue PA8c.0/physical input/
DPI/K7 GDI soak/K8 device-loss/VRAM/release matrix не закрываются этим обновлением.

<a id="текущие-проверки--wsi-stages2026-10-10"></a>
<a id="предыдущие-проверки--hosting-dispatcher2026-10-10"></a>
<a id="предыдущие-проверки--wglthread-lifetime2026-10-10"></a>
<a id="предыдущие-проверки--lifecycleresize2026-10-10"></a>
<a id="предыдущие-проверки--textboxname-smoke2026-10-10"></a>
<a id="предыдущие-проверки--интеграция-в-main2026-10-10"></a>
<a id="предыдущие-ui-проверки--code-run2026-10-09"></a>
<a id="последнее-изменение-формата--2026-10-09"></a>
[Исторические проверки](HISTORY.md#alloy-status-before-dep1-2026-11-15).

<a id="pa8c0-shadow-overlap-2026-11-20"></a>
## PA8c.0 — перекрытие теней у нижнего RichText-поля, 20.11.2026

В версии `1.2611.20.5-alpha` сценарий открывает подсказку нижнего
RichTextEditor через routed hover. Тема Light, логическая область 740×650,
синтетический масштаб 2×, framebuffer 1480×1300. Проба сохраняет исходные
PNG raster/OpenGL/Vulkan, полноразмерные diff PNG и фрагменты 48×48 пикселей,
увеличенные в 8 раз по ближайшему пикселю. JSON содержит логические bounds,
хеши шрифтов и DLL, сведения о backend и драйвере, время захвата и
полноэкранный diff. Допуск остался 2/255 в однородных областях и 32/255 в
симметричном однопиксельном окружении контрастного края.

Source Debug и published Release дали одинаковые логические bounds и
одинаковые расхождения. В обоих сравнениях с raster за допуск вышли только
пиксели `(1077,457)` и `(1078,457)`. На обоих raster даёт `FEFEFEFF`,
OpenGL и Vulkan — `FBFBFBFF`. Эти координаты и значения совпали с
архивным raster/OpenGL случаем UIA3d.2. Проба записала все кадры и вернула
код 1 после записи отчёта.

| Сценарий Debug | OpenGL и Vulkan за допуском относительно raster | Первый архивный пиксель |
| --- | --- | --- |
| Нижняя подсказка с тенями и frosted-меню | По 2 пикселя | Raster `FEFEFEFF`, GPU `FBFBFBFF` |
| `--design-no-shadows` | По 0 пикселей | Все `FFFFFFFF` |
| `--design-opaque-menu` | По 2 пикселя на тех же координатах | Raster `FEFEFEFF`, GPU `FBFBFBFF` |

Контроль со штатной верхней подсказкой прошёл 18 кадров и 12 сравнений
на raster/OpenGL/Vulkan. Vulkan Validation во всех прогонах сообщил 0 ошибок
и предупреждений с учётом освобождения ресурсов. Windows x64, SDK 11.0.100,
SkiaSharp 4.157.0, NVIDIA GeForce RTX 5070 Ti. Драйвер OpenGL 621.14.
Хеш использованной DLL совпал с `NativeAssets/win-x64/libSkiaSharp.dll`.

Время одного захвата включает создание UI-сцены, layout, draw, readback и
её освобождение. Source Debug дал 538.3/40.8/127.0 мс, published Release —
525.4/40.7/107.0 мс для raster/OpenGL/Vulkan соответственно.

| Отчёт под `TestResults/PA8c0-shadow-overlap-20261120-01` | SHA256 |
| --- | --- |
| `source-debug/report.json` | `CA3ABAD042F968F875203907BB941D166CDB32E898925E50E42160DE4988CBAC` |
| `published-release/report.json` | `D758A80BF1D6803648DC0532AA30525318BE5B1E9428D60E7DA1874503FD7448` |
| `standard-control/report.json` | `D8EF5BEA45EEB34177C0C883C7B2B8607C79D861CF32B966D93FA7A253166E37` |
| `no-shadows/report.json` | `BA39B8B62879C452E8F240638C9A436E3C98517901605EDFF8951AC3BA7F5CBA` |
| `opaque-menu/report.json` | `A785B488C83ADE563D13D06BD373AFBA03C19C737B97118DDA99F8EB5E550A5D` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#validation-icons-and-shadows).

<a id="pa8c0-shadow-contributions-2026-11-20"></a>
### PA8c.0 — отдельный вклад теней панели и подсказки, 20.11.2026

Четыре сочетания прогнаны на исходной сцене Light 2× в source Debug и
published Release. У отключённой тени пробы меняют только альфу на ноль.
Геометрия и параметры теней, границы элементов, тень меню и контроль его
размытия совпали во всех вариантах для каждого backend. Кадры с обеими
тенями побайтно совпали с кадрами первого среза.

| Видимые тени панели и подсказки | Raster RGB | OpenGL RGB | Vulkan RGB | Пикселей за допуском на GPU относительно raster |
| --- | --- | --- | --- | --- |
| Ни одной | 255 | 255 | 255 | 0 |
| Только панель | 255 | 254 | 254 | 0 |
| Только подсказка | 254 | 252 | 252 | 0 |
| Обе | 254 | 251 | 251 | 2 |

В таблице указан общий уровень RGB для каждого из двух пикселей
`(1077,457)` и `(1078,457)`, альфа везде 255. На этих координатах
тень панели даёт межбекендную разницу 1/255, тень подсказки — 2/255.
Оба вклада вместе дают 3/255. Каждый изолированный вариант проходит
полноэкранные сравнения с прежним допуском. С обеими тенями за допуск
выходят те же две точки на OpenGL и Vulkan.

Сохранены 24 полноразмерных исходных кадра, 16 полноэкранных сравнений,
увеличения 8× и diff PNG. Во всех 8 прогонах Vulkan Validation сообщил
0 ошибок и предупреждений с учётом освобождения ресурсов. SkiaSharp 4.157.0,
проверена та же нативная DLL. Сводка
`TestResults/PA8c0-shadow-contributions-20261120-01/matrix.json` содержит
относительные пути и SHA256 кадров и отчётов. SHA256 сводки
`267E2652797C4D33DD2BC4474FA1BDD750F8FDBBBEA59ACBDC585D9EEE16F9E2`.
[Параметры раздельного прогона](../../ManualTests/AlloyVulkanTest/README.md#validation-icons-and-shadows).

<a id="pa8c0-fractional-typography-2026-11-20"></a>
### PA8c.0 — мелкий текст, каретка, выделение и тонкие линии при 1,25× и 1,75×, 20.11.2026

В сцене Light с логической областью 368×208 использован штатный Segoe UI Variable
Text. Образцы латиницы и кириллицы имеют размеры 11, 12 и 14 и веса 400 и 600.
Горизонтальные и вертикальные линии и контуры толщиной в одну логическую единицу
проходят по целым и дробным координатам. Проба перемещает каретку клавишами в
сфокусированном TextBox, затем выделяет `Привет` клавишами с Shift при том же
конечном положении каретки. Фиксируются размеры изменённых пикселей и совпадение
логических границ элементов на всех бэкендах.

| Масштаб | Кадр 1:1 | Каретка, физ. пиксели | Выделение raster / GPU, физ. пиксели | Пикселей линий с любой разницей raster / GPU |
| --- | --- | --- | --- | --- |
| 1,25× | 460×260 | 3×21 | 50×21 / 51×21 | 630 |
| 1,75× | 644×364 | 2×29 | 71×29 / 72×29 | 884 |

Каретка совпала по положению и размеру на всех бэкендах. Левая граница
выделения на GPU сместилась на один физический пиксель влево относительно raster.
Во всех кадрах область образцов текста совпала побайтно на raster, OpenGL и
Vulkan. OpenGL и Vulkan совпали во всех областях и обоих состояниях. Для каждой
пары raster и GPU число пикселей с любой разницей в области поля составило
1262/1457 при 1,25× и 2388/2568 при 1,75× для каретки/выделения соответственно.
Все сравнения кадра и отдельных областей прошли с допуском 2/255 и симметричным
окружением радиуса 1 с допуском 24/255 на контрастных краях для raster/GPU.
Для OpenGL/Vulkan применялся допуск 2/255 в той же координате. Региональный
замер использует соседние пиксели полного кадра и на границе области.

Source Debug и published Release прошли по 12 сравнений. Сохранены 24 кадра
1:1, 72 фрагмента 4× с копированием ближайшего пикселя и 24 полноразмерных diff
PNG. SHA256 всех 60 PNG совпали между конфигурациями. В каждом прогоне Vulkan
Validation сообщил 0 ошибок и 0 предупреждений. Windows x64, SDK 11.0.100,
SkiaSharp 4.157.0, NVIDIA GeForce RTX 5070 Ti, драйвер OpenGL 621.14. Хеш
загруженной DLL совпал с `NativeAssets/win-x64/libSkiaSharp.dll`. Отчёт также
содержит хеши системных файлов шрифтов и время построения сцены, ввода, трёх
захватов и освобождения ресурсов. Масштаб задан через тестовый viewport.
Контрольный прогон теней с общим компаратором повторил прежние два пикселя за
допуском для каждого GPU.

| Отчёт под `TestResults/PA8c0-fractional-typography-20261120-05` | SHA256 |
| --- | --- |
| `source-debug/report.json` | `B7B4E3EE33A24A5D4C5C0090E4D08942D2E8AF4F3C6972B60FB178A5879F2A09` |
| `published-release/report.json` | `C52E671BA688F3AEEA7C1FCD075BBD245D43F377E011DCAA8EB9C750CC4A718B` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#fractional-typography-and-thin-lines).

<a id="pa8c1-text-composition-2026-11-21"></a>
### PA8c.1 — мелкий текст в трёх вариантах композиции, 21.11.2026

Те же шесть образцов Segoe UI Variable Text из PA8c.0 отрисованы при
синтетических масштабах 1,25× и 1,75× на raster, OpenGL и Vulkan. Латиница и
кириллица, размеры 11, 12 и 14, веса 400 и 600. Логическая область 368×100,
кадры 460×125 и 644×175. Проба использует текущие настройки текста Alloy.

| Композиция | Различия между бэкендами при 1,25× и 1,75× |
| --- | --- |
| Непрозрачный фон Light | Полные кадры совпали побайтно |
| Панель с общей непрозрачностью 60% поверх двухцветного фона | OpenGL и Vulkan совпали. Raster отличается от каждого GPU на 1815 и 3481 пиксель соответственно, максимум 1/255 на канал |
| Прозрачная промежуточная текстура с текстом, наложение 1:1 на тот же двухцветный фон | Полные кадры совпали побайтно. Смешивание premultiplied RGBA совпало с расчётом на каждом пикселе |

На raster промежуточный снимок накладывается на отдельную поверхность Skia.
На OpenGL текстура компонуется в заимствованный FBO, на Vulkan — в целевое
изображение композитора через аренду VkImage. Чтение итогового кадра идёт
после композиции. Исходная текстура читается отдельно для проверки альфа-канала.

Границы отпечатков глифов совпали для всех шести образцов в 72 попарных
проверках на конфигурацию. Покрытие, восстановленное по контрасту красного
канала на непрозрачном фоне, точно совпало с альфа-каналом промежуточной
текстуры. В полупрозрачной панели восстановленное покрытие отличается максимум
на 1/255. Логические границы совпали во всех режимах и на всех бэкендах.

В source Debug и published Release прошли по 18 сравнений между бэкендами.
Vulkan Validation сообщил 0 ошибок и 0 предупреждений. Для каждого прогона
сохранены 18 итоговых кадров 1:1, 18 фрагментов текста 4×, 6 промежуточных PNG
с альфа-каналом и 18 полноразмерных diff PNG. Все 60 PNG совпали по SHA256
между конфигурациями. Контрольный `--fractional-typography` повторил все 60 PNG
из PA8c.0. Контроль `--backend-compare` прошёл на трёх бэкендах, validation 0/0.
Windows x64, SDK 11.0.100, SkiaSharp 4.157.0, NVIDIA GeForce RTX 5070 Ti,
драйвер OpenGL 621.14. Загруженная DLL совпала по SHA256 с DLL в репозитории.

| Отчёт под `TestResults/PA8c1-typography-composition-20261121-01` | SHA256 |
| --- | --- |
| `source-debug/report.json` | `BDC64547AD5E575BF09FE539393242A349B85845F947CE069CC62E7DEE6D1BE7` |
| `published-release/report.json` | `8C2677DB9E2FB82ECFF2E568C885F0707C48A6CA5BF14D1321D5DA6A68D79941` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#small-text-composition).

<a id="pa8c1-text-rendering-modes-2026-11-21"></a>
### PA8c.1 — сглаживание, hinting и дробная позиция, 21.11.2026

Те же шесть образцов Segoe UI Variable Text при 1,25× и 1,75× отрисованы
на raster, OpenGL и Vulkan. Непрозрачный фон, панель с непрозрачностью 60%
и промежуточная текстура сохраняют цвета и размеры первого среза. Проба
берёт размещение и метрики из штатного UI, задаёт одно свойство `SKFont`
за раз и сравнивает исходную позицию с дополнительным горизонтальным
сдвигом на 0,5 физического пикселя. Штатные параметры в этом окружении —
`Antialias`, `Normal`, `Subpixel=false`, `BaselineSnap=true`.

| Режим | Результат относительно штатных параметров |
| --- | --- |
| `Antialias` явно, `Slight` и `Full` по отдельности | Каждый совпал побайтно во всех 36 сочетаниях масштаба, бэкенда, композиции и позиции |
| `Alias` | Изображение изменилось во всех 36 сочетаниях. Альфа-канал промежуточной текстуры стал бинарным |
| Запрос `SubpixelAntialias` | Изображение изменилось во всех 36 сочетаниях. При 1,25× на Vulkan и исходной позиции частичное покрытие выросло с 1983 до 3003 пикселей в промежуточной текстуре |
| Hinting `None` | Изображение изменилось во всех 36 сочетаниях |
| `Subpixel=true` | Изображение изменилось во всех 36 сочетаниях относительно `Subpixel=false` |

Сдвиг начала строки на 0,5 px измерен по горизонтальному центру покрытия
в альфа-канале текстуры. В штатном режиме диапазон составил 0,416–0,765 px
при 1,25× и 0,346–0,771 px при 1,75×. При `Subpixel=true` диапазоны составили
от −0,501 до 1,544 px и от −0,112 до 0,720 px соответственно. Это замер
распределения покрытия по целой строке при фиксированном layout. Для выбора
настроек позиционирования нужны отдельные замеры координат глифов и advances.
Запрос LCD измерен на штатных offscreen-целях и при их композиции на этой машине.

Контроль `--typography-composition` побайтно подтвердил 18 кадров и 6 исходных
текстур для штатных настроек и исходной позиции. Проба рисует напрямую в
Skia, чтобы управлять параметрами глифов. На OpenGL композиция выполняется
во второй поверхности того же GPU-контекста, на Vulkan используется композитор
хоста с арендой VkImage. Итоговое смешивание промежуточных текстур совпало
с расчётом premultiplied RGBA на каждом пикселе.

Source Debug и published Release сохранили по 324 кадра 1:1, 324 фрагмента 4×
и 108 промежуточных PNG с альфа-каналом. Все 756 PNG совпали по SHA256 между
конфигурациями. В каждой конфигурации выполнены 522 сравнения режимов и
позиций и 324 сравнения между бэкендами. Максимум raster/GPU — 2/255 на канал,
OpenGL/Vulkan — 1/255. Vulkan Validation 0 ошибок и 0 предупреждений.
Windows x64, SDK 11.0.100, SkiaSharp 4.157.0, NVIDIA GeForce RTX 5070 Ti,
драйвер OpenGL 621.14. Хеш нативной DLL совпал с репозиторием.

| Отчёт под `TestResults/PA8c1-typography-modes-20261121-02` | SHA256 |
| --- | --- |
| `source-debug/report.json` | `603F32B2CC846E0168F42E5A981AA291118514E89420FDC87FB4295B87D79A2D` |
| `published-release/report.json` | `68D8A56BDB000A0B05598A8F361A1A1D1529CAFA2DE3DB9A6C6481A3CBA9ED0C` |
| `retained-control/report.json` | `1F0533EF1DE9460B097C63226CC3D8877C0BAE5D598482F9649296644BC63CA2` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#small-text-rendering-modes).

<a id="pa8c1-isolated-glyphs-2026-11-21"></a>
### PA8c.1 — позиции, advances и отсечение отдельных глифов, 21.11.2026

`A V i j Ё ф` отрисованы по одному глифу в ячейке. Segoe UI Variable Text,
11/12/14, 400/600, grayscale и normal hinting. Использованы масштабы 1,25×
и 1,75×, горизонтальные смещения 0 и 0,5 физического пикселя и оба значения
`SKFont.Subpixel`. Метрики получены из `SKFont` в логических единицах. Для
сверки в отчёте записаны те же метрики после масштабирования, а также
измеренные границы и альфа-центры каждого отпечатка.

| Масштаб | Перенос отпечатка при `Subpixel=false` | Сдвиг центра альфа-покрытия при `Subpixel=true` |
| --- | --- | --- |
| 1,25× | Точно +1 px, RGBA совпадает после переноса | +0,367…+0,614 px, среднее +0,492 px |
| 1,75× | Точно +1 px, RGBA совпадает после переноса | +0,451…+0,616 px, среднее +0,504 px |

Между режимами совпали все 36 advance и начальные позиции глифов,
вычисленные `SKFont.GetGlyphPositions` для той же последовательности.
Эти позиции следуют накоплению advance до shaping. Замер центра
покрытия относится к отрисованным глифам в прозрачной текстуре.

Проверены кадр без отсечения, прямоугольник от начала глифа до конца
его advance и контрольный отсекатель на целой координате у середины advance.
При отсечении по advance максимум потерь за один глиф составил 6 пикселей
при `Subpixel=false` и 8 при `Subpixel=true`. Например, `j` 14/600 при
1,75× и смещении 0,5 px потерял 6 и 8 пикселей соответственно при том же
advance. Контрольный отсекатель убрал ровно пиксели за заданной границей.
RGBA каждого сохранившегося пикселя совпал с кадром без отсечения.

Raster, OpenGL и Vulkan дали побайтно одинаковые прозрачные текстуры и
итоговые кадры во всех 72 парах бэкендов на конфигурацию. Наложение
premultiplied RGBA совпало с расчётом на каждом пикселе. Vulkan Validation
сообщил 0 ошибок и 0 предупреждений. В source Debug и published Release
сохранено по 72 кадра 1:1, 72 текстуры с альфа-каналом и 72 первых ряда
с увеличением 4×. SHA256 всех 216 PNG совпали между конфигурациями.
После выделения общего стенда захвата контроль `--typography-rendering-modes`
воспроизвёл SHA256 всех 756 PNG второго среза.

Windows x64, SDK 11.0.100, SkiaSharp 4.157.0, NVIDIA GeForce RTX 5070 Ti,
драйвер OpenGL 621.14. Хеш загруженной нативной DLL совпал с репозиторием.

| Отчёт под `TestResults/PA8c1-typography-glyphs-20261121-01` | SHA256 |
| --- | --- |
| `source-debug/report.json` | `663D8706DD1ED6167B6DD1ECFF29E8B97521C450F522F475C095FDCB705DA80B` |
| `published-release/report.json` | `88FE0101BA8D7290BE1C89ADAA726ACE8344A230877ADBEF83BEE9217E2D212A` |
| `modes-control/report.json` | `715F38461668FC38D6E588069BBA7B359F347BED42DCEB8E3B7C952F37B4F05F` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#isolated-glyph-positions-and-clipping).

<a id="pa8c3c-mixed-emoji-2026-11-21"></a>
### PA8c.3c — цветные эмоджи в TextBox, 21.11.2026

`TextBox.UseShapedText` подключает существующую раскладку RichTextKit.
Раскладка задаёт высоту строки и позиции каретки, используется для
рисования и пересоздаётся при изменении текста, стиля или сервиса.
По умолчанию `UseShapedText=false`. Версия `1.2611.21.1-alpha`.

В Light при размере шрифта 18 проверены `Готово ✅ · Автор 👩‍💻` и
контрольная строка `Готово · Автор`. RichTextKit выбрал Segoe UI Variable
Text 2.03 для обычного текста и Segoe UI Emoji 1.70 для двух эмоджи.
Три кодовые точки `👩‍💻` дали один глиф. У обоих эмоджи есть цветные
пиксели. Область текста на всех трёх бэкендах совпала побайтно с эталоном,
отрисованным по этим font runs. Высота обеих строк — 23,941, базовая линия
от верхней границы строки — 19,424 логических единиц.

Маршрутизованные Right и Left прошли все границы кластеров. Через `👩‍💻`
каретка переходит `17 ↔ 22` по индексам UTF-16 одним шагом. Видимая каретка
подтверждена в четырёх позициях около обоих эмоджи. Отключение опции
вернуло обычную отрисовку. После повторного включения прошла перерисовка
и сессия перешла в состояние покоя.

При 1,25× и 1,75× в source Debug и published Release прошли по шесть
полнокадровых сравнений raster/OpenGL/Vulkan. OpenGL и Vulkan дали одинаковые
кадры. Vulkan Validation сообщил 0 ошибок и 0 предупреждений. В каждой
конфигурации сохранены 6 кадров строки 1:1, 6 увеличений 4× и 24 кадра с
кареткой. SHA256 всех 36 PNG и `report.json` совпали между конфигурациями.
Windows x64, SDK 11.0.100, RichTextKit 0.6.173, SkiaSharp 4.157.0,
NVIDIA GeForce RTX 5070 Ti, драйвер OpenGL 621.14. Хеш загруженной DLL
совпал с репозиторием, хеши системных шрифтов записаны в отчёте.

Кадры и отчёты лежат под `TestResults/PA8c3c-emoji-20261121-02`.
SHA256 `source-debug/report.json` и `published-release/report.json` —
`07F97F8B515FB87027E4FB6D13DDA9488D0A2AC9D67DD5592DBEEBC7B0E740C4`.
Регрессии версии `1.2611.21.1-alpha` прошли в обеих конфигурациях. Alloy
1224, Alloy.Hosting 171 и Aether.Editor 1522 теста на конфигурацию. TRX лежат
в `TestResults/PA8c3c-emoji-20261121-01/regression-results`.

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#mixed-text-and-color-emoji).

<a id="pa8c2a-vector-icons-2026-11-21"></a>
### PA8c.2a — векторные значки панели Editor, 21.11.2026

В `EditorHeaderView` доступны Open, Save, Undo, Redo, Play, Pause и Stop.
Первые четыре кнопки привязаны к тем же командам, что меню «Файл» и «Правка».
При доступной ширине заголовка менее 368 логических единиц их группа
скрывается, действия доступны через меню. Кнопки занимают 32×32, значки —
16×16. Цвет выбирается по теме и состоянию действия.

Argentis хранит контуры в координатах 24×24. Skia рисует их через
`DrawPath`; разобранные контуры и краска принадлежат ресурсам поверхности.
`IconButton.UseVectorSymbol` включает контур для поддержанных символов.
Остальные `IconButton` и контексты без векторной возможности используют
геометрическую отрисовку. Версия `1.2611.21.2-alpha`.

Профиль использует настоящий `EditorHeaderView` с управляемыми моделями
команд. В Light и Dark при 1×, 1,25× и 1,75× на raster, OpenGL и Vulkan
проверены семь кнопок в обычном, нажатом и отключённом состояниях, активация
Enter и сохранение доступа к меню в узком режиме. Кадр сравнения показывает
векторные и прежние формы при одинаковом размере. Логические границы
совпали на всех бэкендах. Центры, взвешенные по контрасту, различались не
более чем на 0,220 px по X и 0,209 px по Y. Края видимой области различались
максимум на один физический пиксель.

В каждой конфигурации выполнены 54 парных сравнения кадров, по семь областей
на пару. В 32 из 378 сравнений областей есть пиксели за прежним допуском:
Open и Save при 1,25× между raster и GPU, Play при 1× и 1,75× между OpenGL
и Vulkan. Максимум — 9 пикселей за допуском в одной области. Пороги исходного
попиксельного сравнения сохранены. Результат геометрии и ввод проверяются
отдельно от попиксельного результата, карты различий сохранены.

В source Debug и published Release получено по 54 кадра 1:1, 54 увеличения
4× и 24 карты различий. Все 132 PNG и `report.json` побайтно совпали между
конфигурациями. Vulkan Validation 0 ошибок и 0 предупреждений во всех шести
запусках на конфигурацию. Windows x64, SDK 11.0.100, SkiaSharp 4.157.0,
NVIDIA GeForce RTX 5070 Ti, OpenGL 621.14. SHA256 DLL совпал с репозиторием.

Отчёты под `TestResults/PA8c2a-vector-icons-20261121-03`.
SHA256 `source-debug/report.json` и `published-release/report.json` —
`90560B61FE174846DE04655D5CDFEE99E7F433E2C44850D25A7C0D6EA6B518C4`.
Регрессии Alloy 1224, Hosting 171, Editor 1522 прошли в каждой конфигурации,
TRX сохранены в `regression-results`.

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#editor-vector-toolbar-icons).

<a id="pa8c1-textbox-positioning-2026-11-21"></a>
### PA8c.1 — дробная прокрутка в TextBox, 21.11.2026

Профиль использует однострочный `TextBox`, ввод через `UiSession` и штатную
службу раскладки Skia. В Light на синтетических масштабах 1,25× и 1,75×
проверена строка `AVij · Ёлка · Автор длинной строки · j  Ё` в Segoe UI
Variable Text размером 14. При каретке в конце строки изменение ширины поля
сдвигает начало строки влево на 0, 0,25, 0,5 и 0,75 физического пикселя.
Диагностический контекст меняет `SKFont.Subpixel` при отрисовке. Настройки
Alloy для приложений сохранены.

В таблице указано смещение центра покрытия последней `Ё` относительно
первой фазы в физических пикселях. Измерения совпали на raster, OpenGL
и Vulkan.

| Масштаб | `Subpixel` | 0 px | 0,25 px | 0,5 px | 0,75 px |
| --- | --- | ---: | ---: | ---: | ---: |
| 1,25× | false | 0 | 0 | −0,025 | −0,025 |
| 1,25× | true | 0 | −0,339 | −0,598 | −0,837 |
| 1,75× | false | 0 | 0 | −1,000 | −1,000 |
| 1,75× | true | 0 | −0,137 | −0,362 | −0,607 |

Клик перед последней буквой ставит каретку на ту же границу в обоих режимах.
`Shift+Left` выделяет последний символ, `End` возвращает каретку и прокрутку,
левый отступ сохраняет цвет фона. Все 48 парных сравнений строки в каждой
конфигурации уложились в допуск. В 16 парах OpenGL и Vulkan пиксели строки
совпали точно. Все восемь сравнений режима `false` со штатным raster
попиксельно совпали в области строки.

Source Debug и published Release дали по 48 кадров 1:1 и 48 фрагментов
4×. Все 96 PNG и отчёт побайтно совпали между конфигурациями. Vulkan
Validation дал 0 ошибок и 0 предупреждений при обоих масштабах.
Windows x64, NVIDIA GeForce RTX 5070 Ti, OpenGL 621.14. Проверки выполнены
на рабочей версии `1.2611.21.2-alpha`. SHA256 загруженной Skia DLL совпал с
поставляемым файлом `1D664EC789D08D769CA3EDC00FFB4BBFFB36879E5678EAE32F7626EFCB038D39`.

Файлы в `TestResults/PA8c1-textbox-positioning-20261121-02`.
SHA256 обоих `report.json` —
`059DD97EDF22396B147CFDD05B91B122A25CA98DE7FEF0DE0991286ECF258C0A`.
Масштаб задаётся профилем, события ввода маршрутизируются через `UiSession`.
[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#fractional-scrolling-in-textbox).

<a id="pa8c1-textbox-dark-bidirectional-2026-11-21"></a>
### PA8c.1 — дробная прокрутка TextBox в Dark в обоих направлениях, 21.11.2026

Профиль `--typography-textbox-positioning --dark-bidirectional --font-output <каталог> --validation`
повторяет замер на трёх строках Segoe UI Variable Text размером 14. Латиница
заканчивается на `W`, кириллица на `Д`, строка с номером сборки на `7`.
По два пробела отделяют измеряемый глиф от соседних символов и от каретки
в конце строки. Профиль проверяет чистые столбцы пикселей по краям области
замера. При синтетических 1,25× и 1,75× сужение поля сдвигает текст влево,
расширение возвращает его вправо. В обратном проходе кадр после Home сбрасывает
удерживаемое смещение, а End пересчитывает его для текущей ширины. Для сравнения
записываются четыре кадра после End на направление.

При каждом заданном шаге 0,25 физического пикселя в режиме `Subpixel=false`
центр покрытия оставался на месте или смещался на 1 px. В режиме
`Subpixel=true` диапазон смещения одного шага составил 0,057–0,497 px.
Среднее абсолютное отклонение от 0,25 px по всем шагам уменьшилось с 0,389 до
0,068 px. Разница измеренного смещения между бэкендами не превышала 0,0031 px.

На raster, OpenGL и Vulkan проверены отсечение текста у левого отступа, клик
на границе перед глифом, каретка, выделение между обеими границами глифа и
возврат прокрутки после End. В каждой конфигурации прошли 288 сравнений области
строки между бэкендами. В 144 сравнениях прямого и обратного прохода полностью
совпали кадры той же фазы. В 48 сверках режима `false` с обычным raster область
строки совпала точно. Контроль Light в Debug дал те же 96 PNG, что в первом
замере.

Source Debug и published Release дали по 288 кадров 1:1 и 288 фрагментов 4×.
Все 576 PNG и отчёт совпали побайтно между конфигурациями. Vulkan Validation
0 ошибок и 0 предупреждений при обоих масштабах. Windows x64, NVIDIA GeForce
RTX 5070 Ti, OpenGL 621.14, версия рабочей сборки `1.2611.21.2-alpha`. SHA256
загруженной Skia DLL совпал с поставляемым файлом
`1D664EC789D08D769CA3EDC00FFB4BBFFB36879E5678EAE32F7626EFCB038D39`.

Кадры и отчёты в `TestResults/PA8c1-textbox-dark-bidirectional-20261121-02`.
SHA256 обоих `report.json` —
`892430386435B7A2968AA58E1ABD86E4348DB0298FA6EF8BF045E08B8097D0A8`.
Замер использует `UiSession`, штатные метрики и диагностический контекст Skia
с переключаемым `Subpixel`. В приложениях действует прежняя настройка.
[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#fractional-scrolling-in-textbox).

<a id="pa8c1-textbox-renderer-positioning-2026-11-21"></a>
### PA8c.1 — дробное позиционирование TextBox на штатных Skia-поверхностях, 21.11.2026

`--typography-textbox-renderer-positioning --font-output <каталог> --validation`
использует `UiSession` и штатные raster, OpenGL и Vulkan поверхности. Матрица
повторяет три строки в Dark, четыре фазы с шагом 0,25 физического пикселя,
оба направления и синтетические масштабы 1,25× и 1,75×. Обратный проход
пересчитывает смещение через Home и End. Изучены обычная строка и
`UseShapedText=true`, каждый путь в штатном режиме и с явными `off` и `on`.

Профиль задаёт режим поверхности один раз до первой раскладки. Обычный
путь использует `SKFont.Subpixel`, формируемый путь передаёт значение в
`TextPaintOptions.SubpixelPositioning` RichTextKit. Штатный режим оставляет
параметр библиотеки. Все 144 кадра обычного текста в штатном режиме совпали
с `off`. Все 144 кадра формируемого текста в штатном режиме совпали с `on`.
Публичным точкам подключения оставлены прежние настройки.

Среднее абсолютное отклонение смещения центра покрытия глифа от шага
0,25 px, по всем строкам, направлениям, масштабам и бэкендам:

| Путь | Штатный | `off` | `on` |
| --- | ---: | ---: | ---: |
| Обычная строка | 0,389 px | 0,389 px | 0,068 px |
| Формируемая строка | 0,066 px | 0,389 px | 0,066 px |

С включённым режимом каждый шаг дал смещение от 0,057 до 0,497 px.
С выключенным режимом наблюдались остановки и целые пиксельные скачки.
В каждой фазе проверены чистый левый отступ, клик перед глифом, пиксели
новой каретки и выделения, точное восстановление кадра по End. Координаты
раскладки и результат ввода совпали во всех 576 сопоставлениях режимов.

В каждой конфигурации прошли 864 парных сравнения области строки между
бэкендами по существующему допуску и 432 попиксельных сравнения полного
кадра между направлениями. В 288 сравнениях соответствующих явных режимов
со штатным кадр совпал точно. В Debug и published Release по 864 кадра 1:1
и 864 фрагмента 4×, все 1728 PNG и JSON побайтно совпали между конфигурациями.
Vulkan Validation 0 ошибок и 0 предупреждений на каждом масштабе.

Версия `1.2611.21.3-alpha`, Windows x64, NVIDIA GeForce RTX 5070 Ti,
OpenGL 621.14. Штатный профиль цветных эмоджи в published Release прошёл шесть
сравнений бэкендов с Vulkan Validation 0/0. SHA256 Skia DLL совпал с
поставляемым файлом `1D664EC789D08D769CA3EDC00FFB4BBFFB36879E5678EAE32F7626EFCB038D39`.

В каждой конфигурации прошли регрессии Alloy (1224), Hosting (171) и
Aether.Editor (1522), без пропусков. TRX лежат в `regressions`.

Файлы в `TestResults/PA8c1-textbox-renderer-positioning-20261121-02`.
SHA256 обоих `report.json` —
`7AAEFEF89E143F0EC421A8C2F17415CE7E45A41A7750C78E29F7D2332090D586`.
[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#fractional-positioning-in-the-skia-renderer).

<a id="pa8c1-textbox-positioning-cost-2026-11-21"></a>
### PA8c.1 / PA8c.5 — стоимость дробного позиционирования TextBox, 21.11.2026

`--typography-textbox-performance --font-output <каталог>` сравнивает
`Subpixel=false` и `true` на штатных raster, OpenGL и Vulkan поверхностях.
Сцена содержит 12 обычных `TextBox` в Dark, три строки предыдущего среза
в четырёх рядах. Размер сцены 568×208 логических пикселей, масштаб
1,25× и 1,75× задан профилем. Проверены неподвижная перерисовка и четыре фазы
горизонтального смещения по 0,25 физического пикселя. Кадр Home между циклами
служит сбросом прокрутки и выполняется вне замера. Во всех измеренных
кадрах используется одна поверхность на серию.

Четыре независимых published Release процесса чередовали порядки off–on–on–off
и on–off–off–on. В каждом процессе 48 серий по 512 кадров после прогрева минимум
192 кадра и 200 мс, всего 98 304 измеренных кадра. Readback после каждой серии
подтвердил разницу режимов и одинаковые изображения при повторе того же режима
между процессами и конфигурациями. Отдельные короткие Debug и published Release
запуски с validation дали по 1536 кадров и 0 ошибок и предупреждений Vulkan.

Перед каждой серией профиль очищает процессный кэш шрифтов Skia и считывает
его после прогрева и измеренных кадров. Во всех сериях после очистки было
0 байт, после прогрева и замера — по две записи с одинаковым объёмом для
соответствующего режима на всех бэкендах. Лимит кэша на машине — 2 097 152 байт
и 2048 записей. Изменение относится к байтам процессного кэша Skia.

| Масштаб | Сценарий | Off, байт | On, байт | Отношение |
| --- | --- | ---: | ---: | ---: |
| 1,25× | Неподвижная перерисовка | 10 142 | 20 779 | 2,05× |
| 1,25× | Прокрутка | 10 142 | 30 649 | 3,02× |
| 1,75× | Неподвижная перерисовка | 14 145 | 30 366 | 2,15× |
| 1,75× | Прокрутка | 14 145 | 47 253 | 3,34× |

Для каждого процесса усреднены две медианы серий внутри режима. В таблице
приведён диапазон изменений Render при включении дробного позиционирования
для прокрутки по четырём процессам. Время — CPU wall time. OpenGL Render
включает Flush, Vulkan Render записывает команды Skia.

| Бэкенд | 1,25× | 1,75× |
| --- | ---: | ---: |
| Raster | −10,1%…+22,3% | −1,3%…+10,6% |
| OpenGL | −4,0%…+1,6% | −5,3%…+4,7% |
| Vulkan | −2,1%…+3,4% | −0,1%…+1,7% |

Направление изменения Render при прокрутке различалось между процессами
в каждом сценарии. Отдельно измеренное завершение Vulkan с Acquire и
ожиданием устройства при 1,75× заняло на 2,0–3,5 мкс больше во всех четырёх
прогонах. Типичные managed allocations Render на кадр в обоих режимах
составили 5088 байт на raster/OpenGL и 5136 байт на Vulkan. Отчёты содержат
все samples, включая выбросы, p95, аллокации owner thread и GPU completion.
GPU-атлас, GPU timestamps, физический DPI и оконный present вне этого замера.

Windows x64, NVIDIA GeForce RTX 5070 Ti, OpenGL 621.14, .NET SDK 11.0.100,
SkiaSharp 4.157.0, сборка `1.2611.21.3-alpha`. Segoe UI Variable Text, ревизия
2.03, SHA256 `27CA1AB4BD5AD3B0404EE6A9A03B143408DBD7E5A4C9E4B2054639C03FC0F682`.
SHA256 Skia DLL совпал с поставляемым файлом
`1D664EC789D08D769CA3EDC00FFB4BBFFB36879E5678EAE32F7626EFCB038D39`.

Данные под `TestResults/PA8c1-textbox-performance-20261121-01`. Таблица
фиксирует SHA256 измерительных `report.json`.

| Каталог | SHA256 |
| --- | --- |
| `release-off-first` | `5676238320EC2C63EE869FB5C014FFEE3355790C4AB9635E92D2640B07FA7CA5` |
| `release-on-first` | `072FBBF7F28F2EE4253F7433CC5F6C8D5D9DD7E9083CB44E3BC92CA6790D0EA7` |
| `release-on-first-repeat` | `37E3DB34A35D2A1997B458E46C7F444FD5B3D61E2EF5E8C98E4BF98A63A9F341` |
| `release-off-first-repeat` | `A51CF2A832A6351BED2498A3BBA15A6664B48C1026680E27FD503D11792B6B2C` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#textbox-positioning-performance).

<a id="pa8c1-inspector-positioning-cost-2026-11-21"></a>
### PA8c.1 / PA8c.5 — стоимость дробного позиционирования в инспекторе Editor, 21.11.2026

`--typography-inspector-performance --font-output <каталог>` использует
штатную фабрику `EditorInspectorView`, `EditorInspectorViewModel` и стили Editor.
Изолированный проект открывает в памяти документ с компонентами Transform,
Appearance, Interaction и полями пользовательской схемы. Сцена Dark
336×600 логических пикселей содержит числовые и булевы поля, многострочный
текст с цветными эмоджи. Внутренний переключатель задаётся поверхности до
первой раскладки для обычного пути Skia. RichTextKit использует своё штатное
дробное позиционирование в обоих режимах.

При синтетических 1,25× и 1,75× проверены неподвижная перерисовка и
горизонтальная прокрутка длинного значения `Transform.x`. В четырёх фазах
ширина поля убывает на 0,25 физического пикселя, каретка стоит в конце.
Перед новым проходом позиция сбрасывается через Home и End. Промежуточный кадр
после Home и чтение пикселей исключены из таймингов. Проверены текст поля,
неизменный документ ревизии 0, отсутствие черновика и идентичность поверхности.
Сцена открыта с пустой историей Undo.
Для сочетания бэкенда, масштаба, сценария и режима итоговый RGBA совпал между
всеми шестью процессами. Короткие запуски сохранили по 24 PNG и прошли
по 1536 кадров с Vulkan Validation 0/0.

Четыре published Release процесса чередовали off–on–on–off и on–off–off–on.
В каждом процессе 48 серий по 512 кадров после прогрева от 192 кадров и 200 мс.
Всего 98 304 измеренных кадра. В каждом процессе сравнивается среднее двух
медиан Render внутри режима. Ни одна серия не исключалась.

| Бэкенд | Неподвижно 1,25× | Неподвижно 1,75× | Прокрутка 1,25× | Прокрутка 1,75× |
| --- | ---: | ---: | ---: | ---: |
| Raster | −30,3%…+0,5% | −4,2%…−0,2% | +0,2%…+22,5% | −0,5%…+1,7% |
| OpenGL | −7,7%…+0,8% | −11,0%…+1,8% | −5,0%…+2,2% | −5,7%…+5,2% |
| Vulkan | −2,8%…+5,7% | −3,9%…+0,8% | −4,6%…+1,4% | −2,2%…+0,8% |

Первый процесс raster при 1,25× и прокрутке дал медианы 1636,4→2004,8 мкс
при включении. Остальные три дали 1072,0→1074,3, 1053,7→1060,0 и
1055,3→1059,9 мкс. Сильный разброс первой серии виден и в неподвижной
перерисовке. На OpenGL и Vulkan изменение времени Render при прокрутке
меняло знак между процессами. Замеры используют CPU wall time, а завершение
GPU и возврат текстуры Vulkan измерены отдельно. В частности, при 1,75×
и прокрутке время завершения Vulkan менялось от −14,4 до +10,8 мкс.

`GRContext.GetResourceCacheUsage` вернул 0 ресурсов и 0 байт сразу после
создания поверхности. С первого отрисованного кадра с кареткой в конце до
всех проверенных фаз после измерения значения были одинаковыми в обоих
режимах, масштабах и сценариях:

| Бэкенд | Число ресурсов Skia | Байты |
| --- | ---: | ---: |
| OpenGL | 6 | 12 728 320 |
| Vulkan | 9 | 12 793 856 |

Снимки относятся к кэшу данного контекста Skia. Raster выполняет отрисовку
на CPU. При прокрутке процессный кэш шрифтов вырос с 28 629 до 33 970 байт
при 1,25× и с 38 194 до 47 081 байта при 1,75×. Количество записей в кэше
шрифтов при этом изменилось с 13 до 11. Данные фиксируют состояние кэшей
в контрольных точках. Общая VRAM процесса и GPU timestamps остаются за
границами профиля, как и физический DPI, игровой viewport и оконный present.

Windows x64, NVIDIA GeForce RTX 5070 Ti, OpenGL 621.14, SDK 11.0.100,
SkiaSharp 4.157.0 и `1.2611.21.4-alpha`. SHA256 загруженной Skia DLL
совпал с поставляемым файлом `1D664EC789D08D769CA3EDC00FFB4BBFFB36879E5678EAE32F7626EFCB038D39`.
В каждой из Debug и Release прошли Alloy (1224), Hosting (171) и
Aether.Editor (1522), без пропусков. На published Release повторены три
контрольных профиля типографики — цветные эмоджи, производительность
группы TextBox и позиционирование на штатных поверхностях. Все три прошли
с Vulkan Validation 0/0. Отчёты, кадры и `regressions` с TRX в
`TestResults/PA8c1-inspector-performance-20261121-01`.
После уточнения проверки результата фабрики повторён короткий профиль
Debug и published Release в `TestResults/PA8c1-inspector-performance-20261121-02`.
Все 24 PNG и значения GPU-кэша в каждой конфигурации совпали с первым
коротким запуском. Vulkan Validation 0/0.

| Каталог | SHA256 `report.json` |
| --- | --- |
| `release-off-first` | `F7BD07295E12A24254688B2988C0339262C6A51E2808153DAB15BD633A5BD5F7` |
| `release-on-first` | `7DD500C5555A639321B3A6974351C4D8B380B257DADDE3BEDE3CE73EBB1CB392` |
| `release-on-first-repeat` | `B0832A278B00BC14B4319535EF972DB370F4C0D26EF9A57A97504CA017A23299` |
| `release-off-first-repeat` | `FFF4001205789C71D71D8C88DF5C497C810B1224290A4AA8B86E6D097CB0FD0E` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#editor-inspector-positioning-performance).

<a id="uia3d4-control-glass-2026-11-21"></a>
### UIA3d.4 — стеклянный стиль контролов и скруглённые поля, 21.11.2026

До среза `PanelBackdrop` и `MenuBackdrop` уже рисовали матовое стекло
у островков Editor, меню и некоторых всплывающих поверхностей. Обычные
поля и кнопки по умолчанию заливались сплошным цветом. В текущем срезе
получили общую стеклянную поверхность TextBox, RichTextEditor, NumberBox,
Button и IconButton, CheckBox, Slider и ProgressBar. Для семантических
панелей и меню используются их собственные материалы, подсказка ошибки
использует материал меню. Вложенные контролы повторно используют
размытый слой предка. Тон затемнения следует текущему состоянию. Для
цветных кнопок с белой надписью альфа не ниже 250 из 255.

У полей радиус 5, видимая плашка валидации до 28×28 логических пикселей.
Она размещается у правой кромки внутри рамки. Вся область значка продолжает
принимать наведение. Хранение черновика, фокус, выбор текста и точное сообщение
валидатора проверены маршрутизованным вводом. Backdrop подключается через
опциональный интерфейс. Реализация без выборки фона использует сплошную заливку.
Локальный или стилевой материал или фон имеет приоритет.

`--control-glass --design-output <каталог> --validation` проверил Light/Dark
при синтетических 1×, 1,25× и 1,75× на штатных Skia raster, OpenGL и Vulkan.
Самостоятельное поле показало размытый переход на чёрно-белой границе.
Кадры проверены по геометрии и цвету плашки, сохранению выделения и содержанию
подсказки. В Debug и published Release по 18 кадров и 12 карт различий с
одинаковыми SHA PNG. Все 12 полнокадровых сравнений в каждой конфигурации
содержат пиксели за прежним допуском, максимум 1817 при Light 1,25×.
Геометрия, контрольные пиксели и поведение совпали. Vulkan Validation 0/0.

В каждой конфигурации прошли регрессии Alloy (1225), Hosting (171) и
Aether.Editor (1522). Контраст текста цветных кнопок проверен на пикселях
raster в normal, hover и pressed. Отдельный короткий published Release
профиль штатного инспектора при 1,25× и 1,75× прошёл 1536 кадров,
сохранил 24 PNG и дал Vulkan Validation 0/0. `SettingsSquare` использует
явно выбранную исходную
комбинацию сплошных заливок и квадратных полей. Старый manifest ожидает DLL
с SHA256 `96525E8EFC1E3BB4B9C64000307D4D11C378FEDAEEB7C1E62D518EF84CDD1ABE`.
На текущей DLL условие provenance останавливает его до сравнения. Для
контроля записан временный кандидат на текущей DLL. Прошли 90 сравнений
при записи в Release и 180 при повторной проверке в Debug. Исторические
эталоны сохранены в репозитории.

Файлы и TRX в `TestResults/UIA3d4-control-glass-20261121-04`. Версия
`1.2611.21.5-alpha`, SkiaSharp 4.157.0, RichTextKit 0.6.174, SDK 11.0.100,
NVIDIA GeForce RTX 5070 Ti, OpenGL 621.14. Таблица фиксирует SHA256 отчётов.

| Отчёт | SHA256 |
| --- | --- |
| `source-debug/report.json` | `58AA7ED85420788025626BA5328E4E82BD502172EDF25387160F6C411234F3D0` |
| `published-release/report.json` | `655E74D7DEA62786C407D7FEF65064CBD29471F5F945D704FE0E4C2294BE0493` |

[Параметры воспроизведения](../../ManualTests/AlloyVulkanTest/README.md#validation-icons-and-shadows).

<a id="uia3d5-window-underlay-2026-11-21"></a>
## 2026-11-21 — UIA3d.5. Цветная подложка окна

`Theme.WindowGradient` задаёт три непрозрачных цвета для стандартной
оконной рамки и пустого viewport Editor. Skia заливает диагональный градиент
до стеклянных панелей. Явный фон рамки имеет приоритет. При выключении
токена используется `Theme.Surface`. Градиент статичный. При запущенной
сцене в viewport рисуется игровой кадр.

Профиль `--window-underlay --design-output <новый каталог> --validation`
прошёл на raster, OpenGL и Vulkan в Light и Dark при 1×, 1,25× и 1,75× в
source Debug и published Release. На каждую конфигурацию сохранено 18 PNG,
12 сравнений и 6 отчётов Vulkan Validation без ошибок и предупреждений.
Проверены выбор цвета под стеклом в двух точках, приоритет явного фона,
сплошной цвет при отключённом градиенте, отсутствие новых кадров в покое
и сплошная заливка значка валидации. Light/Vulkan 1,25× даёт
RGB `212/215/244` → `237/241/249` и `218/212/236` → `238/240/248`
в двух точках панели. В каждой конфигурации четыре сравнения при 1,25×
превысили допуск в области оконных кнопок на 1–12 пикселях. Карты отличий
сохранены рядом с кадрами.

В каждой конфигурации регрессии прошли с результатами 1225 Alloy,
171 Alloy.Hosting и 1522 Aether.Editor. Нативный `AetherEditorHost` Release
прошёл `--smoke-viewport --validation` на отдельной двухкубовой сцене.
Проверены отрисовка игрового кадра, Build → Play → Stop и восстановление
после отмены. В `editor-viewport-verified` сохранены 13 групп проверок и
29 PNG. Все 9 дочерних процессов завершены, ресурсов и ошибок или
предупреждений Vulkan Validation после закрытия нет. Доказательства в
`TestResults/UIA3d5-window-underlay-20261121-03`. Версия
`1.2611.21.6-alpha`, SkiaSharp 4.157.0, SDK 11.0.100, NVIDIA GeForce RTX 5070 Ti.

<a id="pa8c2b-vector-catalog-2026-11-21"></a>
## 2026-11-21 — PA8c.2b. Штатные векторные иконки и Аргентис

`UiSymbols.Draw` выбирает контур для штатных бэкендов, `IconButton` по
умолчанию использует тот же путь. Заменены также нарисованные прямоугольниками
стрелки числового поля и шрифтовые кнопки заголовка демонстраций.
`TrueMoon.Tales.Game/src/TrueMoon.Tales/Assets/Argentis.svg` содержит полную
луну, светлый диск с розовым отливом, серое Море Памяти и стилизованную руну.
Пять контуров и их цвета сверены с кодом Argentis. Источник образа —
`Handbooks/World/Handbook.Moons.md`, раздел «Луна 1: Аргентис».

`--icon-catalog --design-output <каталог> --validation` проверил все 32
значка при 12, 16 и 24 логических пикселях на raster/OpenGL/Vulkan. В каждой
конфигурации Debug и published Release сохранено по 18 кадров и 12 полных
сравнений в Light/Dark при 1×, 1,25× и 1,75×. Совпали логические границы,
контуры видны во всех размерах. Худшее превышение — 123 пикселя в Light 1×.
Vulkan Validation 0 ошибок и 0 предупреждений.

Release повторил 54 кадра панели Editor и проверку её клавиатурных действий,
40 шагов взаимодействия в демо настроек, проверку цветной подложки и нативное
управление оконными кнопками на OpenGL/Vulkan. В Debug и Release прошли по
1225 тестов Alloy, 171 Alloy.Hosting и 1522 Aether.Editor. Финальные кадры
Release лежат в `catalog-final`. Доказательства в
`TestResults/PA8c2b-vector-catalog-20261121-02`. Версия `1.2611.21.7-alpha`.

<a id="alloy-main-glass-icons-2026-11-21"></a>
## 2026-11-21 — поставка стекла, подложки и иконок в main

Точное дерево коммита `20ed7f4` проверено в отдельной рабочей копии.
Профили published Release `--control-glass`, `--window-underlay`,
`--icon-catalog` и `--editor-vector-icons` прошли свои функциональные проверки.
Сохранены соответственно 18, 18, 18 и 54 кадра. Vulkan Validation 0/0.
У всех четырёх профилей строгая попиксельная проверка выявляла расхождения.
Версии зависимостей поставки — SkiaSharp 4.157.0 и RichTextKit 0.6.173.

В Debug и Release прошли по 1 225 тестов Alloy и 171 Alloy.Hosting.
Editor прошёл по 1 522 теста с локальными исходниками
[Nom Backup](../nom/HISTORY.md#nom6-1-clean-checkout-2026-11-21).
Логи и отчёты — в `TestResults/GlassIcons-main-20261121-01`.

<a id="alloy-typography-delivery-2026-11-21"></a>
## 2026-11-21 — проверка поставки замеров типографики

На `1.2611.21.12-alpha` с RichTextKit 0.6.174 прошли 1 225 тестов Alloy,
171 Hosting и 1 522 Editor в Release без ошибок и пропусков.
Профили инспектора, позиционирования TextBox и цветных эмоджи прошли на
raster, OpenGL и Vulkan. Vulkan Validation 0/0. SHA загруженной native Skia
совпал с DLL в репозитории. Пути к кадрам и исходным отчётам с SHA-256
сохранены в `TestResults/Remaining-20261121-12/verification.json`.

<a id="uia1f4f-style-generation-study-2026-11-23"></a>
## 2026-11-23 — UIA1f.4f. Исследование генерации стилей View

Сравнили отдельные C# классы `EditorHierarchyViewStyle` и
`EditorDiagnosticsViewStyle` с `.viewstyle`. Прототип incremental generator
читает `AdditionalFiles` и выпускает отдельный класс `IViewStyle<TView>`
со стандартными вызовами `Root`, `Part`, `TypedPart` и `Role`. Тела правил
используют те же Fluent-методы и выражения Theme. Тестовые файлы подключаются
локальным MSBuild import. Тестовая сборка и её промежуточные файлы остаются
в каталоге исследования.

| Экран | Правил в обоих вариантах | C# без пробелов и комментариев | Декларация без пробелов |
| --- | ---: | ---: | ---: |
| Обозреватель | 14 | 1549 | 1102 |
| Диагностика | 13 | 1168 | 696 |

В Debug и Release прошли по три теста сравнения, а также по 28 штатных
`ViewStyleTests` Alloy. Профиль — Windows x64, SDK `11.0.100`, `net11.0`,
C# 15, `runtime-async=on`, версия рабочей копии `1.2611.23.10-alpha`.

- `Hierarchy_ManualAndGeneratedMatchRasterLayoutAndStylePrecedence`
  подтвердил совпадение эффективных свойств, геометрии и SHA-256 PNG в
  Light и Dark при 250×200 и 420×320. Проверены сохранение фокуса и приоритет
  local → Style элемента → стиль View.
- `Diagnostics_ManualAndGeneratedMatchRasterLayoutAndRetainSelectionAndScroll`
  подтвердил то же совпадение кадров и layout при 880×360 и 1280×480 в обеих
  темах. Смена стиля сохранила выбранное событие, фокус поля и прокрутку на паузе.
- `GeneratedStyle_UsesExistingRuleOrderAndRejectsNestedViewParts` проверил
  порядок пересекающихся правил роли и части. Ошибочный доступ к внутреннему
  контролу вложенного View отклоняется при применении и сохраняет прежний стиль.

Семь отрицательных компиляций сопоставили диагностику со строкой `.viewstyle`.
Проверены неизвестные часть, роль, свойство и токен Theme, несовместимый
получатель `RowHeight`, неверный тип значения и синтаксис прототипа.
`#line` указывает файл и строку декларации. Колонку вычисляет компилятор
по сформированному C#.

Rider Find Usages разрешил обычные C# ссылки `EditorDiagnosticsView.ExportPath`
и `EditorHierarchyView.ActionRole`. В текущем индексе Rider запрос по
сгенерированному `view.Title` вернул «No symbol», а `.viewstyle` из
изолированного CLI-прогона отсутствует в модели решения. Тест переименования
не запускался. Компиляция сгенерированного кода подтверждена отдельно.

Решение — использовать `IViewStyle<TView>` для правил экранов. Генерация
типизированных Fluent-методов и свойств частей сокращает C# в местах
использования. Полная генерация сокращает запись самих селекторов и обвязку
класса. Для поддержки собственного формата потребовались бы правила
синтаксиса и работа с IDE. Версия поставки в рамках исследования не менялась.

Локальный каталог `TestResults/UIA1f4f-20261123-161411` содержит исходники
прототипа, входные декларации, сгенерированный C#, диагностические логи,
`AuthoringMetrics.json`, `RiderChecks.json` и TRX.

```powershell
$study = (Resolve-Path 'TestResults/UIA1f4f-20261123-161411').Path
foreach ($mode in @('Debug', 'Release')) {
    dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj -c $mode --no-restore "-p:CustomBeforeMicrosoftCommonTargets=$study/StyleStudy.targets" --filter 'FullyQualifiedName~StyleStudy.StyleComparisonTests'
    dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj -c $mode --no-restore --filter 'FullyQualifiedName~ViewStyleTests'
}
```

<a id="uiqa1-semantic-snapshot-2026-11-24"></a>
## 2026-11-24 — UIQA.1. Семантический снимок после layout

На `1.2611.24.1-alpha` `UiSession.CaptureSemantics()` возвращает неизменяемое
дерево с логической геометрией и состояниями ввода. Цели обозревателя и
инспектора явно заданы через `SemanticId`. Поля Transform используют ключ
компонента и поля. Снимок не копирует введённый текст. Доступные имена требуют
явного включения.

В `EditorSnapshot_KeepsTargetIdsAndReportsRoutedFocusAndCommandState`
проверены ID при смене темы и масштаба и при пересоздании редактора Transform.
Маршрутизируемый ввод подтвердил фокус дерева, поиска и поля X. Проверены
доступность команд перемещения в корень и Apply, Cancel, Undo, Redo, запись
изменения в документ и отсутствие введённого текста в JSON.
`Snapshot_ReportsTruncationAndOverlayOrderAndRejectsDuplicateIds` проверил
лимит узлов, порядок popup, фокус, захват и конфликт ID.

В Debug и Release прошли по 1 251 тесту Alloy, 171 тесту Alloy.Hosting
и 1 539 тестов Aether.Editor. Проверки использовали `UiSession`, Skia CPU
raster и маршрутизируемый ввод. Доказательства в `TestResults/UIQA1-20261124-115531`,
включая `editor-snapshot.json` и TRX.

<a id="uiqa2-semantic-input-2026-11-24"></a>
## 2026-11-24 — UIQA.2. Поиск и ввод по ID

В `1.2611.24.2-alpha` добавлены `FindSemanticTarget` и `HandleSemanticInput`.
Поиск сверяет сессию, поколения дерева и layout, уникальность ID и живую
доступность. Маршрутизация проверяет hit test, фокус и захват, в том числе
после preview-наблюдателей. Результат различает отказ, перехват и успешную
маршрутизацию и показывает живые ID и handled.

На `UiSession` со Skia CPU raster `EditorSemanticInputTests` проверяет ввод
в поиск, блокировку поиска и Apply перекрывающим popup, отключённую команду
перемещения в корень и Apply, старый снимок после resize и пересоздания
Transform, фокус и ввод поля X. Свежий снимок после закрытия popup позволяет
выполнить Apply один раз. Также проверены wheel, чужой pointer capture и отмена
жеста через FocusLost.

В Debug и Release прошли по 1 251 тесту Alloy, 171 тесту Alloy.Hosting и
1 542 тестам Aether.Editor. TRX и логи в `TestResults/UIQA2-20261124-120714`.

<a id="uia1f11-deferred-content-pilot-2026-11-24"></a>
## 2026-11-24 — UIA1f.11. Пилот отложенного Content

Перегрузка `Content(data, factories, factory)` в `View<TData>` сохраняет
фабрику до первой подготовки к attach. `ViewCreation.Prepare` откладывает
стиль для такого View, чтобы правила могли обратиться к живым частям после
установки содержимого. `UiControlFactories` в Alloy принимает `IFactory<TControl>`.
Контекст Argentis создаёт `UiControl<TControl, TData>` с живым `IDataContext`
и передаёт селектор `Expression` штатной привязке. Дочернее дерево хранит
обычные элементы. Пилот использует `GetRequiredPart<TextBox>("Search")` для
типизированного доступа к части. Генерация доступа из новой формы остаётся
следующим этапом [UIA1f.11](PLAN.md#uia1f11-contextual-content).

В [DeferredContentTests](../../TrueMoon.Alloy.Tests/DeferredContentTests.cs)
проверка первого attach подтверждает ноль вызовов фабрик до подключения,
создание трёх контролов через реестр, применение стиля к именованной части
и начальное значение из актуальной модели. Поздняя вставка и reattach сохраняют
дерево и одну подписку. Маршрутизируемый ввод после замены модели сохраняет
фокус, записывает в новый источник и пропускает старое уведомление. Ошибка
фабрики освобождает созданные контролы и сохраняет содержимое подключённого
контейнера. `Dispose` до attach обходится без создания контролов.

На SDK `11.0.100` и `1.2611.24.7-alpha` прошли 5 адресных тестов и по 1 257
тестов Alloy в Release и Debug. Пилот использует `UiSession` с тестовой
поверхностью и маршрутизируемым вводом. Первый полный прогон выявил нарушение
границы Argentis из-за прямой ссылки на Contracts. После переноса реестра в
Alloy проверка `Argentis_AssemblyReferences_ContainOnlyBcl` прошла. В новых
пакетах `net11.0` у Argentis пустой список зависимостей, у Alloy — Argentis
и Contracts версии `1.2611.24.7-alpha`. TRX, логи и пакеты лежат в
`TestResults/UIA1f11-20261124-37ace4d4/verified`.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore -c Release --filter 'FullyQualifiedName~TrueMoon.Alloy.Tests.DeferredContentTests'
```

<a id="uia1f11-content-parts-2026-11-24"></a>
## 2026-11-24 — UIA1f.11. Именованные части из Content

В `1.2611.24.8-alpha` `ViewPartsGenerator` распознаёт по символу вызов
`View<TData>.Content(data, factories, factory)` из конструктора. Читает
прямые `.Named()` внутри inline-фабрики и извлекает `TControl`, если результат
имеет тип `UiControl<TControl, TData>`. Свойства генерируются в отдельном
классе расширений. Входы `BuildContent()` и `[GenerateViewParts]` сохранены.

`EditorHierarchyView` задаёт дерево в `Content(...)`. Оба поля создаются
через `ui.Create<TextBox>()` и привязываются к текущему `DataContext` через
`.BindValueTwoWay(...)`. Публичные конструктор и фабрика готовят содержимое
через `ViewCreation.PrepareImmediately`, потому что оболочка Editor читает
`Caption` до attach. Вариант с подготовкой при attach использует ту же фабрику.

- Обычный `SearchView` компилируется со сгенерированными `TextBox Search` и
  `HStack SearchLayout`. `FirstAttach_BuildsThroughFactoriesBeforeLayout`
  проверяет тип и экземпляр части и её стиль сразу после подключения.
- `NamedHierarchyParts_PreserveStylesAndRoutedFocusInsideAnotherView`
  проверяет отдельные области имён, стиль поля поиска и редактора имени,
  Ctrl+F, F2 и сохранение фокуса при смене темы и стиля.
- `DataContextSwap_RetainsFocusedEditorAndDiscardsPreviousModelUpdates`
  проходит четыре комбинации поля и режима подготовки. Повторное применение
  стиля сохраняет фокус и значение, отложенные уведомления прежней модели
  отбрасываются, ввод записывается в новую модель. Переименование применяется
  к новой сцене и возвращает фокус дереву.

На SDK `11.0.100` прошли 33 адресных теста Alloy и 98 адресных тестов Editor
в Release. В обеих конфигурациях Debug и Release прошли полные наборы по
1 257 тестов Alloy и 1 548 тестов Editor. В ENG9b Editor два независимых
прогона совпали во всех девяти
контрольных точках, включая CPU Skia PNG. Нормализованные снимки состояния
и геометрии совпали с записью на `1.2611.24.6-alpha`.

TRX, отчёты ENG9b и копии сгенерированных частей сохранены в
`TestResults/UIA1f11-Parts-20261124-0a30ede3`.

```powershell
dotnet test TrueMoon.Alloy.Tests/TrueMoon.Alloy.Tests.csproj --no-restore -c Release --filter 'FullyQualifiedName~DeferredContentTests|FullyQualifiedName~ViewStyleTests'
dotnet test TrueMoon.Aether.Editor.Tests/TrueMoon.Aether.Editor.Tests.csproj --no-restore -c Release -p:EmitCompilerGeneratedFiles=true --filter 'FullyQualifiedName~TrueMoon.Aether.Editor.Tests.Hierarchy|FullyQualifiedName~EditorSemantic|FullyQualifiedName~EditorSceneScenarioTests'
```

<a id="uia1f11-view-consumers-2026-11-24"></a>
## 2026-11-24 — UIA1f.11. Перевод View-потребителей

В `1.2611.24.10-alpha` обозреватель, инспектор и диагностика объявляют
дерево через `Content(model, ui => ...)`. Контролы в дереве создаются
фабриками сессии. Именованные части разрешаются после подготовки View.
Оболочка Editor получает заголовок сцены из обозревателя. Для панелей с
уже созданными дочерними элементами используется `SetContent`.

Инспектор использует сгенерированную часть в обработчике внутри
`Content(...)`. На первом проходе Roslyn оставляет такой вызов без
окончательного связывания. Генератор распознаёт штатную перегрузку по
кандидатам и форме вызова. Сборка с выдачей generated files создала
7 частей обозревателя, 13 частей инспектора и 27 частей диагностики.

Прошли Release-сборки `AetherEditorHost`, `AlloyTest`, `AlloyVulkanTest`,
`EngineSessionProbe`, `RichTextEditorTest` и `KtonVisual`. Отдельная копия
`AlloyPackageConsumer` собрана из десяти пакетов локального feed.
Логи и локальный feed сохранены в
`TestResults/UIA1f11-Views-20261124-c93e9fc5`. Проверки поведения UI
запланированы на следующий этап.

<a id="uia1f11-regression-2026-11-24"></a>
## 2026-11-24 — UIA1f.11. Регрессия отложенного Content

На `1.2611.24.11-alpha` тесты Alloy, Hosting и Editor переведены на
подготовку при первом attach. Проверки отказа фабрики и стиля различают
черновое содержимое, которое освобождает операция, и View, которое при
неудачной передаче остаётся у вызывающего кода. Регрессия со стеком
воспроизвела частичное принятие детей, когда более поздний ребёнок уже
имел владельца. Теперь контекстный `WithChildren` проверяет весь список
и обновляет дерево одной операцией. Пример в `truemoon-ui` собран со
штатным генератором, который выпустил пять именованных частей.

| Конфигурация | Alloy | Hosting | Editor | Упало / пропущено |
| --- | ---: | ---: | ---: | ---: |
| Debug | 1 242 | 171 | 1 548 | 0 / 0 |
| Release | 1 242 | 171 | 1 548 | 0 / 0 |

UiSession подтвердил смену источника с сохранением Search и NameEditor,
отбрасывание прежних уведомлений, стиль, фокус, раскрытие и переименование.
Проверки диагностики покрыли геометрию колонок, фильтры, выбор строки,
прокрутку на паузе и очистку после reattach. В ENG9b два независимых
прогона совпали по состоянию, геометрии и CPU-кадрам на девяти точках
в каждой конфигурации. Состояние документа, семантические цели и их
геометрия совпали с пилотом `1.2611.24.8-alpha`. Контрольный вариант с
другим размером окна и значением Transform сохранил различия и diff PNG.
Проверки выполнены через UiSession и CPU Skia.

SDK `11.0.100`. Логи, TRX, сравнения и исходные PNG сценария сохранены в
`TestResults/UIA1f11-Tests-20261124-96580f2c`.

```powershell
foreach ($configuration in @('Release', 'Debug')) {
    $env:TRUEMOON_EDITOR_SCENARIO_RESULTS = Join-Path $run "eng9b-$configuration"
    foreach ($project in @('TrueMoon.Alloy.Tests', 'TrueMoon.Alloy.Hosting.Tests', 'TrueMoon.Aether.Editor.Tests')) {
        dotnet test "$project/$project.csproj" --no-restore -c $configuration --logger "trx;LogFileName=$project-$configuration.trx" --results-directory $run
    }
}
```

<a id="uia1f11-recheck-2026-11-24"></a>
## 2026-11-24 — UIA1f.11. Повторная проверка

На `1.2611.24.11-alpha` и SDK `11.0.100` повторены три полных набора по
командам предыдущей записи. В каждой конфигурации прошли 1 242 теста
Alloy, 171 Hosting и 1 548 Editor. Падений и пропусков нет. В Debug и
Release оба прогона ENG9b снова совпали на девяти контрольных точках,
включая CPU Skia. Состояние документа и геометрия на всех девяти точках
совпали с пилотом `1.2611.24.8-alpha`. Для изменённого прогона в каждой
конфигурации сохранено девять diff PNG.

Пример из `truemoon-ui` собран как отдельный Release-проект с генератором
и даёт пять типизированных частей. Проверено содержимое локально собранного
`TrueMoon.Argentis.1.2611.24.11-alpha.nupkg`. Для генерации в приложении на
NuGet-пакетах анализатор требуется подключать отдельно. В планах описан
актуальный контракт `Content(...)` и зафиксирована граница локальной приёмки.

Логи, TRX, сравнения, PNG и проверочный пакет сохранены в
`TestResults/UIA1f11-Recheck-20261124-e7813c0f`.
