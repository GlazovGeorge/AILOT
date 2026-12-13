/* Interactive, isolated pitch walkthrough. No API calls, accounts, payments or reviews. */
(function () {
    'use strict';
    const shell = document.querySelector('[data-demo-screen]');
    if (!shell) return;
    const screen = shell.dataset.demoScreen;
    const key = 'ailot-pitch-demo-v2';
    const initial = () => ({ brief: null, presentation: null, agreement: { price: 120000, days: 14, terms: '300 синтетических обращений; обязательные KPI: первый ответ ≤ 30 минут и ошибки ≤ 2%.' }, payment: 'reserved', buyerCases: 1, case: { stage: 'draft' } });
    let state = initial();
    try {
        const stored = JSON.parse(sessionStorage.getItem(key) || 'null');
        if (stored && typeof stored === 'object' && !Array.isArray(stored)) state = { ...state, ...stored };
    } catch { /* local demonstration can run without storage */ }
    const save = () => { try { sessionStorage.setItem(key, JSON.stringify(state)); } catch { /* storage may be disabled */ } };
    const q = (selector, root = shell) => root.querySelector(selector);
    const qa = (selector, root = shell) => [...root.querySelectorAll(selector)];
    const set = (selector, text, root = shell) => { const target = q(selector, root); if (target) target.textContent = text; };
    const rub = amount => new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 }).format(amount) + ' ₽';
    const money = n => Math.round((n + Number.EPSILON) * 100) / 100;
    const num = (value, fallback, min = 0, max = 100000000) => Number.isFinite(Number(value)) && Number(value) >= min && Number(value) <= max ? Number(value) : fallback;
    const values = form => qa('input, textarea, select', form).map(field => field.value.trim().slice(0, 4000));
    const input = (form, name) => form.elements.namedItem(name);
    const price = () => num(state.agreement?.price, 120000, 1);
    const caseStage = () => ['draft', 'submitted', 'confirmed', 'verified'].includes(state.case?.stage) ? state.case.stage : 'draft';
    const caseVerified = () => caseStage() === 'verified';
    const payState = () => ['reserved', 'accepted', 'paid'].includes(state.payment) ? state.payment : 'reserved';
    function status(form, message) { const out = q('[data-demo-form-result]', form); if (out) { out.hidden = false; out.textContent = message; } }
    function setAgreement(next) {
        const changed = next.price !== state.agreement?.price || next.days !== state.agreement?.days || next.terms !== state.agreement?.terms;
        state.agreement = next;
        if (changed) { state.payment = 'reserved'; state.case = { stage: 'draft' }; }
        save();
    }
    function restore(form, data) { if (!Array.isArray(data)) return; qa('input,textarea,select', form).forEach((field, i) => { if (typeof data[i] === 'string') field.value = data[i]; }); }
    function displayMetric(index, text) { set('[data-demo-metric-index="' + index + '"] strong', text); }
    const resetAll = q('[data-pitch-reset-all]');
    if (resetAll) resetAll.addEventListener('click', () => {
        state = initial(); save(); const result = q('[data-pitch-reset-result]');
        result.textContent = 'Сценарий A-104 восстановлен до исходных демонстрационных значений.'; result.hidden = false;
    });
    function replaceDetails(card, items) {
        const list = q('ul', card);
        if (!list) return;
        list.replaceChildren(...items.filter(Boolean).map(item => { const li = document.createElement('li'); li.textContent = item; return li; }));
    }
    function buyerLevel(cases) {
        if (cases >= 10) return { title: 'Амбассадор', rate: 20, threshold: 10 };
        if (cases >= 3) return { title: 'Доверенный заказчик', rate: 15, threshold: 3 };
        if (cases >= 1) return { title: 'Партнёр', rate: 10, threshold: 1 };
        return { title: 'Новый заказчик', rate: 0, threshold: 0 };
    }
    function sellerLevel(orders, cases, rating) {
        const count = Math.min(orders, cases);
        if (rating <= 3) return { title: 'Ачивки сняты', threshold: 0, hint: 'Оценка ≤ 3. Восстановление после выполнения критериев.' };
        if (rating < 4.5) return { title: 'Уровень приостановлен', threshold: 0, hint: 'Средняя оценка ниже 4,5. Подтверждённый уровень не выдаётся.' };
        const levels = [[100, 'Лидер'], [50, 'Надёжный'], [10, 'Аттестован платформой'], [3, 'Проверенный']];
        const tier = levels.find(([threshold]) => count >= threshold);
        if (!tier) return { title: 'Без ачивки', threshold: 0, hint: 'Нужно не менее 3 выполненных заказов и 3 подтверждённых кейсов.' };
        const next = [...levels].reverse().find(([threshold]) => threshold > count);
        return { title: tier[1], threshold: tier[0], hint: next ? 'До уровня «' + next[1] + '» — ещё ' + (next[0] - count) + ' по меньшему показателю (заказы / кейсы).' : 'Максимальный уровень достигнут.' };
    }
    function calculation({ price, commission, cashback, payment, ai, cac, conversion }) {
        const fee = money(price * commission / 100), bonus = money(fee * cashback / 100), paymentCost = money(price * payment / 100), dealCac = money(cac / (conversion / 100));
        const net = money(fee - bonus);
        return { commission: fee, cashback: bonus, net, seller: money(price - fee), payment: paymentCost, ai, dealCac, profit: money(net - paymentCost - ai - dealCac) };
    }

    // An explicitly edited example persists only in the current browser tab/session.
    if (screen === 'task-draft' || screen === 'solution-editor') {
        const form = q('[data-demo-form]');
        if (form) {
            const property = screen === 'task-draft' ? 'brief' : 'presentation';
            restore(form, state[property]);
            form.addEventListener('submit', () => {
                state[property] = values(form); save();
                status(form, screen === 'task-draft' ? 'Предбриф подготовлен в этой вкладке. Откройте подбор или чат.' : 'Презентация собрана из демонстрационной анкеты. Откройте экран презентации.');
            });
        }
    }
    if (screen === 'solution-presentation' && Array.isArray(state.presentation)) {
        const [name, problem, solution, plan, result, cost, stack] = state.presentation;
        const cards = qa('[data-demo-feature-index]');
        if (cards.length >= 3) {
            set('.demo-context', 'Презентация: ' + (name || 'ИИ-решение') + ' · из демо-анкеты');
            set('[data-demo-feature-description]', problem || 'Проблема не указана', cards[0]);
            replaceDetails(cards[0], [name ? 'Решение: ' + name : '', solution ? 'Подход: ' + solution : '']);
            set('[data-demo-feature-description]', plan || 'План уточняется', cards[1]);
            replaceDetails(cards[1], [stack ? 'Стек: ' + stack : '', cost ? 'Цена от: ' + cost + ' ₽' : '']);
            set('[data-demo-feature-description]', result || 'Показатели согласуются с заказчиком', cards[2]);
            replaceDetails(cards[2], ['Плановые KPI, не гарантия результата', 'Пилот и приёмка с условной защищённой оплатой']);
        }
    }
    if (screen === 'messages') {
        const list = q('[data-pitch-brief-list]');
        if (list && Array.isArray(state.brief)) {
            const labels = ['Цель', 'Текущий процесс', 'Ограничения', 'Ожидаемый KPI', 'Срок пилота', 'Предельный бюджет'];
            list.replaceChildren(...labels.map((label, i) => { const div = document.createElement('div'); const dt = document.createElement('dt'); const dd = document.createElement('dd'); dt.textContent = label; dd.textContent = state.brief[i] || 'Уточняется'; div.append(dt, dd); return div; }));
        }
        const form = q('[data-pitch-agreement]');
        if (form) {
            input(form, 'price').value = price(); input(form, 'days').value = num(state.agreement?.days, 14, 1, 365); input(form, 'terms').value = state.agreement?.terms || '';
            form.addEventListener('submit', event => {
                event.preventDefault(); if (!form.reportValidity()) return;
                setAgreement({ price: num(input(form, 'price').value, 120000, 1), days: num(input(form, 'days').value, 14, 1, 365), terms: input(form, 'terms').value.trim().slice(0, 1000) });
                const out = q('[data-pitch-agreement-result]'); out.hidden = false; out.textContent = 'Согласовано в демо: ' + rub(price()) + ', ' + state.agreement.days + ' дн. Условия доступны в пилоте и защищённой оплате.';
                const wrapper = q('[data-demo-chat-messages]'); if (wrapper) {
                    const msg = document.createElement('div'); msg.className = 'demo-message own'; const from = document.createElement('strong'); from.textContent = 'Согласованные условия'; const p = document.createElement('p'); p.textContent = rub(price()) + ' · ' + state.agreement.days + ' дней. ' + state.agreement.terms; const small = document.createElement('small'); small.textContent = 'Только в демонстрации'; msg.append(from, p, small); wrapper.append(msg); wrapper.scrollTop = wrapper.scrollHeight;
                }
            });
        }
    }
    if (screen === 'pilot') {
        const form = q('[data-demo-form]');
        if (form) {
            if (state.agreement?.pilot) restore(form, state.agreement.pilot);
            const fields = qa('input,textarea,select', form); if (fields[5]) fields[5].value = price();
            displayMetric(0, rub(price())); displayMetric(1, num(state.agreement?.days, 14, 1, 365) + ' дней');
            form.addEventListener('submit', () => {
                const data = values(form); const next = { ...state.agreement, price: num(data[5], price(), 1), pilot: data };
                setAgreement(next); displayMetric(0, rub(price())); displayMetric(2, 'Согласовано');
                status(form, 'Демо-условия согласованы: бизнес-KPI, KPI исполнителя и бюджет ' + rub(price()) + '.');
            });
        }
    }
    const seller = q('[data-pitch-seller]');
    if (seller) {
        const form = q('[data-pitch-seller-form]', seller);
        if (caseVerified()) {
            input(form, 'orders').value = '5'; input(form, 'cases').value = '5';
            input(form, 'rating').value = ((4 * 4.9 + num(state.case.rating, 5, 1, 5)) / 5).toFixed(1);
        }
        const update = () => {
            const orders = num(input(form, 'orders').value, 0), cases = num(input(form, 'cases').value, 0), rating = num(input(form, 'rating').value, 0, 0, 5);
            const level = sellerLevel(orders, cases, rating);
            displayMetric(0, String(orders)); displayMetric(1, String(cases)); displayMetric(2, String(rating).replace('.', ',') + ' / 5');
            set('[data-pitch-seller-status]', level.title, seller); set('[data-pitch-seller-hint]', level.hint, seller);
            qa('[data-pitch-seller-tier]', seller).forEach(tier => tier.classList.toggle('current', Number(tier.dataset.pitchSellerTier) === level.threshold));
        };
        form.addEventListener('submit', event => { event.preventDefault(); if (form.reportValidity()) update(); }); update();
    }
    const buyer = q('[data-pitch-buyer]');
    if (buyer) {
        const form = q('[data-pitch-buyer-form]', buyer);
        input(form, 'cases').value = Math.max(caseVerified() ? 1 : 0, num(state.buyerCases, 1)); input(form, 'price').value = price();
        const update = () => {
            const count = num(input(form, 'cases').value, 0); const amount = num(input(form, 'price').value, 120000, 1); state.buyerCases = count; save();
            const level = buyerLevel(count), fee = money(amount * .12), cashback = money(fee * level.rate / 100);
            set('[data-pitch-buyer-status]', level.title, buyer); set('[data-pitch-buyer-cashback]', rub(cashback), buyer); set('[data-pitch-buyer-hint]', level.rate + '% от комиссии ' + rub(fee) + '. Не от полной стоимости сделки.', buyer);
            qa('[data-pitch-buyer-tier]', buyer).forEach(tier => tier.classList.toggle('current', Number(tier.dataset.pitchBuyerTier) === level.threshold));
            set('[data-pitch-buyer-award]', caseVerified() ? (payState() === 'paid' ? 'Кейс A-104 проверен, демо-выплата проведена. Кешбэк из комиссии доступен в демонстрации.' : 'Кейс A-104 проверен. Кешбэк после приёмки и демо-выплаты.') : 'Кешбэк по A-104 доступен только после подтверждения кейса заказчиком и проверки площадкой.', buyer);
        };
        form.addEventListener('submit', event => { event.preventDefault(); if (form.reportValidity()) update(); }); update();
    }
    const casePanel = q('[data-pitch-case]');
    if (casePanel) {
        const sellerForm = q('[data-pitch-case-seller]', casePanel), buyerForm = q('[data-pitch-case-buyer]', casePanel), verify = q('[data-pitch-case-verify]', casePanel);
        const update = () => {
            const stage = caseStage(); const stages = ['draft', 'submitted', 'confirmed', 'verified']; const index = stages.indexOf(stage);
            const labels = ['Черновик', 'На подтверждении у заказчика', 'На проверке площадки', 'Подтверждён и проверен'];
            const hints = ['Кейс ещё не подтверждён и не учитывается в аттестации.', 'Заказчик проверяет результат, оставляет отзыв и оценку.', 'Площадка проверяет основание и факт подтверждения.', 'Демо-кейс учтён в портфолио. Бонус доступен после условной выплаты.'];
            set('[data-pitch-case-status]', labels[index], casePanel); set('[data-pitch-case-result]', index === 3 ? 'Кейс добавлен в демо-портфолио' : labels[index], casePanel); set('[data-pitch-case-description]', hints[index], casePanel);
            const disableForm = (form, disabled) => qa('input,select,textarea,button', form).forEach(control => control.disabled = disabled);
            disableForm(sellerForm, index !== 0); disableForm(buyerForm, index !== 1); verify.disabled = index !== 2;
            qa('[data-pitch-case-step]', casePanel).forEach((card, i) => { card.classList.toggle('current', i === index); card.classList.toggle('complete', i < index); });
        };
        if (state.case?.title) input(sellerForm, 'title').value = state.case.title;
        if (state.case?.result) input(sellerForm, 'result').value = state.case.result;
        if (state.case?.evidence) input(sellerForm, 'evidence').value = state.case.evidence;
        if (state.case?.rating) input(buyerForm, 'rating').value = state.case.rating;
        if (state.case?.review) input(buyerForm, 'review').value = state.case.review;
        sellerForm.addEventListener('submit', event => {
            event.preventDefault(); if (caseStage() !== 'draft' || !sellerForm.reportValidity()) return;
            state.case = { stage: 'submitted', title: input(sellerForm, 'title').value.trim().slice(0, 180), result: input(sellerForm, 'result').value.trim().slice(0, 1000), evidence: input(sellerForm, 'evidence').value.trim().slice(0, 300) }; save(); update();
        });
        buyerForm.addEventListener('submit', event => {
            event.preventDefault(); if (caseStage() !== 'submitted' || !buyerForm.reportValidity()) return;
            state.case = { ...state.case, stage: 'confirmed', rating: input(buyerForm, 'rating').value, review: input(buyerForm, 'review').value.trim().slice(0, 1000) }; save(); update();
        });
        verify.addEventListener('click', () => { if (caseStage() !== 'confirmed') return; state.case.stage = 'verified'; state.buyerCases = Math.max(1, num(state.buyerCases, 1)); save(); update(); });
        q('[data-pitch-case-reset]', casePanel).addEventListener('click', () => { state.case = { stage: 'draft' }; save(); update(); sellerForm.reset(); buyerForm.reset(); });
        update();
    }
    if (screen === 'portfolio' && caseVerified()) {
        const first = q('[data-demo-feature-index="0"]');
        if (first) { set('h3', state.case.title || 'Подтверждённый кейс A-104', first); set('[data-demo-feature-description]', state.case.result || 'Результат подтверждён', first); set('.demo-card-tag', 'Подтверждён и проверен', first); replaceDetails(first, ['Оценка: ' + (state.case.rating || '—') + ' / 5', state.case.review || '', state.case.evidence || '']); }
        displayMetric(0, '5'); displayMetric(1, ((4 * 4.9 + num(state.case.rating, 5, 1, 5)) / 5).toFixed(1).replace('.', ','));
    }
    const escrow = q('[data-pitch-escrow]');
    if (escrow) {
        const update = () => {
            const stage = payState(), orderPrice = price(), fee = money(orderPrice * .12), paid = stage === 'paid', accepted = stage === 'accepted';
            const level = buyerLevel(Math.max(caseVerified() ? 1 : 0, num(state.buyerCases, 1)));
            set('[data-pitch-escrow-status]', paid ? 'Демо-выплата завершена' : accepted ? 'Приёмка подтверждена' : 'На удержании', escrow);
            const sellerPayout = paid ? money(orderPrice - fee) : 0, cashback = paid && caseVerified() ? money(fee * level.rate / 100) : 0;
            set('[data-pitch-escrow-price]', rub(orderPrice), escrow); set('[data-pitch-escrow-held]', rub(paid ? 0 : orderPrice), escrow); set('[data-pitch-escrow-paid]', rub(sellerPayout), escrow); set('[data-pitch-escrow-cashback]', rub(cashback), escrow);
            const journal = qa('[data-demo-table] [data-demo-row]');
            const entries = [['Резервирование бюджета', orderPrice], [stage === 'reserved' ? 'Приёмка KPI (ожидается)' : 'Приёмка KPI подтверждена', 0], [paid ? 'Демо-выплата исполнителю' : 'Выплата исполнителю (ожидается)', sellerPayout], [paid && caseVerified() ? 'Кешбэк за проверенный кейс' : 'Кешбэк за проверенный кейс (ожидается)', cashback]];
            journal.forEach((row, i) => { if (entries[i]) { const cells = qa('td', row); if (cells.length >= 3) { cells[1].textContent = entries[i][0]; cells[2].textContent = rub(entries[i][1]); } } });
            const stages = ['reserved', 'accepted', 'paid']; qa('[data-pitch-escrow-step]', escrow).forEach(step => { const i = stages.indexOf(step.dataset.pitchEscrowStep); step.classList.toggle('current', i === stages.indexOf(stage)); step.classList.toggle('complete', i < stages.indexOf(stage)); });
            q('[data-pitch-escrow-action="accept"]', escrow).disabled = stage !== 'reserved'; q('[data-pitch-escrow-action="pay"]', escrow).disabled = stage !== 'accepted';
            set('[data-pitch-escrow-hint]', paid ? 'Условная комиссия 12%: ' + rub(fee) + '. Выплата рассчитана; реальных денег нет.' : accepted ? 'Критерии KPI приняты. Теперь доступна симуляция выплаты.' : 'Бюджет зарезервирован. После приёмки KPI можно симулировать выплату исполнителю.', escrow);
        };
        qa('[data-pitch-escrow-action]', escrow).forEach(button => button.addEventListener('click', () => {
            const action = button.dataset.pitchEscrowAction;
            if (action === 'accept' && payState() === 'reserved') state.payment = 'accepted';
            else if (action === 'pay' && payState() === 'accepted') state.payment = 'paid';
            else if (action === 'reset') state.payment = 'reserved';
            save(); update();
        })); update();
    }
    const economy = q('[data-pitch-economics]');
    if (economy) {
        const form = q('[data-pitch-economics-form]', economy);
        const update = () => {
            if (!form.checkValidity()) return;
            const data = Object.fromEntries(['price', 'commission', 'cashback', 'payment', 'ai', 'cac', 'conversion'].map(name => [name, Number(input(form, name).value)]));
            if (data.conversion <= 0) return;
            for (const [name, value] of Object.entries(calculation(data))) set('[data-pitch-economy="' + name + '"]', rub(value), economy);
        };
        form.addEventListener('submit', event => { event.preventDefault(); if (form.reportValidity()) update(); }); form.addEventListener('change', update); update();
    }
})();
