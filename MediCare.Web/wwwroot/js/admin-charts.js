// T31 – Admin overview charts (Chart.js v4).
// Each chart fetches { labels, series: [{ label, values }] } from an AdminDashboard *Chart action.
(function () {
    'use strict';

    const root = document.getElementById('adminCharts');
    if (!root || typeof Chart === 'undefined') return;

    const css = getComputedStyle(document.documentElement);
    const color = function (name, fallback) { return (css.getPropertyValue(name) || fallback).trim(); };
    const teal = color('--mc-teal', '#0B6E6E');
    const tealLight = '#A9D8D4';
    const amber = '#D97706';
    const muted = color('--mc-muted', '#4A5A68');
    const grid = '#EEF2F4';

    Chart.defaults.font.family = window.mcLang === 'ar' ? 'Cairo, system-ui, sans-serif' : 'Inter, system-ui, sans-serif';
    Chart.defaults.font.size = 12;
    Chart.defaults.color = muted;
    Chart.defaults.plugins.legend.labels.boxWidth = 10;
    Chart.defaults.plugins.legend.labels.boxHeight = 10;
    Chart.defaults.maintainAspectRatio = false;

    // Arabic: mirror the axes (start from the right) and the legend / tooltips.
    const rtl = document.documentElement.dir === 'rtl';
    function mirror(config) {
        if (!rtl) return config;
        const o = config.options = config.options || {};
        if (o.scales) {
            if (o.scales.x) o.scales.x = Object.assign({}, o.scales.x, { reverse: true });
            if (o.scales.y) o.scales.y = Object.assign({}, o.scales.y, { position: 'right' });
        }
        o.plugins = o.plugins || {};
        o.plugins.legend = Object.assign({ rtl: true }, o.plugins.legend);
        o.plugins.tooltip = Object.assign({ rtl: true }, o.plugins.tooltip);
        return config;
    }

    function load(url) {
        return fetch(url, { headers: { 'Accept': 'application/json' } })
            .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); });
    }

    function showEmpty(canvas, message) {
        const box = canvas.parentElement;
        box.replaceChildren();
        const p = document.createElement('p');
        p.className = 'mc-empty mc-chart-empty';
        p.textContent = message;
        box.appendChild(p);
    }

    function hasData(data) {
        return data.labels.length > 0 && data.series.some(function (s) { return s.values.some(function (v) { return v > 0; }); });
    }

    function render(canvasId, url, build) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        load(url)
            .then(function (data) {
                if (!hasData(data)) { showEmpty(canvas, mcT('No data yet.')); return; }
                new Chart(canvas, mirror(build(data)));
            })
            .catch(function () { showEmpty(canvas, mcT('Could not load this chart.')); });
    }

    const axes = {
        x: { grid: { display: false } },
        y: { beginAtZero: true, grid: { color: grid }, ticks: { precision: 0 } }
    };

    // Monthly appointments: bars (all vs completed), current month highlighted like the design.
    render('chartMonthly', root.dataset.monthlyUrl, function (data) {
        const thisMonth = new Date().getMonth();
        return {
            type: 'bar',
            data: {
                labels: data.labels,
                datasets: [
                    {
                        label: data.series[0].label,
                        data: data.series[0].values,
                        backgroundColor: data.labels.map(function (_, i) { return i === thisMonth ? teal : tealLight; }),
                        borderRadius: 6
                    },
                    { label: data.series[1].label, data: data.series[1].values, backgroundColor: '#E3E8EC', borderRadius: 6 }
                ]
            },
            options: { scales: axes, plugins: { legend: { position: 'bottom' } } }
        };
    });

    // Specializations: horizontal bars.
    render('chartSpecializations', root.dataset.specializationsUrl, function (data) {
        return {
            type: 'bar',
            data: {
                labels: data.labels,
                datasets: [{ label: data.series[0].label, data: data.series[0].values, backgroundColor: teal, borderRadius: 6, barThickness: 12 }]
            },
            options: {
                indexAxis: 'y',
                scales: { x: { beginAtZero: true, grid: { color: grid }, ticks: { precision: 0 } }, y: { grid: { display: false } } },
                plugins: { legend: { display: false } }
            }
        };
    });

    // Revenue: line.
    render('chartRevenue', root.dataset.revenueUrl, function (data) {
        return {
            type: 'line',
            data: {
                labels: data.labels,
                datasets: [{
                    label: data.series[0].label,
                    data: data.series[0].values,
                    borderColor: teal,
                    backgroundColor: 'rgba(11, 110, 110, 0.08)',
                    fill: true,
                    cubicInterpolationMode: 'monotone',   // smooth, but never dips below 0
                    pointRadius: 3,
                    pointBackgroundColor: teal
                }]
            },
            options: {
                scales: { x: axes.x, y: { beginAtZero: true, grid: { color: grid } } },
                plugins: {
                    legend: { display: false },
                    tooltip: { callbacks: { label: function (c) { return mcT('{0} EGP', c.parsed.y.toLocaleString('en-GB')); } } }
                }
            }
        };
    });

    // Demographics: doughnut by gender.
    render('chartDemographics', root.dataset.demographicsUrl, function (data) {
        return {
            type: 'doughnut',
            data: {
                labels: data.labels,
                datasets: [{ data: data.series[0].values, backgroundColor: [teal, amber, tealLight, '#94A3B8'], borderWidth: 0 }]
            },
            options: { cutout: '62%', plugins: { legend: { position: 'bottom' } } }
        };
    });
})();
