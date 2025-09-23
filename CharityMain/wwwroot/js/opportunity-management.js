// Professional Opportunity Management JavaScript
document.addEventListener('DOMContentLoaded', function () {
    initializeOpportunityManagement();
});

function initializeOpportunityManagement() {
    // Initialize search functionality
    initializeSearch();

    // Initialize filters
    initializeFilters();

    // Initialize view toggle
    initializeViewToggle();

    // Initialize animations
    initializeAnimations();

    // Auto-hide alerts
    autoHideAlerts();

    // Initialize tooltips
    initializeTooltips();
}

// Search Functionality
function initializeSearch() {
    const searchInput = document.getElementById('searchInput');
    if (!searchInput) return;

    let searchTimeout;

    searchInput.addEventListener('input', function () {
        clearTimeout(searchTimeout);
        searchTimeout = setTimeout(() => {
            performSearch(this.value.toLowerCase());
        }, 300);
    });
}

function performSearch(searchTerm) {
    const cards = document.querySelectorAll('.opportunity-card');
    let visibleCount = 0;

    cards.forEach(card => {
        const title = card.querySelector('.opportunity-title')?.textContent.toLowerCase() || '';
        const description = card.querySelector('.description p')?.textContent.toLowerCase() || '';
        const location = card.querySelector('.detail-item:first-child span')?.textContent.toLowerCase() || '';
        const category = card.querySelector('.detail-item:nth-child(3) span')?.textContent.toLowerCase() || '';

        const isVisible = !searchTerm ||
            title.includes(searchTerm) ||
            description.includes(searchTerm) ||
            location.includes(searchTerm) ||
            category.includes(searchTerm);

        if (isVisible) {
            card.style.display = 'block';
            card.classList.add('animate__animated', 'animate__fadeInUp');
            visibleCount++;
        } else {
            card.style.display = 'none';
        }
    });

    // Show empty state if no results
    toggleEmptyState(visibleCount === 0 && searchTerm);
}

// Filter Functionality
function initializeFilters() {
    const filterButtons = document.querySelectorAll('.filter-btn');

    filterButtons.forEach(button => {
        button.addEventListener('click', function () {
            // Update active state
            filterButtons.forEach(btn => btn.classList.remove('active'));
            this.classList.add('active');

            // Apply filter
            const filter = this.getAttribute('data-filter');
            applyFilter(filter);
        });
    });
}

function applyFilter(filter) {
    const cards = document.querySelectorAll('.opportunity-card');
    let visibleCount = 0;

    cards.forEach((card, index) => {
        const status = card.getAttribute('data-status');
        const isVisible = filter === 'all' || status === filter;

        if (isVisible) {
            card.style.display = 'block';
            card.style.setProperty('--delay', `${index * 0.1}s`);
            card.classList.add('animate__animated', 'animate__fadeInUp');
            visibleCount++;
        } else {
            card.style.display = 'none';
        }
    });

    // Update stats highlighting
    updateStatsHighlight(filter);

    // Show empty state if no results
    toggleEmptyState(visibleCount === 0);
}

function updateStatsHighlight(filter) {
    const statCards = document.querySelectorAll('.stat-card');

    statCards.forEach(card => {
        card.classList.remove('highlighted');

        if (filter === 'all') return;

        if ((filter === 'active' && card.classList.contains('active')) ||
            (filter === 'completed' && card.classList.contains('completed')) ||
            (filter === 'inactive' && card.classList.contains('inactive')) ||
            (filter === 'cancelled' && card.classList.contains('cancelled'))) {
            card.classList.add('highlighted');
        }
    });
}

// View Toggle Functionality
function initializeViewToggle() {
    const viewButtons = document.querySelectorAll('.view-btn');
    const grid = document.getElementById('opportunitiesGrid');

    viewButtons.forEach(button => {
        button.addEventListener('click', function () {
            // Update active state
            viewButtons.forEach(btn => btn.classList.remove('active'));
            this.classList.add('active');

            // Apply view
            const view = this.getAttribute('data-view');
            applyView(view, grid);
        });
    });
}

function applyView(view, grid) {
    if (!grid) return;

    if (view === 'list') {
        grid.classList.add('list-view');
        grid.style.gridTemplateColumns = '1fr';
    } else {
        grid.classList.remove('list-view');
        grid.style.gridTemplateColumns = 'repeat(auto-fill, minmax(360px, 1fr))';
    }
}

// Animation Initialization
function initializeAnimations() {
    // Stagger card animations
    const cards = document.querySelectorAll('.opportunity-card');
    cards.forEach((card, index) => {
        card.style.setProperty('--delay', `${index * 0.1}s`);
    });

    // Intersection Observer for scroll animations
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('animate__animated', 'animate__fadeInUp');
            }
        });
    }, {
        threshold: 0.1,
        rootMargin: '0px 0px -50px 0px'
    });

    cards.forEach(card => observer.observe(card));
}

// Auto-hide Alerts
function autoHideAlerts() {
    const alerts = document.querySelectorAll('.alert-custom');

    alerts.forEach(alert => {
        setTimeout(() => {
            if (alert.parentElement) {
                alert.classList.add('animate__animated', 'animate__fadeOutUp');
                setTimeout(() => {
                    alert.remove();
                }, 500);
            }
        }, 5000);
    });
}

// Empty State Toggle
function toggleEmptyState(show) {
    let emptyState = document.querySelector('.empty-state');
    const grid = document.getElementById('opportunitiesGrid');

    if (show) {
        if (!emptyState) {
            emptyState = createEmptyState('No opportunities match your search criteria.');
            grid.parentNode.appendChild(emptyState);
        }
        emptyState.style.display = 'block';
        grid.style.display = 'none';
    } else {
        if (emptyState) {
            emptyState.style.display = 'none';
        }
        if (grid) {
            grid.style.display = 'grid';
        }
    }
}

function createEmptyState(message) {
    const emptyState = document.createElement('div');
    emptyState.className = 'empty-state animate__animated animate__fadeIn';
    emptyState.innerHTML = `
        <div class="empty-icon">
            <i class="fas fa-search"></i>
        </div>
        <h3>No Results Found</h3>
        <p>${message}</p>
        <button class="btn-secondary-custom" onclick="clearSearch()">
            <i class="fas fa-times"></i>
            <span>Clear Search</span>
        </button>
    `;
    return emptyState;
}

function clearSearch() {
    const searchInput = document.getElementById('searchInput');
    if (searchInput) {
        searchInput.value = '';
        performSearch('');
    }

    // Reset filter to 'all'
    const allFilter = document.querySelector('.filter-btn[data-filter="all"]');
    if (allFilter) {
        allFilter.click();
    }
}

// Tooltip Initialization
function initializeTooltips() {
    const tooltipElements = document.querySelectorAll('[title]');

    tooltipElements.forEach(element => {
        element.addEventListener('mouseenter', showTooltip);
        element.addEventListener('mouseleave', hideTooltip);
        element.addEventListener('focus', showTooltip);
        element.addEventListener('blur', hideTooltip);
    });
}

function showTooltip(event) {
    const element = event.target;
    const title = element.getAttribute('title');
    if (!title) return;

    // Create tooltip
    const tooltip = document.createElement('div');
    tooltip.className = 'tooltip';
    tooltip.textContent = title;
    tooltip.style.cssText = `
        position: absolute;
        z-index: 1001;
        background: var(--gray-900);
        color: white;
        padding: 0.5rem 0.75rem;
        border-radius: 6px;
        font-size: 0.875rem;
        white-space: nowrap;
        pointer-events: none;
        opacity: 0;
        transition: opacity 0.2s ease;
    `;

    document.body.appendChild(tooltip);

    // Position tooltip
    const rect = element.getBoundingClientRect();
    tooltip.style.left = `${rect.left + (rect.width / 2) - (tooltip.offsetWidth / 2)}px`;
    tooltip.style.top = `${rect.top - tooltip.offsetHeight - 8}px`;

    // Show tooltip
    requestAnimationFrame(() => {
        tooltip.style.opacity = '1';
    });

    // Store reference
    element._tooltip = tooltip;

    // Remove title to prevent browser tooltip
    element.setAttribute('data-title', title);
    element.removeAttribute('title');
}

function hideTooltip(event) {
    const element = event.target;
    const tooltip = element._tooltip;

    if (tooltip) {
        tooltip.style.opacity = '0';
        setTimeout(() => {
            if (tooltip.parentNode) {
                tooltip.parentNode.removeChild(tooltip);
            }
        }, 200);
        delete element._tooltip;
    }

    // Restore title
    const title = element.getAttribute('data-title');
    if (title) {
        element.setAttribute('title', title);
        element.removeAttribute('data-title');
    }
}

// Modal Functions
function showModal(modalId) {
    const modal = document.getElementById(modalId);
    if (modal) {
        modal.classList.add('active');
        modal.querySelector('.modal-container').classList.remove('animate__zoomOut');
        modal.querySelector('.modal-container').classList.add('animate__zoomIn');

        // Focus first focusable element
        const focusable = modal.querySelector('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
        if (focusable) focusable.focus();
    }
}

function closeModal(modalId) {
    const modal = document.getElementById(modalId);
    if (modal) {
        const container = modal.querySelector('.modal-container');
        container.classList.remove('animate__zoomIn');
        container.classList.add('animate__zoomOut');

        setTimeout(() => {
            modal.classList.remove('active');
        }, 300);
    }
}

// Opportunity Management Functions
function deleteOpportunity(id, title) {
    document.getElementById('opportunityTitle').textContent = title;

    // Update form action with proper URL construction
    const deleteForm = document.getElementById('deleteForm');
    const baseUrl = deleteForm.getAttribute('action') || window.location.pathname.replace(/\/[^\/]*$/, '');
    deleteForm.action = `${baseUrl}/DeleteOpportunity/${id}`;

    showModal('deleteModal');
}

function changeStatus(id, action) {
    const actionText = action === 'pause' ? 'pause' : 'activate';
    const confirmText = `Are you sure you want to ${actionText} this opportunity?`;

    if (confirm(confirmText)) {
        // Show loading state
        showNotification(`${actionText.charAt(0).toUpperCase() + actionText.slice(1)}ing opportunity...`, 'info');

        // Here you would typically make an AJAX call to update the status
        // For now, we'll show a message that this feature is coming soon
        setTimeout(() => {
            showNotification('Status change functionality will be added soon!', 'warning');
        }, 1000);
    }
}

function toggleDropdown(id) {
    // Close other dropdowns
    document.querySelectorAll('.dropdown-menu').forEach(menu => {
        if (menu.getAttribute('data-opportunity-id') !== id.toString()) {
            menu.remove();
        }
    });

    // Toggle current dropdown
    const existingDropdown = document.querySelector(`.dropdown-menu[data-opportunity-id="${id}"]`);
    if (existingDropdown) {
        existingDropdown.remove();
        return;
    }

    // Create dropdown menu
    const dropdown = document.createElement('div');
    dropdown.className = 'dropdown-menu animate__animated animate__fadeInDown animate__faster';
    dropdown.setAttribute('data-opportunity-id', id);
    dropdown.innerHTML = `
        <button onclick="duplicateOpportunity(${id})">
            <i class="fas fa-copy"></i> Duplicate
        </button>
        <button onclick="viewApplications(${id})">
            <i class="fas fa-users"></i> View Applications
        </button>
        <button onclick="generateReport(${id})">
            <i class="fas fa-chart-bar"></i> Generate Report
        </button>
    `;

    // Position dropdown
    const moreBtn = document.querySelector(`[onclick="toggleDropdown(${id})"]`);
    const rect = moreBtn.getBoundingClientRect();
    dropdown.style.cssText = `
        position: fixed;
        top: ${rect.bottom + 8}px;
        right: ${window.innerWidth - rect.right}px;
        z-index: 1000;
        background: white;
        border-radius: 8px;
        box-shadow: 0 10px 25px rgba(0,0,0,0.15);
        padding: 0.5rem 0;
        min-width: 150px;
    `;

    dropdown.querySelectorAll('button').forEach(btn => {
        btn.style.cssText = `
            width: 100%;
            padding: 0.75rem 1rem;
            border: none;
            background: none;
            text-align: left;
            font-size: 0.875rem;
            color: var(--gray-700);
            cursor: pointer;
            display: flex;
            align-items: center;
            gap: 0.5rem;
            transition: background 0.15s ease;
        `;

        btn.addEventListener('mouseenter', () => {
            btn.style.background = 'var(--gray-50)';
        });

        btn.addEventListener('mouseleave', () => {
            btn.style.background = 'none';
        });
    });

    document.body.appendChild(dropdown);

    // Close dropdown when clicking outside
    const closeHandler = (e) => {
        if (!dropdown.contains(e.target) && e.target !== moreBtn) {
            dropdown.remove();
            document.removeEventListener('click', closeHandler);
        }
    };

    setTimeout(() => {
        document.addEventListener('click', closeHandler);
    }, 100);
}

// Additional Features (Placeholder functions)
function duplicateOpportunity(id) {
    showNotification('Duplicate functionality coming soon!', 'info');
}

function viewApplications(id) {
    showNotification('Application management coming soon!', 'info');
}

function generateReport(id) {
    showNotification('Report generation coming soon!', 'info');
}

// Notification System
function showNotification(message, type = 'success') {
    // Remove existing notifications
    document.querySelectorAll('.notification').forEach(n => n.remove());

    const notification = document.createElement('div');
    notification.className = `notification ${type} animate__animated animate__fadeInRight`;

    const icon = {
        success: 'fa-check-circle',
        error: 'fa-exclamation-triangle',
        warning: 'fa-exclamation-circle',
        info: 'fa-info-circle'
    }[type] || 'fa-info-circle';

    notification.innerHTML = `
        <div class="notification-icon">
            <i class="fas ${icon}"></i>
        </div>
        <div class="notification-content">
            <p>${message}</p>
        </div>
        <button class="notification-close" onclick="this.parentElement.remove()">
            <i class="fas fa-times"></i>
        </button>
    `;

    notification.style.cssText = `
        position: fixed;
        top: 2rem;
        right: 2rem;
        z-index: 1002;
        background: white;
        border-radius: 12px;
        padding: 1rem 1.5rem;
        box-shadow: 0 10px 25px rgba(0,0,0,0.15);
        display: flex;
        align-items: center;
        gap: 0.75rem;
        max-width: 400px;
        border-left: 4px solid var(--${type === 'error' ? 'danger' : type}-color);
    `;

    document.body.appendChild(notification);

    // Auto-remove after 5 seconds
    setTimeout(() => {
        if (notification.parentElement) {
            notification.classList.add('animate__fadeOutRight');
            setTimeout(() => notification.remove(), 300);
        }
    }, 5000);
}

// Keyboard Navigation
document.addEventListener('keydown', function (e) {
    // Close modal with Escape key
    if (e.key === 'Escape') {
        const activeModal = document.querySelector('.modal-overlay.active');
        if (activeModal) {
            closeModal(activeModal.id);
        }
    }

    // Quick search with Ctrl/Cmd + F
    if ((e.ctrlKey || e.metaKey) && e.key === 'f') {
        e.preventDefault();
        const searchInput = document.getElementById('searchInput');
        if (searchInput) {
            searchInput.focus();
            searchInput.select();
        }
    }
});

// Performance Optimization: Debounced Resize Handler
let resizeTimeout;
window.addEventListener('resize', function () {
    clearTimeout(resizeTimeout);
    resizeTimeout = setTimeout(function () {
        // Recalculate any position-dependent elements
        const dropdowns = document.querySelectorAll('.dropdown-menu');
        dropdowns.forEach(dropdown => dropdown.remove());
    }, 250);
});

// Enhanced CSS for additional elements
const additionalStyles = `
<style>
.dropdown-menu button:hover {
    background: var(--gray-50) !important;
    color: var(--gray-900) !important;
}

.notification {
    border-left: 4px solid var(--success-color);
}

.notification.error {
    border-left-color: var(--danger-color);
}

.notification.warning {
    border-left-color: var(--warning-color);
}

.notification.info {
    border-left-color: var(--info-color);
}

.notification-icon {
    width: 20px;
    height: 20px;
    display: flex;
    align-items: center;
    justify-content: center;
}

.notification.success .notification-icon {
    color: var(--success-color);
}

.notification.error .notification-icon {
    color: var(--danger-color);
}

.notification.warning .notification-icon {
    color: var(--warning-color);
}

.notification.info .notification-icon {
    color: var(--info-color);
}

.notification-content p {
    margin: 0;
    font-size: 0.875rem;
    color: var(--gray-700);
}

.notification-close {
    background: none;
    border: none;
    color: var(--gray-400);
    cursor: pointer;
    padding: 0.25rem;
    border-radius: 4px;
    transition: all 0.15s ease;
}

.notification-close:hover {
    background: var(--gray-100);
    color: var(--gray-600);
}

.stat-card.highlighted {
    transform: scale(1.02);
    box-shadow: var(--shadow-lg);
}

.stat-card.highlighted::before {
    height: 6px;
}

@media (max-width: 768px) {
    .notification {
        right: 1rem;
        left: 1rem;
        max-width: none;
    }
}
</style>
`;

// Inject additional styles
if (!document.querySelector('#additional-opportunity-styles')) {
    const styleSheet = document.createElement('div');
    styleSheet.id = 'additional-opportunity-styles';
    styleSheet.innerHTML = additionalStyles;
    document.head.appendChild(styleSheet);
}