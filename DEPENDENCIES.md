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
  models/
```

Базовая версия MediaSDK 3.1.5; заголовки, import lib, DLL и модели должны принадлежать одной версии. SHA256 всех 16 файлов моделей в прежнем runtime совпадает с 3.1.5. В 3.2.0 два файла моделей переименованы и добавлен один новый; совместимость новой версии пока не проверена. По пользовательскому сравнению SHA256 MediaSDK.dll, MNN.dll и OpenCV в runtime и старой публикации совпадают; комплект DLL runtime соответствует 3.1.5. Сохраняем vendor runtime до проверки динамически загружаемых библиотек на Intel/AMD/NVIDIA.

MNN static собран с MSVC /MT, shared нужен для F5. Для bridge используются указанные заголовки, включая schema/current и FlatBuffers; весь исходный код MNN для этой сборки не требуется. FFmpeg используется статически. CvBridge использует OpenCV 4.7 DLL из MediaSDK и отдельные headers. При распространении соблюдайте лицензии и сохраняйте notices.

В runtime/models требуется 19 файлов: MAIN (7 основных + tsm_hl, action_twohead, orient + 3 трекера), APEI Standard/Light (6). Точный список — tools/required-models.txt; tools/verify-models.ps1 проверяет комплект до native-сборки Desktop и после публикации. При запуске MAIN/APEI используют models/ рядом с EXE, без обхода родительских и research-каталогов. MediaSDK и SDK worker также берутся из приложения. Явные переменные окружения для диагностики сохранены; не задавайте их для обычного запуска. WaveBeat пока остаётся существующим asset FrontendRuntime. Meishe SDK пока остаётся в InstaSDK. Для экспериментальных metadata/gyro probes нужен отдельный runtime/metadata-sdk или явный -MetadataSdkRoot.

Каталог runtime пока исключён из Git: требуется проверить лицензии на публичное распространение SDK/моделей и выбрать способ поставки больших файлов. Git LFS не отменяет лицензионных требований. Не удаляйте локальные игнорируемые файлы. Автоматической загрузки ещё нет.

## Сборка

Скрипты tools/build-native-bridge.ps1 и tools/build-static-bridges.ps1 используют runtime/ текущего checkout. Явный AutoEditDependenciesRoot задаёт другой корень с той же структурой runtime/; автоматического поиска родительского каталога нет. При обычной сборке SDK bridge и публикация используют один и тот же runtime; -SdkRoot предназначен для ручных экспериментов. tools/prepare-runtime.ps1 проверяет SDK на месте и не копирует его bin сам в себя.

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

## Следующий шаг очистки Git

Сначала `tools/stage-remaining-runtime.ps1` копирует пять файлов Meishe, WaveBeat и музыку в локальный runtime с проверкой SHA256. Исходные файлы сохраняются; скрипт не перезаписывает отличающиеся локальные файлы. После подтверждения копирования можно переключить ссылки сборки и убрать vendor assets из текущего дерева Git. До проверки лицензий не добавлять эти файлы в публичный Git или LFS. Удаление из текущего дерева не удаляет их из истории; историю без отдельного решения не переписывать. Оптимизация и кэш отложены.
