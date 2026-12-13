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

    // ── Zwischenablage für Blazor ──────────────────────────────
    window.schreibtisch = window.schreibtisch || {};
    window.schreibtisch.kopieren = function (text) {
        if (!navigator.clipboard) return false;
        return navigator.clipboard.writeText(text).then(function () { return true; }, function () { return false; });
    };
    window.schreibtisch.lesen = function (max) {
        if (!navigator.clipboard || !navigator.clipboard.readText) return null;
        return navigator.clipboard.readText().then(function (t) { return t.slice(0, max); }, function () { return null; });
    };

    // ── Einrücken mit Tab in Textfeldern mit data-einzug ───────
    var tabFrei = false;   // nach Esc verlässt Tab das Feld wie gewohnt
    document.addEventListener('keydown', function (e) {
        var feld = e.target;
        if (!feld || !feld.matches || !feld.matches('textarea[data-einzug]')) return;
        if (e.key === 'Escape') { tabFrei = true; return; }
        if (e.key !== 'Tab') { tabFrei = false; return; }
        if (tabFrei) { tabFrei = false; return; }
        e.preventDefault();
        var breite = parseInt(feld.getAttribute('data-einzug'), 10) || 4;
        var anfang = feld.selectionStart, ende = feld.selectionEnd, wert = feld.value;
        var zeile = wert.lastIndexOf('\n', anfang - 1) + 1;
        if (e.shiftKey) {
            var weg = (wert.slice(zeile).match(new RegExp('^(\t| {1,' + breite + '})')) || [''])[0].length;
            if (!weg) return;
            feld.setRangeText('', zeile, zeile + weg, 'preserve');
        } else {
            feld.setRangeText(' '.repeat(breite), anfang, ende, 'end');
        }
        feld.dispatchEvent(new Event('input', { bubbles: true }));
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
