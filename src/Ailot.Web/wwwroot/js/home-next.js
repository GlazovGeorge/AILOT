(function () {
    'use strict';

    const form = document.getElementById('hn-analysis-form');
    if (!form) return;
    const company = document.getElementById('hn-company');
    const problem = document.getElementById('hn-problem');
    const status = document.getElementById('hn-analysis-status');
    const results = document.getElementById('hn-results');
    const submit = form.querySelector('button[type="submit"]');
    const token = form.querySelector('input[name="__RequestVerificationToken"]');
    let lastPayload = null;
    let busy = false;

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
            const response = await fetch('/?handler=Analyze', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token.value },
                body: JSON.stringify(payload)
            });
            const data = await response.json().catch(() => null);
            if (!response.ok || !data || data.error) {
                throw new Error(data?.error || 'Не удалось получить анализ. Попробуйте ещё раз.');
            }
            lastPayload = payload;
            render(data);
            message('Анализ готов.');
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
