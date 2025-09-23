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

// MAIN NAVIGATION FUNCTIONS (THESE WERE MISSING!)
function nextStep() {
    const currentStepContent = document.querySelector(`.step-content[data-step="${currentStep}"]`);

    // Validate current step before proceeding
    if (!validateCurrentStep()) {
        return;
    }

    if (currentStep < totalSteps) {
        // Hide current step
        currentStepContent.classList.remove('active');
        currentStepContent.style.display = 'none';

        // Move to next step
        currentStep++;

        // Show next step
        const nextStepContent = document.querySelector(`.step-content[data-step="${currentStep}"]`);
        nextStepContent.classList.add('active');
        nextStepContent.style.display = 'block';

        // Update UI elements
        updateProgress();
        updateStepIndicators();
        updateNavigationButtons();
        updateSummary();

        // Add animation
        nextStepContent.classList.add('animate__animated', 'animate__fadeInRight');
        setTimeout(() => {
            nextStepContent.classList.remove('animate__animated', 'animate__fadeInRight');
        }, 500);
    }
}

function previousStep() {
    if (currentStep > 1) {
        // Hide current step
        const currentStepContent = document.querySelector(`.step-content[data-step="${currentStep}"]`);
        currentStepContent.classList.remove('active');
        currentStepContent.style.display = 'none';

        // Move to previous step
        currentStep--;

        // Show previous step
        const prevStepContent = document.querySelector(`.step-content[data-step="${currentStep}"]`);
        prevStepContent.classList.add('active');
        prevStepContent.style.display = 'block';

        // Update UI elements
        updateProgress();
        updateStepIndicators();
        updateNavigationButtons();

        // Add animation
        prevStepContent.classList.add('animate__animated', 'animate__fadeInLeft');
        setTimeout(() => {
            prevStepContent.classList.remove('animate__animated', 'animate__fadeInLeft');
        }, 500);
    }
}

function validateCurrentStep() {
    const currentStepContent = document.querySelector(`.step-content[data-step="${currentStep}"]`);
    const inputs = currentStepContent.querySelectorAll('input[required], textarea[required], select[required]');
    let isValid = true;

    inputs.forEach(input => {
        if (!validateField(input)) {
            isValid = false;
        }
    });

    if (!isValid) {
        showNotification('Please fill in all required fields before proceeding.', 'error');
    }

    return isValid;
}

function updateProgress() {
    const progressFill = document.querySelector('.progress-fill');
    const progressText = document.querySelector('.progress-text');

    if (progressFill) {
        const percentage = ((currentStep - 1) / (totalSteps - 1)) * 100;
        progressFill.style.width = `${percentage}%`;
    }

    if (progressText) {
        progressText.textContent = `Step ${currentStep} of ${totalSteps}`;
    }
}

function updateStepIndicators() {
    const stepIndicators = document.querySelectorAll('.form-steps .step');

    stepIndicators.forEach((step, index) => {
        const stepNumber = index + 1;
        step.classList.remove('active', 'completed');

        if (stepNumber < currentStep) {
            step.classList.add('completed');
        } else if (stepNumber === currentStep) {
            step.classList.add('active');
        }
    });
}

function updateNavigationButtons() {
    const prevBtn = document.getElementById('prevBtn');
    const nextBtn = document.getElementById('nextBtn');
    const submitBtn = document.getElementById('submitBtn');

    if (prevBtn) {
        prevBtn.style.display = currentStep > 1 ? 'flex' : 'none';
    }

    if (nextBtn && submitBtn) {
        if (currentStep === totalSteps) {
            nextBtn.style.display = 'none';
            submitBtn.style.display = 'flex';
        } else {
            nextBtn.style.display = 'flex';
            submitBtn.style.display = 'none';
        }
    }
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
}

function updateDurationPreview() {
    const startInput = document.getElementById('StartDate');
    const endInput = document.getElementById('EndDate');
    const durationElement = document.getElementById('duration-preview');

    if (startInput && endInput && durationElement) {
        const startDate = new Date(startInput.value);
        const endDate = new Date(endInput.value);

        if (startInput.value && endInput.value && startDate < endDate) {
            const timeDiff = endDate.getTime() - startDate.getTime();
            const daysDiff = Math.ceil(timeDiff / (1000 * 3600 * 24));

            durationElement.textContent = daysDiff === 1 ? '1 day' : `${daysDiff} days`;
            durationElement.style.display = 'block';
        } else {
            durationElement.style.display = 'none';
        }
    }
}

// Character Counters
function initializeCharCounters() {
    const textareas = document.querySelectorAll('textarea[data-max-length]');

    textareas.forEach(textarea => {
        const maxLength = parseInt(textarea.getAttribute('data-max-length'));
        const counterId = textarea.id + '-counter';
        const counterElement = document.getElementById(counterId);

        if (counterElement) {
            const updateCounter = () => {
                const currentLength = textarea.value.length;
                counterElement.textContent = `${currentLength}/${maxLength}`;

                if (currentLength > maxLength * 0.9) {
                    counterElement.style.color = 'var(--warning-color)';
                } else if (currentLength >= maxLength) {
                    counterElement.style.color = 'var(--danger-color)';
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

        case 'EndDate':
            if (value) {
                const startDate = document.getElementById('StartDate').value;
                if (startDate && new Date(value) <= new Date(startDate)) {
                    isValid = false;
                    errorMessage = 'End date must be after start date';
                }
            }
            break;

        case 'MaxVolunteers':
            if (value && parseInt(value) < 1) {
                isValid = false;
                errorMessage = 'Must need at least 1 volunteer';
            }
            break;
    }

    // Update error display
    if (isValid) {
        clearFieldError(field);
    } else {
        showFieldError(field, errorMessage);
    }

    return isValid;
}

function clearFieldError(field) {
    const errorElement = document.getElementById(`${field.name}-error`);
    if (errorElement) {
        errorElement.textContent = '';
        errorElement.style.display = 'none';
    }
    field.classList.remove('is-invalid');
}

function showFieldError(field, message) {
    const errorElement = document.getElementById(`${field.name}-error`);
    if (errorElement) {
        errorElement.textContent = message;
        errorElement.style.display = 'block';
    }
    field.classList.add('is-invalid');
}

function getFieldLabel(fieldName) {
    const field = document.querySelector(`[name="${fieldName}"]`);
    const label = document.querySelector(`label[for="${fieldName}"]`);
    return label ? label.textContent.replace('*', '').trim() : fieldName;
}

// Real-time Updates
function initializeRealTimeUpdates() {
    const form = document.getElementById('opportunityForm');
    if (!form) return;

    const inputs = form.querySelectorAll('input, textarea, select');
    inputs.forEach(input => {
        input.addEventListener('input', updateSummary);
        input.addEventListener('change', updateSummary);
    });
}

function updateSummary() {
    const title = document.getElementById('Title')?.value || 'Untitled Opportunity';
    const location = document.getElementById('Location')?.value || 'Location TBD';
    const startDate = document.getElementById('StartDate')?.value;
    const endDate = document.getElementById('EndDate')?.value;
    const maxVolunteers = document.getElementById('MaxVolunteers')?.value || '1';

    // Update summary elements
    const summaryTitle = document.getElementById('summaryTitle');
    const summaryLocation = document.getElementById('summaryLocation');
    const summaryDates = document.getElementById('summaryDates');
    const summaryVolunteers = document.getElementById('summaryVolunteers');

    if (summaryTitle) summaryTitle.textContent = title;
    if (summaryLocation) summaryLocation.textContent = location;

    if (summaryDates) {
        if (startDate && endDate) {
            const start = new Date(startDate).toLocaleDateString();
            const end = new Date(endDate).toLocaleDateString();
            summaryDates.textContent = `${start} - ${end}`;
        } else if (startDate) {
            summaryDates.textContent = `From ${new Date(startDate).toLocaleDateString()}`;
        } else {
            summaryDates.textContent = 'Dates will appear here';
        }
    }

    if (summaryVolunteers) {
        const count = parseInt(maxVolunteers) || 1;
        summaryVolunteers.textContent = `${count} volunteer${count !== 1 ? 's' : ''} needed`;
    }
}

// Number Adjusters
function initializeNumberAdjusters() {
    const numberInputs = document.querySelectorAll('.number-adjuster-group');

    numberInputs.forEach(group => {
        const input = group.querySelector('input[type="number"]');
        const decreaseBtn = group.querySelector('.number-decrease');
        const increaseBtn = group.querySelector('.number-increase');

        if (decreaseBtn) {
            decreaseBtn.addEventListener('click', () => {
                const currentValue = parseInt(input.value) || 0;
                const min = parseInt(input.getAttribute('min')) || 0;
                if (currentValue > min) {
                    input.value = currentValue - 1;
                    input.dispatchEvent(new Event('input'));
                }
            });
        }

        if (increaseBtn) {
            increaseBtn.addEventListener('click', () => {
                const currentValue = parseInt(input.value) || 0;
                const max = parseInt(input.getAttribute('max')) || 999;
                if (currentValue < max) {
                    input.value = currentValue + 1;
                    input.dispatchEvent(new Event('input'));
                }
            });
        }
    });
}

// Form Submission
function initializeFormSubmission() {
    const form = document.getElementById('opportunityForm');
    if (!form) return;

    form.addEventListener('submit', function (e) {
        e.preventDefault();

        // Final validation
        if (!validateAllFields()) {
            showNotification('Please fix all errors before submitting.', 'error');
            return;
        }

        // Show loading state
        const submitBtn = document.getElementById('submitBtn');
        if (submitBtn) {
            const originalText = submitBtn.innerHTML;
            submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Creating...';
            submitBtn.disabled = true;

            setTimeout(() => {
                form.submit();
            }, 500);
        }
    });
}

function validateAllFields() {
    const form = document.getElementById('opportunityForm');
    const inputs = form.querySelectorAll('input[required], textarea[required], select[required]');
    let isValid = true;

    inputs.forEach(input => {
        if (!validateField(input)) {
            isValid = false;
        }
    });

    return isValid;
}

// Draft Management
function saveDraft() {
    const form = document.getElementById('opportunityForm');
    const formData = new FormData(form);
    const draftData = {};

    for (let [key, value] of formData.entries()) {
        draftData[key] = value;
    }

    localStorage.setItem('opportunityDraft', JSON.stringify(draftData));
    showNotification('Draft saved successfully!', 'success');
}

function loadDraft() {
    const draftData = localStorage.getItem('opportunityDraft');
    if (!draftData) return;

    try {
        const draft = JSON.parse(draftData);
        Object.keys(draft).forEach(key => {
            const element = document.getElementById(key) || document.querySelector(`[name="${key}"]`);
            if (element) {
                element.value = draft[key];
            }
        });

        updateSummary();
        showNotification('Draft loaded', 'info');
    } catch (e) {
        console.warn('Could not load draft:', e);
    }
}

// Utility Functions
function autoHideAlerts() {
    const alerts = document.querySelectorAll('.alert-modern');
    alerts.forEach(alert => {
        setTimeout(() => {
            if (alert.parentElement) {
                alert.style.opacity = '0';
                alert.style.transform = 'translateY(-20px)';
                setTimeout(() => alert.remove(), 300);
            }
        }, 5000);
    });
}

function showNotification(message, type = 'info') {
    const notification = document.createElement('div');
    notification.className = `alert-modern ${type} animate__animated animate__fadeInDown`;
    notification.innerHTML = `
        <div class="alert-icon">
            <i class="fas fa-${type === 'error' ? 'exclamation-triangle' : type === 'success' ? 'check-circle' : 'info-circle'}"></i>
        </div>
        <div class="alert-content">
            <p>${message}</p>
        </div>
        <button class="alert-dismiss" onclick="this.parentElement.remove()">
            <i class="fas fa-times"></i>
        </button>
    `;

    document.querySelector('.form-container').insertBefore(notification, document.querySelector('.form-card'));

    setTimeout(() => {
        if (notification.parentElement) {
            notification.remove();
        }
    }, 4000);
}