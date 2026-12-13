// Переключатель темы (Авто/День/Ночь) — витрина, кабинет и консоль делят этот файл.
// Сервер тему не хранит и не варьирует HTML; всё состояние — в localStorage клиента.
// Мгновенная подстановка до первой отрисовки — отдельный инлайн-скрипт _ThemeBootScript.cshtml,
// этот файл только обслуживает клики и держит кнопки в актуальном состоянии.
document.addEventListener('DOMContentLoaded', function () {
  var STORAGE_KEY = 'theme';
  var buttons = document.querySelectorAll('[data-theme-choice]');
  if (!buttons.length) {
    return;
  }

  // Без сохранённого выбора — «День»: светлая тема основная, «Авто» (системная) — явный
  // выбор, который сохраняется наравне с остальными.
  function currentChoice() {
    try {
      var stored = window.localStorage.getItem(STORAGE_KEY);
      return stored === 'light' || stored === 'dark' || stored === 'auto' ? stored : 'light';
    } catch (e) {
      return 'light';
    }
  }

  function applyChoice(choice) {
    if (choice === 'auto') {
      document.documentElement.removeAttribute('data-theme');
    } else {
      document.documentElement.setAttribute('data-theme', choice);
    }

    buttons.forEach(function (button) {
      var isCurrent = button.getAttribute('data-theme-choice') === choice;
      button.setAttribute('aria-pressed', isCurrent ? 'true' : 'false');
    });
  }

  buttons.forEach(function (button) {
    button.addEventListener('click', function () {
      var choice = button.getAttribute('data-theme-choice');
      try {
        window.localStorage.setItem(STORAGE_KEY, choice);
      } catch (e) {
        // Приватный режим и т.п. — тема продержится до конца этой загрузки страницы, не дольше.
      }

      applyChoice(choice);
    });
  });

  applyChoice(currentChoice());
});

// Show the compact workspace menu by default on a wide screen, collapse it on phones/tablets.
// The details remains a normal keyboard-accessible disclosure, including without JavaScript.
document.addEventListener('DOMContentLoaded', function () {
  var panel = document.querySelector('.cabinet-menu-panel');
  if (!panel) return;
  var wide = window.matchMedia('(min-width: 1025px)');
  var syncPanel = function () { panel.open = wide.matches; };
  syncPanel();
  if (wide.addEventListener) wide.addEventListener('change', syncPanel);
  else if (wide.addListener) wide.addListener(syncPanel);
});
