(function () {
    'use strict';

    var passwordButtons = document.querySelectorAll('[data-toggle-password]');
    passwordButtons.forEach(function (button) {
        var input = button.parentElement.querySelector('input');
        if (!input) return;

        button.addEventListener('click', function () {
            var showPassword = input.type === 'password';
            input.type = showPassword ? 'text' : 'password';
            var label = showPassword
                ? button.getAttribute('data-hide-label')
                : button.getAttribute('data-show-label');
            button.textContent = label;
            button.setAttribute('aria-pressed', String(showPassword));
            button.setAttribute('aria-label', label);
        });
    });

    document.querySelectorAll('[data-toast]').forEach(function (toast) {
        var closeButton = toast.querySelector('[data-toast-close]');
        var dismiss = function () { toast.remove(); };
        if (closeButton) closeButton.addEventListener('click', dismiss);
        setTimeout(dismiss, 5000);
    });
})();
