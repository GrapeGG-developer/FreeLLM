# FreeLLM — CI/CD и деплой

## Что где

| Файл | Назначение |
|------|-----------|
| `.github/workflows/ci.yml` | Сборка на каждый push/PR в main — артефакт `FreeLLM-win-x64` |
| `.github/workflows/release.yml` | GitHub Release с `FreeLLM.exe` при теге `v*` |
| `build-and-run.bat` | Локальная сборка + запуск (для разработки) |

## CI — автоматическая сборка при push

Срабатывает на push и pull request в `main`/`master`:
1. `dotnet restore` → `dotnet build -c Release`
2. `dotnet publish -r win-x64 --self-contained false -p:PublishSingleFile=true`
3. Артефакт `FreeLLM-win-x64` (14 дней) — скачать на странице запуска workflow.

## Публикация release

1. Обновите `<Version>` в `FreeLLM.csproj` (например `2.0.1`)
2. Создайте тег и запушьте его:
   ```bash
   git tag v2.0.1
   git push origin v2.0.1
   ```
3. `release.yml` соберёт **self-contained single-file** exe и создаст GitHub Release
   с автогенерированными release notes.

Self-contained означает: .NET на целевой машине не нужен, `FreeLLM.exe` запускается как есть.

## Деплой на целевую машину (Windows 10/11 x64)

### A. Из GitHub Release (рекомендуется)
```bash
gh release download v2.0.1 -R <org>/<repo> --dir C:\apps\FreeLLM
C:\apps\FreeLLM\FreeLLM.exe
```

### B. Из CI-артефакта (framework-dependent — нужен .NET 8 Desktop Runtime)
Скачайте `FreeLLM-win-x64` со страницы Actions → Run → Artifacts.

### C. Локально
```bat
build-and-run.bat
```

## Требования

- Framework-dependent exe: **.NET 8 Desktop Runtime** (https://dotnet.microsoft.com/download/dotnet/8.0)
- Self-contained (release exe): ничего — всё внутри
- WebView2 Runtime: обычно предустановлен в Windows 10/11; если нет — https://developer.microsoft.com/microsoft-edge/webview2

## Первый запуск проекта в GitHub

Папка сейчас не git-репозиторий. Чтобы CI заработал:

```bash
cd G:\Projects\Orca\Main\FreeLLM
git init
git add .github DEPLOY.md FreeLLM.csproj Program.cs Config.cs WayUI app.manifest *.md *.png *.way *.bat
git commit -m "Add CI/CD workflows and deploy instructions"
git remote add origin <URL вашего репозитория>
git push -u origin main
```

`bin/` и `obj/` в коммит не включайте — при желании добавьте `.gitignore`
(`dotnet new gitignore` создаст подходящий).

## Секреты

Ничего настраивать не нужно: релизный workflow использует встроенный
`GITHUB_TOKEN` с `permissions: contents: write`.
