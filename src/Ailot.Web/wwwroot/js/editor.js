document.addEventListener('DOMContentLoaded', function () {
  document.querySelectorAll('.editor-toolbar').forEach(function (toolbar) {
    var textarea = document.getElementById(toolbar.getAttribute('data-editor-target'));
    if (!textarea) {
      return;
    }

    toolbar.querySelectorAll('button[data-cmd]').forEach(function (button) {
      button.addEventListener('click', function () {
        applyCommand(textarea, button.getAttribute('data-cmd'));
      });
    });
  });

  function applyCommand(textarea, cmd) {
    var start = textarea.selectionStart;
    var end = textarea.selectionEnd;
    var selected = textarea.value.slice(start, end);

    switch (cmd) {
      case 'h3':
        wrapLine(textarea, start, end, '<h3>', '</h3>');
        break;
      case 'bold':
        wrapSelection(textarea, start, end, selected, '<strong>', '</strong>', 'жирный текст');
        break;
      case 'italic':
        wrapSelection(textarea, start, end, selected, '<em>', '</em>', 'курсив');
        break;
      case 'ul':
        wrapList(textarea, start, end, selected, 'ul');
        break;
      case 'ol':
        wrapList(textarea, start, end, selected, 'ol');
        break;
      case 'link':
        insertLink(textarea, start, end, selected);
        break;
    }
  }

  function wrapSelection(textarea, start, end, selected, open, close, placeholder) {
    var text = selected.length > 0 ? selected : placeholder;
    replaceRange(textarea, start, end, open + text + close, open.length, text.length);
  }

  function wrapLine(textarea, start, end, open, close) {
    var text = start === end ? 'Заголовок' : textarea.value.slice(start, end);
    replaceRange(textarea, start, end, open + text + close, open.length, text.length);
  }

  function wrapList(textarea, start, end, selected, tag) {
    var lines = (selected.length > 0 ? selected : 'Пункт списка').split('\n').filter(function (line) {
      return line.length > 0;
    });
    var items = lines.map(function (line) { return '  <li>' + line + '</li>'; }).join('\n');
    var block = '<' + tag + '>\n' + items + '\n</' + tag + '>';
    replaceRange(textarea, start, end, block, 0, block.length);
  }

  function insertLink(textarea, start, end, selected) {
    var url = window.prompt('Адрес ссылки (http:// или https://)');
    if (!url) {
      return;
    }

    if (!/^https?:\/\//i.test(url)) {
      window.alert('Ссылка должна начинаться с http:// или https:// — не добавлена.');
      return;
    }

    var text = selected.length > 0 ? selected : url;
    var open = '<a href="' + url + '">';
    replaceRange(textarea, start, end, open + text + '</a>', open.length, text.length);
  }

  function replaceRange(textarea, start, end, replacement, caretOffset, caretLength) {
    var value = textarea.value;
    textarea.value = value.slice(0, start) + replacement + value.slice(end);
    textarea.focus();
    textarea.setSelectionRange(start + caretOffset, start + caretOffset + caretLength);
  }
});
