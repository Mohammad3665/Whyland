//#region Phone OTP Verification
/* ============================================================
   Phone OTP Verification — edit-profile page
   Sends an SMS code to the number the account is missing and
   binds it once the code is proved. The code is issued and
   checked on the server (`/Password/SendPhoneCode` and
   `/Password/VerifyPhoneCode`); this file only drives the modal.

   Required DOM ids:
     phone-number, phone-verify-btn, phone-error,
     phone-verified-badge, phone-unverified-badge,
     otp-modal, otp-modal-backdrop, otp-modal-close,
     otp-display-phone, otp-form, otp-error,
     otp-timer, otp-resend, otp-cancel
     [data-otp] inputs

   Exposes:
     window.PhoneOtp.isVerified()
     window.PhoneOtp.getNumber()
     window.PhoneOtp.isValid(value)
   ============================================================ */
(function () {
    'use strict';

    var PERSIAN = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];
    function toPersian(str) {
        return String(str).replace(/\d/g, function (d) { return PERSIAN[d]; });
    }
    function toEnglishDigits(str) {
        return String(str)
            .replace(/[۰-۹]/g, function (d) { return '۰۱۲۳۴۵۶۷۸۹'.indexOf(d); })
            .replace(/[٠-٩]/g, function (d) { return '٠١٢٣٤٥٦٧٨٩'.indexOf(d); });
    }
    function isValidPhone(value) {
        return /^09\d{9}$/.test(toEnglishDigits(value).trim());
    }

    // Matched with Auth:OtpResendCooldownSeconds / the code lifetime on the server.
    var COOLDOWN_SECONDS = 120;

    var verified = false;

    function setup() {
        var phoneInput = document.getElementById('phone-number');
        var verifyBtn = document.getElementById('phone-verify-btn');
        var phoneError = document.getElementById('phone-error');
        var verifiedBadge = document.getElementById('phone-verified-badge');
        var unverifiedBadge = document.getElementById('phone-unverified-badge');
        var modal = document.getElementById('otp-modal');
        var backdrop = document.getElementById('otp-modal-backdrop');
        var closeBtn = document.getElementById('otp-modal-close');
        var displayPhone = document.getElementById('otp-display-phone');
        var form = document.getElementById('otp-form');
        var editForm = document.getElementById('edit-profile-form');
        var inputs = document.querySelectorAll('[data-otp]');
        var otpError = document.getElementById('otp-error');
        var timerEl = document.getElementById('otp-timer');
        var resendBtn = document.getElementById('otp-resend');
        var cancelBtn = document.getElementById('otp-cancel');

        if (!phoneInput || !verifyBtn || !modal) return;

        // The account already owns a proved number: the form shows it finished, nothing to send.
        if (verifyBtn.dataset.verified === 'true') {
            verified = true;
            return;
        }

        var timerInterval = null;
        var remaining = 0;

        function antiforgeryToken() {
            var field = editForm
                ? editForm.querySelector('input[name="__RequestVerificationToken"]')
                : null;
            return field ? field.value : '';
        }

        async function post(url, payload) {
            try {
                var response = await fetch(url, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        RequestVerificationToken: antiforgeryToken(),
                    },
                    credentials: 'same-origin',
                    body: JSON.stringify(payload),
                });

                var body = await response.json().catch(function () { return null; });

                if (!response.ok || !body || !body.success) {
                    return { ok: false, error: (body && body.error) || 'خطا در انجام درخواست.' };
                }

                return { ok: true };
            } catch (err) {
                return { ok: false, error: err.message };
            }
        }

        function showPhoneError(message) {
            phoneError.textContent = message;
            phoneError.classList.remove('hidden');
        }

        function number() {
            return toEnglishDigits(phoneInput.value).trim();
        }

        function sendCode() {
            return post('/Password/SendPhoneCode', { phoneNumber: number() });
        }

        function openModal() {
            displayPhone.textContent = toPersian(number());
            otpError.classList.add('hidden');
            modal.classList.remove('hidden');
            modal.classList.add('flex');
            document.body.style.overflow = 'hidden';
            inputs.forEach(function (i) { i.value = ''; });
            inputs[0].focus();
            startTimer();
        }

        function closeModal() {
            modal.classList.add('hidden');
            modal.classList.remove('flex');
            document.body.style.overflow = '';
            clearInterval(timerInterval);
        }

        function startTimer() {
            remaining = COOLDOWN_SECONDS;
            timerEl.textContent = toPersian('02:00');
            resendBtn.disabled = true;
            resendBtn.classList.add('text-dark/40', 'cursor-not-allowed');
            resendBtn.classList.remove('text-primary', 'cursor-pointer', 'hover:underline');

            clearInterval(timerInterval);
            timerInterval = setInterval(function () {
                remaining--;
                if (remaining <= 0) {
                    clearInterval(timerInterval);
                    timerEl.textContent = toPersian('00:00');
                    resendBtn.disabled = false;
                    resendBtn.classList.remove('text-dark/40', 'cursor-not-allowed');
                    resendBtn.classList.add('text-primary', 'cursor-pointer', 'hover:underline');
                } else {
                    var m = Math.floor(remaining / 60).toString().padStart(2, '0');
                    var s = (remaining % 60).toString().padStart(2, '0');
                    timerEl.textContent = toPersian(m + ':' + s);
                }
            }, 1000);
        }

        verifyBtn.addEventListener('click', async function () {
            phoneError.classList.add('hidden');

            if (!isValidPhone(phoneInput.value)) {
                showPhoneError('شماره موبایل معتبر نیست. (مثال: 09123456789)');
                return;
            }

            verifyBtn.disabled = true;
            var sent = await sendCode();
            verifyBtn.disabled = false;

            if (!sent.ok) {
                showPhoneError(sent.error);
                return;
            }

            openModal();
        });

        closeBtn.addEventListener('click', closeModal);
        backdrop.addEventListener('click', closeModal);
        cancelBtn.addEventListener('click', closeModal);
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && !modal.classList.contains('hidden')) closeModal();
        });

        // Spreads digits across the boxes from `from` and focuses the next free one
        // (same behaviour as the login page: one paste fills every box).
        function fillFrom(from, digits) {
            for (var i = 0; i < digits.length && from + i < inputs.length; i++) {
                inputs[from + i].value = digits[i];
            }
            inputs[Math.min(from + digits.length, inputs.length - 1)].focus();
        }

        inputs.forEach(function (input, idx) {
            input.addEventListener('input', function (e) {
                // Persian/Arabic digits become Latin first, otherwise the strip below would
                // delete them and a code typed in Persian could never be verified.
                var digits = toEnglishDigits(e.target.value).replace(/[^0-9]/g, '');

                if (digits.length > 1) {
                    // More than one digit landed in one box (autofill or a paste without a
                    // paste event): spread it from here instead of losing the rest.
                    e.target.value = '';
                    fillFrom(idx, digits);
                    return;
                }

                e.target.value = digits;
                if (e.target.value && idx < inputs.length - 1) inputs[idx + 1].focus();
            });
            input.addEventListener('keydown', function (e) {
                if (e.key === 'Backspace' && !e.target.value && idx > 0) inputs[idx - 1].focus();
            });
            // The six digits normally arrive from the clipboard: fill every box with one paste.
            input.addEventListener('paste', function (e) {
                e.preventDefault();
                var clipboard = e.clipboardData || window.clipboardData;
                var digits = toEnglishDigits(clipboard ? clipboard.getData('text') : '').replace(/[^0-9]/g, '');
                if (digits) fillFrom(idx, digits);
            });
        });

        resendBtn.addEventListener('click', async function () {
            if (resendBtn.disabled) return;

            resendBtn.disabled = true;

            var sent = await sendCode();
            if (!sent.ok) {
                otpError.textContent = sent.error;
                otpError.classList.remove('hidden');
                resendBtn.disabled = false;
                return;
            }

            inputs.forEach(function (i) { i.value = ''; });
            inputs[0].focus();
            startTimer();
        });

        form.addEventListener('submit', async function (e) {
            e.preventDefault();
            otpError.classList.add('hidden');

            var code = Array.prototype.map.call(inputs, function (i) { return i.value; }).join('');
            if (code.length !== 6) {
                otpError.textContent = 'کد ۶ رقمی را کامل وارد کنید.';
                otpError.classList.remove('hidden');
                return;
            }

            var submitBtn = form.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;

            var result = await post('/Password/VerifyPhoneCode', { phoneNumber: number(), code: code });

            if (submitBtn) submitBtn.disabled = false;

            if (!result.ok) {
                otpError.textContent = result.error;
                otpError.classList.remove('hidden');
                return;
            }

            // The number is stored on the server by that call; this only shows the new state.
            verified = true;
            closeModal();
            phoneError.classList.add('hidden');
            phoneInput.readOnly = true;
            verifyBtn.textContent = 'تایید شده';
            verifyBtn.disabled = true;
            verifyBtn.dataset.verified = 'true';
            verifyBtn.classList.remove(
                'cursor-pointer', 'border-primary', 'text-primary',
                'hover:bg-primary', 'hover:text-white');
            verifyBtn.classList.add('cursor-not-allowed', 'border-emerald-500', 'text-emerald-500');

            if (verifiedBadge) {
                verifiedBadge.classList.remove('hidden');
                verifiedBadge.classList.add('flex');
            }
            if (unverifiedBadge) {
                unverifiedBadge.classList.add('hidden');
                unverifiedBadge.classList.remove('flex');
            }

            document.dispatchEvent(new CustomEvent('phone:verified', {
                detail: { phone: number() },
            }));
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', setup);
    } else {
        setup();
    }

    // Public API
    window.PhoneOtp = {
        isVerified: function () { return verified; },
        getNumber: function () {
            var el = document.getElementById('phone-number');
            return el ? toEnglishDigits(el.value).trim() : '';
        },
        isValid: isValidPhone,
    };
})();
//#endregion
