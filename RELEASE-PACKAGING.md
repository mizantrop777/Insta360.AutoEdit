# Публикация и упаковка Windows x64

Текущий профиль Visual Studio: Insta360.AutoEdit.Desktop/Properties/PublishProfiles/FolderProfile.pubxml. Кнопка «Опубликовать» по-прежнему выводит в bin/Release/net11.0/publish/win-x64/.

Перед копированием выполняется tools/clean-publish-directory.ps1: удаляет старые файлы публикации, сохраняет корневой data и все reparse points/junctions, не следует по ссылкам; разрешает очистку только внутри bin этого проекта. Открытый основной EXE отклоняется до удаления файлов. DeleteExistingFiles=false оставлен специально: полное удаление каталога средствами VS может затронуть пользовательские данные. Реальная очистка включена отдельным AutoEditCleanPublishDirectory=true.

В публикацию больше не включаются VLC x86/ARM64, PDB/ILK/EXP/LIB, MediaSDKTest.exe и RealTimeStitcherSDKTest.exe. VLC x64 со всеми его плагинами остаётся. Все DLL MediaSDK, CUDA/OpenCV и модели сохранены: Intel/AMD/NVIDIA бэкенды не вырезались. x64 означает архитектуру CPU, не производителя GPU. Сборка NuGet VideoLAN также собирает Content для чистой публикации NoBuild, чтобы после очистки VLC не пропал.

## Архив для GitHub Release

После публикации откройте PowerShell 7 в корне этого репозитория и выполните:

```powershell
./tools/package-release.ps1 -PublicationDirectory ./Insta360.AutoEdit.Desktop/bin/Release/net11.0/publish/win-x64 -OutputDirectory ./dist/release-package-NEW
```

Нужен установленный 7-Zip; путь можно передать через -SevenZipPath. OutputDirectory должен быть новым и находиться вне каталога публикации. Скрипт создаёт отдельную копию payload, .7z и .zip, проверяет архивы, сохраняет SHA256/manifest. Исходная публикация не изменяется; пользовательский data и существующие архивы в корне публикации исключаются. Для одного ZIP можно указать -Format Zip.

Первая переупаковка выпущенного v0.1: 907482580bytes → 7z354300619bytes (−60.96%); ZIP838875539bytes. Payload2201010121bytes,621file. EXE и vendor DLL не перекомпилировались и не патчились при переупаковке. Main EXE исходного пользовательского ZIP:637C7A8D56BDE121F380B2D44AA4AEBB631B1DE044ECD076B7FFED888165BB02. Сильное сжатие не уменьшает размер распакованного SDK; основная часть ~1.94GB — поставляемые vendor DLL.

Файл .7z прикладывается к GitHub Release как asset. Публикация VS и упаковка архива — отдельные действия; автоматического долгого 7z-сжатия на каждое нажатие «Опубликовать» нет.

## Отложенный аудит состава SDK

Полный комплект DLL пока сохраняется. Отдельно требуется доказать минимальный набор с учётом static/delay/dynamic loading и используемых функций на Intel/AMD/NVIDIA. Одного списка импортов недостаточно. Insta360SdkPreviewStream.exe — собственный обязательный worker; перенести его позднее в отдельный каталог после проверки загрузки SDK dependencies.

## Исправление согласованности native bridges

Desktop Native AOT использует общую с AotSmoke конфигурацию статической линковки MediaBridge и MnnBridge. DLL этих bridges и MNN.dll больше не должны находиться в корне новой публикации. SDK и Cv остаются отдельными нативными компонентами; publish собирает их из исходников, копирует свежие outputs и выполняет проверку. Публикация без сборки запрещена. Ранее выпущенный архив v0.1 этим изменением не обновляется.

Внешние SDK, FFmpeg, MNN, OpenCV и модели размещаются внутри runtime/ текущего checkout. Сборка использует runtime/mediasdk/include и lib, публикация копирует runtime/mediasdk/bin, модели MAIN/APEI, Meishe SDK, WaveBeat и музыку (без compile-time headers и LIB). SDK 3.1.5 сохранён как базовая версия. Автоматического поиска в родительском каталоге нет. Исходный runtime загружен через Git LFS в коммите 78574b2; проверка скачивания и сборки чистого клона ещё предстоит. Минимизация vendor DLL отложена до тестов.

MeisheWorker (runtime/meishe/studio-exporter-service.exe) также статически линкует MediaBridge/FFmpeg через общие targets, но без MNN. AOT-публикация не копирует динамический MediaBridge рядом с этим worker; verify-native-publication.ps1 проверяет отсутствие DLL. Managed F5 сохраняет динамический bridge. Требуется проверка публикации и экспорта с эффектами на Windows.
