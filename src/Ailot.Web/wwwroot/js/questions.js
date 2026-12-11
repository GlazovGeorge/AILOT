document.addEventListener('DOMContentLoaded', function () {
  var form = document.getElementById('question-form');
  if (!form) {
    return;
  }

  var productId = Number(form.getAttribute('data-product-id'));
  var errorBox = document.getElementById('question-form-error');
  var successBox = document.getElementById('question-form-success');

  // Форма отправляется только через fetch — без JS её негде обработать (страница товара
  // не разбирает обычный POST на себя), поэтому она скрыта до этого места, как форма отзыва.
  form.hidden = false;

  form.addEventListener('submit', function (event) {
    event.preventDefault();
    errorBox.hidden = true;
    successBox.hidden = true;

    var submitButton = form.querySelector('button[type="submit"]');
    submitButton.disabled = true;

    fetch('/questions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        productId: productId,
        text: document.getElementById('question-text').value,
        name: document.getElementById('question-name').value,
        email: document.getElementById('question-email').value,
        website: document.getElementById('question-website').value
      })
    })
      .then(function (response) { return response.json(); })
      .then(function (result) {
        if (result.succeeded) {
          form.reset();
          successBox.hidden = false;
        } else {
          errorBox.textContent = result.error || 'Не удалось отправить вопрос.';
          errorBox.hidden = false;
        }
        submitButton.disabled = false;
      })
      .catch(function () {
        errorBox.textContent = 'Не удалось отправить вопрос — проверьте соединение.';
        errorBox.hidden = false;
        submitButton.disabled = false;
      });
  });
});
