# Примеры использования FreeLLM Dashboard

## Быстрый старт

### Запуск приложения

1. Запустите `FreeLLM.exe`
2. Приложение автоматически запустит сервер FreeLLM и откроет вкладку **Терминал**
3. Дождитесь строк готовности сервера в выводе `[free-llm]`

### Первый запрос

Переключитесь на вкладку **Дашборд** и введите:
```
Привет, расскажи о себе!
```

## Примеры использования интерфейса

### Работа с терминалом

Вкладка **Терминал** открывается при запуске и показывает только stdout/stderr сервера в реальном времени:

```
[free-llm] Starting free-llm server...
[free-llm] Loading model: llama-2-7b
[free-llm] GPU detected: NVIDIA GeForce RTX 4090
[free-llm] Model loaded in 12.5s
[free-llm] Server ready at http://127.0.0.1:4000
```

Если на GitHub есть новая версия, в терминале появляется одна строка:
```
Доступна новая версия: v1.1.0
```

### Переключение между режимами

- Вкладка **Терминал** — вывод сервера
- Вкладка **Дашборд** — веб-интерфейс
- Вкладка **О Free-LLM** — версия, логотипы, настройки и проверка обновлений

### Настройка автозапуска

1. Перейдите на вкладку **О Free-LLM**
2. Включите чекбокс автозапуска с Windows
3. Приложение будет запускаться автоматически

## Примеры использования API

### Генерация текста (Python)

```python
import requests

# Простая генерация
response = requests.post(
    'http://127.0.0.1:4000/api/generate',
    json={
        'model': 'llama-2-7b',
        'prompt': 'Напиши стихотворение о программировании',
        'maxTokens': 256,
        'temperature': 0.8
    }
)

result = response.json()
print(result['output'])
```

### Чат-бот (Python)

```python
import requests

# Создание чата
chat = requests.post(
    'http://127.0.0.1:4000/api/chats',
    json={
        'model': 'llama-2-7b',
        'systemPrompt': 'Ты дружелюбный помощник на русском языке'
    }
)
chat_id = chat.json()['id']

# Диалог
messages = [
    "Привет! Мне нужно помочь с домашним заданием",
    "Объясни теорему Пифагора",
    "Можешь привести пример из жизни?"
]

for msg in messages:
    response = requests.post(
        f'http://127.0.0.1:4000/api/chats/{chat_id}/messages',
        json={'role': 'user', 'content': msg}
    )
    result = response.json()
    print(f"Вы: {msg}")
    print(f"AI: {result['content']}\n")
```

### Streaming генерация (Python)

```python
import requests
import json

response = requests.post(
    'http://127.0.0.1:4000/api/generate',
    json={
        'model': 'llama-2-7b',
        'prompt': 'Напиши историю о космосе',
        'stream': True
    },
    stream=True
)

print("Генерация текста:", end='', flush=True)

for line in response.iter_lines():
    if line:
        data = json.loads(line.decode('utf-8').removeprefix('data: '))
        delta = data.get('delta', '')
        print(delta, end='', flush=True)
        if data.get('finish'):
            print("\nГотово!")
```

### Работа с моделями (JavaScript)

```javascript
// Получить список моделей
const modelsResponse = await fetch('http://127.0.0.1:4000/api/models');
const models = await modelsResponse.json();
console.log('Доступные модели:', models.models);

// Загрузить модель
const loadResponse = await fetch('http://127.0.0.1:4000/api/models/load', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ modelId: 'mistral-7b', gpuLayers: 30 })
});
console.log('Модель загружена:', await loadResponse.json());

// Сгенерировать текст
const generateResponse = await fetch('http://127.0.0.1:4000/api/generate', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    model: 'mistral-7b',
    prompt: 'Что такое искусственный интеллект?',
    maxTokens: 512,
    temperature: 0.7
  })
});
const result = await generateResponse.json();
console.log(result.output);
```

### Чат-бот (JavaScript)

```javascript
class FreeLLMChat {
  constructor(baseUrl = 'http://127.0.0.1:4000') {
    this.baseUrl = baseUrl;
    this.chatId = null;
  }

  async createChat(model = 'llama-2-7b', systemPrompt = 'Ты полезный помощник') {
    const response = await fetch(`${this.baseUrl}/api/chats`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ model, systemPrompt })
    });
    const data = await response.json();
    this.chatId = data.id;
    return this.chatId;
  }

  async sendMessage(message) {
    if (!this.chatId) {
      throw new Error('Chat not created. Call createChat() first.');
    }

    const response = await fetch(`${this.baseUrl}/api/chats/${this.chatId}/messages`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ role: 'user', content: message })
    });

    return await response.json();
  }

  async getHistory() {
    const response = await fetch(`${this.baseUrl}/api/chats/${this.chatId}/messages`);
    return await response.json();
  }
}

// Использование
const chat = new FreeLLMChat();
await chat.createChat();

const response1 = await chat.sendMessage('Привет! Расскажи о Python');
console.log(response1.content);

const response2 = await chat.sendMessage('Какие фреймворки популярны?');
console.log(response2.content);
```

### Мониторинг системы (cURL)

```bash
# Проверка здоровья сервера
curl http://127.0.0.1:4000/health

# Получение статуса системы
curl http://127.0.0.1:4000/api/status

# Получение списка моделей
curl http://127.0.0.1:4000/api/models

# Получение логов
curl "http://127.0.0.1:4000/api/logs?lines=50"

# Получение настроек
curl http://127.0.0.1:4000/api/config

# Обновление настроек
curl -X PUT http://127.0.0.1:4000/api/config \
  -H "Content-Type: application/json" \
  -d '{"gpuLayers": 30, "contextSize": 8192}'
```

## Примеры использования WebSocket

### Подключение и мониторинг (Python)

```python
import websocket
import json

def on_message(ws, message):
    data = json.loads(message)
    print(f"Получено: {data['type']}")

    if data['type'] == 'model_status':
        print(f"  Модель: {data['data']['modelId']}")
        print(f"  Статус: {data['data']['status']}")
        print(f"  Прогресс: {data['data']['progress']:.2%}")
    elif data['type'] == 'generation_chunk':
        print(f"  Текст: {data['data']['delta']}", end='', flush=True)
    elif data['type'] == 'error':
        print(f"  Ошибка: {data['data']['message']}")

def on_error(ws, error):
    print(f"Ошибка подключения: {error}")

def on_close(ws, close_status_code, close_msg):
    print("Подключение закрыто")

def on_open(ws):
    print("Подключено к WebSocket")

# Подключение
ws = websocket.WebSocketApp(
    'ws://127.0.0.1:4000/ws',
    on_open=on_open,
    on_message=on_message,
    on_error=on_error,
    on_close=on_close
)

ws.run_forever()
```

### Подключение и мониторинг (JavaScript)

```javascript
const ws = new WebSocket('ws://127.0.0.1:4000/ws');

ws.onopen = () => {
  console.log('Подключено к WebSocket');
};

ws.onmessage = (event) => {
  const data = JSON.parse(event.data);

  switch (data.type) {
    case 'model_status':
      console.log(`Модель: ${data.data.modelId}`);
      console.log(`Статус: ${data.data.status}`);
      console.log(`Прогресс: ${(data.data.progress * 100).toFixed(1)}%`);
      break;

    case 'generation_chunk':
      process.stdout.write(data.data.delta);
      break;

    case 'error':
      console.error(`Ошибка: ${data.data.message}`);
      break;
  }
};

ws.onerror = (error) => {
  console.error('Ошибка подключения:', error);
};

ws.onclose = () => {
  console.log('Подключение закрыто');
};
```

## Примеры автоматизации

### Скрипт для запуска (PowerShell)

```powershell
# Проверка статуса
$health = Invoke-RestMethod -Uri "http://127.0.0.1:4000/health"
Write-Host "Статус: $($health.status)"

# Загрузка модели
$loadResult = Invoke-RestMethod -Uri "http://127.0.0.1:4000/api/models/load" -Method POST -Body ('{"modelId":"llama-2-7b"}' | ConvertTo-Json)

# Генерация текста
$prompt = @"
Напиши краткое резюме статьи о искусственном интеллекте
"@

$result = Invoke-RestMethod -Uri "http://127.0.0.1:4000/api/generate" -Method POST -Body (@{
    model = "llama-2-7b"
    prompt = $prompt
    maxTokens = 512
} | ConvertTo-Json -Compress) -ContentType "application/json"

Write-Host $result.output
```

### Скрипт для batch обработки (Python)

```python
import requests
import json
from pathlib import Path

# Чтение списка.prompts
prompts_file = Path('prompts.txt')
prompts = prompts_file.read_text().strip().split('\n')

results = []

for i, prompt in enumerate(prompts, 1):
    print(f"Обработка {i}/{len(prompts)}...", end=' ')

    response = requests.post(
        'http://127.0.0.1:4000/api/generate',
        json={
            'model': 'llama-2-7b',
            'prompt': prompt,
            'maxTokens': 256
        }
    )

    result = response.json()
    results.append({
        'prompt': prompt,
        'output': result['output'],
        'tokens': result['usage']['totalTokens']
    })
    print("Готово")

# Сохранение результатов
with open('results.json', 'w', encoding='utf-8') as f:
    json.dump(results, f, ensure_ascii=False, indent=2)

print(f"Обработано {len(results)} запросов")
```

## Примеры использования в реальных сценариях

### Помощник для программирования

```python
import requests

def code_assistant(prompt):
    """Помощник для написания кода"""
    system_prompt = """Ты опытный программист. Помогай писать качественный код,
    объясняй решения и следуй лучшим практикам."""

    chat = requests.post(
        'http://127.0.0.1:4000/api/chats',
        json={'model': 'llama-2-7b', 'systemPrompt': system_prompt}
    )
    chat_id = chat.json()['id']

    response = requests.post(
        f'http://127.0.0.1:4000/api/chats/{chat_id}/messages',
        json={'role': 'user', 'content': prompt}
    )

    return response.json()['content']

# Использование
code = code_assistant(
    "Напиши функцию на Python для сортировки списка по алгоритму merge sort"
)
print(code)
```

### Генератор контента

```python
import requests

def generate_content(topic, length='medium'):
    """Генератор контента на заданную тему"""
    length_map = {
        'short': 150,
        'medium': 500,
        'long': 1000
    }

    prompt = f"Напиши статью о {topic} в {length_map[length]} слов"

    response = requests.post(
        'http://127.0.0.1:4000/api/generate',
        json={
            'model': 'llama-2-7b',
            'prompt': prompt,
            'maxTokens': length_map[length],
            'temperature': 0.9
        }
    )

    return response.json()['output']

# Использование
article = generate_content('искусственный интеллект в медицине', 'long')
print(article)
```

### Анализатор текстов

```python
import requests

def analyze_text(text, analysis_type='summary'):
    """Анализ текста: резюме, ключевые слова, тональность"""
    prompts = {
        'summary': f"Сделай краткое резюме этого текста:\n\n{text}",
        'keywords': f"Выдели ключевые слова из этого текста:\n\n{text}",
        'sentiment': f"Проанализируй тональность этого текста:\n\n{text}"
    }

    response = requests.post(
        'http://127.0.0.1:4000/api/generate',
        json={
            'model': 'llama-2-7b',
            'prompt': prompts[analysis_type],
            'maxTokens': 256
        }
    )

    return response.json()['output']

# Использование
text = """Искусственный интеллект быстро развивается и меняет многие отрасли.
Компании внедряют AI для автоматизации процессов и повышения эффективности."""

print("Резюме:", analyze_text(text, 'summary'))
print("Ключевые слова:", analyze_text(text, 'keywords'))
print("Тональность:", analyze_text(text, 'sentiment'))
```

## Советы по использованию

### Оптимизация производительности

1. **Настройте GPU layers** в веб-дашборде или конфигурации `free-llm` для баланса между скоростью и памятью
2. **Используйте streaming** для длинных ответов
3. **Кэшируйте чаты** для повторного использования
4. **Мониторьте ресурсы** через `/api/status`

### Лучшие практики

1. **System prompts** - используйте для настройки поведения модели
2. **Temperature** - понижайте для фактических ответов, повышайте для креатива
3. **Max tokens** - устанавливайте разумные лимиты
4. **Context size** - увеличивайте для длинных диалогов

### Решение проблем

- **Медленная генерация**: уменьшите gpuLayers или contextSize
- **Ошибка памяти**: выгрузите неиспользуемые модели
- **Некогерентные ответы**: снизьте temperature
- **Короткие ответы**: увеличьте maxTokens