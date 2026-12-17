# Документация API FreeLLM Dashboard

## Обзор

FreeLLM Dashboard предоставляет HTTP API для взаимодействия с локальным LLM сервером. API доступен через встроенный веб-интерфейс и может использоваться внешними приложениями.

## Базовый URL

```
http://127.0.0.1:4000
```

Адрес и порт настраиваются в `~/.free-llm/config.json`.

## Аутентификация

API не требует аутентификации для локального доступа. Для удаленного доступа настройте аутентификацию на уровне сервера.

## Endpoints

### Health Check

Проверяет состояние сервера.

**Request:**
```http
GET /health
```

**Response (200 OK):**
```json
{
  "ok": true,
  "status": "running",
  "uptime": 3600,
  "version": "1.0.0"
}
```

**Response (503 Service Unavailable):**
```json
{
  "ok": false,
  "status": "starting",
  "error": "Server initialization in progress"
}
```

### Модели

#### Получить список моделей

**Request:**
```http
GET /api/models
```

**Response (200 OK):**
```json
{
  "models": [
    {
      "id": "llama-2-7b",
      "name": "Llama 2 7B",
      "size": "4.1GB",
      "context": 4096,
      "status": "loaded"
    },
    {
      "id": "mistral-7b",
      "name": "Mistral 7B",
      "size": "4.1GB",
      "context": 8192,
      "status": "available"
    }
  ]
}
```

#### Загрузить модель

**Request:**
```http
POST /api/models/load
Content-Type: application/json

{
  "modelId": "llama-2-7b",
  "gpuLayers": 20
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "modelId": "llama-2-7b",
  "status": "loading",
  "progress": 0
}
```

#### Выгрузить модель

**Request:**
```http
POST /api/models/unload
Content-Type: application/json

{
  "modelId": "llama-2-7b"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "modelId": "llama-2-7b",
  "status": "unloaded"
}
```

### Генерация текста

#### Создать запрос

**Request:**
```http
POST /api/generate
Content-Type: application/json

{
  "model": "llama-2-7b",
  "prompt": "Привет, как дела?",
  "maxTokens": 256,
  "temperature": 0.7,
  "topP": 0.95,
  "stop": ["\n\nHuman:"],
  "stream": false
}
```

**Response (200 OK, non-streaming):**
```json
{
  "id": "gen_1234567890",
  "model": "llama-2-7b",
  "created": 1702900000,
  "output": "Привет! У меня все хорошо, спасибо!",
  "usage": {
    "promptTokens": 12,
    "completionTokens": 15,
    "totalTokens": 27
  },
  "metrics": {
    "time": 1.2,
    "tokensPerSecond": 12.5
  }
}
```

#### Streaming генерация

**Request:**
```http
POST /api/generate
Content-Type: application/json

{
  "model": "llama-2-7b",
  "prompt": "Расскажи историю",
  "stream": true
}
```

**Response (200 OK, SSE stream):**
```
data: {"id": "gen_1234567890", "delta": "Р", "usage": {"promptTokens": 5}}
data: {"id": "gen_1234567890", "delta": "а", "usage": null}
data: {"id": "gen_1234567890", "delta": "с", "usage": null}
data: {"id": "gen_1234567890", "delta": "с", "usage": null}
data: {"id": "gen_1234567890", "delta": "к", "usage": null}
data: {"id": "gen_1234567890", "delta": "а", "usage": null}
data: {"id": "gen_1234567890", "delta": "ж", "usage": null}
data: {"id": "gen_1234567890", "delta": "и", "usage": null}
data: {"id": "gen_1234567890", "delta": ":", "finish": true, "usage": {"totalTokens": 42}}
```

### Чаты

#### Создать чат

**Request:**
```http
POST /api/chats
Content-Type: application/json

{
  "model": "llama-2-7b",
  "systemPrompt": "Ты полезный помощник",
  "messages": []
}
```

**Response (201 Created):**
```json
{
  "id": "chat_abc123",
  "model": "llama-2-7b",
  "created": 1702900000,
  "messages": []
}
```

#### Отправить сообщение

**Request:**
```http
POST /api/chats/chat_abc123/messages
Content-Type: application/json

{
  "role": "user",
  "content": "Что такое квантовая физика?",
  "stream": false
}
```

**Response (200 OK):**
```json
{
  "id": "msg_xyz789",
  "chatId": "chat_abc123",
  "role": "assistant",
  "content": "Квантовая физика — это раздел физики...",
  "created": 1702900001,
  "usage": {
    "promptTokens": 25,
    "completionTokens": 150,
    "totalTokens": 175
  }
}
```

#### Получить историю чата

**Request:**
```http
GET /api/chats/chat_abc123/messages
```

**Response (200 OK):**
```json
{
  "chatId": "chat_abc123",
  "messages": [
    {
      "id": "msg_001",
      "role": "system",
      "content": "Ты полезный помощник",
      "created": 1702900000
    },
    {
      "id": "msg_002",
      "role": "user",
      "content": "Что такое квантовая физика?",
      "created": 1702900001
    },
    {
      "id": "msg_003",
      "role": "assistant",
      "content": "Квантовая физика — это раздел физики...",
      "created": 1702900002
    }
  ]
}
```

#### Удалить чат

**Request:**
```http
DELETE /api/chats/chat_abc123
```

**Response (204 No Content)

### Настройки

#### Получить настройки

**Request:**
```http
GET /api/config
```

**Response (200 OK):**
```json
{
  "host": "127.0.0.1",
  "port": 4000,
  "gpuLayers": 20,
  "contextSize": 4096,
  "batchSize": 512,
  "threads": 4,
  "mlock": false,
  "mmap": true
}
```

#### Обновить настройки

**Request:**
```http
PUT /api/config
Content-Type: application/json

{
  "gpuLayers": 30,
  "contextSize": 8192
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Configuration updated",
  "restartRequired": true
}
```

### Мониторинг

#### Статус системы

**Request:**
```http
GET /api/status
```

**Response (200 OK):**
```json
{
  "server": {
    "status": "running",
    "uptime": 7200,
    "version": "1.0.0"
  },
  "gpu": {
    "name": "NVIDIA GeForce RTX 4090",
    "memoryTotal": 24576,
    "memoryUsed": 12288,
    "memoryFree": 12288,
    "utilization": 45
  },
  "cpu": {
    "cores": 16,
    "utilization": 25,
    "memoryTotal": 32768,
    "memoryUsed": 16384
  },
  "models": {
    "loaded": 1,
    "available": 5
  }
}
```

#### Логи

**Request:**
```http
GET /api/logs?lines=100
```

**Response (200 OK):**
```json
{
  "logs": [
    {
      "timestamp": 1702900000,
      "level": "INFO",
      "message": "Server started successfully"
    },
    {
      "timestamp": 1702900001,
      "level": "INFO",
      "message": "Model llama-2-7b loaded"
    }
  ]
}
```

## Ошибки

### Коды ошибок

| Код | Описание |
|-----|----------|
| 400 | Неверный запрос |
| 401 | Не авторизован |
| 403 | Доступ запрещен |
| 404 | Ресурс не найден |
| 409 | Конфликт (модель уже загружена) |
| 429 | Слишком много запросов |
| 500 | Ошибка сервера |
| 503 | Сервис недоступен |

### Формат ошибки

```json
{
  "error": {
    "code": "MODEL_NOT_FOUND",
    "message": "Model 'unknown-model' not found",
    "details": "Available models: llama-2-7b, mistral-7b",
    "requestId": "req_123456"
  }
}
```

## WebSocket

### Подключение

```
ws://127.0.0.1:4000/ws
```

### Сообщения от сервера

#### Статус модели
```json
{
  "type": "model_status",
  "data": {
    "modelId": "llama-2-7b",
    "status": "loading",
    "progress": 0.45
  }
}
```

#### Новая генерация
```json
{
  "type": "generation_chunk",
  "data": {
    "id": "gen_1234567890",
    "delta": "Привет",
    "usage": {"promptTokens": 5, "completionTokens": 3}
  }
}
```

#### Ошибка
```json
{
  "type": "error",
  "data": {
    "code": "OUT_OF_MEMORY",
    "message": "Not enough GPU memory to load model"
  }
}
```

## Примеры использования

### cURL

```bash
# Health check
curl http://127.0.0.1:4000/health

# Получить модели
curl http://127.0.0.1:4000/api/models

# Сгенерировать текст
curl -X POST http://127.0.0.1:4000/api/generate \
  -H "Content-Type: application/json" \
  -d '{"model":"llama-2-7b","prompt":"Привет","maxTokens":100}'
```

### Python

```python
import requests

# Health check
response = requests.get('http://127.0.0.1:4000/health')
print(response.json())

# Генерация текста
response = requests.post(
    'http://127.0.0.1:4000/api/generate',
    json={
        'model': 'llama-2-7b',
        'prompt': 'Что такое Python?',
        'maxTokens': 256
    }
)
print(response.json()['output'])

# Streaming
import json
response = requests.post(
    'http://127.0.0.1:4000/api/generate',
    json={
        'model': 'llama-2-7b',
        'prompt': 'Расскажи историю',
        'stream': True
    },
    stream=True
)

for line in response.iter_lines():
    if line:
        data = json.loads(line.decode('utf-8').removeprefix('data: '))
        print(data.get('delta', ''), end='', flush=True)
```

### JavaScript

```javascript
// Health check
const health = await fetch('http://127.0.0.1:4000/health');
console.log(await health.json());

// Генерация текста
const response = await fetch('http://127.0.0.1:4000/api/generate', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    model: 'llama-2-7b',
    prompt: 'Что такое JavaScript?',
    maxTokens: 256
  })
});
const result = await response.json();
console.log(result.output);

// Streaming
const response = await fetch('http://127.0.0.1:4000/api/generate', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    model: 'llama-2-7b',
    prompt: 'Расскажи историю',
    stream: true
  })
});

const reader = response.body.getReader();
const decoder = new TextDecoder();

while (true) {
  const { done, value } = await reader.read();
  if (done) break;
  
  const lines = decoder.decode(value).split('\n');
  for (const line of lines) {
    if (line.startsWith('data: ')) {
      const data = JSON.parse(line.slice(6));
      process.stdout.write(data.delta || '');
    }
  }
}
```

## Rate Limiting

По умолчанию rate limiting не включен для локального доступа. Можно настроить через конфигурацию:

```json
{
  "rateLimit": {
    "enabled": true,
    "requestsPerMinute": 60,
    "requestsPerHour": 1000
  }
}
```

## CORS

CORS включен для локальной разработки:
- `http://localhost:*`
- `http://127.0.0.1:*`

Дляproduction настройте через конфигурацию:

```json
{
  "cors": {
    "allowedOrigins": ["https://yourdomain.com"],
    "allowedMethods": ["GET", "POST", "PUT", "DELETE"],
    "allowedHeaders": ["Content-Type", "Authorization"]
  }
}
```