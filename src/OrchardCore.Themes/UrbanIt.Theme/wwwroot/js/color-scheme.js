// urbanit: light / Night.
// Follows the visitor's system preference until they pick one with the header switch;
// that choice is remembered in this browser (localStorage) and wins over the system.
// Bootstrap 5.3 switches its own colours on data-bs-theme; the urbanit tokens follow the same attribute.
(function () {
    var KEY = 'urbanit-theme';
    var PAPER = { light: '#fafaf8', dark: '#141618' };
    var root = document.documentElement;
    var query = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;

    var stored = function () {
        try {
            var value = window.localStorage.getItem(KEY);
            return value === 'light' || value === 'dark' ? value : null;
        } catch (e) {
            return null;
        }
    };

    var store = function (value) {
        try {
            window.localStorage.setItem(KEY, value);
        } catch (e) {
            // Private mode or blocked storage: the switch still works for this page view.
        }
    };

    var system = function () {
        return query && query.matches ? 'dark' : 'light';
    };

    var current = function () {
        return root.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
    };

    var sync = function () {
        var theme = current();
        var explicit = stored() !== null;

        // Browser chrome colour: follow the media queries, unless the visitor chose a mode.
        var metas = document.querySelectorAll('meta[name="theme-color"]');
        for (var i = 0; i < metas.length; i++) {
            var meta = metas[i];
            if (!meta.hasAttribute('data-media')) {
                meta.setAttribute('data-media', meta.getAttribute('media') || '');
            }
            if (explicit) {
                meta.removeAttribute('media');
                meta.setAttribute('content', PAPER[theme]);
            } else {
                var media = meta.getAttribute('data-media');
                if (media) {
                    meta.setAttribute('media', media);
                    meta.setAttribute('content', media.indexOf('dark') !== -1 ? PAPER.dark : PAPER.light);
                }
            }
        }

        var buttons = document.querySelectorAll('[data-urbanit-theme-toggle]');
        for (var j = 0; j < buttons.length; j++) {
            var label = theme === 'dark' ? 'Switch to light mode' : 'Switch to Night mode';
            buttons[j].setAttribute('aria-label', label);
            buttons[j].setAttribute('title', label);
            buttons[j].hidden = false;
        }
    };

    var apply = function (theme) {
        root.setAttribute('data-bs-theme', theme);
        sync();
    };

    // Before first paint: no flash of the wrong mode.
    apply(stored() || system());

    if (query) {
        var onSystemChange = function () {
            if (stored() === null) {
                apply(system());
            }
        };
        if (query.addEventListener) {
            query.addEventListener('change', onSystemChange);
        } else if (query.addListener) {
            query.addListener(onSystemChange);
        }
    }

    document.addEventListener('click', function (event) {
        var button = event.target.closest ? event.target.closest('[data-urbanit-theme-toggle]') : null;
        if (!button) {
            return;
        }
        var next = current() === 'dark' ? 'light' : 'dark';
        store(next);
        apply(next);
    });

    // The header and meta tags may be parsed after this script runs.
    document.addEventListener('DOMContentLoaded', sync);
})();
