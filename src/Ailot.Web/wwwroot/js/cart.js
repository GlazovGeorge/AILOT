// Единственный экземпляр всплывающего уведомления (задача 099, ТЗ п. 57) — повторное
// добавление обновляет текст и таймер, а не плодит второй тост поверх первого.
var cartToast = null;
var cartToastTimer = null;

function showCartToast(message) {
  if (!cartToast) {
    cartToast = document.createElement('div');
    cartToast.className = 'toast';
    cartToast.setAttribute('role', 'status');
    cartToast.setAttribute('aria-live', 'polite');

    var text = document.createElement('span');
    text.className = 'toast-text';
    cartToast.appendChild(text);

    var link = document.createElement('a');
    link.className = 'toast-link';
    link.href = '/cart';
    link.textContent = 'Перейти в корзину';
    cartToast.appendChild(link);

    var close = document.createElement('button');
    close.type = 'button';
    close.className = 'toast-close';
    close.setAttribute('aria-label', 'Закрыть уведомление');
    close.textContent = String.fromCharCode(215);
    close.addEventListener('click', hideCartToast);
    cartToast.appendChild(close);

    document.body.appendChild(cartToast);
  }

  cartToast.querySelector('.toast-text').textContent = message;
  cartToast.hidden = false;

  clearTimeout(cartToastTimer);
  cartToastTimer = setTimeout(hideCartToast, 5000);
}

function hideCartToast() {
  if (cartToast) {
    cartToast.hidden = true;
  }
  clearTimeout(cartToastTimer);
}

document.addEventListener('keydown', function (event) {
  if (event.key === 'Escape' && cartToast && !cartToast.hidden) {
    hideCartToast();
  }
});

document.addEventListener('DOMContentLoaded', function () {
  var buttons = document.querySelectorAll('[data-add-to-cart]');
  if (!buttons.length) {
    return;
  }

  buttons.forEach(function (button) {
    button.addEventListener('click', function () {
      if (button.disabled) {
        return;
      }
      button.disabled = true;

      var productId = Number(button.getAttribute('data-product-id'));
      var variantAttr = button.getAttribute('data-variant-id');
      var variantId = variantAttr ? Number(variantAttr) : null;

      var lines = readCart();
      var existing = lines.find(function (line) {
        return line.p === productId && line.v === variantId;
      });

      if (existing) {
        existing.q = Math.min(existing.q + CART_MIN_QUANTITY, CART_MAX_QUANTITY);
      } else {
        lines.push({ p: productId, v: variantId, q: CART_MIN_QUANTITY });
      }
      writeCart(lines);

      var cartCount = document.getElementById('cart-count-value');
      if (cartCount) {
        renderCartCount(cartCount);
      }

      showCartToast('Товар добавлен в корзину');

      button.disabled = false;
    });
  });
});

document.addEventListener('DOMContentLoaded', function () {
  var reorderButton = document.querySelector('[data-reorder-lines]');
  if (!reorderButton) {
    return;
  }

  reorderButton.addEventListener('click', function () {
    var orderLines;
    try {
      orderLines = JSON.parse(reorderButton.getAttribute('data-reorder-lines'));
    } catch (error) {
      return;
    }

    var lines = readCart();
    orderLines.forEach(function (orderLine) {
      var existing = lines.find(function (line) {
        return line.p === orderLine.p && line.v === orderLine.v;
      });

      if (existing) {
        existing.q = Math.min(existing.q + orderLine.q, CART_MAX_QUANTITY);
      } else {
        lines.push({ p: orderLine.p, v: orderLine.v, q: Math.min(orderLine.q, CART_MAX_QUANTITY) });
      }
    });

    writeCart(lines);
    window.location.href = '/cart';
  });
});

document.addEventListener('DOMContentLoaded', function () {
  var variantList = document.querySelector('.variant-list');
  var addButton = document.querySelector('[data-add-to-cart]');
  if (!variantList || !addButton) {
    return;
  }

  variantList.addEventListener('click', function (event) {
    var option = event.target.closest('[data-variant-option]');
    if (!option || option.disabled) {
      return;
    }

    variantList.querySelectorAll('[data-variant-option]').forEach(function (button) {
      button.setAttribute('aria-pressed', String(button === option));
    });
    addButton.setAttribute('data-variant-id', option.getAttribute('data-variant-id'));
    addButton.disabled = false;
  });
});

document.addEventListener('DOMContentLoaded', function () {
  var root = document.getElementById('cart-root');
  if (!root) {
    return;
  }

  var elements = {
    empty: document.getElementById('cart-empty'),
    error: document.getElementById('cart-error'),
    undo: document.getElementById('cart-undo'),
    page: document.getElementById('cart-page'),
    groups: document.getElementById('cart-groups'),
    count: document.getElementById('cart-count'),
    unavailableRow: document.getElementById('cart-unavailable-row'),
    unavailableCount: document.getElementById('cart-unavailable-count'),
    total: document.getElementById('cart-total'),
    checkout: document.getElementById('cart-checkout'),
    allUnavailable: document.getElementById('cart-all-unavailable'),
    multiSellerNotice: document.getElementById('cart-multi-seller-notice'),
    multiSellerTitle: document.getElementById('cart-multi-seller-title')
  };

  // Строка, убранная последним нажатием «Удалить» — держится только в памяти вкладки,
  // «Вернуть» действует до перезагрузки страницы, не переживает её.
  var lastRemoved = null;

  loadCart();

  function loadCart() {
    root.hidden = false;
    var lines = readCart();

    if (!lines.length) {
      showEmpty();
      return;
    }

    fetchSummary(lines).then(renderSummary).catch(showError);
  }

  function fetchSummary(lines) {
    return fetch('/cart/lines', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(lines)
    }).then(function (response) {
      if (!response.ok) {
        throw new Error('cart lines request failed');
      }
      return response.json();
    });
  }

  function showEmpty() {
    elements.empty.hidden = false;
    elements.error.hidden = true;
    elements.page.hidden = true;
    elements.groups.innerHTML = '';
  }

  function showError() {
    elements.error.hidden = false;
    elements.empty.hidden = true;
    elements.page.hidden = true;
    elements.groups.innerHTML = '';
  }

  function renderSummary(summary) {
    elements.empty.hidden = true;
    elements.error.hidden = true;
    elements.page.hidden = false;
    elements.groups.innerHTML = '';

    var groups = groupBySeller(summary.lines);
    groups.forEach(function (group) {
      elements.groups.appendChild(renderGroup(group));
    });

    elements.multiSellerNotice.hidden = groups.length < 2;
    if (groups.length >= 2) {
      elements.multiSellerTitle.textContent = groups.length + ' продавца — ' + groups.length + ' заказа';
    }

    elements.count.textContent = String(summary.lines.length);
    var unavailableCount = summary.lines.filter(function (line) { return !line.available; }).length;
    elements.unavailableRow.hidden = unavailableCount === 0;
    elements.unavailableCount.textContent = String(unavailableCount);

    elements.total.textContent = formatRubles(summary.availableTotalKopecks);
    var hasAvailable = summary.lines.some(function (line) { return line.available; });
    elements.checkout.hidden = !hasAvailable;
    elements.allUnavailable.hidden = hasAvailable;
  }

  function groupBySeller(lines) {
    var groups = [];
    var bySellerId = {};
    lines.forEach(function (line) {
      var group = bySellerId[line.sellerId];
      if (!group) {
        group = { sellerName: line.sellerName, sellerUrl: line.sellerUrl, lines: [] };
        bySellerId[line.sellerId] = group;
        groups.push(group);
      }
      group.lines.push(line);
    });
    return groups;
  }

  function renderGroup(group) {
    var wrapper = document.createElement('div');
    wrapper.className = 'cart-seller-group';

    var header = document.createElement('div');
    header.className = 'cart-seller-group-header';

    var name = document.createElement('a');
    name.className = 'cart-seller-group-name';
    name.href = group.sellerUrl;
    name.textContent = group.sellerName + ' — отдельный заказ';
    header.appendChild(name);

    var subtotal = group.lines
      .filter(function (line) { return line.available; })
      .reduce(function (sum, line) { return sum + line.totalKopecks; }, 0);
    var total = document.createElement('span');
    total.className = 'cart-seller-group-total';
    total.textContent = formatRubles(subtotal);
    header.appendChild(total);

    wrapper.appendChild(header);

    group.lines.forEach(function (line) {
      wrapper.appendChild(renderLine(line));
    });

    return wrapper;
  }

  function renderLine(line) {
    var item = document.createElement('div');
    item.className = line.available ? 'cart-line' : 'cart-line is-unavailable';

    var media = document.createElement('img');
    media.className = 'cart-line-media';
    media.src = line.imageUrl;
    media.alt = '';
    item.appendChild(media);

    var body = document.createElement('div');
    body.className = 'cart-line-body';

    var title = document.createElement('a');
    title.className = 'cart-line-title';
    title.href = line.url;
    title.textContent = line.productName;
    body.appendChild(title);

    if (!line.available) {
      var reason = document.createElement('div');
      reason.className = 'cart-line-reason';
      reason.textContent = line.reason || 'Недоступно — не входит в сумму';
      body.appendChild(reason);
      item.appendChild(body);
      return item;
    }

    if (line.variantName) {
      var variant = document.createElement('div');
      variant.className = 'cart-line-variant';
      variant.textContent = 'Вариант: ' + line.variantName;
      body.appendChild(variant);
    }

    if (line.availabilityNote) {
      var note = document.createElement('div');
      note.className = 'cart-line-variant';
      note.textContent = line.availabilityNote;
      body.appendChild(note);
    }

    var price = document.createElement('div');
    price.className = 'cart-line-price';
    if (line.discountKopecks > 0) {
      var oldPrice = document.createElement('span');
      oldPrice.className = 'price-old';
      oldPrice.textContent = formatRubles(line.listPriceKopecks);
      price.appendChild(oldPrice);

      var newPrice = document.createElement('span');
      newPrice.className = 'price-new';
      newPrice.textContent = formatRubles(line.unitKopecks);
      price.appendChild(newPrice);
    } else {
      price.textContent = formatRubles(line.unitKopecks);
    }
    body.appendChild(price);

    var actions = document.createElement('div');
    actions.className = 'cart-line-actions';
    actions.appendChild(renderQuantityControls(line));

    var removeButton = document.createElement('button');
    removeButton.className = 'btn btn-secondary';
    removeButton.type = 'button';
    removeButton.textContent = 'Удалить';
    removeButton.addEventListener('click', function () {
      applyRemoval(line);
    });
    actions.appendChild(removeButton);

    body.appendChild(actions);
    item.appendChild(body);
    return item;
  }

  function renderQuantityControls(line) {
    var wrapper = document.createElement('div');
    wrapper.className = 'qty-stepper';

    var minus = document.createElement('button');
    minus.type = 'button';
    minus.setAttribute('aria-label', 'Меньше');
    minus.textContent = String.fromCharCode(8722);
    minus.addEventListener('click', function () {
      changeQuantity(line, line.quantity - 1);
    });
    wrapper.appendChild(minus);

    var input = document.createElement('input');
    input.type = 'number';
    input.setAttribute('inputmode', 'numeric');
    input.setAttribute('aria-label', 'Количество');
    input.min = String(CART_MIN_QUANTITY);
    input.max = String(CART_MAX_QUANTITY);
    input.value = String(line.quantity);
    input.addEventListener('change', function () {
      changeQuantity(line, Number(input.value));
    });
    wrapper.appendChild(input);

    var plus = document.createElement('button');
    plus.type = 'button';
    plus.setAttribute('aria-label', 'Больше');
    plus.textContent = '+';
    plus.addEventListener('click', function () {
      changeQuantity(line, line.quantity + 1);
    });
    wrapper.appendChild(plus);

    return wrapper;
  }

  function changeQuantity(line, quantity) {
    if (!(quantity >= CART_MIN_QUANTITY)) {
      applyRemoval(line);
      return;
    }

    var lines = readCart();
    var stored = lines.find(function (l) { return l.p === line.p && l.v === line.v; });
    if (!stored) {
      return;
    }

    stored.q = Math.min(quantity, CART_MAX_QUANTITY);
    writeCart(lines);
    loadCart();
  }

  function applyRemoval(line) {
    var lines = readCart();
    var index = lines.findIndex(function (l) { return l.p === line.p && l.v === line.v; });
    if (index < 0) {
      return;
    }

    lastRemoved = { line: lines[index], productName: line.productName };
    lines.splice(index, 1);
    writeCart(lines);
    showUndo();
    loadCart();
  }

  function showUndo() {
    elements.undo.innerHTML = '';
    if (!lastRemoved) {
      elements.undo.hidden = true;
      return;
    }

    elements.undo.hidden = false;
    var label = document.createElement('span');
    label.textContent = 'Удалено: ' + lastRemoved.productName;
    elements.undo.appendChild(label);

    var undoButton = document.createElement('button');
    undoButton.className = 'undo-link';
    undoButton.type = 'button';
    undoButton.textContent = 'Вернуть';
    undoButton.addEventListener('click', function () {
      var lines = readCart();
      lines.push(lastRemoved.line);
      writeCart(lines);
      lastRemoved = null;
      elements.undo.hidden = true;
      loadCart();
    });
    elements.undo.appendChild(undoButton);
  }

  function formatRubles(kopecks) {
    return (kopecks / 100).toFixed(2).replace('.', ',') + ' ₽';
  }
});
