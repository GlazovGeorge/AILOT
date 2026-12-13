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
    const returnVisitKey = 'ailot-analyst-return-v1';
    const stepNumbers = { intro: 1, return: 1, task: 2, loading: 3, review: 3, clarify: 3, recommendations: 4, prebrief: 4 };
    const stack = [];
    let current = { step: 'intro' };
    let opener = null;
    let tokenRequest = null;
    let activeRequest = null;
    let analystAccount = { buyer: false, authenticated: false, bonusAvailable: false };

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

    function canShowReturn() {
        try { return Date.now() - Number(localStorage.getItem(returnVisitKey) || 0) >= 24 * 60 * 60 * 1000; }
        catch { try { return !sessionStorage.getItem(returnVisitKey); } catch { return false; } }
    }

    function markReturnSeen() {
        try { localStorage.setItem(returnVisitKey, String(Date.now())); }
        catch { try { sessionStorage.setItem(returnVisitKey, '1'); } catch { /* no storage */ } }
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
                analystAccount = data;
                updateConversion();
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
        const products = (Array.isArray(data.solutions) ? data.solutions : []).filter(item => typeof item.url === 'string' && /^\/product\/[^/\\?#]+$/.test(item.url));
        const top = document.getElementById('hn-top-picks');
        top.replaceChildren();
        const topProducts = shortList(products);
        top.hidden = !topProducts.length;
        if (topProducts.length) {
            top.append(node('strong', 'Короткий список · до 3 предложений'));
            const picks = node('div', '', 'analyst-top-pick-links');
            topProducts.forEach(product => { const link = node('a', product.name + ' ↗'); link.href = product.url; picks.append(link); });
            top.append(picks, node('small', 'Ниже — все варианты отдельно по каждой выявленной проблеме.'));
        }
        (Array.isArray(data.problems) ? data.problems : []).forEach((item, index) => {
            const pair = node('article', '', 'analyst-pair');
            const issue = node('div', '', 'analyst-pair-problem');
            issue.append(node('span', 'ПРОБЛЕМА 0' + (index + 1), 'analyst-card-number'), node('h3', item.title), node('p', item.description));
            const arrow = node('span', '→', 'analyst-pair-arrow'); arrow.setAttribute('aria-hidden', 'true');
            const solution = node('div', '', 'analyst-pair-solution');
            solution.append(node('span', 'РЕШЕНИЕ', 'analyst-card-number'), node('p', item.approach || 'Уточните задачу, чтобы подобрать подход.'));
            const matched = products.filter(product => product.problemTitle === item.title);
            const links = node('div', '', 'analyst-pair-products');
            matched.forEach(product => {
                const link = node('a', '', 'analyst-pair-product'); link.href = product.url;
                const detail = node('div'); detail.append(node('strong', product.name), node('small', product.seller));
                link.append(detail, node('span', (product.priceLabel || 'Подробнее') + ' ↗'));
                links.append(link);
            });
            if (!matched.length) links.append(node('p', 'Пока нет точного совпадения в каталоге. Подход можно обсудить с исполнителем.', 'analyst-muted'));
            solution.append(links); pair.append(issue, arrow, solution); results.append(pair);
        });
        if (!results.children.length) {
            results.append(node('p', 'Пока не нашли подходящих предложений. Уточните задачу или посмотрите весь каталог.', 'analyst-empty'));
        }
        document.getElementById('hn-results-note').textContent = data.demoNote || '';
        message(document.getElementById('hn-save-status'), '');
        message(document.getElementById('hn-save-compact-status'), '');
        updateConversion();
        requestToken().catch(() => { /* state is refreshed on save */ });
    }

    function shortList(products) {
        const seen = new Set();
        return products.filter(product => {
            if (typeof product.url !== 'string' || !/^\/product\/[^/\\?#]+$/.test(product.url) || seen.has(product.url)) return false;
            seen.add(product.url); return true;
        }).slice(0, 3);
    }

    // Build a transparent, editable-by-the-user handoff from the current analysis.
    // The content stays in memory; the separate /demo scenario always uses its own synthetic data.
    function prebriefFields(frame) {
        const payload = frame.payload || {};
        const data = frame.data || {};
        const problems = Array.isArray(data.problems) ? data.problems : [];
        const solutions = Array.isArray(data.solutions) ? data.solutions : [];
        return [
            ['Компания', payload.site || 'Не указана'],
            ['Исходная задача', payload.text || 'Исследование возможностей ИИ'],
            ['Контекст и уточнения', payload.clarification || 'Дополнительных уточнений нет'],
            ['Что понял аналитик', data.understanding || 'Потребность уточняется'],
            ['Гипотезы и подходы к решению', problems.map((issue, index) => `${index + 1}. ${issue.title || 'Задача'}: ${issue.description || ''}\nПодход: ${issue.approach || 'Уточнить с исполнителем'}`).join('\n\n') || 'Уточнить с исполнителем'],
            ['Короткий список предложений', shortList(solutions).map(solution => `${solution.name || ''} — ${solution.seller || ''}${solution.priceLabel ? ' · ' + solution.priceLabel : ''}`).join('\n') || 'Точного совпадения пока нет'],
            ['Предложения по каждой проблеме', solutions.map(solution => `${solution.problemTitle || 'Задача'}: ${solution.name || ''} — ${solution.seller || ''}${solution.priceLabel ? ' · ' + solution.priceLabel : ''}`).join('\n') || 'Точного совпадения пока нет'],
            ['Измеримый результат / KPI', 'Согласовать базовую линию, ожидаемый эффект, ограничения и критерии приёмки с исполнителем.'],
            ['Пилот, бюджет и сроки', 'Согласовать после оценки потенциала и объёма внедрения.']
        ];
    }

    function renderPrebrief(frame) {
        const container = document.getElementById('hn-prebrief-content');
        container.replaceChildren();
        const list = node('dl', '', 'analyst-prebrief-facts');
        prebriefFields(frame).forEach(([label, value]) => {
            const row = node('div'); row.append(node('dt', label), node('dd', value)); list.append(row);
        });
        container.append(list);
    }

    function downloadPrebrief() {
        if (current.step !== 'prebrief') return;
        const content = 'AILOT — предбриф исполнителю\nЧерновик по данным пользователя; KPI и условия требуют согласования.\n\n' +
            prebriefFields(current).map(([label, value]) => label + '\n' + value).join('\n\n');
        const url = URL.createObjectURL(new Blob(['\ufeff', content], { type: 'text/plain;charset=utf-8' }));
        const link = document.createElement('a'); link.href = url; link.download = 'AILOT-предбриф.txt'; document.body.append(link); link.click(); link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    }

    function updateConversion() {
        const buyer = analystAccount.buyer;
        const bonus = analystAccount.bonusAvailable && !analystAccount.authenticated;
        document.getElementById('hn-registration-bonus').hidden = !bonus;
        document.getElementById('hn-return-bonus').hidden = !bonus;
        document.getElementById('hn-compact-bonus').hidden = !bonus;
        document.getElementById('hn-compact-default').hidden = !!bonus;
        document.getElementById('hn-save-compact').textContent = buyer ? 'Сохранить →' : 'Регистрация →';
        document.getElementById('hn-save-primary').textContent = buyer ? 'Сохранить в личный кабинет →' : 'Зарегистрироваться и сохранить →';
        document.getElementById('hn-save-login').hidden = buyer;
        document.getElementById('hn-save-description').textContent = buyer
            ? 'Сохраните результаты в вашем кабинете заказчика, чтобы вернуться к рекомендациям и продолжить диагностику.'
            : 'Создайте личный кабинет заказчика: результаты будут доступны в любое время, а ИИ-аналитик поможет глубже исследовать вашу компанию.';
    }

    async function saveAndContinue(mode) {
        const saveStatus = document.getElementById('hn-save-status');
        const compactStatus = document.getElementById('hn-save-compact-status');
        const buttons = dialog.querySelectorAll('[data-analyst-save]');
        if (!current.data?.saveToken || buttons[0].disabled) return;
        const frame = current;
        const saveToken = frame.data.saveToken;
        buttons.forEach(button => { button.disabled = true; });
        message(saveStatus, 'Подготавливаем сохранение анализа…');
        message(compactStatus, 'Сохраняем…');
        try {
            const token = await requestToken();
            const response = await fetch('/?handler=SaveAnalyst', {
                method: 'POST', credentials: 'same-origin', cache: 'no-store',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ saveToken, mode })
            });
            const data = await response.json().catch(() => null);
            if (!response.ok || !data?.nextUrl || !/^\/(account\/(signup|login)(\?|$)|cabinet\/customer\/analyst$)/.test(data.nextUrl))
                throw new Error(data?.error || 'Не удалось сохранить анализ. Попробуйте ещё раз.');
            if (current === frame && dialog.open) location.assign(data.nextUrl);
        } catch (error) { message(saveStatus, error.message || 'Не удалось сохранить анализ.', true); message(compactStatus, error.message || 'Не удалось сохранить анализ.', true); }
        finally { buttons.forEach(button => { button.disabled = false; }); }
    }

    function showFrame(frame) {
        current = frame;
        const active = slides.find(slide => slide.dataset.analystSlide === frame.step);
        if (frame.step === 'review') renderReview(frame.data);
        if (frame.step === 'recommendations') renderRecommendations(frame.data);
        if (frame.step === 'prebrief') renderPrebrief(frame);
        dialog.querySelector('[data-analyst-compact]').hidden = frame.step !== 'recommendations';
        dialog.dataset.analystCurrent = frame.step;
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
        if (target.hasAttribute('data-analyst-new') || target.hasAttribute('data-analyst-resume')) {
            stack.length = 0;
            current = { step: 'intro' };
            company.value = target.dataset.analystSite || '';
            problem.value = [target.dataset.analystTask, target.dataset.analystClarification].filter(Boolean).join('\n\nУточнение: ').slice(0, 4000);
            if (target.hasAttribute('data-analyst-resume')) { stack.push(current); current = { step: 'task' }; }
        }
        openAnalyst(target);
    });

    dialog.querySelector('[data-analyst-start]').addEventListener('click', () => advance({ step: 'task' }));
    dialog.querySelector('[data-analyst-return-start]').addEventListener('click', () => advance({ step: 'task' }));
    backButton.addEventListener('click', goBack);
    dialog.querySelector('[data-analyst-recommend]').addEventListener('click', () =>
        advance({ step: 'recommendations', data: current.data, payload: current.payload }));
    dialog.querySelector('[data-analyst-prebrief]').addEventListener('click', () =>
        advance({ step: 'prebrief', data: current.data, payload: current.payload }));
    dialog.querySelector('[data-analyst-return-results]').addEventListener('click', goBack);
    dialog.querySelector('[data-analyst-download-prebrief]').addEventListener('click', downloadPrebrief);
    dialog.querySelectorAll('[data-analyst-refine]').forEach(button => button.addEventListener('click', () =>
        advance({ step: 'clarify', data: current.data, payload: current.payload, draft: '' })));
    dialog.querySelectorAll('[data-analyst-save]').forEach(button => button.addEventListener('click', () => saveAndContinue(button.dataset.analystSave)));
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
    } else if (document.querySelector('[data-analyst-first-visit]')) {
        if (!hasSeenIntro()) {
            window.setTimeout(() => { if (!hasSeenIntro() && !dialog.open) openAnalyst(null); }, 850);
        } else if ((parameters.get('retargeting') === '1' || /^(retargeting|remarketing|retarget)$/i.test(parameters.get('utm_medium') || '')) && canShowReturn()) {
            window.setTimeout(async () => {
                try {
                    await requestToken();
                    if (!analystAccount.authenticated && !dialog.open && current.step === 'intro' && canShowReturn()) {
                        current = { step: 'return' };
                        markReturnSeen();
                        openAnalyst(null);
                    }
                } catch { /* do not interrupt visitors when account state is unavailable */ }
            }, 850);
        }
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

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        const payload = { site: company.value.trim(), text: problem.value.trim(), clarification: '' };
        if (!payload.site && !payload.text) {
            message(status, 'Укажите компанию или опишите задачу.', true);
            company.focus();
            return;
        }
        // Компания (сайт, название или ИНН) идёт в двухэтапный разбор: идентификация и карточка
        // подтверждения, затем сбор по юрлицу. Отчёт ИИ-аналитика остаётся для описания задачи.
        if (payload.site && !payload.text) {
            try {
                const token = await requestToken();
                const formNode = document.createElement('form');
                formNode.method = 'post';
                formNode.action = '/Test';
                const query = document.createElement('input');
                query.type = 'hidden';
                query.name = 'Query';
                query.value = payload.site;
                formNode.appendChild(query);
                const tokenNode = document.createElement('input');
                tokenNode.type = 'hidden';
                tokenNode.name = '__RequestVerificationToken';
                tokenNode.value = token;
                formNode.appendChild(tokenNode);
                document.body.appendChild(formNode);
                formNode.submit();
            } catch {
                message(status, 'Не удалось запустить разбор. Попробуйте ещё раз.', true);
            }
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
