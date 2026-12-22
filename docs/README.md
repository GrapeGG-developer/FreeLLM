# FreeLLM Dashboard

## Описание

FreeLLM Dashboard — лёгкое приложение для управления локальным LLM-сервером. Интерфейс выполнен в стиле Metro/Windows 8: сверху расположена компактная панель разделов, а всё остальное пространство занимает содержимое выбранной вкладки.

Репозиторий: https://github.com/GrapeGG-developer/FreeLLM

## Возможности

### Интерфейс
- Верхние вкладки **Терминал**, **Дашборд** и **О Free-LLM**
- При запуске открывается **Терминал**
- Плавная анимация переключения страниц
- Цветное подчёркивание активной вкладки: оранжевое у терминала, четырёхцветное Google-у подчёркивание у дашборда, сине-голубой градиент у страницы «О программе»
- Полноэкранный режим (F11 для переключения)

### Разделы
- **Терминал** — вывод сервера `free-llm` (stdout/stderr) в реальном времени; собственные диагностические сообщения приложения не выводятся. При наличии новой версии на GitHub здесь появляется уведомление «Доступна новая версия: vX.Y.Z».
- **Дашборд** — веб-интерфейс FreeLLM во встроенном WebView2.
- **О Free-LLM** — версия, логотипы, настройки автозапуска и ручная кнопка «Проверить обновления».

### Автоматизация
- Автоматический запуск и перезапуск сервера `free-llm`
- Тихая фоновая проверка обновлений при запуске (без лишних сообщений, если версия актуальна)
- Системный трей с контекстным меню
- Автозапуск при старте Windows

## Требования

- Windows 10 или новее (64-bit)
- Установленный `free-llm` (в PATH или в `C:\npm-global\free-llm.cmd`)
- WebView2 Runtime (устанавливается автоматически при первом запуске)
- Для сборки из исходников: .NET 8 SDK

Release-версия `FreeLLM.exe` является self-contained single-file сборкой и не требует отдельной установки .NET Runtime.

## Установка

1. Скачайте `FreeLLM.exe` или установщик `FreeLLM-1.0.0.0-Setup.exe` со страницы релизов: https://github.com/GrapeGG-developer/FreeLLM/releases/latest
2. Запустите `FreeLLM.exe` (или установите через Setup)
3. При первом запуске приложение автоматически найдёт `free-llm` и запустит сервер

## Конфигурация

Конфигурация FreeLLM хранится в файле `~/.free-llm/config.json`:

```json
{
  "host": "127.0.0.1",
  "port": 4000
}
```

Приложение автоматически определяет:
- Путь к `free-llm` через `where.exe`
- Альтернативный путь: `C:\npm-global\free-llm.cmd`

## Горячие клавиши

- **F11** — переключение полноэкранного режима
- **Drag** — перетаскивание окна (когда не в полноэкранном режиме)

## Системный трей

Приложение сворачивается в системный трей:
- Двойной клик — показать окно
- Правый клик — контекстное меню:
  - Show window — показать окно
  - Open dashboard — открыть веб-интерфейс
  - Restart free-llm — перезапустить сервер
  - Start with Windows — автозапуск Windows
  - Exit — выход из приложения

## Сборка из исходного кода

1. Убедитесь, что установлен .NET 8 SDK
2. Клонируйте репозиторий:
   ```bash
   git clone https://github.com/GrapeGG-developer/FreeLLM.git
   cd FreeLLM
   ```
3. Соберите и опубликуйте self-contained single-file exe:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Готовый файл: `bin\Release\net8.0-windows\win-x64\publish\FreeLLM.exe`.

Или запустите `build-and-run.bat`. Для сборки установщика требуется Inno Setup 6:

```bash
iscc "Installer\FreeLLM-Installer.iss"
```

## Технические детали

### Архитектура

Приложение построено на основе:
- .NET 8 Windows Forms
- WebView2 для встраивания веб-интерфейса
- WayUI (WayPalette, MetroWindow, MetroCaptionBar, MetroContentHost) — кастомный UI в стиле Metro
- Процессы для управления сервером `free-llm`

### Структура проекта

```
FreeLLM/
├── FreeLLM.csproj       — конфигурация проекта (single-file, встроенные ресурсы)
├── Program.cs           — точка входа
├── Config.cs            — конфигурация, поиск free-llm, URL релизов
├── WayUI/               — UI-компоненты
│   ├── MetroHost.cs     — хост приложения, трей, сервер, обновления
│   ├── MetroWindow.cs   — окно (заголовок + контент)
│   ├── MetroCaptionBar.cs — верхние вкладки и подчёркивание
│   ├── MetroContentHost.cs — страницы и анимация перехода
│   ├── WayPalette.cs    — цветовая палитра
│   ├── TerminalBuffer.cs — терминальный буфер
│   └── ...
├── www/                 — веб-ассеты
├── FreeLLM.Api/         — отдельный backend API
├── Installer/           — скрипт Inno Setup
├── .github/workflows/   — CI и Release (GitHub Actions)
└── docs/                — документация
```

### Проверка обновлений

Обновления проверяются через GitHub Releases API:
- `https://api.github.com/repos/GrapeGG-developer/FreeLLM/releases/latest`
- Проверка при запуске выполняется тихо и пишет в терминал только уведомление о новой версии
- Кнопка «Проверить обновления» на странице «О Free-LLM» показывает результат вручную

## Лицензия

© FreeLLM
