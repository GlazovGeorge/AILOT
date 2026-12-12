document.addEventListener('DOMContentLoaded', function () {
  // Очистка не раньше показа страницы: сорвавшаяся отправка (сеть, ошибка сервера) не должна
  // оставлять покупателя без корзины — сюда скрипт доходит только на настоящем успехе.
  writeCart([]);

  var cartCount = document.getElementById('cart-count-value');
  if (cartCount) {
    renderCartCount(cartCount);
  }
});
