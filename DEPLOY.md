# FreeLLM — CI/CD и релизы

## Что где

| Файл | Назначение |
|------|-----------|
| `.github/workflows/ci.yml` | Сборка + публикация self-contained single-file `FreeLLM.exe` на push/PR в `main`/`master` |
| `.github/workflows/release.yml` | GitHub Release с `FreeLLM.exe` и установщиком `FreeLLM-1.0.0.0-Setup.exe` при пуше тега `v*` |
| `Installer/FreeLLM-Installer.iss` | Скрипт Inno Setup 6 |
| `build-and-run.bat` | Локальная сборка + запуск |

Репозиторий: https://github.com/GrapeGG-developer/FreeLLM

## CI — автоматическая сборка при push

При push или pull request в `main`/`master` workflow выполняет:
1. `dotnet restore FreeLLM.csproj`
2. `dotnet build FreeLLM.csproj -c Release --no-restore`
3. `dotnet publish FreeLLM.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`
4. Загружает артефакт `FreeLLM-win-x64` (14 дней) — `bin/Release/net8.0-windows/win-x64/publish/FreeLLM.exe`.

## Публикация release

1. Обновите `<Version>` в `FreeLLM.csproj` и `MyAppVersion` в `Installer/FreeLLM-Installer.iss` (например, `1.1.0.0`).
2. Закоммитьте изменения и создайте тег:
   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```
3. `release.yml` на `windows-latest`:
   - собирает проект;
   - публикует self-contained single-file `FreeLLM.exe`;
   - устанавливает Inno Setup через Chocolatey и собирает `Installer/FreeLLM-1.0.0.0-Setup.exe`;
   - создаёт GitHub Release с автоматическими release notes и прикрепляет `dist/FreeLLM.exe` и установщик.

Self-contained сборка включает .NET Runtime: пользователю не нужно устанавливать .NET отдельно, достаточно одного `FreeLLM.exe`.

## Установка на целевой машине (Windows 10/11 x64)

### A. Из GitHub Release (рекомендуется)

```bash
gh release download v1.0.0 -R GrapeGG-developer/FreeLLM --dir C:\apps\FreeLLM
C:\apps\FreeLLM\FreeLLM.exe
```

Или скачайте вручную: https://github.com/GrapeGG-developer/FreeLLM/releases/latest

### B. Из CI-артефакта

Скачайте `FreeLLM-win-x64` в разделе Actions → Run → Artifacts. Это тот же self-contained single-file exe.

### C. Локально

```bat
build-and-run.bat
```

Или вручную:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "Installer\FreeLLM-Installer.iss"
```

## Требования на машине пользователя

- Windows 10/11 x64
- `free-llm` CLI в PATH или `C:\npm-global\free-llm.cmd`
- WebView2 Runtime (обычно уже установлен в Windows 10/11; скачать: https://developer.microsoft.com/microsoft-edge/webview2)
- .NET Runtime не требуется (release exe — self-contained)

## Первый пуш в GitHub

```bash
cd G:\Projects\Orca\Main\FreeLLM
git remote add origin https://github.com/GrapeGG-developer/FreeLLM.git
git push -u origin main
git tag v1.0.0
git push origin v1.0.0
```

`bin/` и `obj/` в `.gitignore` — они не коммитятся.

## Секреты

Релизный workflow использует автоматически предоставленный `GITHUB_TOKEN` с `permissions: contents: write`. Дополнительные секреты не нужны.
