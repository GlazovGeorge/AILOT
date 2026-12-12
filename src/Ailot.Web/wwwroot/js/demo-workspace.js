(function () {
    'use strict';
    const shell = document.querySelector('.demo-workspace');
    if (!shell) return;
    const toast = document.querySelector('[data-demo-toast]');
    let toastTimer;
    const notify = text => {
        toast.querySelector('[data-demo-toast-text]').textContent = text;
        toast.hidden = false;
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => { toast.hidden = true; }, 6500);
    };
    toast.querySelector('[data-demo-toast-close]').addEventListener('click', () => { toast.hidden = true; });
    shell.querySelectorAll('[data-demo-action]').forEach(button => button.addEventListener('click', () => notify(button.dataset.demoAction)));
    const normalize = value => value.toLocaleLowerCase('ru-RU').replace(/ё/g, 'е').trim();

    const catalogSearch = shell.querySelector('[data-demo-screen-search]');
    if (catalogSearch) {
        const groups = [...shell.querySelectorAll('[data-demo-group]')];
        const all = [...shell.querySelectorAll('[data-demo-screen-item]')];
        const update = () => {
            const query = normalize(catalogSearch.value);
            all.forEach(item => { item.hidden = !!query && !normalize(item.textContent).includes(query); });
            groups.forEach(group => { group.hidden = !group.querySelector('[data-demo-screen-item]:not([hidden])'); });
            const count = all.filter(item => !item.hidden).length;
            shell.querySelector('[data-demo-count]').textContent = 'Найдено: ' + count;
            shell.querySelector('[data-demo-screen-empty]').hidden = count !== 0;
        };
        catalogSearch.addEventListener('input', update);
        update();
    }

    shell.querySelectorAll('[data-demo-table]').forEach(table => {
        const search = table.querySelector('[data-demo-row-search]');
        const status = table.querySelector('[data-demo-row-status]');
        const rows = [...table.querySelectorAll('[data-demo-row]')];
        const update = () => {
            const query = normalize(search.value);
            rows.forEach(row => { row.hidden = (!!query && !normalize(row.textContent).includes(query)) || (!!status?.value && row.dataset.status !== status.value); });
            const count = rows.filter(row => !row.hidden).length;
            table.querySelector('[data-demo-row-count]').textContent = 'Записей: ' + count;
            table.querySelector('[data-demo-row-empty]').hidden = count !== 0;
        };
        search.addEventListener('input', update);
        status?.addEventListener('change', update);
    });

    shell.querySelectorAll('[data-demo-form]').forEach(form => {
        form.addEventListener('submit', event => {
            event.preventDefault();
            const output = form.querySelector('[data-demo-form-result]');
            let message = form.dataset.demoSuccess;
            if (form.dataset.demoCalculator === 'true') {
                const fields = [...form.querySelectorAll('input[type="number"]')];
                const [hours, rate, percentage, investment, expenses] = fields.map(field => Number(field.value));
                if (fields.some(field => !field.value || !Number.isFinite(Number(field.value)) || Number(field.value) < 0) || percentage > 100) {
                    output.hidden = false;
                    output.textContent = 'Проверьте ввод: значения неотрицательны, доля автоматизации — от 0 до 100%.';
                    return;
                }
                const savings = hours * rate * percentage / 100 - expenses;
                form.querySelector('[data-demo-roi-savings]').textContent = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 0 }).format(savings) + ' ₽';
                form.querySelector('[data-demo-roi-payback]').textContent = savings > 0 ? new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 1 }).format(investment / savings) + ' мес.' : 'Не окупается';
                message = 'Условный прогноз пересчитан по введённым данным.';
            }
            output.textContent = message;
            output.hidden = false;
            notify(message);
        });
    });

    shell.querySelectorAll('[data-demo-timeline]').forEach(timeline => {
        const buttons = [...timeline.querySelectorAll('[data-demo-step]')];
        buttons.forEach((button, index) => {
            button.addEventListener('click', () => {
                const done = button.getAttribute('aria-pressed') !== 'true';
                button.setAttribute('aria-pressed', String(done));
                button.textContent = done ? '✓' : String(index + 1).padStart(2, '0');
                const row = button.closest('.demo-step');
                row.classList.toggle('done', done);
                row.classList.toggle('active', !done);
                row.querySelector('[data-demo-step-status]').textContent = done ? 'Готово' : 'В работе';
                timeline.querySelector('[data-demo-step-count]').textContent = buttons.filter(item => item.getAttribute('aria-pressed') === 'true').length + ' / ' + buttons.length;
            });
        });
    });

    const chatForm = shell.querySelector('[data-demo-chat-form]');
    if (chatForm) chatForm.addEventListener('submit', event => {
        event.preventDefault();
        const input = chatForm.querySelector('input');
        const text = input.value.trim();
        if (!text) return;
        const wrapper = shell.querySelector('[data-demo-chat-messages]');
        const message = document.createElement('div'); message.className = 'demo-message own';
        const from = document.createElement('strong'); from.textContent = 'Вы';
        const body = document.createElement('p'); body.textContent = text;
        const time = document.createElement('small'); time.textContent = 'Только в демонстрации';
        message.append(from, body, time); wrapper.append(message);
        input.value = ''; wrapper.scrollTop = wrapper.scrollHeight;
        notify('Сообщение появилось в демонстрационном чате, реальному получателю не отправлено.');
    });

    if (matchMedia('(max-width: 760px)').matches) shell.querySelector('.demo-menu').open = false;
})();
