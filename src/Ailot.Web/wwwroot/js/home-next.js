(function () {
    'use strict';

    const dialog = document.getElementById('ai-analyst');
    const form = document.getElementById('hn-analysis-form');
    if (!form || !dialog || typeof dialog.showModal !== 'function') return;
    const stage = dialog.querySelector('[data-analyst-stage]');
    const slides = Array.from(dialog.querySelectorAll('[data-analyst-slide]'));
    const backButton = dialog.querySelector('[data-analyst-back]');
    const progress = dialog.querySelectorAll('[data-analyst-progress]');
    const stepCount = dialog.querySelector('[data-analyst-step-count]');
    const ownerLink = dialog.querySelector('[data-analyst-owner]');
    const company = document.getElementById('hn-company');
    const problem = document.getElementById('hn-problem');
    const status = document.getElementById('hn-analysis-status');
    const clarifyForm = document.getElementById('hn-clarify-form');
    const clarificationInput = document.getElementById('hn-clarification');
    const clarifyStatus = document.getElementById('hn-clarify-status');
    const visitKey = 'ailot-analyst-intro-v1';
    const stepNumbers = { intro: 1, task: 2, loading: 3, review: 3, clarify: 3, recommendations: 4 };
    const stack = [];
    let current = { step: 'intro' };
    let opener = null;
    let tokenRequest = null;
    let activeRequest = null;

    function hasSeenIntro() {
        try { if (localStorage.getItem(visitKey) === '1') return true; } catch { /* storage may be disabled */ }
        try { if (sessionStorage.getItem(visitKey) === '1') return true; } catch { /* storage may be disabled */ }
        return document.cookie.split(';').some(part => part.trim() === visitKey + '=1');
    }

    function markSeen() {
        try { localStorage.setItem(visitKey, '1'); return; } catch { /* fall back without collecting personal data */ }
        try { sessionStorage.setItem(visitKey, '1'); } catch { /* storage may be disabled */ }
        document.cookie = visitKey + '=1; Path=/; Max-Age=31536000; SameSite=Lax' + (location.protocol === 'https:' ? '; Secure' : '');
    }

    async function requestToken() {
        if (!tokenRequest) {
            tokenRequest = fetch('/?handler=AnalystToken', {
                credentials: 'same-origin', cache: 'no-store', headers: { 'Accept': 'application/json' }
            }).then(async response => {
                if (!response.ok) throw new Error('Не удалось подготовить анализ. Попробуйте ещё раз.');
                const data = await response.json();
                if (!data.requestToken) throw new Error('Не удалось подготовить анализ. Попробуйте ещё раз.');
                ownerLink.hidden = !data.owner;
                return data.requestToken;
            }).finally(() => { tokenRequest = null; });
        }
        return tokenRequest;
    }

    function node(tag, text, className) {
        const element = document.createElement(tag);
        if (text) element.textContent = text;
        if (className) element.className = className;
        return element;
    }

    function message(element, text, error = false) {
        element.textContent = text;
        element.classList.toggle('hn-error', error);
    }

    function renderReview(data) {
        document.getElementById('hn-understanding').textContent = data.understanding || '';
        const problems = document.getElementById('hn-problems');
        problems.replaceChildren();
        (Array.isArray(data.problems) ? data.problems : []).forEach((item, index) => {
            const card = node('article', '', 'analyst-problem');
            card.append(node('span', '0' + (index + 1), 'analyst-card-number'), node('h3', item.title), node('p', item.description));
            problems.append(card);
        });
        document.getElementById('hn-review-note').textContent = data.demoNote || '';
    }

    function renderRecommendations(data) {
        const results = document.getElementById('hn-results');
        results.replaceChildren();
        (Array.isArray(data.solutions) ? data.solutions : []).forEach((item, index) => {
            if (typeof item.url !== 'string' || !/^\/product\/[^/\\?#]+$/.test(item.url)) return;
            const card = node('a', '', 'analyst-solution');
            card.href = item.url;
            card.append(node('span', 'РЕШЕНИЕ 0' + (index + 1), 'analyst-card-number'),
                node('h3', item.name), node('p', item.seller), node('span', item.problemTitle || item.industry, 'analyst-solution-context'));
            const bottom = node('div', '', 'analyst-solution-bottom');
            bottom.append(node('strong', item.priceLabel || 'Подробнее'), node('span', 'Смотреть решение ↗'));
            card.append(bottom);
            results.append(card);
        });
        if (!results.children.length) {
            results.append(node('p', 'Пока не нашли подходящих предложений. Уточните задачу или посмотрите весь каталог.', 'analyst-empty'));
        }
        document.getElementById('hn-results-note').textContent = data.demoNote || '';
    }

    function showFrame(frame) {
        current = frame;
        const active = slides.find(slide => slide.dataset.analystSlide === frame.step);
        if (frame.step === 'review') renderReview(frame.data);
        if (frame.step === 'recommendations') renderRecommendations(frame.data);
        if (frame.step === 'clarify') {
            document.getElementById('hn-clarify-question').textContent = frame.data.clarifyQuestion || 'Что ещё важно учесть?';
            clarificationInput.value = frame.draft || '';
            message(clarifyStatus, frame.error || '', !!frame.error);
        }
        if (frame.step === 'task') {
            message(status, frame.error || '', !!frame.error);
            requestToken().catch(() => { /* submit retries the uncached request */ });
        }
        slides.forEach(slide => { slide.hidden = slide !== active; });
        const number = stepNumbers[frame.step];
        progress.forEach(item => {
            const itemNumber = Number(item.dataset.analystProgress);
            item.classList.toggle('is-done', itemNumber < number);
            if (itemNumber === number) item.setAttribute('aria-current', 'step');
            else item.removeAttribute('aria-current');
        });
        stepCount.textContent = 'Шаг ' + number + ' из 4';
        backButton.hidden = !stack.length;
        dialog.setAttribute('aria-labelledby', active.getAttribute('aria-labelledby'));
        stage.scrollTop = 0;
        if (dialog.open) document.getElementById(active.getAttribute('aria-labelledby')).focus({ preventScroll: true });
    }

    function advance(frame) {
        stack.push(current);
        showFrame(frame);
    }

    function goBack() {
        if (!stack.length) return;
        if (activeRequest) {
            activeRequest.abort();
            activeRequest = null;
        }
        showFrame(stack.pop());
    }

    function openAnalyst(source) {
        if (dialog.open) return;
        opener = source;
        dialog.showModal();
        document.documentElement.classList.add('analyst-open');
        markSeen();
        showFrame(current);
    }

    document.addEventListener('click', event => {
        const target = event.target.closest('[data-analyst-open]');
        if (!target || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        openAnalyst(target);
    });

    dialog.querySelector('[data-analyst-start]').addEventListener('click', () => advance({ step: 'task' }));
    backButton.addEventListener('click', goBack);
    dialog.querySelector('[data-analyst-recommend]').addEventListener('click', () =>
        advance({ step: 'recommendations', data: current.data, payload: current.payload }));
    dialog.querySelectorAll('[data-analyst-refine]').forEach(button => button.addEventListener('click', () =>
        advance({ step: 'clarify', data: current.data, payload: current.payload, draft: '' })));
    clarificationInput.addEventListener('input', () => { if (current.step === 'clarify') current.draft = clarificationInput.value; });
    dialog.querySelectorAll('[data-analyst-close]').forEach(button => button.addEventListener('click', () => dialog.close()));
    dialog.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
    dialog.addEventListener('close', () => {
        if (current.step === 'loading') goBack();
        document.documentElement.classList.remove('analyst-open');
        if (opener && opener.isConnected) opener.focus();
        opener = null;
    });

    const parameters = new URLSearchParams(location.search);
    if (parameters.get('analyst') === 'open' || location.hash === '#diagnostic') {
        openAnalyst(null);
        parameters.delete('analyst');
        const query = parameters.toString();
        history.replaceState(history.state, '', location.pathname + (query ? '?' + query : '') + (location.hash === '#diagnostic' ? '' : location.hash));
    } else if (document.querySelector('[data-analyst-first-visit]') && !hasSeenIntro()) {
        window.setTimeout(() => { if (!hasSeenIntro() && !dialog.open) openAnalyst(null); }, 850);
    }

    async function analyze(payload) {
        if (activeRequest) return;
        const controller = new AbortController();
        activeRequest = controller;
        current.error = '';
        advance({ step: 'loading' });
        try {
            const token = await requestToken();
            if (controller.signal.aborted) return;
            const response = await fetch('/?handler=Analyze', {
                method: 'POST', credentials: 'same-origin', cache: 'no-store', signal: controller.signal,
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify(payload)
            });
            const data = await response.json().catch(() => null);
            if (controller.signal.aborted) return;
            if (!response.ok || !data || data.error) {
                throw new Error(data?.error || 'Не удалось получить анализ. Попробуйте ещё раз.');
            }
            if (activeRequest !== controller) return;
            showFrame({ step: 'review', data, payload });
        } catch (error) {
            if (controller.signal.aborted || activeRequest !== controller) return;
            const previous = stack.pop();
            previous.error = error.message || 'Не удалось получить анализ. Попробуйте ещё раз.';
            showFrame(previous);
        } finally {
            if (activeRequest === controller) activeRequest = null;
        }
    }

    form.addEventListener('submit', event => {
        event.preventDefault();
        const payload = { site: company.value.trim(), text: problem.value.trim(), clarification: '' };
        if (!payload.site && !payload.text) {
            message(status, 'Укажите компанию или опишите задачу.', true);
            company.focus();
            return;
        }
        analyze(payload);
    });

    clarifyForm.addEventListener('submit', event => {
        event.preventDefault();
        const clarification = clarificationInput.value.trim();
        if (!clarification) {
            message(clarifyStatus, 'Напишите уточнение, чтобы обновить анализ.', true);
            clarificationInput.focus();
            return;
        }
        current.draft = clarificationInput.value;
        analyze({ ...current.payload, clarification });
    });
})();
