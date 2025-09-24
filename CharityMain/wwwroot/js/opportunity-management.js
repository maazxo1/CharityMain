// Opportunity Management JavaScript
document.addEventListener('DOMContentLoaded', function () {
    initializeFilters();
    initializeSearch();
    initializeViewToggle();
    initializeDropdowns();
    autoHideAlerts();
});

// Filter functionality
function initializeFilters() {
    const filterButtons = document.querySelectorAll('.filter-btn');
    const opportunities = document.querySelectorAll('.opportunity-card');

    filterButtons.forEach(button => {
        button.addEventListener('click', () => {
            // Update active filter button
            filterButtons.forEach(btn => btn.classList.remove('active'));
            button.classList.add('active');

            const filter = button.getAttribute('data-filter');

            // Filter opportunities
            opportunities.forEach(card => {
                if (filter === 'all') {
                    card.style.display = 'block';
                    card.classList.add('animate__animated', 'animate__fadeInUp');
                } else {
                    const cardStatus = card.getAttribute('data-status');
                    if (cardStatus === filter) {
                        card.style.display = 'block';
                        card.classList.add('animate__animated', 'animate__fadeInUp');
                    } else {
                        card.style.display = 'none';
                        card.classList.remove('animate__animated', 'animate__fadeInUp');
                    }
                }
            });

            // Update stats
            updateVisibleStats();
        });
    });
}

// Search functionality
function initializeSearch() {
    const searchInput = document.getElementById('searchInput');
    const opportunities = document.querySelectorAll('.opportunity-card');

    if (searchInput) {
        searchInput.addEventListener('input', (e) => {
            const searchTerm = e.target.value.toLowerCase();

            opportunities.forEach(card => {
                const title = card.querySelector('.opportunity-title').textContent.toLowerCase();
                const description = card.querySelector('.opportunity-description p').textContent.toLowerCase();
                const location = card.querySelector('.detail-item span').textContent.toLowerCase();

                if (title.includes(searchTerm) || description.includes(searchTerm) || location.includes(searchTerm)) {
                    card.style.display = 'block';
                } else {
                    card.style.display = 'none';
                }
            });

            updateVisibleStats();
        });
    }
}

// View toggle functionality
function initializeViewToggle() {
    const viewButtons = document.querySelectorAll('.view-btn');
    const grid = document.getElementById('opportunitiesGrid');

    viewButtons.forEach(button => {
        button.addEventListener('click', () => {
            viewButtons.forEach(btn => btn.classList.remove('active'));
            button.classList.add('active');

            const view = button.getAttribute('data-view');

            if (view === 'list') {
                grid.classList.add('list-view');
            } else {
                grid.classList.remove('list-view');
            }
        });
    });
}

// Dropdown functionality
function initializeDropdowns() {
    document.addEventListener('click', (e) => {
        // Close all dropdowns when clicking outside
        if (!e.target.closest('.card-actions')) {
            document.querySelectorAll('.dropdown-menu').forEach(menu => {
                menu.classList.remove('active');
            });
        }
    });
}

function toggleDropdown(button) {
    const dropdown = button.nextElementSibling;
    const isActive = dropdown.classList.contains('active');

    // Close all other dropdowns
    document.querySelectorAll('.dropdown-menu').forEach(menu => {
        menu.classList.remove('active');
    });

    // Toggle current dropdown
    if (!isActive) {
        dropdown.classList.add('active');
    }
}

// Delete confirmation modal
let currentDeleteId = null;

function confirmDelete(opportunityId, title) {
    currentDeleteId = opportunityId;
    document.getElementById('deleteOpportunityTitle').textContent = title;
    document.getElementById('deleteForm').action = `/NGO/DeleteOpportunity/${opportunityId}`;
    document.getElementById('deleteModal').classList.add('active');
}

function closeDeleteModal() {
    document.getElementById('deleteModal').classList.remove('active');
    currentDeleteId = null;
}

// Update visible statistics
function updateVisibleStats() {
    const visibleCards = document.querySelectorAll('.opportunity-card[style*="display: block"], .opportunity-card:not([style*="display: none"])');

    // Count by status
    const stats = {
        active: 0,
        completed: 0,
        inactive: 0,
        cancelled: 0
    };

    visibleCards.forEach(card => {
        const status = card.getAttribute('data-status');
        if (stats.hasOwnProperty(status)) {
            stats[status]++;
        }
    });

    // Update stat cards if they exist
    Object.keys(stats).forEach(status => {
        const statCard = document.querySelector(`.stat-card.${status} .stat-number`);
        if (statCard) {
            statCard.textContent = stats[status];
        }
    });
}

// Auto-hide alerts
function autoHideAlerts() {
    const alerts = document.querySelectorAll('.alert-custom');
    alerts.forEach(alert => {
        setTimeout(() => {
            if (alert && alert.parentNode) {
                alert.style.transition = 'opacity 0.5s ease, transform 0.5s ease';
                alert.style.opacity = '0';
                alert.style.transform = 'translateY(-20px)';
                setTimeout(() => {
                    if (alert.parentNode) {
                        alert.remove();
                    }
                }, 500);
            }
        }, 5000);
    });
}

// Keyboard shortcuts
document.addEventListener('keydown', (e) => {
    // Ctrl/Cmd + K for search
    if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault();
        const searchInput = document.getElementById('searchInput');
        if (searchInput) {
            searchInput.focus();
        }
    }

    // Escape to close modal
    if (e.key === 'Escape') {
        closeDeleteModal();
        document.querySelectorAll('.dropdown-menu').forEach(menu => {
            menu.classList.remove('active');
        });
    }
});

// Close modal when clicking outside
document.getElementById('deleteModal')?.addEventListener('click', (e) => {
    if (e.target.id === 'deleteModal') {
        closeDeleteModal();
    }
});

// Add loading states to buttons
document.addEventListener('submit', (e) => {
    if (e.target.id === 'deleteForm') {
        const submitBtn = e.target.querySelector('button[type="submit"]');
        if (submitBtn) {
            submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Deleting...';
            submitBtn.disabled = true;
        }
    }
});

// Animate cards on load
window.addEventListener('load', () => {
    const cards = document.querySelectorAll('.opportunity-card');
    cards.forEach((card, index) => {
        setTimeout(() => {
            card.classList.add('animate__animated', 'animate__fadeInUp');
        }, index * 100);
    });
});

// Progress bar animations
const observerOptions = {
    threshold: 0.1,
    rootMargin: '0px 0px -50px 0px'
};

const progressObserver = new IntersectionObserver((entries) => {
    entries.forEach(entry => {
        if (entry.isIntersecting) {
            const progressFill = entry.target.querySelector('.progress-fill');
            if (progressFill) {
                const width = progressFill.style.width;
                progressFill.style.width = '0%';
                setTimeout(() => {
                    progressFill.style.width = width;
                }, 200);
            }
        }
    });
}, observerOptions);

// Observe all progress sections
document.querySelectorAll('.progress-section').forEach(section => {
    progressObserver.observe(section);
});