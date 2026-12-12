(function () {
    'use strict';

    const form = document.getElementById('hn-analysis-form');
    const dialog = document.getElementById('ai-analyst');
    if (!form || !dialog || typeof dialog.showModal !== 'function') return;
    const intro = dialog.querySelector('[data-analyst-intro]');
    const diagnostic = dialog.querySelector('[data-analyst-diagnostic]');
    const ownerLink = dialog.querySelector('[data-analyst-owner]');
    const company = document.getElementById('hn-company');
    const problem = document.getElementById('hn-problem');
    const status = document.getElementById('hn-analysis-status');
    const results = document.getElementById('hn-results');
    const submit = form.querySelector('button[type="submit"]');
    let lastPayload = null;
    let busy = false;
    let opener = null;
    let tokenRequest = null;
    const visitKey = 'ailot-analyst-intro-v1';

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

    function showStep(analyzeStep) {
        intro.hidden = analyzeStep;
        diagnostic.hidden = !analyzeStep;
        dialog.setAttribute('aria-labelledby', analyzeStep ? 'diagnostic-title' : 'analyst-title');
        dialog.scrollTop = 0;
        if (analyzeStep) {
            document.getElementById('diagnostic-title').focus();
            requestToken().catch(() => { /* submit retries the uncached request */ });
        } else {
            dialog.querySelector('[data-analyst-start]').focus();
        }
    }

    function openAnalyst(source, analyzeStep) {
        if (dialog.open) return;
        opener = source;
        dialog.showModal();
        document.documentElement.classList.add('analyst-open');
        markSeen();
        showStep(analyzeStep);
    }

    document.addEventListener('click', event => {
        const target = event.target.closest('[data-analyst-open]');
        if (!target || event.defaultPrevented || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        openAnalyst(target, true);
    });
    dialog.querySelector('[data-analyst-start]').addEventListener('click', () => showStep(true));
    dialog.querySelector('[data-analyst-back]').addEventListener('click', () => showStep(false));
    dialog.querySelectorAll('[data-analyst-close]').forEach(button => button.addEventListener('click', () => dialog.close()));
    dialog.addEventListener('click', event => { if (event.target === dialog) dialog.close(); });
    dialog.addEventListener('close', () => {
        document.documentElement.classList.remove('analyst-open');
        if (opener && opener.isConnected) opener.focus();
        opener = null;
    });

    const parameters = new URLSearchParams(location.search);
    if (parameters.get('analyst') === 'open' || location.hash === '#diagnostic') {
        openAnalyst(null, true);
        parameters.delete('analyst');
        const query = parameters.toString();
        history.replaceState(history.state, '', location.pathname + (query ? '?' + query : '') + (location.hash === '#diagnostic' ? '' : location.hash));
    } else if (document.querySelector('[data-analyst-first-visit]') && !hasSeenIntro()) {
        window.setTimeout(() => { if (!hasSeenIntro() && !dialog.open) openAnalyst(null, false); }, 850);
    }

    function node(tag, text, className) {
        const element = document.createElement(tag);
        if (text) element.textContent = text;
        if (className) element.className = className;
        return element;
    }

    function message(text, error = false) {
        status.textContent = text;
        status.classList.toggle('hn-error', error);
    }

    function render(data) {
        results.replaceChildren(node('h3', 'Предварительный анализ'), node('p', data.understanding));
        if (Array.isArray(data.problems) && data.problems.length) {
            const list = node('ul');
            data.problems.forEach(item => {
                const line = node('li');
                line.append(node('strong', item.title), document.createTextNode(item.description ? ' — ' + item.description : ''));
                list.append(line);
            });
            results.append(list);
        }

        results.append(node('h3', 'Рекомендации'));
        const solutions = Array.isArray(data.solutions) ? data.solutions : [];
        let count = 0;
        solutions.forEach(item => {
            if (typeof item.url !== 'string' || !/^\/product\/[^/\\?#]+$/.test(item.url)) return;
            const card = node('a', '', 'hn-result-card');
            card.href = item.url;
            const title = node('div');
            title.append(node('strong', item.name), node('p', item.seller));
            card.append(title, node('span', item.priceLabel || 'Подробнее →'));
            results.append(card);
            count++;
        });
        if (count === 0) {
            results.append(node('p', 'Подходящих решений пока нет. Уточните задачу или изучите каталог.'));
        }

        if (data.clarifyQuestion) {
            const refine = node('div', '', 'hn-refine');
            const label = node('label', data.clarifyQuestion);
            label.htmlFor = 'hn-clarification';
            const input = node('input');
            input.id = 'hn-clarification';
            input.maxLength = 4000;
            input.placeholder = 'Напишите уточнение';
            const button = node('button', 'Уточнить анализ →', 'hn-button hn-button-secondary');
            button.type = 'button';
            button.addEventListener('click', () => {
                const clarification = input.value.trim();
                if (!clarification) {
                    input.focus();
                    return;
                }
                if (lastPayload) analyze({ ...lastPayload, clarification });
            });
            refine.append(label, input, button);
            results.append(refine);
        }
        if (data.demoNote) results.append(node('p', data.demoNote, 'hn-results-note'));
        const profileLink = node('a', 'Зарегистрироваться и открыть личный кабинет →', 'hn-text-link');
        profileLink.href = '/account/signup';
        results.append(profileLink);
        results.hidden = false;
    }

    async function analyze(payload) {
        if (busy) return;
        busy = true;
        submit.disabled = true;
        results.querySelectorAll('button').forEach(button => { button.disabled = true; });
        form.setAttribute('aria-busy', 'true');
        message('Анализируем задачу и подбираем направления…');
        try {
            const token = await requestToken();
            const response = await fetch('/?handler=Analyze', {
                method: 'POST',
                credentials: 'same-origin', cache: 'no-store',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify(payload)
            });
            const data = await response.json().catch(() => null);
            if (!response.ok || !data || data.error) {
                throw new Error(data?.error || 'Не удалось получить анализ. Попробуйте ещё раз.');
            }
            lastPayload = payload;
            render(data);
            message('Анализ готов.');
            if (dialog.open && !diagnostic.hidden) {
                const heading = results.querySelector('h3');
                heading.tabIndex = -1;
                heading.focus({ preventScroll: true });
                results.scrollIntoView({ block: 'start' });
            }
        } catch (error) {
            message(error.message || 'Не удалось получить анализ. Попробуйте ещё раз.', true);
        } finally {
            busy = false;
            submit.disabled = false;
            results.querySelectorAll('button').forEach(button => { button.disabled = false; });
            form.removeAttribute('aria-busy');
        }
    }

    form.addEventListener('submit', event => {
        event.preventDefault();
        const payload = { site: company.value.trim(), text: problem.value.trim(), clarification: '' };
        if (!payload.site && !payload.text) {
            message('Укажите компанию или опишите задачу.', true);
            company.focus();
            return;
        }
        analyze(payload);
    });
})();
