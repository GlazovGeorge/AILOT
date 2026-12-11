document.addEventListener('DOMContentLoaded', function () {
  var slot = document.getElementById('review-form-slot');
  if (!slot) {
    return;
  }

  var productId = Number(slot.getAttribute('data-product-id'));
  var loginLink = document.getElementById('review-login-link');
  var alreadyMessage = document.getElementById('review-already-message');
  var form = document.getElementById('review-form');
  var errorBox = document.getElementById('review-form-error');
  var successBox = document.getElementById('review-form-success');

  fetch('/reviews/state?productId=' + productId)
    .then(function (response) {
      if (!response.ok) {
        throw new Error('reviews state request failed');
      }
      return response.json();
    })
    .then(function (state) {
      if (state.alreadyReviewed) {
        loginLink.hidden = true;
        alreadyMessage.hidden = false;
        return;
      }

      if (state.canReview) {
        loginLink.hidden = true;
        form.hidden = false;
      }
    })
    .catch(function () {
      // Гостевая ссылка «Войдите, чтобы оставить отзыв» остаётся видимой по умолчанию — тот же
      // безопасный вид, что и до JS (постепенное улучшение, не обязательное условие показа).
    });

  form.addEventListener('submit', function (event) {
    event.preventDefault();
    errorBox.hidden = true;
    successBox.hidden = true;

    var submitButton = form.querySelector('button[type="submit"]');
    submitButton.disabled = true;

    fetch('/reviews', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        productId: productId,
        text: document.getElementById('review-text').value,
        website: document.getElementById('review-website').value
      })
    })
      .then(function (response) { return response.json(); })
      .then(function (result) {
        if (result.succeeded) {
          form.hidden = true;
          successBox.hidden = false;
        } else {
          errorBox.textContent = result.error || 'Не удалось отправить отзыв.';
          errorBox.hidden = false;
          submitButton.disabled = false;
        }
      })
      .catch(function () {
        errorBox.textContent = 'Не удалось отправить отзыв — проверьте соединение.';
        errorBox.hidden = false;
        submitButton.disabled = false;
      });
  });
});
