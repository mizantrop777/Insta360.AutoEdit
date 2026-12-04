# Insta360 AutoEdit Desktop

Windows-приложение для анализа и автоматического монтажа 360° видео. Интерфейс: Avalonia; воспроизведение: LibVLC; проекты .NET 11, публикация собственных исполняемых компонентов — Native AOT.

Открыть **Insta360.AutoEdit.sln** в Visual Studio 2026 с установленной нагрузкой Desktop development with C++. В решении видны четыре C++ проекта (NMake поверх CMake/скриптов); Desktop автоматически собирает нужные bridges. Этот каталог подготовлен как отдельный корень Git-репозитория.

## Сборка исходников

Установите .NET SDK 11.0.100, затем из корня:

```powershell
dotnet restore Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj
dotnet build Insta360.AutoEdit.Desktop/Insta360.AutoEdit.Desktop.csproj -c Release --no-restore
```

Managed-сборка из dotnet CLI проверяет исходники без C++ зависимостей. Для полной managed-сборки из CLI добавьте `-p:AutoEditBuildNativeOnBuild=true`; в VS отключить её можно свойством `AutoEditBuildNativeOnBuild=false`. Для обработки видео нужны native bridges, MediaSDK runtime и модели. Для Native AOT дополнительно требуются Visual Studio C++ x64 Build Tools, Windows SDK, CMake/Ninja, статические MNN и FFmpeg. Пути описаны в [DEPENDENCIES.md](DEPENDENCIES.md). Внешние зависимости размещаются в `runtime/` текущего репозитория; `tools/` содержит скрипты. Автоматического поиска в родительском каталоге нет. При запуске MAIN/APEI используют models/ рядом с EXE, MediaSDK и SDK worker — локальные каталоги приложения. Обязательные 19 моделей перечислены в tools/required-models.txt; сборка и публикация проверяют комплект. Собственные bridges всегда строятся в текущем checkout.

## Работа без установленной Insta360 Studio

Effect SDK с лицензией и VC runtime размещается в локальном `runtime/meishe-sdk/`. WaveBeat находится в `runtime/models/`, музыка — в `runtime/assets/auto_frame/`. При сборке выходные пути приложения не изменяются: Meishe в `runtime/meishe-sdk/`, WaveBeat и музыка в `assets/auto_frame/` рядом с EXE. Программа не ищет его в Program Files.

MediaSDK размещается в `runtime/mediasdk/` (include, lib, bin); его модели остаются в `bin/models/`. Сборка и публикация используют один комплект SDK. Для проверки подготовленного комплекта:

```powershell
./tools/prepare-runtime.ps1
```

Для поставки зависимостей в `runtime/` настроен Git LFS. Комплект runtime загружен в коммите 78574b2 (419 файлов, 184 объекта LFS). Установите Git LFS перед клонированием; после клонирования выполните `git lfs pull` и `git lfs fsck`. Полная сборка из чистого клона ещё не проверена. Для штатного `runtime/meishe-sdk/meishesdk.lic` предусмотрено точечное исключение из .gitignore; включайте этот файл только при наличии прав на его использование и распространение. Индивидуальные лицензии и секреты не добавляйте. Сборка копирует только необходимые runtime-ресурсы. Распространяйте публикацию только при наличии соответствующих прав. Установленная Studio на целевом компьютере не требуется.

## Сырой 360 предпросмотр

LibVLC получает поток сшитого LRV по мере воспроизведения; предварительный полный экспорт не выполняется. Доступны звук, перемотка и изменение ракурса мышью. Потоковый worker собирается с `tools/build-sdk-bridge.ps1 -SdkRoot <package> -PreviewStream` и размещается рядом с MediaSDK DLL. Текущая быстрая версия пока без FlowState: горизонт и исходная ориентация камеры не исправляются. Это ограничение предпросмотра; для анализа и экспорта продолжают использоваться оригиналы и прежний рецепт подготовки.

## Состояние

Проект ещё не release candidate: повторный аудит Auto Edit продолжается. Соответствия готовых роликов с роликами из мобильного приложения пока не достигнуто.


Подготовка компактного релизного архива и очистка при публикации VS описаны в [RELEASE-PACKAGING.md](RELEASE-PACKAGING.md).
