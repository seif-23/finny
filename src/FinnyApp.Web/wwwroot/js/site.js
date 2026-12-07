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

    // Confirmation for destructive forms (e.g. delete goal).
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (!window.confirm(form.getAttribute('data-confirm'))) event.preventDefault();
        });
    });

    // Parent jar settings: live total of the four percentages (server validates again).
    document.querySelectorAll('[data-jar-settings]').forEach(function (form) {
        var inputs = form.querySelectorAll('[data-jar-percent]');
        var totalBox = form.querySelector('[data-jar-total]');
        var totalValue = form.querySelector('[data-jar-total-value]');
        var update = function () {
            var total = 0;
            inputs.forEach(function (input) { total += parseInt(input.value, 10) || 0; });
            totalValue.textContent = total;
            totalBox.classList.toggle('is-invalid', total !== 100);
            totalBox.classList.toggle('is-valid', total === 100);
            inputs[0].setCustomValidity(total === 100 ? '' : 'The four percentages must add up to exactly 100%.');
        };
        inputs.forEach(function (input) { input.addEventListener('input', update); });
        update();
    });

    // Child dashboard: celebrate level-ups and badges earned since the last visit.
    var gamification = document.querySelector('[data-gamification]');
    if (gamification) {
        var storageKey = 'finny-achievements-' + gamification.getAttribute('data-child-id');
        var level = parseInt(gamification.getAttribute('data-level'), 10) || 1;
        var earned = Array.prototype.slice.call(document.querySelectorAll('[data-badge-earned="true"]'));
        var seen = null;
        try { seen = JSON.parse(window.localStorage.getItem(storageKey)); } catch (error) { seen = null; }

        var newBadges = earned.filter(function (tile) {
            if (seen && Array.isArray(seen.badges)) return seen.badges.indexOf(tile.getAttribute('data-badge-code')) === -1;
            // First visit on this device: only celebrate badges awarded in the last day.
            var awarded = Date.parse(tile.getAttribute('data-badge-awarded'));
            return !isNaN(awarded) && Date.now() - awarded < 24 * 60 * 60 * 1000;
        });
        var levelUp = seen && typeof seen.level === 'number' && level > seen.level;

        try {
            window.localStorage.setItem(storageKey, JSON.stringify({
                level: level,
                badges: earned.map(function (tile) { return tile.getAttribute('data-badge-code'); })
            }));
        } catch (error) { /* storage unavailable: celebrations simply repeat */ }

        if (newBadges.length > 0 || levelUp) {
            newBadges.forEach(function (tile) { tile.classList.add('is-new'); });
            var parts = newBadges.map(function (tile) { return 'New badge: ' + tile.getAttribute('data-badge-name') + '!'; });
            if (levelUp) parts.unshift('Level up! You reached level ' + level + '.');
            showCelebration(parts.join(' '));
        }
    }

    function showCelebration(message) {
        var stack = document.querySelector('.toast-stack');
        if (stack) {
            var toast = document.createElement('div');
            toast.className = 'toast toast-success';
            toast.setAttribute('role', 'status');
            toast.textContent = message;
            stack.appendChild(toast);
            setTimeout(function () { toast.remove(); }, 6000);
        }
        if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;

        var colors = ['#FFC233', '#12A594', '#C42A4F', '#4C5FD5', '#1B2559'];
        var layer = document.createElement('div');
        layer.className = 'confetti-layer';
        layer.setAttribute('aria-hidden', 'true');
        for (var i = 0; i < 90; i++) {
            var piece = document.createElement('span');
            piece.className = 'confetti-piece';
            piece.style.left = (Math.random() * 100) + 'vw';
            piece.style.background = colors[i % colors.length];
            piece.style.animationDelay = (Math.random() * 0.6) + 's';
            piece.style.animationDuration = (2.2 + Math.random() * 1.4) + 's';
            piece.style.setProperty('--drift', ((Math.random() - 0.5) * 220) + 'px');
            piece.style.setProperty('--spin', ((Math.random() - 0.5) * 1440) + 'deg');
            layer.appendChild(piece);
        }
        document.body.appendChild(layer);
        setTimeout(function () { layer.remove(); }, 4500);
    }
})();
