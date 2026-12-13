// Корзина живёт в localStorage браузера, не на сервере — эти помощники общие
// для счётчика в шапке (ниже) и для cart.js (карточка товара, страница /cart).
var CART_STORAGE_KEY = 'cart';
var CART_MIN_QUANTITY = 1;
var CART_MAX_QUANTITY = 99;

function readCart() {
  var raw;
  try {
    raw = window.localStorage.getItem(CART_STORAGE_KEY);
  } catch (error) {
    return [];
  }

  if (!raw) {
    return [];
  }

  var parsed = parseCartValue(raw);
  if (parsed === null) {
    // Неразбираемое значение — корзина считается пустой, а хранилище переписывается.
    writeCart([]);
    return [];
  }

  return parsed;
}

function parseCartValue(raw) {
  var parsed;
  try {
    parsed = JSON.parse(raw);
  } catch (error) {
    return null;
  }

  if (!Array.isArray(parsed)) {
    return null;
  }

  var everyLineValid = parsed.every(function (line) {
    return line && typeof line.p === 'number'
      && (line.v === null || typeof line.v === 'number')
      && typeof line.q === 'number' && line.q > 0;
  });

  return everyLineValid ? parsed : null;
}

function writeCart(lines) {
  try {
    window.localStorage.setItem(CART_STORAGE_KEY, JSON.stringify(lines));
  } catch (error) {
    // localStorage недоступен (приватный режим, отключён в настройках) — корзина работает
    // только в пределах текущей загрузки страницы, страницу это не роняет.
  }
}

function renderCartCount(el) {
  var count = readCart().reduce(function (sum, line) { return sum + line.q; }, 0);
  el.textContent = count > 0 ? String(count) : '';
}

// A catalog image can be listed in the database while its physical file is missing. Keep cards
// and product galleries readable in that case instead of showing the browser's broken image icon.
(function () {
  var selector = '.product-card-media, .gallery-main, .gallery-thumbs img, .cart-line-media, .cart-line-media img';
  function fallback(image) {
    if (image instanceof HTMLImageElement && image.matches(selector)
      && image.getAttribute('src') !== '/img/no-photo.svg') {
      image.src = '/img/no-photo.svg';
    }
  }
  document.addEventListener('error', function (event) { fallback(event.target); }, true);
  document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll(selector).forEach(function (image) {
      if (image.complete && image.naturalWidth === 0) fallback(image);
    });
  });
})();

document.addEventListener('DOMContentLoaded', function () {
  var cartCount = document.getElementById('cart-count-value');
  if (cartCount) {
    renderCartCount(cartCount);
  }
});

document.addEventListener('DOMContentLoaded', function () {
  var mainPhoto = document.getElementById('main-photo');
  var gallery = document.getElementById('gallery');
  if (!mainPhoto || !gallery) {
    return;
  }

  gallery.addEventListener('click', function (event) {
    var link = event.target.closest('[data-gallery-image]');
    if (!link) {
      return;
    }

    event.preventDefault();
    mainPhoto.src = link.getAttribute('data-gallery-image');
  });
});

document.addEventListener('DOMContentLoaded', function () {
  var slot = document.getElementById('voice-input-slot');
  var field = document.getElementById('home-query');
  if (!slot || !field) {
    return;
  }

  var SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (!SpeechRecognition) {
    return;
  }

  // Кнопка садится в тот же слот, что .mic-btn эталона (внутри .prompt-field, в один ряд
  // с полем) — статус и пояснение туда не помещаются по вёрстке, у них свой контейнер рядом.
  // Кнопка — одна иконка микрофона из спрайта: слово несёт aria-label, состояние записи —
  // aria-pressed (кнопка заливается) и строка статуса рядом.
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var button = document.createElement('button');
  button.type = 'button';
  button.className = 'mic-btn';
  button.setAttribute('aria-label', 'Наговорить запрос голосом');
  button.setAttribute('aria-pressed', 'false');
  var icon = document.createElementNS(SVG_NS, 'svg');
  icon.setAttribute('class', 'icon');
  icon.setAttribute('aria-hidden', 'true');
  icon.setAttribute('focusable', 'false');
  var use = document.createElementNS(SVG_NS, 'use');
  use.setAttribute('href', '/img/icons.svg#mic');
  icon.appendChild(use);
  button.appendChild(icon);

  var status = document.createElement('span');
  status.setAttribute('role', 'status');
  status.setAttribute('aria-live', 'polite');

  var note = document.createElement('p');
  note.textContent = 'Распознавание речи выполняет браузер; в некоторых браузерах это происходит '
    + 'на серверах его производителя.';

  slot.appendChild(button);
  var statusContainer = document.getElementById('voice-input-status') || slot;
  statusContainer.appendChild(status);
  statusContainer.appendChild(note);

  var recognition = new SpeechRecognition();
  recognition.lang = 'ru-RU';
  recognition.interimResults = false;
  recognition.maxAlternatives = 1;

  var listening = false;

  button.addEventListener('click', function () {
    if (listening) {
      recognition.stop();
      return;
    }

    try {
      recognition.start();
    } catch (error) {
      status.textContent = 'Не удалось запустить распознавание — введите текст вручную.';
    }
  });

  recognition.addEventListener('start', function () {
    listening = true;
    button.setAttribute('aria-pressed', 'true');
    button.setAttribute('aria-label', 'Остановить запись');
    status.textContent = 'Слушаю. Говорите.';
  });

  recognition.addEventListener('result', function (event) {
    field.value = event.results[0][0].transcript;
  });

  recognition.addEventListener('error', function (event) {
    status.textContent = event.error === 'not-allowed' || event.error === 'permission-denied'
      ? 'Доступ к микрофону запрещён — введите текст вручную.'
      : 'Не удалось распознать речь — введите текст вручную.';
  });

  recognition.addEventListener('end', function () {
    listening = false;
    button.setAttribute('aria-pressed', 'false');
    button.setAttribute('aria-label', 'Наговорить запрос голосом');
  });
});

// Панель фильтров каталога: в разметке всегда открыта (без скрипта видна везде), на узком
// экране сворачивается при загрузке — покупатель сначала видит товары, потом фильтры.
document.addEventListener('DOMContentLoaded', function () {
  var panel = document.querySelector('[data-catalog-filters]');
  if (!panel || !window.matchMedia) {
    return;
  }

  if (window.matchMedia('(max-width: 899px)').matches) {
    panel.removeAttribute('open');
  }
});

// Подсказки строки поиска шапки (задача 103): без JS форма отправляется как обычно на /search.
document.addEventListener('DOMContentLoaded', function () {
  var input = document.getElementById('header-search');
  var form = input && input.closest('form');
  if (!input || !form) {
    return;
  }

  var list = document.createElement('div');
  list.className = 'suggest';
  list.id = 'header-search-suggest';
  list.setAttribute('role', 'listbox');
  list.hidden = true;
  form.appendChild(list);

  input.setAttribute('role', 'combobox');
  input.setAttribute('aria-expanded', 'false');
  input.setAttribute('aria-controls', list.id);
  input.setAttribute('aria-autocomplete', 'list');
  input.setAttribute('autocomplete', 'off');

  var debounceTimer = null;
  var abortController = null;
  var items = [];
  var activeIndex = -1;

  function closeList() {
    list.hidden = true;
    list.innerHTML = '';
    items = [];
    activeIndex = -1;
    input.setAttribute('aria-expanded', 'false');
    input.removeAttribute('aria-activedescendant');
  }

  function addGroup(title, entries) {
    if (!entries || !entries.length) {
      return;
    }

    var groupEl = document.createElement('div');
    groupEl.className = 'suggest-group';

    var heading = document.createElement('div');
    heading.className = 'suggest-group-title';
    heading.textContent = title;
    groupEl.appendChild(heading);

    entries.forEach(function (entry) {
      var link = document.createElement('a');
      link.className = 'suggest-item';
      link.id = 'header-search-suggest-' + items.length;
      link.href = entry.url;
      link.setAttribute('role', 'option');
      link.textContent = entry.name;
      groupEl.appendChild(link);
      items.push(link);
    });

    list.appendChild(groupEl);
  }

  function renderSuggestions(data) {
    list.innerHTML = '';
    items = [];
    activeIndex = -1;

    addGroup('Товары', data.products);
    addGroup('Категории', data.categories);
    addGroup('Продавцы', data.sellers);

    if (!items.length) {
      closeList();
      return;
    }

    list.hidden = false;
    input.setAttribute('aria-expanded', 'true');
  }

  function setActive(index) {
    if (activeIndex >= 0 && items[activeIndex]) {
      items[activeIndex].classList.remove('is-active');
    }

    activeIndex = index;
    if (activeIndex >= 0 && items[activeIndex]) {
      items[activeIndex].classList.add('is-active');
      input.setAttribute('aria-activedescendant', items[activeIndex].id);
      items[activeIndex].scrollIntoView({ block: 'nearest' });
    } else {
      input.removeAttribute('aria-activedescendant');
    }
  }

  input.addEventListener('input', function () {
    var query = input.value.trim();
    clearTimeout(debounceTimer);

    if (query.length < 2) {
      closeList();
      return;
    }

    debounceTimer = setTimeout(function () {
      if (abortController) {
        abortController.abort();
      }
      abortController = new AbortController();

      fetch('/search/suggest?q=' + encodeURIComponent(query), { signal: abortController.signal })
        .then(function (response) { return response.ok ? response.json() : null; })
        .then(function (data) {
          if (data) {
            renderSuggestions(data);
          }
        })
        .catch(function () {
          // Отменённый (новый ввод подряд) или неудавшийся запрос — список не обновляется.
        });
    }, 200);
  });

  input.addEventListener('keydown', function (event) {
    if (list.hidden) {
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setActive(activeIndex + 1 >= items.length ? 0 : activeIndex + 1);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setActive(activeIndex - 1 < 0 ? items.length - 1 : activeIndex - 1);
    } else if (event.key === 'Enter' && activeIndex >= 0 && items[activeIndex]) {
      event.preventDefault();
      window.location.href = items[activeIndex].getAttribute('href');
    } else if (event.key === 'Escape') {
      closeList();
    }
  });

  document.addEventListener('click', function (event) {
    if (!form.contains(event.target)) {
      closeList();
    }
  });
});

// Мобильное меню шапки: кнопка раскрывает панель разделов и темы; Escape закрывает.
document.addEventListener('DOMContentLoaded', function () {
  var toggle = document.querySelector('[data-nav-toggle]');
  var panel = document.querySelector('[data-nav-panel]');
  if (!toggle || !panel) {
    return;
  }

  function setOpen(open) {
    panel.classList.toggle('is-open', open);
    toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
  }

  toggle.addEventListener('click', function () {
    setOpen(toggle.getAttribute('aria-expanded') !== 'true');
  });

  document.addEventListener('keydown', function (event) {
    if (event.key === 'Escape' && toggle.getAttribute('aria-expanded') === 'true') {
      setOpen(false);
      toggle.focus();
    }
  });
});

// Плашка о куках: «Понятно» помнится в localStorage браузера — не кукой и не на сервере.
// Метку cookie-ok на <html> по сохранённому значению ставит инлайн-скрипт до отрисовки.
document.addEventListener('DOMContentLoaded', function () {
  var close = document.querySelector('[data-cookie-notice-close]');
  if (!close) {
    return;
  }

  close.addEventListener('click', function () {
    try {
      window.localStorage.setItem('cookie-notice', 'ok');
    } catch (e) {
      /* localStorage недоступен — плашка скроется до конца страницы, вернётся на следующей */
    }
    document.documentElement.classList.add('cookie-ok');
  });
});
