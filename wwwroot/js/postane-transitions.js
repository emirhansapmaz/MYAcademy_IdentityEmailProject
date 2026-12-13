/* ============================================================================
   POSTANE — İZOLE SAYFA GEÇİŞ VE ZARF ANİMASYON MOTORU
   Mevcut MVC mimarisine dokunmaz; tek dosyadan yönetilir ve kolayca geri alınır.
   ============================================================================ */
(function () {
    'use strict';

    const root = document.documentElement;
    const body = document.body;
    if (!body) return;

    const prefersReduced =
        window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function buildLetterHtml(kind) {
        if (kind === 'compose') {
            return (
                '<div class="postane-letter-bar">' +
                    '<span class="postane-letter-brand">' +
                        '<span class="postane-letter-logo">' +
                            '<svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4">' +
                                '<rect x="3" y="5" width="18" height="14" rx="2"></rect>' +
                                '<path d="m3 7 9 6 9-6"></path>' +
                            '</svg>' +
                        '</span>' +
                        'Postane' +
                    '</span>' +
                    '<span class="postane-letter-pill">İletiliyor</span>' +
                '</div>' +
                '<div class="postane-letter-compose">' +
                    '<div class="lc-line head"></div>' +
                    '<div class="lc-line"></div>' +
                    '<div class="lc-line short"></div>' +
                    '<div class="lc-line"></div>' +
                    '<div class="lc-line short"></div>' +
                '</div>'
            );
        }

        return (
            '<div class="postane-letter-bar">' +
                '<span class="postane-letter-brand">' +
                    '<span class="postane-letter-logo">' +
                        '<svg width="11" height="11" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4">' +
                            '<rect x="3" y="5" width="18" height="14" rx="2"></rect>' +
                            '<path d="m3 7 9 6 9-6"></path>' +
                        '</svg>' +
                    '</span>' +
                    'Postane' +
                '</span>' +
                '<span class="postane-letter-pill">Gelen Kutusu</span>' +
            '</div>' +
            '<div class="postane-letter-body">' +
                '<div class="postane-letter-side">' +
                    '<span class="is-btn"></span>' +
                    '<span class="is-active"></span>' +
                    '<span></span>' +
                    '<span></span>' +
                    '<span></span>' +
                '</div>' +
                '<div class="postane-letter-main">' +
                    '<div class="postane-letter-row">' +
                        '<span class="postane-letter-avatar"></span>' +
                        '<div class="postane-letter-lines"><i class="strong"></i><i class="soft"></i></div>' +
                    '</div>' +
                    '<div class="postane-letter-row">' +
                        '<span class="postane-letter-avatar peach"></span>' +
                        '<div class="postane-letter-lines"><i class="strong"></i><i class="soft"></i></div>' +
                    '</div>' +
                    '<div class="postane-letter-row">' +
                        '<span class="postane-letter-avatar"></span>' +
                        '<div class="postane-letter-lines"><i class="strong"></i><i class="soft"></i></div>' +
                    '</div>' +
                '</div>' +
            '</div>'
        );
    }

    function mountEnvelopeStage(modeClass, letterKind, captionText, durationMs, revealAtMs, allowSkip) {
        const existing = document.getElementById('postaneEnvStage');
        if (existing) existing.remove();

        const stage = document.createElement('div');
        stage.id = 'postaneEnvStage';
        stage.className = 'postane-env-stage ' + modeClass;
        stage.setAttribute('aria-hidden', 'true');

        stage.innerHTML =
            '<div class="postane-env-shadow"></div>' +
            '<div class="postane-env-wrap">' +
                '<div class="postane-flight-trails">' +
                    '<span style="width:62px;"></span>' +
                    '<span style="width:82px; margin-left:-10px;"></span>' +
                    '<span style="width:48px; margin-left:8px;"></span>' +
                '</div>' +
                '<div class="postane-env-back"></div>' +
                '<div class="postane-env-letter">' + buildLetterHtml(letterKind) + '</div>' +
                '<div class="postane-env-pocket"></div>' +
                '<div class="postane-paper-grain"></div>' +
                '<div class="postane-env-flap">' +
                    '<div class="postane-env-flap-front"></div>' +
                    '<div class="postane-env-flap-inner"></div>' +
                '</div>' +
                '<div class="postane-wax-seal">' +
                    '<svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9">' +
                        '<rect x="3" y="5" width="18" height="14" rx="2"></rect>' +
                        '<path d="m3 7 9 6 9-6"></path>' +
                    '</svg>' +
                '</div>' +
            '</div>' +
            (captionText ? '<div class="postane-env-label">' + captionText + '</div>' : '');

        root.classList.add('postane-transition-mounted');
        body.appendChild(stage);

        let cleaned = false;
        function cleanup() {
            if (cleaned) return;
            cleaned = true;
            stage.remove();
            root.removeAttribute('data-postane-transition');
            body.removeAttribute('data-postane-transition');
            root.classList.remove(
                'postane-transition-mounted',
                'postane-reveal-app',
                'postane-reveal-soft',
                'postane-reveal-ready'
            );
            body.classList.remove('postane-closing-app');
        }

        if (revealAtMs > 0) {
            window.setTimeout(function () {
                if (!cleaned) root.classList.add('postane-reveal-ready');
            }, revealAtMs);
        }

        if (durationMs > 0) {
            window.setTimeout(cleanup, durationMs);
        }

        if (allowSkip) {
            stage.addEventListener('click', cleanup, { once: true });
            const onKey = function (ev) {
                if (ev.key === 'Escape') {
                    cleanup();
                    window.removeEventListener('keydown', onKey);
                }
            };
            window.addEventListener('keydown', onKey);
            window.setTimeout(function () {
                window.removeEventListener('keydown', onKey);
            }, durationMs + 50);
        }

        return stage;
    }

    function runIncomingTransition() {
        const effect = (
            root.getAttribute('data-postane-transition') ||
            body.getAttribute('data-postane-transition') ||
            ''
        ).trim();

        if (prefersReduced) {
            root.removeAttribute('data-postane-transition');
            body.removeAttribute('data-postane-transition');
            return;
        }

        if (effect === 'envelope-open') {
            root.classList.add('postane-reveal-app');
            mountEnvelopeStage('mode-open', 'inbox', 'Postane Açılıyor', 1100, 560, true);
            return;
        }

        if (effect === 'envelope-sent') {
            root.classList.add('postane-reveal-soft');
            mountEnvelopeStage('mode-sent', 'compose', 'Mesaj Gönderiliyor', 980, 620, true);
            return;
        }

        if (effect === 'envelope-logout') {
            root.classList.add('postane-reveal-soft');
            mountEnvelopeStage('mode-logout-arrive', 'inbox', 'Oturum Kapatıldı', 540, 200, true);
            return;
        }

        // Sahne 3: Normal klasör geçişlerinde sadece içerik alanı yumuşak kağıt akışıyla gelir
        body.classList.add('postane-paper-ready');
    }

    function wireLogoutTransition() {
        if (prefersReduced) return;

        document.addEventListener('submit', function (event) {
            const form = event.target;
            if (!(form instanceof HTMLFormElement)) return;

            const action = (form.getAttribute('action') || '').toLowerCase();
            if (!action.endsWith('/login/logout') && !action.endsWith('login/logout')) return;
            if (form.dataset.postaneLogoutDone === '1') return;

            event.preventDefault();
            form.dataset.postaneLogoutDone = '1';

            body.classList.add('postane-closing-app');
            mountEnvelopeStage('mode-logout-exit', 'inbox', 'Güvenli Çıkış', 0, 0, false);

            window.setTimeout(function () {
                HTMLFormElement.prototype.submit.call(form);
            }, 560);
        });
    }

    // Tarayıcı Geri/İleri önbelleğinden (bfcache) dönüldüğünde sahne asılı kalmasın
    window.addEventListener('pageshow', function (event) {
        if (event.persisted) {
            const leftover = document.getElementById('postaneEnvStage');
            if (leftover) leftover.remove();
            root.removeAttribute('data-postane-transition');
            body.removeAttribute('data-postane-transition');
            root.classList.remove(
                'postane-transition-mounted',
                'postane-reveal-app',
                'postane-reveal-soft',
                'postane-reveal-ready'
            );
            body.classList.remove('postane-closing-app');
        }
    });

    runIncomingTransition();
    wireLogoutTransition();
})();
