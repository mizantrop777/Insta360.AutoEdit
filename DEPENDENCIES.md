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

Базовая версия MediaSDK 3.1.5; заголовки, import lib, DLL и модели должны принадлежать одной версии. SHA256 всех 16 файлов моделей в прежнем runtime совпадает с 3.1.5. В 3.2.0 два файла моделей переименованы и добавлен один новый; совместимость новой версии пока не проверена. DLL существующего runtime ещё необходимо сверить с исходным SDK. Сохраняем vendor runtime до проверки динамически загружаемых библиотек на Intel/AMD/NVIDIA.

MNN static собран с MSVC /MT, shared нужен для F5. Для bridge используются указанные заголовки, включая schema/current и FlatBuffers; весь исходный код MNN для этой сборки не требуется. FFmpeg используется статически. CvBridge использует OpenCV 4.7 DLL из MediaSDK и отдельные headers. При распространении соблюдайте лицензии и сохраняйте notices.

В runtime/models размещены локальные модели MAIN (7), APEI Standard/Light (6) и трекера (3). Это подтверждённый набор, не окончательный аудит всех путей исполнения. WaveBeat пока остаётся существующим asset FrontendRuntime. Meishe SDK пока остаётся в InstaSDK. Для экспериментальных metadata/gyro probes нужен отдельный runtime/metadata-sdk или явный -MetadataSdkRoot.

Каталог runtime пока исключён из Git: требуется проверить лицензии на публичное распространение SDK/моделей и выбрать способ поставки больших файлов. Git LFS не отменяет лицензионных требований. Не удаляйте локальные игнорируемые файлы. Автоматической загрузки ещё нет.

## Сборка

Скрипты tools/build-native-bridge.ps1 и tools/build-static-bridges.ps1 используют runtime/ текущего checkout. Явный AutoEditDependenciesRoot задаёт другой корень с той же структурой runtime/; автоматического поиска родительского каталога нет. При обычной сборке SDK bridge и публикация используют один и тот же runtime; -SdkRoot предназначен для ручных экспериментов. tools/prepare-runtime.ps1 проверяет SDK на месте и не копирует его bin сам в себя.

Четыре NMake-проекта в solution используют общие скрипты. Desktop управляет порядком сборки; F5 собирает динамические bridges в native/*/build-managed. При Native AOT Media/Mnn собираются статически в native/*/build-static-aot; Cv/Sdk и preview worker пересобираются отдельно. В публикацию попадает только mediasdk/bin, не include/lib, и модели приложения. Не используйте --no-build. Старые native/*/build/ не используются.

```powershell
dotnet publish Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj -c Release -r win-x64 -p:UsedAvaloniaProducts= -o artifacts/desktop
./tools/verify-native-publication.ps1 -PublicationDirectory artifacts/desktop
```

Новая структура ещё требует локальной Windows-сборки и проверки реальных видео. Старые исследовательские CLI StudioThumbnail*/StudioExporter* могут отдельно использовать runtime/studio-services/.
