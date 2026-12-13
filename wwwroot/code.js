// Codeanzeige: „Code kopieren“ und Syntax-Hervorhebung (highlight.js), gemeinsam für alle Module.
// Der Code steht immer als Text im Element (nie als HTML) und wird erst hier im Browser eingefärbt.
(function () {
    'use strict';

    // ── Code kopieren ──────────────────────────────────────────
    document.addEventListener('click', function (e) {
        var knopf = e.target && e.target.closest ? e.target.closest('[data-code-kopieren]') : null;
        if (!knopf) return;
        var code = knopf.closest('.code-block');
        code = code ? code.querySelector('pre code') : null;
        if (!code || !navigator.clipboard) return;
        navigator.clipboard.writeText(code.textContent).then(function () {
            var alt = knopf.lastChild.textContent;
            knopf.lastChild.textContent = 'Kopiert';
            setTimeout(function () { knopf.lastChild.textContent = alt; }, 1500);
        });
    });

    // ── Syntax-Hervorhebung (highlight.js) ─────────────────────
    function einfaerben(wurzel) {
        if (!window.hljs || !wurzel.querySelectorAll) return;
        wurzel.querySelectorAll('pre code[class*="language-"]:not([data-hl])').forEach(function (el) {
            el.setAttribute('data-hl', '');
            var sprache = (el.className.match(/language-([\w+-]+)/) || [])[1];
            if (sprache && window.hljs.getLanguage(sprache)) {
                try { window.hljs.highlightElement(el); } catch (x) { }
            }
        });
    }

    function starten() {
        einfaerben(document);
        new MutationObserver(function (aenderungen) {
            aenderungen.forEach(function (a) {
                a.addedNodes.forEach(function (n) { if (n.nodeType === 1) einfaerben(n.parentNode || n); });
            });
        }).observe(document.body, { childList: true, subtree: true });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', starten); else starten();
})();
