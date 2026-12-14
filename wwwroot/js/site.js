// De-Firdaus portal — small shell behaviour: mobile sidebar + overlay.
(function () {
    var toggle = document.querySelector('.menu-toggle');
    var sidebar = document.getElementById('sidebar');
    if (!toggle || !sidebar) return;

    var overlay = document.createElement('div');
    overlay.className = 'sidebar-overlay';
    overlay.setAttribute('aria-hidden', 'true');
    document.body.appendChild(overlay);

    function close() {
        sidebar.classList.remove('open');
        overlay.classList.remove('show');
    }
    toggle.addEventListener('click', function () {
        var open = sidebar.classList.toggle('open');
        overlay.classList.toggle('show', open);
    });
    overlay.addEventListener('click', close);
    sidebar.addEventListener('click', function (e) {
        if (e.target.closest('a.nav-link')) close();
    });
})();
