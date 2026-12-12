document.addEventListener('DOMContentLoaded', function () {
  // Панель разделов кабинета: на широком экране меню всегда раскрыто, на телефоне —
  // свёрнуто в строку «Разделы кабинета» (иначе список съедает первый экран).
  var panel = document.querySelector('.console-menu-panel');
  if (panel) {
    var wide = window.matchMedia('(min-width: 901px)');
    var syncPanel = function () { panel.open = wide.matches; };
    syncPanel();
    if (wide.addEventListener) {
      wide.addEventListener('change', syncPanel);
    } else if (wide.addListener) {
      wide.addListener(syncPanel);
    }
  }

  var groups = document.querySelectorAll('[data-console-group]');
  if (!groups.length) {
    return;
  }

  var storageKey = function (name) {
    return 'console-menu-group:' + name;
  };

  groups.forEach(function (details) {
    var name = details.getAttribute('data-console-group');
    var stored = window.localStorage.getItem(storageKey(name));
    if (stored === 'closed') {
      details.removeAttribute('open');
    }
    else if (stored === 'open') {
      details.setAttribute('open', '');
    }

    details.addEventListener('toggle', function () {
      window.localStorage.setItem(storageKey(name), details.open ? 'open' : 'closed');
    });
  });
});

// Матрица прав роли: «Выбрать всё» по разделу (data-select-all="<раздел>") и целиком
// (data-select-all="all") — отмечает/снимает флажки с тем же data-select-all-group.
document.addEventListener('DOMContentLoaded', function () {
  var selectAllBoxes = document.querySelectorAll('[data-select-all]');
  selectAllBoxes.forEach(function (box) {
    var group = box.getAttribute('data-select-all');
    var targets = group === 'all'
      ? document.querySelectorAll('[data-select-all-group]')
      : document.querySelectorAll('[data-select-all-group="' + group + '"]');

    box.addEventListener('change', function () {
      targets.forEach(function (target) {
        target.checked = box.checked;
      });
    });
  });
});
