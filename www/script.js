// API endpoint configuration
const API_BASE_URL = 'http://localhost:5000/api'; // Default endpoint

// DOM elements
const navButtons = document.querySelectorAll('.nav-btn');
const tabContents = document.querySelectorAll('.tab-content');
const promptTextarea = document.getElementById('prompt');
const modelSelect = document.getElementById('model-select');
const sendRequestBtn = document.getElementById('send-request');
const modelsGrid = document.querySelector('.models-grid');
const requestsList = document.querySelector('.requests-list');
const logsContent = document.getElementById('logs-content');

// Initialize the dashboard
document.addEventListener('DOMContentLoaded', async () => {
    setupNavigation();
    await loadModels();
    await loadLogs();
    setupRequestForm();
});

// Navigation setup
function setupNavigation() {
    navButtons.forEach(button => {
        button.addEventListener('click', () => {
            const targetTab = button.dataset.tab;

            // Update active states
            navButtons.forEach(btn => btn.classList.remove('active'));
            tabContents.forEach(content => content.classList.remove('active'));

            button.classList.add('active');
            document.getElementById(targetTab).classList.add('active');
        });
    });
}

// Load available models
async function loadModels() {
    try {
        const response = await fetch(`${API_BASE_URL}/models`);
        const models = await response.json();

        modelsGrid.innerHTML = '';
        modelSelect.innerHTML = '<option value="">Выберите модель</option>';

        models.forEach(model => {
            // Add to model grid
            const modelCard = createModelCard(model);
            modelsGrid.appendChild(modelCard);

            // Add to select dropdown
            const option = document.createElement('option');
            option.value = model.id;
            option.textContent = model.name;
            modelSelect.appendChild(option);
        });
    } catch (error) {
        console.error('Error loading models:', error);
        showError('Не удалось загрузить модели');
    }
}

// Create model card element
function createModelCard(model) {
    const card = document.createElement('div');
    card.className = 'model-card';

    card.innerHTML = `
        <h3>${model.name}</h3>
        <p><strong>ID:</strong> ${model.id}</p>
        <p><strong>Размер:</strong> ${model.size || 'N/A'}</p>
        <p><strong>Описание:</strong> ${model.description || 'Нет описания'}</p>
    `;

    return card;
}

// Setup request form
function setupRequestForm() {
    sendRequestBtn.addEventListener('click', sendRequest);

    // Add keyboard shortcut (Ctrl+Enter) to send request
    promptTextarea.addEventListener('keydown', (e) => {
        if (e.ctrlKey && e.key === 'Enter') {
            sendRequest();
        }
    });
}

// Send request to API
async function sendRequest() {
    const prompt = promptTextarea.value.trim();
    const modelId = modelSelect.value;

    if (!prompt) {
        showError('Пожалуйста, введите ваш запрос');
        return;
    }

    if (!modelId) {
        showError('Пожалуйста, выберите модель');
        return;
    }

    // Disable button and show loading
    sendRequestBtn.disabled = true;
    sendRequestBtn.textContent = 'Отправка...';

    try {
        const response = await fetch(`${API_BASE_URL}/generate`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({
                prompt: prompt,
                model_id: modelId
            })
        });

        const data = await response.json();

        if (response.ok) {
            // Add to requests list
            addRequestToHistory(prompt, data.response);
            clearForm();
            showSuccess('Запрос успешно обработан');
        } else {
            showError(data.error || 'Ошибка при обработке запроса');
        }
    } catch (error) {
        console.error('Error sending request:', error);
        showError('Не удалось отправить запрос. Проверьте подключение к серверу.');
    } finally {
        // Re-enable button
        sendRequestBtn.disabled = false;
        sendRequestBtn.textContent = 'Отправить';
    }
}

// Add request to history
function addRequestToHistory(prompt, response) {
    const requestItem = document.createElement('div');
    requestItem.className = 'request-item';

    const timestamp = new Date().toLocaleString('ru-RU');

    requestItem.innerHTML = `
        <h4>Запрос к ${modelSelect.options[modelSelect.selectedIndex].text}</h4>
        <div class="timestamp">${timestamp}</div>
        <div><strong>Запрос:</strong></div>
        <div style="margin: 10px 0; padding: 10px; background: #f8f9fa; border-radius: 5px;">${prompt}</div>
        <div><strong>Ответ:</strong></div>
        <div class="response">${response}</div>
    `;

    requestsList.insertBefore(requestItem, requestsList.firstChild);
}

// Clear form
function clearForm() {
    promptTextarea.value = '';
    modelSelect.value = '';
}

// Show success message
function showSuccess(message) {
    const toast = createToast(message, 'success');
    document.body.appendChild(toast);
    setTimeout(() => toast.remove(), 3000);
}

// Show error message
function showError(message) {
    const toast = createToast(message, 'error');
    document.body.appendChild(toast);
    setTimeout(() => toast.remove(), 5000);
}

// Create toast notification
function createToast(message, type) {
    const toast = document.createElement('div');
    toast.className = `toast toast-${type}`;
    toast.textContent = message;
    toast.style.cssText = `
        position: fixed;
        top: 20px;
        right: 20px;
        padding: 15px 25px;
        border-radius: 5px;
        color: white;
        font-weight: 500;
        z-index: 1000;
        animation: slideIn 0.3s ease;
        background: ${type === 'success' ? '#4caf50' : '#f44336'};
    `;

    // Add animation styles
    const style = document.createElement('style');
    style.textContent = `
        @keyframes slideIn {
            from { transform: translateX(100%); opacity: 0; }
            to { transform: translateX(0); opacity: 1; }
        }
    `;
    document.head.appendChild(style);

    return toast;
}

// Load logs
async function loadLogs() {
    try {
        const response = await fetch(`${API_BASE_URL}/logs`);
        const logs = await response.text();

        logsContent.textContent = logs || 'Нет доступных логов';

        // Auto-scroll to bottom
        logsContent.scrollTop = logsContent.scrollHeight;
    } catch (error) {
        console.error('Error loading logs:', error);
        logsContent.textContent = 'Не удалось загрузить логи';
    }
}

// Periodically refresh logs
setInterval(loadLogs, 5000); // Refresh every 5 seconds