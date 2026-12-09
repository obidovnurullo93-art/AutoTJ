// Единая точка настройки адреса backend API для всех страниц сайта.
// Локальная разработка (localhost/127.0.0.1 — Vite, Live Server, открытие файла
// напрямую) всегда использует адрес ASP.NET Core из launchSettings.json.
// На проде фронтенд и API считаются обслуживаемыми с одного origin.
(function () {
  var DEV_HOSTS = ['localhost', '127.0.0.1'];
  var DEV_API_ORIGIN = 'http://localhost:5252';

  window.API_ORIGIN = DEV_HOSTS.indexOf(window.location.hostname) !== -1
    ? DEV_API_ORIGIN
    : window.location.origin;
})();
