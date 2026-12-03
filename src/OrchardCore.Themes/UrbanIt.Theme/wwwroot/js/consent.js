// urbanit: cookie consent for Google Analytics (through Google Tag Manager).
// Basic consent mode: gtm.js is not requested at all until the visitor accepts.
// The decision is kept in this browser (localStorage) for 12 months, then asked again.
(function () {
    var KEY = 'urbanit-consent';
    var MAX_AGE_MS = 365 * 24 * 60 * 60 * 1000;
    var banner = document.getElementById('urbanit-consent');
    if (!banner) {
        return;
    }
    var containerId = banner.getAttribute('data-gtm-id') || '';
    var loaded = false;

    var read = function () {
        try {
            var value = JSON.parse(window.localStorage.getItem(KEY) || 'null');
            if (value && (value.analytics === true || value.analytics === false) && Date.now() - value.at < MAX_AGE_MS) {
                return value;
            }
        } catch (e) {
            // Unreadable or blocked storage: ask again.
        }
        return null;
    };

    var write = function (analytics) {
        try {
            window.localStorage.setItem(KEY, JSON.stringify({ analytics: analytics, at: Date.now(), v: 1 }));
        } catch (e) {
            // Blocked storage: the choice applies to this page view only.
        }
    };

    window.dataLayer = window.dataLayer || [];
    var gtag = function () {
        window.dataLayer.push(arguments);
    };

    var loadTagManager = function () {
        if (loaded || !/^GTM-[A-Z0-9]{4,12}$/.test(containerId)) {
            return;
        }
        loaded = true;
        // Only analytics is granted; advertising signals stay denied.
        gtag('consent', 'default', {
            ad_storage: 'denied',
            ad_user_data: 'denied',
            ad_personalization: 'denied',
            analytics_storage: 'granted'
        });
        window.dataLayer.push({ 'gtm.start': new Date().getTime(), event: 'gtm.js' });
        var script = document.createElement('script');
        script.async = true;
        script.src = 'https://www.googletagmanager.com/gtm.js?id=' + encodeURIComponent(containerId);
        document.head.appendChild(script);
    };

    // Remove Google Analytics cookies (_ga, _ga_*, _gid) on this host and its parent domains.
    var clearAnalyticsCookies = function () {
        var names = document.cookie.split(';').map(function (c) {
            return c.split('=')[0].trim();
        }).filter(function (name) {
            return name === '_ga' || name === '_gid' || name.indexOf('_ga_') === 0 || name.indexOf('_gat') === 0;
        });
        var parts = window.location.hostname.split('.');
        var domains = [''];
        for (var i = 0; i < parts.length - 1; i++) {
            domains.push('; domain=.' + parts.slice(i).join('.'));
        }
        names.forEach(function (name) {
            domains.forEach(function (domain) {
                document.cookie = name + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/' + domain;
            });
        });
    };

    // While the banner is open, pad the page by its height so it never hides the end of the page.
    var reserveSpace = function () {
        document.body.style.paddingBottom = banner.hidden ? '' : banner.offsetHeight + 'px';
    };

    var show = function () {
        banner.hidden = false;
        reserveSpace();
    };

    var hide = function () {
        banner.hidden = true;
        reserveSpace();
    };

    window.addEventListener('resize', reserveSpace);

    banner.addEventListener('click', function (event) {
        var button = event.target.closest ? event.target.closest('[data-urbanit-consent]') : null;
        if (!button) {
            return;
        }
        var accepted = button.getAttribute('data-urbanit-consent') === 'accept';
        var wasLoaded = loaded;
        write(accepted);
        hide();
        if (accepted) {
            loadTagManager();
        } else {
            clearAnalyticsCookies();
            if (wasLoaded) {
                // Tag Manager is already running on this page: reload so it is gone.
                window.location.reload();
            }
        }
    });

    // "Cookie settings" in the footer reopens the banner.
    var openers = document.querySelectorAll('[data-urbanit-consent-open]');
    for (var i = 0; i < openers.length; i++) {
        openers[i].hidden = false;
        openers[i].addEventListener('click', function () {
            show();
            var first = banner.querySelector('[data-urbanit-consent]');
            if (first) {
                first.focus();
            }
        });
    }

    var decision = read();
    if (decision === null) {
        show();
    } else if (decision.analytics) {
        loadTagManager();
    }
})();
