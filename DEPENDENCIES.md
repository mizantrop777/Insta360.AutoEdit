# Зависимости сборки

Все managed-проекты используют .NET 11. Версии NuGet указаны в проектах и `Directory.Build.props`. Исходники Json.NET 13.0.4 и их MIT-лицензия включены; это специальный AOT-профиль, не подмена официального NuGet-бинарника.

Для Native AOT подготовьте:

- Visual Studio C++ x64 Build Tools / Windows SDK, CMake и Ninja.
- MNN source tree в `tools/MNN/`, статическую сборку `tools/MNN/build-vs18-static/MNN.lib` (MSVC `/MT`). Исходники MNN и его outputs не копируются из рабочего исследовательского каталога.
- FFmpeg static x64 libraries и headers в `vcpkg_installed/x64-windows-static/`. Требуются avformat, avcodec, avfilter, swscale, swresample, avutil.
- Официальный MediaSDK: `tools/build-sdk-bridge.ps1 -SdkRoot <package> -PreviewStream` собирает собственный SDK worker. `tools/build-static-bridges.ps1 -Bridge Mnn` и `-Bridge Media` собирают статические bridges.
- Для CvBridge — SDK OpenCV 4.7 runtime и совместимые headers в `tools/opencv-4.7.0-headers/`; пути CMake доступны как параметры проекта.

После подготовки native-зависимостей:

```powershell
dotnet publish Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj -c Release -r win-x64 -p:UsedAvaloniaProducts= -o artifacts/desktop
./tools/verify-native-publication.ps1 -PublicationDirectory artifacts/desktop
```

Исполняемые компоненты публикуются только Native AOT. Для запуска полного AI-анализа рядом с приложением также нужен каталог `models/` с проверенным набором моделей; инструмент подготовки принимает `-ModelDirectory`. Эти большие ресурсы распространяются вместе с приложением отдельно от исходного Git-коммита.

Старые тестовые CLI `StudioThumbnail*`/`StudioExporter*` используют явный application-local `runtime/studio-services/` и не ищут установленную Studio. Основной Desktop использует собственный MediaSDK worker и собственный worker эффектов.
