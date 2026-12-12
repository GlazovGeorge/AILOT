document.addEventListener('DOMContentLoaded', function () {
  var root = document.getElementById('checkout-root');
  var empty = document.getElementById('checkout-empty');
  if (!root || !empty) {
    return;
  }

  var summaryEl = document.getElementById('checkout-summary');
  var itemsEl = document.getElementById('checkout-items');
  var compositionEl = document.getElementById('checkout-composition');

  var lines = readCart();
  if (!lines.length) {
    empty.hidden = false;
    return;
  }

  fetch('/cart/lines', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(lines)
  }).then(function (response) {
    if (!response.ok) {
      throw new Error('cart lines request failed');
    }
    return response.json();
  }).then(function (summary) {
    if (!summary.lines.some(function (line) { return line.available; })) {
      empty.hidden = false;
      return;
    }

    renderSummary(summary);
    renderComposition(summary);
    renderHiddenItems(lines);
    root.hidden = false;
  }).catch(function () {
    empty.hidden = false;
  });

  // Два шага в одной форме, без сессии — состояние в скрытом поле Input.Step; переход между
  // шагами не отправляет форму, только показывает/скрывает уже заполненные секции, поэтому
  // возврат на шаг 1 не теряет введённое (задача 111).
  var step1 = document.getElementById('checkout-step-1');
  var step2 = document.getElementById('checkout-step-2');
  var stepValue = document.getElementById('checkout-step-value');
  var nextButton = document.getElementById('checkout-next');
  var backButton = document.getElementById('checkout-back');

  // Сервер вернул страницу после отказа со значением шага (например, «состав изменился» —
  // это разговор шага 2) — тем же полем формы, без сессии.
  if (stepValue && stepValue.value === '2' && step1 && step2) {
    step1.hidden = true;
    step2.hidden = false;
  }

  // Обязательность полей отмечена только атрибутами data-val-* для серверной валидации
  // (jQuery Unobtrusive Validation на эту страницу не подключён) — нативного `required` у
  // полей нет, поэтому reportValidity() без явного setCustomValidity() пропустил бы пустые
  // поля молча. Формат почты браузер уже проверяет сам через type="email".
  function markRequired(id, emptyMessage) {
    var el = document.getElementById(id);
    if (!el) {
      return true;
    }

    if (!el.value.trim()) {
      el.setCustomValidity(emptyMessage);
      return false;
    }

    el.setCustomValidity('');
    return el.checkValidity();
  }

  ['Input_Name', 'Input_Phone', 'Input_Email'].forEach(function (id) {
    var el = document.getElementById(id);
    if (el) {
      el.addEventListener('input', function () { el.setCustomValidity(''); });
    }
  });
  var consentInput = document.querySelector('[name="Input.ConsentAccepted"]');
  if (consentInput) {
    consentInput.addEventListener('change', function () { consentInput.setCustomValidity(''); });
  }

  if (nextButton && step1 && step2) {
    nextButton.addEventListener('click', function () {
      var nameOk = markRequired('Input_Name', 'Укажите имя.');
      var phoneOk = markRequired('Input_Phone', 'Укажите телефон.');
      var emailOk = markRequired('Input_Email', 'Укажите почту.');

      var consentEl = document.querySelector('[name="Input.ConsentAccepted"]');
      var consentOk = true;
      if (consentEl) {
        consentOk = consentEl.checked;
        consentEl.setCustomValidity(consentOk ? '' : 'Нужно согласие на обработку персональных данных.');
      }

      if (!nameOk || !phoneOk || !emailOk || !consentOk) {
        root.querySelector('form').reportValidity();
        return;
      }

      step1.hidden = true;
      step2.hidden = false;
      stepValue.value = '2';
      window.scrollTo(0, 0);
    });
  }

  if (backButton && step1 && step2) {
    backButton.addEventListener('click', function () {
      step2.hidden = true;
      step1.hidden = false;
      stepValue.value = '1';
      window.scrollTo(0, 0);
    });
  }

  function renderComposition(summary) {
    compositionEl.innerHTML = '';

    var groups = [];
    var bySeller = {};
    summary.lines.forEach(function (line) {
      if (!line.available) {
        return;
      }

      var group = bySeller[line.sellerId];
      if (!group) {
        group = { sellerName: line.sellerName, sellerUrl: line.sellerUrl,
          paymentTerms: line.sellerPaymentTerms, deliveryTerms: line.sellerDeliveryTerms, lines: [] };
        bySeller[line.sellerId] = group;
        groups.push(group);
      }
      group.lines.push(line);
    });

    groups.forEach(function (group) {
      compositionEl.appendChild(renderCompositionGroup(group));
    });
  }

  function renderCompositionGroup(group) {
    var wrapper = document.createElement('div');
    wrapper.className = 'checkout-seller-group';

    var header = document.createElement('div');
    header.className = 'cart-seller-group-header';
    var name = document.createElement('a');
    name.href = group.sellerUrl;
    name.textContent = group.sellerName + ' — отдельный заказ';
    header.appendChild(name);
    wrapper.appendChild(header);

    group.lines.forEach(function (line) {
      var row = document.createElement('div');
      row.className = 'cart-line';
      var title = document.createElement('span');
      title.textContent = line.productName + (line.variantName ? ' (' + line.variantName + ')' : '') + ' × ' + line.quantity;
      row.appendChild(title);
      var price = document.createElement('span');
      price.textContent = formatRubles(line.totalKopecks);
      row.appendChild(price);
      wrapper.appendChild(row);

      if (line.availabilityNote) {
        var note = document.createElement('div');
        note.className = 'cart-line-variant';
        note.textContent = line.availabilityNote;
        wrapper.appendChild(note);
      }
    });

    if (group.paymentTerms) {
      wrapper.appendChild(termsRow('Оплата: ' + group.paymentTerms));
    }
    if (group.deliveryTerms) {
      wrapper.appendChild(termsRow('Доставка: ' + group.deliveryTerms));
    }

    return wrapper;
  }

  function termsRow(text) {
    var row = document.createElement('p');
    row.className = 'field-hint';
    row.textContent = text;
    return row;
  }

  function renderSummary(summary) {
    summaryEl.innerHTML = '';

    var order = [];
    var bySeller = {};
    summary.lines.forEach(function (line) {
      var group = bySeller[line.sellerId];
      if (!group) {
        group = { name: line.sellerName, total: 0 };
        bySeller[line.sellerId] = group;
        order.push(group);
      }
      if (line.available) {
        group.total += line.totalKopecks;
      }
    });

    order.forEach(function (group) {
      summaryEl.appendChild(renderRow(group.name, formatRubles(group.total)));
    });

    var total = document.createElement('div');
    total.className = 'cart-summary-total';
    var totalLabel = document.createElement('span');
    totalLabel.textContent = 'Итого';
    var totalValue = document.createElement('span');
    totalValue.textContent = formatRubles(summary.availableTotalKopecks);
    total.appendChild(totalLabel);
    total.appendChild(totalValue);
    summaryEl.appendChild(total);
  }

  function renderRow(label, value) {
    var row = document.createElement('div');
    row.className = 'cart-summary-row';
    var labelEl = document.createElement('span');
    labelEl.textContent = label;
    var valueEl = document.createElement('span');
    valueEl.textContent = value;
    row.appendChild(labelEl);
    row.appendChild(valueEl);
    return row;
  }

  function renderHiddenItems(lines) {
    itemsEl.innerHTML = '';
    lines.forEach(function (line, index) {
      itemsEl.appendChild(hiddenInput('Input.Items[' + index + '].ProductId', line.p));
      if (line.v !== null && line.v !== undefined) {
        itemsEl.appendChild(hiddenInput('Input.Items[' + index + '].VariantId', line.v));
      }
      itemsEl.appendChild(hiddenInput('Input.Items[' + index + '].Quantity', line.q));
    });
  }

  function hiddenInput(name, value) {
    var input = document.createElement('input');
    input.type = 'hidden';
    input.name = name;
    input.value = String(value);
    return input;
  }

  function formatRubles(kopecks) {
    return (kopecks / 100).toFixed(2).replace('.', ',') + ' ₽';
  }
});
