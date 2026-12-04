# Зависимости сборки

Все managed-проекты используют .NET 11. Версии NuGet указаны в проектах и Directory.Build.props. Исходники Json.NET 13.0.4 и их MIT-лицензия включены для специального AOT-профиля. Для native Windows x64 нужны Visual Studio C++ Build Tools, Windows SDK, CMake и Ninja.

## Единая локальная структура

```text
runtime/
  mediasdk/
    include/
    lib/MediaSDK.lib
    bin/MediaSDK.dll, остальные DLL и models/
  mnn/
    include/
    schema/current/
    3rd_party/flatbuffers/include/
    lib/static/MNN.lib
    lib/shared/MNN.lib
    bin/MNN.dll
  ffmpeg/
    include/
    lib/avformat.lib, avcodec.lib, avfilter.lib, avutil.lib, swscale.lib, swresample.lib
  opencv/include/
  models/  # 19 MAIN/APEI + WaveBeat
  meishe-sdk/  # NvEffectSdkCore.dll, meishesdk.lic, msvcp140.dll, vcruntime140.dll, vcruntime140_1.dll
  assets/auto_frame/Rocker Trap.mp3
```

Базовая версия MediaSDK 3.1.5; заголовки, import lib, DLL и модели должны принадлежать одной версии. SHA256 всех 16 файлов моделей в прежнем runtime совпадает с 3.1.5. В 3.2.0 два файла моделей переименованы и добавлен один новый; совместимость новой версии пока не проверена. По пользовательскому сравнению SHA256 MediaSDK.dll, MNN.dll и OpenCV в runtime и старой публикации совпадают; комплект DLL runtime соответствует 3.1.5. Сохраняем vendor runtime до проверки динамически загружаемых библиотек на Intel/AMD/NVIDIA.

MNN static собран с MSVC /MT, shared нужен для F5. Для bridge используются указанные заголовки, включая schema/current и FlatBuffers; весь исходный код MNN для этой сборки не требуется. FFmpeg используется статически. CvBridge использует OpenCV 4.7 DLL из MediaSDK и отдельные headers. При распространении соблюдайте лицензии и сохраняйте notices.

В runtime/models требуется 19 файлов: MAIN (7 основных + tsm_hl, action_twohead, orient + 3 трекера), APEI Standard/Light (6). Точный список — tools/required-models.txt; tools/verify-models.ps1 проверяет комплект до native-сборки Desktop и после публикации. При запуске MAIN/APEI используют models/ рядом с EXE, без обхода родительских и research-каталогов. MediaSDK и SDK worker также берутся из приложения. Явные переменные окружения для диагностики сохранены; не задавайте их для обычного запуска. WaveBeat теперь берётся из runtime/models; Meishe из runtime/meishe-sdk; музыка из runtime/assets/auto_frame. В публикации сохраняются прежние пути assets/auto_frame и runtime/meishe-sdk. Для экспериментальных metadata/gyro probes нужен отдельный runtime/metadata-sdk или явный -MetadataSdkRoot.

Выбран вариант хранения runtime непосредственно в репозитории через Git LFS вместо отдельного архива. Настроены .gitignore и .gitattributes для семи каталогов зависимостей. Индивидуальные лицензии и потенциальные секреты остаются локальными. Точечное исключение сделано для штатного runtime/meishe-sdk/meishesdk.lic, который, по сообщению пользователя, поставляется в открытом виде в официальном Desktop; права на повторное распространение отдельно не подтверждены. Payload загружен пользователем в коммите 78574b2; права на повторное распространение SDK, музыки и моделей не подтверждены. Git LFS не отменяет лицензионных требований. Не удаляйте локальные игнорируемые файлы.

## Сборка

Скрипты tools/build-native-bridge.ps1 и tools/build-static-bridges.ps1 используют runtime/ текущего checkout. Явный AutoEditDependenciesRoot задаёт другой корень с той же структурой runtime/; автоматического поиска родительского каталога нет. При обычной сборке SDK bridge и публикация используют один и тот же runtime; -SdkRoot предназначен для ручных экспериментов. tools/prepare-runtime.ps1 проверяет SDK на месте и не копирует его bin сам в себя. tools/verify-runtime-assets.ps1 проверяет 19 моделей MAIN/APEI и ещё 7 файлов (Meishe, WaveBeat, музыка).

Четыре NMake-проекта в solution используют общие скрипты. Desktop управляет порядком сборки; F5 собирает динамические bridges в native/*/build-managed. При Native AOT Media/Mnn собираются статически в native/*/build-static-aot; Cv/Sdk и preview worker пересобираются отдельно. В публикацию попадает только mediasdk/bin, не include/lib, и модели приложения. Не используйте --no-build. Старые native/*/build/ не используются.

```powershell
dotnet publish Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj -c Release -r win-x64 -p:UsedAvaloniaProducts= -o artifacts/desktop
./tools/verify-native-publication.ps1 -PublicationDirectory artifacts/desktop
```

Новая структура ещё требует локальной Windows-сборки и проверки реальных видео. Старые исследовательские CLI StudioThumbnail*/StudioExporter* могут отдельно использовать runtime/studio-services/.

## Проверка 2026-12-04

Пользователь подтвердил сборку четырёх динамических bridges и статических Media/Mnn через Visual Studio на единой структуре. После публикации обнаружено, что 16 моделей недостаточно для MAIN: добавлены три обязательных файла в manifest и устранён неявный поиск в старых каталогах. Повторный анализ может быть связан с прежней APEI-идентификацией по пути/дате; миграция кэша остаётся отдельной задачей. Manifest 19 моделей проверен пользователем; повторная публикация запущена.

### Кэш Forward

Третий этап Desktop — Forward, не APEI. Ключ Forward (обычный и общий проход MAIN) включает SHA256 Insta360CvBridge.dll. Для MSVC добавлены /Brepro и /INCREMENTAL:NO, чтобы неизменённая DLL не получала новый хеш только из-за времени линковки. Проверить двумя последовательными сборками на Windows. Прежний кэш с отличающимся хешем не переносится автоматически; незавершённый Forward также не сохраняется как полный. Проверки совместимости кэша не ослаблены.

### Диагностика APEI

После двух пересборок CvBridge пользователь подтвердил совпадение SHA256. Далее выполнение дошло до этапа APEI, где MediaSDK worker вернул exit 1; видимые предупреждения pixel_format и slow stitch не устанавливают первопричину. Добавлена запись полного stdout/stderr неуспешного пакета, команды, пути SDK и worker, индексов и параметров кадров в data/logs/sdk-batch-*.log; исключение основного анализа также пишется в desktop.log. Рецепт сшивки не изменён. Повторный запуск успешно прошёл все этапы анализа и начал синтез; первоначальная причина сбоя не установлена.

## Перенос оставшихся ресурсов

Пользователь подтвердил SHA256 всех семи перенесённых файлов. Сборка переключена на runtime, прежние vendor assets удалены из текущего дерева Git; старый скрипт переноса удалён. История Git не переписана. Публикация vendor assets зависит от прав на распространение. Оптимизация и кэш отложены. Новые пути сборки и публикации требуют локальной проверки Windows.

## Git LFS

Для заполненного runtime: установить Git LFS, выполнить `git lfs install`, проверить `git status --short --untracked-files=all`, добавить только разрешённые к распространению зависимости, проверить `git lfs ls-files` и staged diff. Не использовать `git add -f runtime`: это может включить лицензии, секреты и служебные файлы. После загрузки и клонирования выполнить `git lfs pull` и `tools/prepare-runtime.ps1`. Для полной сборки требуется действительный файл лицензии Meishe; не публикуйте индивидуальные лицензии. История Git не переписывается.

Пользователь выполнил `git lfs fsck` (OK) и успешный push 78574b2: 184/184 объектов, 2.7 GB. Дерево GitHub проверено: 419 файлов (163 MediaSDK, 147 FFmpeg, 49 MNN, 34 OpenCV, 20 моделей, 5 Meishe, 1 музыкальный файл); все 184 бинарных файла представлены blob размером не более 200 байт, соответствующим LFS-указателям. Проверка скачивания всех объектов и сборки из независимого чистого клона ещё предстоит. Реальная проверка прав на распространение не выполнялась.

## Статический аудит зависимостей после загрузки LFS (2026-12-04)

Проверено дерево main на ee07ac7, CMake четырёх bridges, NMake-проекты, C# project references, MSBuild targets, скрипты сборки, прямые include основных native translation units и manifest 19 моделей. Все явно требуемые SDK/FFmpeg/MNN/OpenCV libraries и проверенные заголовки, модели и штатные Meishe assets присутствуют. Newtonsoft.Json (240 .cs), Eigen FFT, protobuf/flatbuffers schemas включены. NuGet зависимости восстанавливаются отдельно. TemplateResourceDownloader скачивает шаблоны, эффекты, их лицензии, шрифты, музыку в локальный кэш. Дополнительный metadata-sdk требуется только для явных MetadataProbe/GyroProbe; StudioExporterOptions/StudioThumbnailOptions содержат legacy путь runtime/studio-services, не входящий в основной runtime. Не считать это полной проверкой всех call sites.

Обнаружен риск чистой AOT-публикации: MeisheWorker вызывает NativeVideoWriter, который импортирует Insta360MediaBridge; сам MeisheWorker не импортирует NativeAotBridges.targets, а MediaRuntime включает динамический bridge только при существовании build-managed DLL во время MSBuild evaluation. Поэтому публикация в чистом checkout может создать worker без требуемого DLL, в отличие от уже использовавшегося checkout. Рекомендуется отдельно обеспечить статическую линковку MediaBridge/FFmpeg в MeisheWorker (без MNN) и проверить реальный экспорт с эффектами. Код сборки при данном аудите не менялся. Дополнительно проверки verify-models/verify-runtime-assets проверяют наличие и ненулевой размер, но не исключают LFS pointer вместо настоящего файла: git lfs fsck и фактическая проверка скачивания/сборки остаются необходимы. Повторный clone не выполнялся из-за недостатка места у пользователя.

## Исправление Native AOT MeisheWorker

MeisheWorker теперь использует общий NativeAotBridges.targets с AutoEditLinkMnnBridge=false: статически линкуются MediaBridge, FFmpeg и системные библиотеки, MNN не подключается и не собирается для этого worker. Desktop/AotSmoke сохраняют прежнюю конфигурацию. Динамический MediaBridge исключён из AOT-публикации worker; старый DLL удаляется только из каталогов публикации worker. Проверка публикации требует отсутствия этой DLL рядом с studio-exporter-service.exe. Для обычного managed F5 Desktop дополнительно копирует свежий MediaBridge в runtime/meishe, поскольку worker запускается отдельным процессом. Алгоритмы анализа, экспорта и кэширования не менялись. Проверка Windows AOT и реальный экспорт с эффектами ещё предстоят; второй clone не требуется.

### Проверка исправления на Windows

Пользователь подтвердил успешную публикацию после b128e0c: MediaBridge собран статически, MeisheWorker прошёл Native AOT link.exe, проверка обоих x64 PE без CLR directory успешна, PASS Meishe worker layout: no dynamic MediaBridge, PASS 19 моделей и итоговая проверка packaging. Visual Studio: 10 успешных сборок, 0 ошибок. Проверка выполнена в существующем checkout; отдельный чистый clone не выполнялся из-за недостатка места. Реальный экспорт с эффектами после исправления ещё не подтверждён.
