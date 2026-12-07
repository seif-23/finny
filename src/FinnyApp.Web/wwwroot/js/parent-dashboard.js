(function () {
    'use strict';

    // Charts are an enhancement: every value is also printed as text on the page.
    if (typeof window.Chart === 'undefined') return;

    // Validated categorical palette (fixed order matches JarType: Save, Spend, Give, Invest).
    var jarColors = { Save: '#12A594', Spend: '#E0A100', Give: '#C42A4F', Invest: '#4C5FD5' };
    var ink = '#1B2559';
    var inkSoft = '#4A5489';
    var grid = '#DDE3F7';
    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.color = inkSoft;
    if (reduceMotion) Chart.defaults.animation = false;

    document.querySelectorAll('canvas[data-chart]').forEach(function (canvas) {
        var data;
        try {
            data = JSON.parse(canvas.getAttribute('data-chart-data'));
        } catch (error) {
            console.error('Finny: invalid chart data', error);
            return;
        }

        if (canvas.getAttribute('data-chart') === 'week') {
            new Chart(canvas, {
                type: 'bar',
                data: {
                    labels: data.labels,
                    datasets: [{
                        label: 'Approved tasks',
                        data: data.values,
                        backgroundColor: '#4C5FD5',
                        borderRadius: { topLeft: 4, topRight: 4 },
                        borderSkipped: 'bottom',
                        maxBarThickness: 28
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        x: { grid: { display: false }, ticks: { color: inkSoft } },
                        y: { beginAtZero: true, ticks: { precision: 0, color: inkSoft }, grid: { color: grid }, border: { display: false } }
                    }
                }
            });
        } else if (canvas.getAttribute('data-chart') === 'jars') {
            new Chart(canvas, {
                type: 'doughnut',
                data: {
                    labels: data.labels,
                    datasets: [{
                        label: 'Finnies',
                        data: data.values,
                        backgroundColor: data.labels.map(function (label) { return jarColors[label] || inkSoft; }),
                        borderColor: '#FFFFFF',
                        borderWidth: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    cutout: '60%',
                    plugins: { legend: { position: 'right', labels: { color: ink, boxWidth: 12 } } }
                }
            });
        }
    });
})();
