/* ==================================
   MODERN NGO DASHBOARD SCRIPTS
   Professional UI Interactions
   ================================== */

class ModernNGOUI {
    constructor() {
        this.init();
    }

    init() {
        this.initAnimations();
        this.initCards();
        this.initButtons();
        this.initForms();
        this.initAlerts();
        this.initTooltips();
        this.initCounters();
        this.initSearchFilters();
        this.initMobileOptimizations();
    }

    // ===== SMOOTH ANIMATIONS =====
    initAnimations() {
        // Intersection Observer for fade-in animations
        const observerOptions = {
            threshold: 0.1,
            rootMargin: '0px 0px -50px 0px'
        };

        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('animate-fadeInUp');
                }
            });
        }, observerOptions);

        // Observe all cards and important elements
        document.querySelectorAll('.modern-card, .stats-card, .opportunity-card').forEach(el => {
            observer.observe(el);
        });

        // Stagger animation for multiple elements
        this.staggerAnimations();
    }

    staggerAnimations() {
        const cards = document.querySelectorAll('.stats-card, .opportunity-card');
        cards.forEach((card, index) => {
            card.style.animationDelay = `${index * 0.1}s`;
        });
    }

    // ===== ENHANCED CARD INTERACTIONS =====
    initCards() {
        document.querySelectorAll('.opportunity-card, .stats-card').forEach(card => {
            // Add ripple effect
            card.addEventListener('click', this.createRipple.bind(this));

            // Add tilt effect on mouse move
            card.addEventListener('mousemove', this.cardTilt.bind(this));
            card.addEventListener('mouseleave', this.resetCardTilt.bind(this));
        });
    }

    createRipple(e) {
        const card = e.currentTarget;
        const rect = card.getBoundingClientRect();
        const size = Math.max(rect.width, rect.height);
        const x = e.clientX - rect.left - size / 2;
        const y = e.clientY - rect.top - size / 2;

        const ripple = document.createElement('div');
        ripple.style.cssText = `
            position: absolute;
            width: ${size}px;
            height: ${size}px;
            left: ${x}px;
            top: ${y}px;
            background: rgba(255, 255, 255, 0.3);
            border-radius: 50%;
            pointer-events: none;
            transform: scale(0);
            animation: ripple 0.6s linear;
            z-index: 1;
        `;

        card.style.position = 'relative';
        card.style.overflow = 'hidden';
        card.appendChild(ripple);

        setTimeout(() => ripple.remove(), 600);
    }

    cardTilt(e) {
        const card = e.currentTarget;
        const rect = card.getBoundingClientRect();
        const centerX = rect.left + rect.width / 2;
        const centerY = rect.top + rect.height / 2;
        const deltaX = e.clientX - centerX;
        const deltaY = e.clientY - centerY;

        const rotateX = (deltaY / rect.height) * 10;
        const rotateY = (deltaX / rect.width) * -10;

        card.style.transform = `perspective(1000px) rotateX(${rotateX}deg) rotateY(${rotateY}deg) translateZ(10px)`;
    }

    resetCardTilt(e) {
        const card = e.currentTarget;
        card.style.transform = 'perspective(1000px) rotateX(0) rotateY(0) translateZ(0)';
    }

    // ===== MODERN BUTTON INTERACTIONS =====
    initButtons() {
        document.querySelectorAll('.btn-modern').forEach(btn => {
            btn.addEventListener('click', this.buttonClick.bind(this));
            btn.addEventListener('mouseenter', this.buttonHover.bind(this));
        });

        // Add loading states for form submissions
        document.querySelectorAll('form').forEach(form => {
            form.addEventListener('submit', this.handleFormSubmit.bind(this));
        });
    }

    buttonClick(e) {
        const btn = e.currentTarget;

        // Add clicked animation
        btn.style.transform = 'scale(0.95)';
        setTimeout(() => {
            btn.style.transform = '';
        }, 150);

        // Add loading state for submit buttons
        if (btn.type === 'submit') {
            this.setButtonLoading(btn, true);
        }
    }

    buttonHover(e) {
        const btn = e.currentTarget;

        // Create floating effect
        btn.style.transform = 'translateY(-2px)';
        btn.addEventListener('mouseleave', () => {
            btn.style.transform = '';
        }, { once: true });
    }

    setButtonLoading(btn, loading) {
        if (loading) {
            btn.dataset.originalText = btn.innerHTML;
            btn.innerHTML = `
                <span class="spinner-border spinner-border-sm me-2" role="status"></span>
                Processing...
            `;
            btn.disabled = true;
        } else {
            btn.innerHTML = btn.dataset.originalText;
            btn.disabled = false;
        }
    }

    handleFormSubmit(e) {
        const form = e.currentTarget;
        const submitBtn = form.querySelector('button[type="submit"]');

        if (submitBtn) {
            this.setButtonLoading(submitBtn, true);

            // Reset loading state after 5 seconds (fallback)
            setTimeout(() => {
                this.setButtonLoading(submitBtn, false);
            }, 5000);
        }
    }

    // ===== ENHANCED FORM INTERACTIONS =====
    initForms() {
        document.querySelectorAll('.modern-form-control').forEach(input => {
            // Add floating label effect
            this.setupFloatingLabel(input);

            // Add validation styling
            input.addEventListener('blur', this.validateField.bind(this));
            input.addEventListener('input', this.clearValidation.bind(this));
        });

        // Real-time character counters
        document.querySelectorAll('textarea[maxlength]').forEach(textarea => {
            this.setupCharacterCounter(textarea);
        });

        // Enhanced date pickers
        document.querySelectorAll('input[type="datetime-local"]').forEach(input => {
            this.enhanceDatePicker(input);
        });
    }

    setupFloatingLabel(input) {
        const wrapper = document.createElement('div');
        wrapper.className = 'modern-form-floating';
        input.parentNode.insertBefore(wrapper, input);
        wrapper.appendChild(input);

        if (input.placeholder) {
            const label = document.createElement('label');
            label.textContent = input.placeholder;
            label.className = 'modern-form-floating-label';
            wrapper.appendChild(label);
            input.placeholder = '';
        }

        input.addEventListener('focus', () => wrapper.classList.add('focused'));
        input.addEventListener('blur', () => {
            if (!input.value) wrapper.classList.remove('focused');
        });

        if (input.value) wrapper.classList.add('focused');
    }

    validateField(e) {
        const input = e.target;
        const isValid = input.checkValidity();

        input.classList.remove('is-valid', 'is-invalid');
        input.classList.add(isValid ? 'is-valid' : 'is-invalid');

        // Add custom validation messages
        this.showValidationFeedback(input, isValid);
    }

    clearValidation(e) {
        const input = e.target;
        input.classList.remove('is-valid', 'is-invalid');
        this.hideValidationFeedback(input);
    }

    showValidationFeedback(input, isValid) {
        let feedback = input.parentNode.querySelector('.validation-feedback');
        if (!feedback) {
            feedback = document.createElement('div');
            feedback.className = 'validation-feedback';
            input.parentNode.appendChild(feedback);
        }

        feedback.className = `validation-feedback ${isValid ? 'valid' : 'invalid'}`;
        feedback.textContent = isValid ? 'Looks good!' : input.validationMessage;
        feedback.style.display = 'block';
    }

    hideValidationFeedback(input) {
        const feedback = input.parentNode.querySelector('.validation-feedback');
        if (feedback) {
            feedback.style.display = 'none';
        }
    }

    setupCharacterCounter(textarea) {
        const maxLength = parseInt(textarea.getAttribute('maxlength'));
        const counter = document.createElement('div');
        counter.className = 'character-counter';
        textarea.parentNode.appendChild(counter);

        const updateCounter = () => {
            const remaining = maxLength - textarea.value.length;
            counter.textContent = `${remaining} characters remaining`;
            counter.className = `character-counter ${remaining < 100 ? 'warning' : ''}`;
        };

        textarea.addEventListener('input', updateCounter);
        updateCounter();
    }

    enhanceDatePicker(input) {
        // Add calendar icon
        const wrapper = document.createElement('div');
        wrapper.className = 'date-picker-wrapper';
        input.parentNode.insertBefore(wrapper, input);
        wrapper.appendChild(input);

        const icon = document.createElement('i');
        icon.className = 'fas fa-calendar-alt date-picker-icon';
        wrapper.appendChild(icon);

        icon.addEventListener('click', () => input.showPicker?.());
    }

    // ===== SMART ALERTS =====
    initAlerts() {
        // Auto-hide alerts with smooth animation
        document.querySelectorAll('.modern-alert').forEach(alert => {
            this.setupAutoHideAlert(alert);
        });
    }

    setupAutoHideAlert(alert) {
        const autoHideDelay = alert.dataset.autoHide || 5000;

        // Add close button if not present
        if (!alert.querySelector('.btn-close')) {
            const closeBtn = document.createElement('button');
            closeBtn.className = 'btn-close';
            closeBtn.innerHTML = '&times;';
            alert.appendChild(closeBtn);

            closeBtn.addEventListener('click', () => this.hideAlert(alert));
        }

        // Auto-hide
        setTimeout(() => this.hideAlert(alert), autoHideDelay);
    }

    hideAlert(alert) {
        alert.style.transform = 'translateX(100%)';
        alert.style.opacity = '0';
        setTimeout(() => alert.remove(), 300);
    }

    // ===== MODERN TOOLTIPS =====
    initTooltips() {
        document.querySelectorAll('[data-tooltip]').forEach(element => {
            this.createTooltip(element);
        });
    }

    createTooltip(element) {
        const tooltip = document.createElement('div');
        tooltip.className = 'modern-tooltip';
        tooltip.textContent = element.dataset.tooltip;
        document.body.appendChild(tooltip);

        element.addEventListener('mouseenter', (e) => {
            const rect = e.target.getBoundingClientRect();
            tooltip.style.left = `${rect.left + rect.width / 2}px`;
            tooltip.style.top = `${rect.top - 10}px`;
            tooltip.classList.add('show');
        });

        element.addEventListener('mouseleave', () => {
            tooltip.classList.remove('show');
        });
    }

    // ===== ANIMATED COUNTERS =====
    initCounters() {
        const counters = document.querySelectorAll('.stats-card-value');
        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    this.animateCounter(entry.target);
                }
            });
        });

        counters.forEach(counter => observer.observe(counter));
    }

    animateCounter(element) {
        const target = parseInt(element.textContent);
        const duration = 1000;
        const step = target / (duration / 16);
        let current = 0;

        const updateCounter = () => {
            current += step;
            if (current < target) {
                element.textContent = Math.floor(current);
                requestAnimationFrame(updateCounter);
            } else {
                element.textContent = target;
            }
        };

        updateCounter();
    }

    // ===== SEARCH AND FILTER =====
    initSearchFilters() {
        // Real-time search
        const searchInputs = document.querySelectorAll('[data-search]');
        searchInputs.forEach(input => {
            let timeout;
            input.addEventListener('input', (e) => {
                clearTimeout(timeout);
                timeout = setTimeout(() => {
                    this.performSearch(e.target);
                }, 300);
            });
        });

        // Filter buttons
        document.querySelectorAll('[data-filter]').forEach(button => {
            button.addEventListener('click', this.handleFilter.bind(this));
        });
    }

    performSearch(input) {
        const query = input.value.toLowerCase();
        const target = document.querySelector(input.dataset.search);
        const items = target.querySelectorAll('[data-searchable]');

        items.forEach(item => {
            const text = item.textContent.toLowerCase();
            const match = text.includes(query);

            item.style.display = match ? '' : 'none';
            item.style.opacity = match ? '1' : '0';
        });

        // Show "no results" message
        this.toggleNoResults(target, query, items);
    }

    toggleNoResults(container, query, items) {
        const visibleItems = Array.from(items).filter(item =>
            item.style.display !== 'none'
        );

        let noResultsMsg = container.querySelector('.no-results');

        if (visibleItems.length === 0 && query) {
            if (!noResultsMsg) {
                noResultsMsg = document.createElement('div');
                noResultsMsg.className = 'no-results text-center py-4';
                noResultsMsg.innerHTML = `
                    <i class="fas fa-search fa-3x text-muted mb-3"></i>
                    <h5>No results found</h5>
                    <p class="text-muted">Try adjusting your search terms</p>
                `;
                container.appendChild(noResultsMsg);
            }
            noResultsMsg.style.display = 'block';
        } else if (noResultsMsg) {
            noResultsMsg.style.display = 'none';
        }
    }

    handleFilter(e) {
        const button = e.currentTarget;
        const filterValue = button.dataset.filter;
        const target = document.querySelector(button.dataset.target);
        const items = target.querySelectorAll('[data-filter-item]');

        // Update active button
        document.querySelectorAll('[data-filter]').forEach(btn =>
            btn.classList.remove('active'));
        button.classList.add('active');

        // Filter items
        items.forEach(item => {
            const itemCategories = item.dataset.filterItem.split(' ');
            const match = filterValue === 'all' || itemCategories.includes(filterValue);

            if (match) {
                item.style.display = '';
                item.classList.add('animate-fadeInUp');
            } else {
                item.style.display = 'none';
            }
        });
    }

    // ===== MOBILE OPTIMIZATIONS =====
    initMobileOptimizations() {
        if (window.innerWidth <= 768) {
            this.setupMobileNavigation();
            this.setupSwipeGestures();
            this.optimizeForTouch();
        }
    }

    setupMobileNavigation() {
        // Add mobile-friendly navigation toggles
        const navToggles = document.querySelectorAll('.mobile-nav-toggle');
        navToggles.forEach(toggle => {
            toggle.addEventListener('click', this.toggleMobileNav.bind(this));
        });
    }

    setupSwipeGestures() {
        let startX, startY, distX, distY;
        const threshold = 100;

        document.addEventListener('touchstart', (e) => {
            startX = e.touches[0].clientX;
            startY = e.touches[0].clientY;
        });

        document.addEventListener('touchend', (e) => {
            distX = e.changedTouches[0].clientX - startX;
            distY = e.changedTouches[0].clientY - startY;

            if (Math.abs(distX) > Math.abs(distY) && Math.abs(distX) > threshold) {
                if (distX > 0) {
                    this.handleSwipeRight();
                } else {
                    this.handleSwipeLeft();
                }
            }
        });
    }

    optimizeForTouch() {
        // Increase touch targets
        document.querySelectorAll('.btn, .card').forEach(element => {
            element.style.minHeight = '44px';
            element.style.minWidth = '44px';
        });
    }

    // ===== UTILITY METHODS =====
    toggleMobileNav() {
        const nav = document.querySelector('.mobile-nav');
        nav.classList.toggle('open');
    }

    handleSwipeRight() {
        // Handle swipe right gesture
        const sidebar = document.querySelector('.sidebar');
        if (sidebar) sidebar.classList.add('open');
    }

    handleSwipeLeft() {
        // Handle swipe left gesture
        const sidebar = document.querySelector('.sidebar');
        if (sidebar) sidebar.classList.remove('open');
    }

    // ===== PROGRESSIVE LOADING =====
    initProgressiveLoading() {
        const loadingPlaceholders = document.querySelectorAll('.loading-skeleton');

        // Simulate content loading
        loadingPlaceholders.forEach((placeholder, index) => {
            setTimeout(() => {
                placeholder.classList.add('loaded');
                setTimeout(() => placeholder.remove(), 300);
            }, index * 200 + 1000);
        });
    }

    // ===== THEME MANAGEMENT =====
    initThemeToggle() {
        const themeToggle = document.querySelector('.theme-toggle');
        if (themeToggle) {
            themeToggle.addEventListener('click', this.toggleTheme.bind(this));
            this.setInitialTheme();
        }
    }

    toggleTheme() {
        const currentTheme = document.documentElement.getAttribute('data-theme');
        const newTheme = currentTheme === 'dark' ? 'light' : 'dark';

        document.documentElement.setAttribute('data-theme', newTheme);
        localStorage.setItem('theme', newTheme);

        // Animate theme transition
        document.body.style.transition = 'all 0.3s ease';
        setTimeout(() => {
            document.body.style.transition = '';
        }, 300);
    }

    setInitialTheme() {
        const savedTheme = localStorage.getItem('theme') || 'light';
        document.documentElement.setAttribute('data-theme', savedTheme);
    }
}

// ===== GLOBAL FUNCTIONS FOR EXISTING FUNCTIONALITY =====
window.modernNGO = new ModernNGOUI();

// Existing functions with modern enhancements
window.deleteOpportunity = function (id, title) {
    const modal = document.getElementById('deleteModal');
    if (modal) {
        document.getElementById('opportunityTitle').textContent = title;
        document.getElementById('deleteForm').action = `/NGO/DeleteOpportunity/${id}`;

        // Add modern styling to modal
        modal.classList.add('modern-modal');

        // Show modal with animation
        const bootstrapModal = new bootstrap.Modal(modal);
        bootstrapModal.show();

        // Add entrance animation
        modal.addEventListener('shown.bs.modal', () => {
            modal.querySelector('.modal-dialog').classList.add('animate-fadeInUp');
        });
    }
};

window.changeStatus = function (id, newStatus) {
    // Enhanced confirmation with modern styling
    const confirmModal = this.createConfirmModal(
        'Change Status',
        `Are you sure you want to change this opportunity status to ${newStatus}?`,
        'warning'
    );

    confirmModal.onConfirm = () => {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/NGO/ChangeOpportunityStatus';

        // Add anti-forgery token
        const tokenInput = document.createElement('input');
        tokenInput.type = 'hidden';
        tokenInput.name = '__RequestVerificationToken';
        tokenInput.value = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

        // Add opportunity ID
        const idInput = document.createElement('input');
        idInput.type = 'hidden';
        idInput.name = 'id';
        idInput.value = id;

        // Add status
        const statusInput = document.createElement('input');
        statusInput.type = 'hidden';
        statusInput.name = 'status';
        statusInput.value = newStatus;

        form.appendChild(tokenInput);
        form.appendChild(idInput);
        form.appendChild(statusInput);
        document.body.appendChild(form);
        form.submit();
    };
};

window.updateApplicationStatus = function (applicationId, status, opportunityId) {
    const action = status.toLowerCase();
    const confirmModal = this.createConfirmModal(
        `${action.charAt(0).toUpperCase() + action.slice(1)} Application`,
        `Are you sure you want to ${action} this application?`,
        status === 'Approved' ? 'success' : 'danger'
    );

    confirmModal.onConfirm = () => {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/NGO/UpdateApplicationStatus';

        const tokenInput = document.createElement('input');
        tokenInput.type = 'hidden';
        tokenInput.name = '__RequestVerificationToken';
        tokenInput.value = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

        const appIdInput = document.createElement('input');
        appIdInput.type = 'hidden';
        appIdInput.name = 'applicationId';
        appIdInput.value = applicationId;

        const statusInput = document.createElement('input');
        statusInput.type = 'hidden';
        statusInput.name = 'status';
        statusInput.value = status;

        const oppIdInput = document.createElement('input');
        oppIdInput.type = 'hidden';
        oppIdInput.name = 'opportunityId';
        oppIdInput.value = opportunityId;

        form.appendChild(tokenInput);
        form.appendChild(appIdInput);
        form.appendChild(statusInput);
        form.appendChild(oppIdInput);
        document.body.appendChild(form);
        form.submit();
    };
};

window.verifyHours = function (hourId, verify) {
    const action = verify ? "verify" : "unverify";
    const confirmModal = this.createConfirmModal(
        `${action.charAt(0).toUpperCase() + action.slice(1)} Hours`,
        `Are you sure you want to ${action} these volunteer hours?`,
        verify ? 'success' : 'warning'
    );

    confirmModal.onConfirm = () => {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/NGO/VerifyVolunteerHours';

        const tokenInput = document.createElement('input');
        tokenInput.type = 'hidden';
        tokenInput.name = '__RequestVerificationToken';
        tokenInput.value = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

        const hourIdInput = document.createElement('input');
        hourIdInput.type = 'hidden';
        hourIdInput.name = 'hourId';
        hourIdInput.value = hourId;

        const verifyInput = document.createElement('input');
        verifyInput.type = 'hidden';
        verifyInput.name = 'verify';
        verifyInput.value = verify;

        form.appendChild(tokenInput);
        form.appendChild(hourIdInput);
        form.appendChild(verifyInput);
        document.body.appendChild(form);
        form.submit();
    };
};

// Modern confirmation modal creator
window.createConfirmModal = function (title, message, type = 'primary') {
    const modal = document.createElement('div');
    modal.className = 'modal fade modern-modal';
    modal.innerHTML = `
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header bg-${type} text-white">
                    <h5 class="modal-title">${title}</h5>
                </div>
                <div class="modal-body">
                    <p class="mb-0">${message}</p>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-modern btn-modern-outline" data-bs-dismiss="modal">Cancel</button>
                    <button type="button" class="btn btn-modern btn-modern-${type}" id="confirmBtn">Confirm</button>
                </div>
            </div>
        </div>
    `;

    document.body.appendChild(modal);
    const bootstrapModal = new bootstrap.Modal(modal);
    bootstrapModal.show();

    modal.addEventListener('hidden.bs.modal', () => {
        modal.remove();
    });

    const confirmBtn = modal.querySelector('#confirmBtn');
    const modalObj = {
        onConfirm: () => { }
    };

    confirmBtn.addEventListener('click', () => {
        modalObj.onConfirm();
        bootstrapModal.hide();
    });

    return modalObj;
};

// Enhanced filter functions
window.filterHours = function (filter) {
    const rows = document.querySelectorAll('.hour-row');
    const filterBtns = document.querySelectorAll('[data-filter]');

    // Update active button with modern styling
    filterBtns.forEach(btn => {
        btn.classList.remove('active');
        if (btn.getAttribute('onclick')?.includes(filter)) {
            btn.classList.add('active');
        }
    });

    // Filter rows with animation
    rows.forEach((row, index) => {
        const rowFilter = row.getAttribute('data-filter');
        const shouldShow = filter === 'all' || rowFilter === filter;

        if (shouldShow) {
            setTimeout(() => {
                row.style.display = '';
                row.classList.add('animate-fadeInUp');
            }, index * 50);
        } else {
            row.style.display = 'none';
            row.classList.remove('animate-fadeInUp');
        }
    });
};

// Initialize everything when DOM is ready
document.addEventListener('DOMContentLoaded', () => {
    // Add CSS animations
    const style = document.createElement('style');
    style.textContent = `
        @keyframes ripple {
            to {
                transform: scale(4);
                opacity: 0;
            }
        }
        
        .modern-tooltip {
            position: absolute;
            background: rgba(0, 0, 0, 0.8);
            color: white;
            padding: 0.5rem 1rem;
            border-radius: 6px;
            font-size: 0.875rem;
            pointer-events: none;
            opacity: 0;
            transform: translateX(-50%) translateY(-100%);
            transition: opacity 0.3s ease;
            z-index: 1000;
        }
        
        .modern-tooltip.show {
            opacity: 1;
        }
        
        .modern-tooltip::after {
            content: '';
            position: absolute;
            top: 100%;
            left: 50%;
            margin-left: -5px;
            border-width: 5px;
            border-style: solid;
            border-color: rgba(0, 0, 0, 0.8) transparent transparent transparent;
        }
        
        .character-counter {
            text-align: right;
            font-size: 0.75rem;
            color: #6b7280;
            margin-top: 0.25rem;
        }
        
        .character-counter.warning {
            color: #f59e0b;
            font-weight: 600;
        }
        
        .validation-feedback {
            font-size: 0.875rem;
            margin-top: 0.25rem;
            padding: 0.5rem;
            border-radius: 6px;
        }
        
        .validation-feedback.valid {
            color: #059669;
            background: #d1fae5;
        }
        
        .validation-feedback.invalid {
            color: #dc2626;
            background: #fee2e2;
        }
        
        .modern-form-floating {
            position: relative;
        }
        
        .modern-form-floating-label {
            position: absolute;
            left: 1rem;
            top: 1rem;
            color: #9ca3af;
            font-size: 1rem;
            transition: all 0.2s ease;
            pointer-events: none;
            background: white;
            padding: 0 0.25rem;
        }
        
        .modern-form-floating.focused .modern-form-floating-label {
            top: -0.5rem;
            left: 0.75rem;
            font-size: 0.75rem;
            color: #3b82f6;
            font-weight: 600;
        }
        
        .date-picker-wrapper {
            position: relative;
        }
        
        .date-picker-icon {
            position: absolute;
            right: 1rem;
            top: 50%;
            transform: translateY(-50%);
            color: #9ca3af;
            cursor: pointer;
            transition: color 0.2s ease;
        }
        
        .date-picker-icon:hover {
            color: #3b82f6;
        }
    `;
    document.head.appendChild(style);
});