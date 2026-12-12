// Инспектор разметки AILOT: при зажатом Alt клик по элементу (левой или правой кнопкой) показывает
// его границы и подпись — тег, класс оформления, подсказку и обрезанный текст. Клик по подписи
// копирует CSS-селектор элемента, Esc закрывает. Обычные клики не перехватываются.
// Подключается на всех экранах витрины, кабинета и консоли, чтобы дизайнер называл правку точным
// адресом, а не словами «вот эта штука».
(function () {
    'use strict';

    if (window.__ailotInspectorEnabled) {
        return;
    }

    window.__ailotInspectorEnabled = true;

    // Классы, которые несут имя блока в оформлении AILOT; первый подходящий и показываем.
    var CLASS_PREFIXES = [
        'sys-', 'landing-', 'funnel-', 'report-', 'solution-', 'promo-', 'gift',
        'design-', 'site-', 'header-', 'cabinet-', 'console-', 'product-', 'cart-',
        'checkout-', 'pilot-', 'escrow-', 'catalog-', 'seller-', 'account-'
    ];

    var box = null;
    var caption = null;
    var picked = null;
    var flashTimer = null;
    var photo = null;

    function ensureNodes() {
        if (box) {
            return;
        }

        box = document.createElement('div');
        box.setAttribute('data-ailot-inspector', 'box');
        box.style.cssText = 'position:fixed;left:0;top:0;width:0;height:0;border:2px solid #e11d48;'
            + 'border-radius:4px;pointer-events:none;z-index:2147483000;box-sizing:border-box;'
            + 'display:none;box-shadow:0 0 0 1px rgba(225,29,72,.25);';

        caption = document.createElement('div');
        caption.setAttribute('data-ailot-inspector', 'caption');
        caption.style.cssText = 'position:fixed;left:0;top:0;max-width:560px;padding:7px 10px;'
            + 'border-radius:6px;background:#1f2328;color:#fff;font:12px/1.5 "Segoe UI",system-ui,sans-serif;'
            + 'box-shadow:0 6px 22px rgba(0,0,0,.35);z-index:2147483001;display:none;cursor:copy;'
            + 'white-space:pre-wrap;overflow-wrap:anywhere;';
        caption.addEventListener('mousedown', onCaptionDown);

        document.body.appendChild(box);
        document.body.appendChild(caption);
    }

    function isAlt(event) {
        return event.altKey === true;
    }

    function onMouseDown(event) {
        if (!isAlt(event) || isOurNode(event.target)) {
            return;
        }

        // Alt + левая кнопка: гасим обычный клик, чтобы ссылка не открылась и текст не выделился.
        event.preventDefault();
        event.stopPropagation();
        picked = photo = null;
        pick(event.target);
    }

    function onClick(event) {
        if (!isAlt(event) || isOurNode(event.target)) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        if (!picked) {
            pick(event.target);
        }
    }

    function onContextMenu(event) {
        if (!isAlt(event) || isOurNode(event.target)) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        picked = photo = null;
        pick(event.target);
    }

    function isOurNode(node) {
        return !!(caption && node && caption.contains(node));
    }

    function onCaptionDown(event) {
        if (!picked) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        var selector = selectorOf(picked);
        copy(selector);
        if (flashTimer) {
            clearTimeout(flashTimer);
        }

        caption.textContent = 'Селектор скопирован\n' + selector;
        flashTimer = setTimeout(function () {
            if (picked) {
                pick(picked);
            }
        }, 1800);
    }

    function onKeyDown(event) {
        if (event.key === 'Escape') {
            hide();
        }
    }

    function pick(element) {
        if (!element || element.nodeType !== 1 || element === document.body || element === document.documentElement) {
            return;
        }

        picked = element;
        ensureNodes();

        var rect = element.getBoundingClientRect();
        box.style.display = 'block';
        box.style.left = rect.left + 'px';
        box.style.top = rect.top + 'px';
        box.style.width = rect.width + 'px';
        box.style.height = rect.height + 'px';

        var named = nameOf(element);
        var text = textOf(element);
        var lines = [named.name];
        if (named.hint) {
            lines.push('«' + named.hint + '»');
        }

        if (text) {
            lines.push('«' + text + '»');
        }

        lines.push('клик по подписи — скопировать селектор');
        caption.textContent = lines.join('\n');
        caption.style.display = 'block';

        var top = rect.bottom + 6;
        var height = caption.offsetHeight;
        if (top + height > window.innerHeight - 8) {
            top = Math.max(8, rect.top - height - 6);
        }

        var left = Math.max(8, Math.min(rect.left, window.innerWidth - caption.offsetWidth - 8));
        caption.style.left = left + 'px';
        caption.style.top = top + 'px';
    }

    function hide() {
        if (flashTimer) {
            clearTimeout(flashTimer);
            flashTimer = null;
        }

        picked = null;
        photo = null;
        if (box) {
            box.style.display = 'none';
        }

        if (caption) {
            caption.style.display = 'none';
        }
    }

    // Имя элемента: ближайшая подсказка (data-tip, aria-label, title) и ближайший класс AILOT;
    // иначе тег. Так подпись называет то, что видно на экране.
    function nameOf(element) {
        for (var node = element; node && node !== document.body; node = node.parentElement) {
            var hint = node.getAttribute('data-tip') || node.getAttribute('aria-label') || node.getAttribute('title') || '';
            var cls = designClass(node);
            if (hint || cls || node.id) {
                var tag = node.tagName.toLowerCase();
                var name = node.id ? '#' + escapeName(node.id) : tag;
                if (cls) {
                    name += '.' + cls;
                }

                return { name: name, hint: hint };
            }
        }

        return { name: element.tagName.toLowerCase(), hint: '' };
    }

    function designClass(element) {
        if (!element.classList || element.classList.length === 0) {
            return '';
        }

        for (var prefixIndex = 0; prefixIndex < CLASS_PREFIXES.length; prefixIndex += 1) {
            for (var classIndex = 0; classIndex < element.classList.length; classIndex += 1) {
                var name = element.classList[classIndex];
                if (name.indexOf(CLASS_PREFIXES[prefixIndex]) === 0) {
                    return name;
                }
            }
        }

        return element.classList[0];
    }

    function textOf(element) {
        var text = (element.innerText || element.textContent || '').replace(/\s+/g, ' ').trim();
        return text.length > 70 ? text.slice(0, 70) + '…' : text;
    }

    // Селектор: id, иначе цепочка от ближайшего именованного блока вниз; одноимённые соседи
    // разделяются :nth-of-type, чтобы строку списка можно было назвать точно.
    function selectorOf(element) {
        if (element.id) {
            return '#' + escapeName(element.id);
        }

        var parts = [];
        var node = element;
        while (node && node.nodeType === 1 && node !== document.body && parts.length < 6) {
            var tag = node.tagName.toLowerCase();
            var cls = designClass(node);
            if (cls) {
                parts.unshift(tag + '.' + escapeName(cls));
                break;
            }

            parts.unshift(tag + indexOf(node));
            node = node.parentElement;
        }

        return parts.join(' > ');
    }

    function indexOf(element) {
        if (!element.parentElement) {
            return '';
        }

        var same = Array.prototype.filter.call(
            element.parentElement.children,
            function (sibling) { return sibling.tagName === element.tagName; });
        if (same.length < 2) {
            return '';
        }

        return ':nth-of-type(' + (same.indexOf(element) + 1) + ')';
    }

    function escapeName(name) {
        if (window.CSS && window.CSS.escape) {
            return window.CSS.escape(name);
        }

        return String(name).replace(/[^a-zA-Z0-9_-]/g, function (symbol) { return '\\' + symbol; });
    }

    function copy(text) {
        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(text).catch(function () { legacyCopy(text); });
            return;
        }

        legacyCopy(text);
    }

    function legacyCopy(text) {
        var field = document.createElement('textarea');
        field.value = text;
        field.style.cssText = 'position:fixed;left:-1000px;top:0;opacity:0;';
        document.body.appendChild(field);
        field.select();
        try {
            document.execCommand('copy');
        } catch (error) {
            // Буфер недоступен — селектор всё равно виден в подписи.
        }

        field.remove();
    }

    document.addEventListener('mousedown', onMouseDown, true);
    document.addEventListener('click', onClick, true);
    document.addEventListener('contextmenu', onContextMenu, true);
    document.addEventListener('keydown', onKeyDown, true);
    document.addEventListener('scroll', hide, true);
    window.addEventListener('resize', hide);
})();
