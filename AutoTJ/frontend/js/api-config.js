// Единая точка настройки адреса backend API для всех страниц сайта.
// Локальная разработка (localhost/127.0.0.1 — Vite, Live Server, открытие файла
// напрямую) всегда использует адрес ASP.NET Core из launchSettings.json.
// На проде фронтенд и API считаются обслуживаемыми с одного origin.
(function () {
  var DEV_HOSTS = ['localhost', '127.0.0.1'];
  var DEV_API_ORIGIN = 'http://localhost:5252';

  // Открытие файла напрямую (двойной клик) даёт protocol "file:" и пустой
  // hostname — location.origin в этом случае равен строке "null", а не
  // реальному адресу, поэтому его нельзя использовать как fallback.
  var isLocalDev = window.location.protocol === 'file:'
    || DEV_HOSTS.indexOf(window.location.hostname) !== -1;

  window.API_ORIGIN = isLocalDev ? DEV_API_ORIGIN : window.location.origin;
})();
