/* ============================================================
   Course player (Plyr)
   - One Plyr instance on the course page's #course-video.
   - Resumes the position the server stored for this account.
   - Reports the playback position while playing and again when
     the page is hidden, closed or left, so the next visit picks
     up exactly where the viewer stopped.
   ============================================================ */
(function () {
    'use strict';

    var video = document.getElementById('course-video');
    if (!video || typeof Plyr === 'undefined') {
        return;
    }

    var progressUrl = video.dataset.progressUrl || '';
    var episodeId = video.dataset.episodeId || '';
    var resumeAt = parseInt(video.dataset.resumeSeconds || '0', 10) || 0;

    // The hidden form rendered next to the player carries the antiforgery token; the beacon is a form
    // post, so the token travels in the body and [ValidateAntiForgeryToken] accepts it.
    var tokenField = document.querySelector('#episode-progress-antiforgery input[name="__RequestVerificationToken"]');
    var token = tokenField ? tokenField.value : '';

    //#region Plyr initialization
    // The options, labels and defaults are the ones the public template customizes in its own
    // video-player.js, so the course page plays exactly like the template (the template's playlist
    // script is not used: the source is decided by the server, episode by episode).
    var player = new Plyr(video, {
        controls: [
            'play-large',
            'play',
            'current-time',
            'progress',
            'duration',
            'mute',
            'volume',
            'captions',
            'settings',
            'pip',
            'airplay',
            'fullscreen'
        ],

        i18n: {
            restart: 'شروع دوباره',
            rewind: 'عقب بردن {seektime} ثانیه',
            play: 'پخش',
            pause: 'توقف',
            fastForward: 'جلو بردن {seektime} ثانیه',
            seek: 'جستجو',
            played: 'پخش شده',
            buffered: 'بارگذاری شده',
            currentTime: 'زمان فعلی',
            duration: 'مدت زمان',
            volume: 'صدا',
            mute: 'بی‌صدا',
            unmute: 'باصدا',
            enableCaptions: 'فعال‌سازی زیرنویس',
            disableCaptions: 'غیرفعال‌سازی زیرنویس',
            enterFullscreen: 'ورود به حالت تمام‌صفحه',
            pip: 'تصویر در تصویر',
            exitFullscreen: 'خروج از حالت تمام‌صفحه',
            frameTitle: 'پلیر برای {title}',
            captions: 'زیرنویس',
            settings: 'تنظیمات',
            speed: 'سرعت',
            normal: 'عادی',
            quality: 'کیفیت',
            loop: 'تکرار',
            start: 'شروع',
            end: 'پایان',
            all: 'همه',
            reset: 'بازنشانی',
            disabled: 'غیرفعال',
            enabled: 'فعال',
            advertisement: 'تبلیغ'
        },

        settings: ['captions', 'quality', 'speed', 'loop'],
        keyboard: { focused: true, global: false },
        tooltips: { controls: true, seek: true },
        captions: { active: false, language: 'auto', update: false },
        speed: { selected: 1, options: [0.5, 0.75, 1, 1.25, 1.5, 1.75, 2] },
        ratio: '16:9',
        storage: { enabled: true, key: 'plyr' },
        fullscreen: { enabled: true, fallback: true, iosNative: false },
        autoplay: false,
        autopause: true,
        clickToPlay: true,
        hideControls: true,
        resetOnEnd: false,
        seekTime: 10,
        volume: 1,
        muted: false,
        invertTime: true,
        toggleInvert: true,
        displayDuration: true,
        disableContextMenu: true
    });
    //#endregion

    //#region Progress reporting
    var lastSent = -1;

    function position() {
        var seconds = Math.floor(video.currentTime || 0);
        return seconds > 0 ? seconds : 0;
    }

    /**
     * Sends the current position to the server. A beacon is used on the way out because a normal
     * request is cancelled when the page unloads; it also works while the tab is closed.
     * @param {boolean} leaving - true when the page is going away, which always sends.
     */
    function report(leaving) {
        if (!progressUrl || !episodeId || !token) {
            return;
        }

        var current = position();
        if (!leaving && Math.abs(current - lastSent) < 5) {
            return;
        }

        lastSent = current;

        var body = new URLSearchParams();
        body.set('episodeId', episodeId);
        body.set('positionSeconds', String(current));
        body.set('__RequestVerificationToken', token);

        if (leaving && navigator.sendBeacon && navigator.sendBeacon(progressUrl, body)) {
            return;
        }

        fetch(progressUrl, {
            method: 'POST',
            body: body,
            credentials: 'same-origin',
            keepalive: true
        }).catch(function () {
            // A lost update only costs a few seconds of position; the next report retries on its own.
        });
    }

    // Every ten seconds of playback, so a crash or a killed browser still keeps most of the position.
    window.setInterval(function () {
        if (!video.paused && !video.ended) {
            report(false);
        }
    }, 10000);

    player.on('pause', function () {
        report(false);
    });

    player.on('ended', function () {
        report(true);
    });

    // The reliable pair for "the tab was closed / the browser was closed / the page was left".
    document.addEventListener('visibilitychange', function () {
        if (document.visibilityState === 'hidden') {
            report(true);
        }
    });

    window.addEventListener('pagehide', function () {
        report(true);
    });

    window.addEventListener('beforeunload', function () {
        report(true);
    });
    //#endregion

    //#region Resume
    var resumed = false;

    function resume() {
        if (resumed || resumeAt <= 2) {
            return;
        }

        var duration = video.duration;

        // Only a position inside the last three seconds means the episode was finished; anything else
        // (even on a short clip) is a real place to continue from.
        if (isFinite(duration) && duration > 0 && duration - resumeAt <= 3) {
            return;
        }

        try {
            video.currentTime = resumeAt;
            player.currentTime = resumeAt;
            lastSent = resumeAt;
            resumed = true;
        } catch (error) {
            // Seeking before the media is seekable is harmless to ignore; the viewer can seek manually.
        }
    }

    if (video.readyState >= 1) {
        resume();
    }

    video.addEventListener('loadedmetadata', resume);
    player.on('canplay', resume);
    //#endregion

    window.coursePlayer = player;
})();
