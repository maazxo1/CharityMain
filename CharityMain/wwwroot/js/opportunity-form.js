// Professional Opportunity Form JavaScript
let currentStep = 1;
const totalSteps = 3;
let formData = {};

document.addEventListener('DOMContentLoaded', function () {
    initializeForm();
});

function initializeForm() {
    // Set default dates
    setDefaultDates();

    // Initialize character counters
    initializeCharCounters();

    // Initialize form validation
    initializeValidation();

    // Initialize real-time updates
    initializeRealTimeUpdates();

    // Initialize number adjusters
    initializeNumberAdjusters();

    // Auto-hide alerts
    autoHideAlerts();

    // Initialize form submission
    initializeFormSubmission();

    // Load draft if exists
    loadDraft();

    // Update progress
    updateProgress();
}

// Date Management
function setDefaultDates() {
    const today = new Date();
    const startDate = new Date(today.getTime() + 7 * 24 * 60 * 60 * 1000); // 7 days from now
    const endDate = new Date(today.getTime() + 30 * 24 * 60 * 60 * 1000); // 30 days from now

    const startInput = document.getElementById('StartDate');
    const endInput = document.getElementById('EndDate');

    if (startInput && !startInput.value) {
        startInput.value = startDate.toISOString().split('T')[0];
        startInput.setAttribute('min', today.toISOString().split('T')[0]);
    }

    if (endInput && !endInput.value) {
        endInput.value = endDate.toISOString().split('T')[0];
    }

    // Add event listeners for date changes
    if (startInput) {
        startInput.addEventListener('change', function () {
            if (endInput) {
                endInput.setAttribute('min', this.value);
                if (endInput.value && endInput.value <= this.value) {
                    endInput.value = '';
                }
            }
            updateDurationPreview();
            updateSummary();
        });
    }

    if (endInput) {
        endInput.addEventListener('change', function () {
            updateDurationPreview();
            updateSummary();
        });
    }

    // Initial duration update
    updateDurationPreview();
}

function updateDurationPreview() {
    const startDate = document.getElementById('StartDate')?.value;
    const endDate = document.getElementById('EndDate')?.value;
    const durationText = document.getElementById('durationText');

    if (!durationText) return;

    if (startDate && endDate) {
        const start = new Date(startDate);
        const end = new Date(endDate);
        const diffTime = Math.abs(end - start);
        const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

        if (diffDays === 0) {
            durationText.textContent = 'Same day event';
        } else if (diffDays === 1) {
            durationText.textContent = '1 day duration';
        } else {
            durationText.textContent = `${diffDays} days duration`;
        }

        durationText.style.color = 'var(--success-color)';
    } else {
        durationText.textContent = 'Select dates to see duration';
        durationText.style.color = 'var(--gray-500)';
    }
}

// Character Counters
function initializeCharCounters() {
    const textareas = document.querySelectorAll('textarea[maxlength]');

    textareas.forEach(textarea => {
        const maxLength = parseInt(textarea.getAttribute('maxlength'));
        const counterElement = textarea.parentNode.querySelector('.char-count');

        if (counterElement) {
            const updateCounter = () => {
                const currentLength = textarea.value.length;
                counterElement.textContent = `${currentLength}/${maxLength}`;

                // Color coding
                const percentage = (currentLength / maxLength) * 100;
                if (percentage >= 90) {
                    counterElement.style.color = 'var(--danger-color)';
                } else if (percentage >= 75) {
                    counterElement.style.color = 'var(--warning-color)';
                } else {
                    counterElement.style.color = 'var(--gray-400)';
                }
            };

            textarea.addEventListener('input', updateCounter);
            updateCounter(); // Initial count
        }
    });
}

// Form Validation
function initializeValidation() {
    const form = document.getElementById('opportunityForm');
    if (!form) return;

    // Real-time validation
    const inputs = form.querySelectorAll('input, textarea, select');
    inputs.forEach(input => {
        input.addEventListener('blur', () => validateField(input));
        input.addEventListener('input', () => clearFieldError(input));
    });
}

function validateField(field) {
    const value = field.value.trim();
    const fieldName = field.name;
    const errorElement = document.getElementById(`${fieldName}-error`);

    if (!errorElement) return true;

    let isValid = true;
    let errorMessage = '';

    // Required field validation
    if (field.hasAttribute('required') && !value) {
        isValid = false;
        errorMessage = `${getFieldLabel(fieldName)} is required`;
    }

    // Specific field validations
    switch (fieldName) {
        case 'Title':
            if (value && value.length < 3) {
                isValid = false;
                errorMessage = 'Title must be at least 3 characters long';
            }
            break;

        case 'Description':
            if (value && value.length < 10) {
                isValid = false;
                errorMessage = 'Description must be at least 10 characters long';
            }
            break;

        case 'StartDate':
            if (value) {
                const selectedDate = new Date(value);
                const today = new Date();
                today.setHours(0, 0, 0, 0);

                if (selectedDate < today) {
                    isValid = false;
                    errorMessage = 'Start date cannot be in the past';
                }
            }
            break;