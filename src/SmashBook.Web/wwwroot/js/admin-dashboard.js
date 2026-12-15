/* ==========================================================================
   Pulpit administratora – wykresy (Chart.js). Dane osadzone w <script type="application/json">.
   ========================================================================== */
(function () {
    'use strict';

    const source = document.getElementById('dashboardData');
    if (!source || !window.Chart) {
        return;
    }

    const data = JSON.parse(source.textContent);
    const colors = {
        approved: '#2f6db3',
        pending: '#e0a23a',
        services: '#16325c',
        grid: '#e3e9f1',
        text: '#5b6b80',
        surface: '#ffffff'
    };

    Chart.defaults.font.family = "'Barlow', system-ui, sans-serif";
    Chart.defaults.font.size = 13;
    Chart.defaults.color = colors.text;

    const labels = data.dayLabels.map((label, index) => (index === data.todayIndex ? `Dziś (${label})` : label));

    new Chart(document.getElementById('dailyChart'), {
        type: 'bar',
        data: {
            labels,
            datasets: [
                {
                    label: 'Zatwierdzone',
                    data: data.approvedPerDay,
                    backgroundColor: colors.approved,
                    borderColor: colors.surface,
                    borderWidth: { top: 2 },
                    borderSkipped: 'bottom',
                    borderRadius: 4,
                    stack: 'reservations'
                },
                {
                    label: 'Oczekujące',
                    data: data.pendingPerDay,
                    backgroundColor: colors.pending,
                    borderColor: colors.surface,
                    borderWidth: { top: 2 },
                    borderSkipped: 'bottom',
                    borderRadius: 4,
                    stack: 'reservations'
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'index', intersect: false },
            scales: {
                x: {
                    stacked: true,
                    grid: { display: false },
                    ticks: {
                        font: (context) => ({ weight: context.index === data.todayIndex ? '700' : '400' })
                    }
                },
                y: {
                    stacked: true,
                    beginAtZero: true,
                    ticks: { precision: 0 },
                    grid: { color: colors.grid },
                    border: { display: false }
                }
            },
            plugins: {
                legend: { position: 'bottom', labels: { usePointStyle: true, pointStyle: 'rectRounded' } },
                tooltip: {
                    callbacks: {
                        footer: (items) => `Razem: ${items.reduce((sum, item) => sum + item.parsed.y, 0)}`
                    }
                }
            }
        }
    });

    new Chart(document.getElementById('serviceChart'), {
        type: 'bar',
        data: {
            labels: data.serviceLabels,
            datasets: [{
                label: 'Rezerwacje',
                data: data.reservationsPerService,
                backgroundColor: colors.services,
                borderRadius: 4,
                barThickness: 18
            }]
        },
        options: {
            indexAxis: 'y',
            responsive: true,
            maintainAspectRatio: false,
            scales: {
                x: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: colors.grid }, border: { display: false } },
                y: { grid: { display: false } }
            },
            plugins: { legend: { display: false } }
        }
    });
})();
