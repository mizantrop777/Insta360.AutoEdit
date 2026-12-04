# Зависимости сборки

Все managed-проекты используют .NET 11. Версии NuGet указаны в проектах и `Directory.Build.props`. Исходники Json.NET 13.0.4 и их MIT-лицензия включены; это специальный AOT-профиль, не подмена официального NuGet-бинарника.

Для Native AOT подготовьте:

- Visual Studio C++ x64 Build Tools / Windows SDK, CMake и Ninja.
- MNN source tree в `tools/MNN/`, статическую сборку `tools/MNN/build-vs18-static/MNN.lib` (MSVC `/MT`). Исходники MNN и его outputs не копируются из рабочего исследовательского каталога.
- FFmpeg static x64 libraries и headers в `tools/vcpkg_installed/x64-windows-static/`. Требуются avformat, avcodec, avfilter, swscale, swresample, avutil.
- Официальный MediaSDK распакуйте в `tools/Windows_CameraSDK-*/` (или `tools/MediaSDK-*/`): `tools/build-sdk-bridge.ps1 -SdkRoot <package> -PreviewStream` собирает собственный SDK worker. `tools/build-static-bridges.ps1 -Bridge Mnn` и `-Bridge Media` собирают статические bridges.
- Для CvBridge — SDK OpenCV 4.7 runtime и совместимые headers в `tools/opencv-4.7.0-headers/`; пути CMake доступны как параметры проекта.

После подготовки native-зависимостей:

```powershell
dotnet publish Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj -c Release -r win-x64 -p:UsedAvaloniaProducts= -o artifacts/desktop
./tools/verify-native-publication.ps1 -PublicationDirectory artifacts/desktop
```

Исполняемые компоненты публикуются только Native AOT. Для запуска полного AI-анализа рядом с приложением также нужен каталог `models/` с проверенным набором моделей; инструмент подготовки принимает `-ModelDirectory`. Эти большие ресурсы распространяются вместе с приложением отдельно от исходного Git-коммита, при наличии прав на распространение. `tools/prepare-runtime.ps1` без аргументов выбирает тот же MediaSDK, что и сборка; при смене версии подготовьте runtime из этого же пакета. Не смешивайте DLL разных версий. Модели `runtime/models/` подготавливаются отдельно; `runtime/mediasdk/bin/models/` является частью MediaSDK.

Старые тестовые CLI `StudioThumbnail*`/`StudioExporter*` используют явный application-local `runtime/studio-services/` и не ищут установленную Studio. Основной Desktop использует собственный MediaSDK worker и собственный worker эффектов.

## Связь с Visual Studio и публикацией

Четыре NMake-проекта в solution используют те же CMake/PowerShell сценарии, а не отдельные настройки компиляции. Они видны и доступны для ручной сборки, но не включены в параллельную сборку solution: Desktop управляет порядком сборки. Нативные конфигурации x64 используют оптимизированную сборку Release и при Debug C#.

- При обычной сборке Desktop в VS (F5) `tools/build-native-bridge.ps1` собирает динамические Media/Mnn/Cv/Sdk в `native/*/build-managed/`. Для Mnn в этом режиме необходим shared MNN: `tools/MNN/build-vs18-ninja/MNN.lib` и `MNN.dll`. MediaBridge использует статические FFmpeg libraries.
- При Native AOT-публикации Media/Mnn собираются статически и линкуются через DirectPInvoke; Cv/Sdk и preview worker пересобираются отдельно и копируются явно. Не используйте `--no-build`.
- Старый `native/*/build/` не используется. Все собственные исходники и outputs находятся в текущем checkout. Сторонние зависимости размещаются в `tools/`: `MNN/`, `opencv-4.7.0-headers/`, `vcpkg_installed/`, распакованный `Windows_CameraSDK-*/` или `MediaSDK-*/`. Поиск в родительском каталоге отключён; явный `AutoEditDependenciesRoot` остаётся допустимым для аналогичной структуры. MediaSDK определяется по фактическим include/lib/bin, без зашитой версии. Если пакетов несколько, задайте `AutoEditSdkRoot` либо `-SdkRoot` для скриптов. Для CvBridge по-прежнему нужны OpenCV 4.7 DLL; новый SDK может потребовать отдельной адаптации.
- Проверка публикации теперь требует CvBridge, SDK bridge/worker, preview worker и отсутствие отдельных динамических Media/Mnn/MNN DLL. DirectPInvoke проверяет требуемые статические символы на этапе линковки; managed MediaBridge дополнительно проверяет экспорты по заголовку.
- Windows-сборку и запуск на реальных видео следует проверить локально: SDK, MNN и FFmpeg не входят в Git.
