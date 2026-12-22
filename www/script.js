/* ══════════════════════════════════════════════
   FreeLLM Dashboard — Client Script
   ══════════════════════════════════════════════ */

// ── Config ──
const API_BASE = '';  // Relative — served from same origin
const POLL_INTERVAL = 3000;

// ── State ──
let requestCount = 0;
let pollTimer = null;
let logs = [];

// ══════════════════════════════════════════════
//  TAB SWITCHING
// ══════════════════════════════════════════════

let activeTab = 'overview';
let tabAnimating = false;

function switchTab(tab, btn) {
    if (tab === activeTab || tabAnimating) return;
    const target = document.getElementById(`tab-${tab}`);
    const current = document.getElementById(`tab-${activeTab}`);
    if (!target) return;

    // Update nav
    document.querySelectorAll('.nav-item').forEach(b => b.classList.remove('active'));
    if (btn) btn.classList.add('active');

    const reducedMotion = window.matchMedia &&
        window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const showTarget = () => {
        activeTab = tab;
        document.querySelectorAll('.tab-content').forEach(c => {
            c.classList.remove('active', 'leaving');
        });
        target.classList.add('active');
        tabAnimating = false;
        const main = target.closest('.main');
        if (main) main.scrollTop = 0;
    };

    if (reducedMotion || !current) {
        showTarget();
        return;
    }

    tabAnimating = true;
    current.classList.remove('active');
    current.classList.add('leaving');
    // Let the leave animation play briefly, then cross-fade to the new tab.
    setTimeout(showTarget, 180);
}

document.querySelectorAll('.nav-item').forEach(btn => {
    btn.addEventListener('click', () => switchTab(btn.dataset.tab, btn));
});

// ══════════════════════════════════════════════
//  SERVER STATUS
// ══════════════════════════════════════════════

async function fetchHealth() {
    try {
        const res = await fetch(`${API_BASE}/api/health`);
        if (!res.ok) throw new Error('Health check failed');
        const data = await res.json();
        return data;
    } catch {
        return null;
    }
}

async function fetchProcessStatus() {
    try {
        const res = await fetch(`${API_BASE}/api/process`);
        if (!res.ok) throw new Error('Process status failed');
        const data = await res.json();
        return data;
    } catch {
        return null;
    }
}

async function updateOverview() {
    const health = await fetchHealth();
    const process = await fetchProcessStatus();

    const dot = document.getElementById('statusDot');
    const statusText = document.getElementById('statusText');
    const serverStatus = document.getElementById('statServerStatus');
    const uptime = document.getElementById('statUptime');
    const lastUpdate = document.getElementById('lastUpdate');

    if (health && health.ok) {
        dot.className = 'status-dot online';
        statusText.textContent = 'Онлайн';
        serverStatus.textContent = 'Работает';
        serverStatus.style.color = 'var(--ok)';

        if (process && process.uptime) {
            uptime.textContent = formatUptime(process.uptime);
        }
    } else {
        dot.className = 'status-dot offline';
        statusText.textContent = 'Не в сети';
        serverStatus.textContent = 'Остановлен';
        serverStatus.style.color = 'var(--error)';
        uptime.textContent = '—';
    }

    if (lastUpdate) {
        lastUpdate.textContent = `Обновлено: ${new Date().toLocaleTimeString('ru-RU')}`;
    }
}

// ══════════════════════════════════════════════
//  MODELS
// ══════════════════════════════════════════════

async function loadModels() {
    const grid = document.getElementById('modelsGrid');
    if (!grid) return;

    try {
        const res = await fetch(`${API_BASE}/api/models`);
        if (!res.ok) throw new Error('Failed to load models');
        const data = await res.json();
        const models = data.data || [];

        // Update stat
        const statModels = document.getElementById('statModels');
        if (statModels) statModels.textContent = models.length;

        if (models.length === 0) {
            grid.innerHTML = `
                <div class="empty-state" style="grid-column: 1/-1">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" width="48" height="48">
                        <path d="M12 2L2 7l10 5 10-5-10-5z"/>
                        <path d="M2 17l10 5 10-5"/>
                        <path d="M2 12l10 5 10-5"/>
                    </svg>
                    <p>Модели не найдены</p>
                </div>`;
            return;
        }

        grid.innerHTML = models.map(m => `
            <div class="model-card">
                <div class="model-name">${escapeHtml(m.name || m.id)}</div>
                <div class="model-id">${escapeHtml(m.id)}</div>
                <div class="model-desc">${escapeHtml(m.description || 'Нет описания')}</div>
                <div class="model-meta">
                    <span class="model-owner">
                        <span class="model-owner-dot"></span>
                        ${escapeHtml(m.owned_by || 'неизвестно')}
                    </span>
                    <span>${m.created ? new Date(m.created).toLocaleDateString('ru-RU') : ''}</span>
                </div>
            </div>
        `).join('');

        addLog('ok', `Загружено ${models.length} моделей`);
    } catch (err) {
        grid.innerHTML = `
            <div class="empty-state" style="grid-column: 1/-1">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" width="48" height="48">
                    <path d="M12 2L2 7l10 5 10-5-10-5z"/>
                    <path d="M2 17l10 5 10-5"/>
                    <path d="M2 12l10 5 10-5"/>
                </svg>
                <p>Не удалось загрузить модели</p>
            </div>`;
        addLog('error', `Ошибка загрузки моделей: ${err.message}`);
    }
}

// ══════════════════════════════════════════════
//  REQUESTS
// ══════════════════════════════════════════════

function addRequestEntry(model, prompt, tokens, status) {
    const tbody = document.getElementById('requestsBody');
    if (!tbody) return;

    // Remove empty row
    const emptyRow = tbody.querySelector('.empty-row');
    if (emptyRow) emptyRow.remove();

    requestCount++;
    const counter = document.getElementById('requestCounter');
    if (counter) counter.textContent = `${requestCount} запросов`;

    const statRequests = document.getElementById('statRequests');
    if (statRequests) statRequests.textContent = requestCount;

    const time = new Date().toLocaleTimeString('ru-RU');
    const statusClass = status === 'ok' ? 'ok' : status === 'error' ? 'error' : 'pending';
    const statusLabel = status === 'ok' ? '✓ OK' : status === 'error' ? '✗ Ошибка' : '◷ Ожидание';

    const row = document.createElement('tr');
    row.innerHTML = `
        <td>${time}</td>
        <td>${escapeHtml(model)}</td>
        <td class="request-prompt" title="${escapeHtml(prompt)}">${escapeHtml(prompt)}</td>
        <td>${tokens || '—'}</td>
        <td><span class="request-status ${statusClass}">${statusLabel}</span></td>
    `;

    // Insert at top
    tbody.insertBefore(row, tbody.firstChild);

    // Keep max 100 rows
    while (tbody.children.length > 100) {
        tbody.removeChild(tbody.lastChild);
    }

    addLog('info', `Запрос: ${model} — ${statusLabel}`);
}

// ══════════════════════════════════════════════
//  LOGS
// ══════════════════════════════════════════════

function addLog(level, message) {
    const container = document.getElementById('logsContainer');
    if (!container) return;

    const time = new Date().toLocaleTimeString('ru-RU');
    const levelLabel = level.toUpperCase();

    const line = document.createElement('div');
    line.className = 'log-line';
    line.innerHTML = `
        <span class="log-time">${time}</span>
        <span class="log-level ${level}">${levelLabel}</span>
        <span class="log-message">${escapeHtml(message)}</span>
    `;

    container.appendChild(line);

    // Auto-scroll
    container.scrollTop = container.scrollHeight;

    // Keep max 500 lines
    while (container.children.length > 500) {
        container.removeChild(container.firstChild);
    }
}

// ══════════════════════════════════════════════
//  PROCESS CONTROL
// ══════════════════════════════════════════════

async function controlProcess(action) {
    try {
        const url = action === 'start' ? `${API_BASE}/api/process/start`
                 : action === 'stop' ? `${API_BASE}/api/process/stop`
                 : `${API_BASE}/api/process/restart`;

        const res = await fetch(url, { method: 'POST' });
        const data = await res.json();
        const actionLabel = action === 'start' ? 'Запуск'
                          : action === 'stop' ? 'Остановка'
                          : 'Перезапуск';

        if (res.ok) {
            addLog('ok', `${actionLabel}: ${data.message || 'Успешно'}`);
            setTimeout(updateOverview, 1000);
        } else {
            addLog('error', `${actionLabel}: ${data.error || 'Ошибка'}`);
        }
    } catch (err) {
        const actionLabel = action === 'start' ? 'Запуск'
                          : action === 'stop' ? 'Остановка'
                          : 'Перезапуск';
        addLog('error', `${actionLabel}: ${err.message}`);
    }
}

// ══════════════════════════════════════════════
//  SIGNALR (real-time updates)
// ══════════════════════════════════════════════

function initSignalR() {
    // Check if signalr is available (it may not be if loaded from file://)
    if (typeof signalR === 'undefined') {
        addLog('warn', 'SignalR не загружен — использование polling');
        startPolling();
        return;
    }

    try {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl(`${API_BASE}/statusHub`)
            .withAutomaticReconnect()
            .build();

        connection.on('StatusUpdate', (status) => {
            const statusLabel = status.status === 'running' ? 'работает'
                              : status.status === 'offline' ? 'остановлен'
                              : status.status;
            addLog('info', `Статус: ${statusLabel} (PID: ${status.processId || '—'})`);
            updateOverview();
        });

        connection.on('LogMessage', (message) => {
            addLog('info', message);
        });

        connection.start()
            .then(() => {
                addLog('ok', 'SignalR подключён');
            })
            .catch(err => {
                addLog('warn', `SignalR ошибка: ${err.message}. Переключение на polling.`);
                startPolling();
            });
    } catch (err) {
        addLog('warn', `SignalR инициализация: ${err.message}. Переключение на polling.`);
        startPolling();
    }
}

// ══════════════════════════════════════════════
//  POLLING FALLBACK
// ══════════════════════════════════════════════

function startPolling() {
    if (pollTimer) return;
    pollTimer = setInterval(async () => {
        await updateOverview();
    }, POLL_INTERVAL);
}

// ══════════════════════════════════════════════
//  UTILS
// ══════════════════════════════════════════════

function escapeHtml(text) {
    if (!text) return '';
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

function formatUptime(seconds) {
    const s = Math.floor(seconds);
    const h = Math.floor(s / 3600);
    const m = Math.floor((s % 3600) / 60);
    const sec = s % 60;
    if (h > 0) return `${h}ч ${m}м ${sec}с`;
    if (m > 0) return `${m}м ${sec}с`;
    return `${sec}с`;
}

// ══════════════════════════════════════════════
//  EVENT LISTENERS
// ══════════════════════════════════════════════

document.addEventListener('DOMContentLoaded', () => {
    // Process control buttons
    const btnStart = document.getElementById('btnStart');
    const btnRestart = document.getElementById('btnRestart');
    const btnStop = document.getElementById('btnStop');
    const btnRefreshModels = document.getElementById('btnRefreshModels');
    const btnClearRequests = document.getElementById('btnClearRequests');
    const btnClearLogs = document.getElementById('btnClearLogs');

    if (btnStart) btnStart.addEventListener('click', () => controlProcess('start'));
    if (btnRestart) btnRestart.addEventListener('click', () => controlProcess('restart'));
    if (btnStop) btnStop.addEventListener('click', () => controlProcess('stop'));
    if (btnRefreshModels) btnRefreshModels.addEventListener('click', loadModels);

    if (btnClearRequests) btnClearRequests.addEventListener('click', () => {
        const tbody = document.getElementById('requestsBody');
        if (tbody) {
            tbody.innerHTML = `
                <tr class="empty-row">
                    <td colspan="5">
                        <div class="empty-state">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" width="48" height="48">
                                <polyline points="22 12 18 12 15 21 9 3 6 12 2 12"/>
                            </svg>
                            <p>Запросы будут отображаться здесь</p>
                        </div>
                    </td>
                </tr>`;
        }
        requestCount = 0;
        const counter = document.getElementById('requestCounter');
        if (counter) counter.textContent = '0 запросов';
        const statRequests = document.getElementById('statRequests');
        if (statRequests) statRequests.textContent = '0';
        addLog('info', 'Список запросов очищен');
    });

    if (btnClearLogs) btnClearLogs.addEventListener('click', () => {
        const container = document.getElementById('logsContainer');
        if (container) container.innerHTML = '';
        addLog('info', 'Логи очищены');
    });

    // Initial load
    updateOverview();
    loadModels();
    initSignalR();
});
