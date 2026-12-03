// urbanit: follow the visitor's light / Night preference.
// Bootstrap 5.3 switches its own colours on data-bs-theme; the urbanit tokens follow the same attribute.
(function () {
    var query = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;
    var apply = function () {
        document.documentElement.setAttribute('data-bs-theme', query && query.matches ? 'dark' : 'light');
    };
    apply();
    if (query) {
        if (query.addEventListener) {
            query.addEventListener('change', apply);
        } else if (query.addListener) {
            query.addListener(apply);
        }
    }
})();
