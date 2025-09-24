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
    updateStepIndicators();
    updateNavigationButtons();
}

// MAIN NAVIGATION FUNCTIONS
function nextStep() {
    if (currentStep < totalSteps) {
        if (validateCurrentStep()) {
            saveStepData();
            currentStep++;
            showStep(currentStep);
            updateProgress();
            updateStepIndicators();
            updateNavigationButtons();
        }
    }
}

function previousStep() {
    if (currentStep > 1) {
        saveStepData();
        currentStep--;
        showStep(currentStep);
        updateProgress();
        updateStepIndicators();
        updateNavigationButtons();
    }
}

function showStep(step) {
    // Hide all step contents
    document.querySelectorAll('.step-content').forEach(content => {
        content.classList.remove('active');
    });

    // Show current step content
    const currentContent = document.querySelector(`[data-step="${step}"]`);
    if (currentContent) {
        currentContent.classList.add('active');

        // Add animation
        currentContent.style.opacity = '0';
        currentContent.style.transform = 'translateX(20px)';

        setTimeout(() => {
            currentContent.style.transition = 'opacity 0.3s ease, transform 0.3s ease';
            currentContent.style.opacity = '1';
            currentContent.style.transform = 'translateX(0)';
        }, 50);
    }
}

function validateCurrentStep() {
    const currentStepElement = document.querySelector(`[data-step="${currentStep}"].active`);
    if (!currentStepElement) return true;

    const requiredFields = currentStepElement.querySelectorAll('[required]');
    let isValid = true;

    requiredFields.forEach(field => {
        if (!validateField(field)) {
            isValid = false;
        }
    });

    // Additional step-specific validation
    if (currentStep === 2) {
        const startDate = document.getElementById('StartDate');
        const endDate = document.getElementById('EndDate');

        if (startDate.value && endDate.value) {
            const start = new Date(startDate.value);
            const end = new Date(endDate.value);

            if (end <= start) {
                showFieldError('EndDate', 'End date must be after start date');
                isValid = false;
            }
        }
    }

    return isValid;
}

function saveStepData() {
    const currentStepElement = document.querySelector(`[data-step="${currentStep}"].active`);
    if (!currentStepElement) return;

    const inputs = currentStepElement.querySelectorAll('input, textarea, select');
    inputs.forEach(input => {
        if (input.type === 'checkbox') {
            formData[input.name] = input.checked;
        } else {
            formData[input.name] = input.value;
        }
    });

    // Save to localStorage as draft
    localStorage.setItem('opportunityDraft', JSON.stringify(formData));
}

function loadDraft() {
    const draft = localStorage.getItem('opportunityDraft');
    if (draft) {
        try {
            formData = JSON.parse(draft);

            // Populate form fields
            Object.keys(formData).forEach(key => {
                const field = document.querySelector(`[name="${key}"]`);
                if (field) {
                    if (field.type === 'checkbox') {
                        field.checked = formData[key];
                    } else {
                        field.value = formData[key];
                    }
                }
            });

            // Update character counters
            initializeCharCounters();

            // Update real-time previews
            updateAllPreviews();
        } catch (e) {
            console.log('Error loading draft:', e);
        }
    }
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

    if (nextBtn) {
        nextBtn.style.display = currentStep < totalSteps ? 'flex' : 'none';
    }

    if (submitBtn) {
        submitBtn.style.display = currentStep === totalSteps ? 'flex' : 'none';
    }
}

// Set default dates
function setDefaultDates() {
    const startDateInput = document.getElementById('StartDate');
    const endDateInput = document.getElementById('EndDate');

    if (startDateInput && !startDateInput.value) {
        const nextWeek = new Date();
        nextWeek.setDate(nextWeek.getDate() + 7);
        startDateInput.value = nextWeek.toISOString().split('T')[0];
    }

    if (endDateInput && !endDateInput.value) {
        const nextMonth = new Date();
        nextMonth.setMonth(nextMonth.getMonth() + 1);
        endDateInput.value = nextMonth.toISOString().split('T')[0];
    }
}

// Initialize real-time updates
function initializeRealTimeUpdates() {
    // Date change handlers
    const startDate = document.getElementById('StartDate');
    const endDate = document.getElementById('EndDate');

    if (startDate) {
        startDate.addEventListener('change', updateDurationPreview);
    }

    if (endDate) {
        endDate.addEventListener('change', updateDurationPreview);
    }

    // Summary updates
    const titleInput = document.getElementById('Title');
    const locationInput = document.getElementById('Location');
    const maxVolunteersInput = document.getElementById('MaxVolunteers');

    if (titleInput) {
        titleInput.addEventListener('input', () => {
            updateSummaryField('summaryTitle', titleInput.value || 'Title will appear here');
        });
    }

    if (locationInput) {
        locationInput.addEventListener('input', () => {
            updateSummaryField('summaryLocation', locationInput.value || 'Location will appear here');
        });
    }

    if (maxVolunteersInput) {
        maxVolunteersInput.addEventListener('input', () => {
            const count = maxVolunteersInput.value || 1;
            const text = count == 1 ? '1 volunteer needed' : `${count} volunteers needed`;
            updateSummaryField('summaryVolunteers', text);
        });
    }

    // Initial summary update
    updateAllPreviews();
}

function updateSummaryField(elementId, value) {
    const element = document.getElementById(elementId);
    if (element) {
        element.textContent = value;
    }
}

function updateAllPreviews() {
    updateDurationPreview();

    const titleInput = document.getElementById('Title');
    const locationInput = document.getElementById('Location');
    const maxVolunteersInput = document.getElementById('MaxVolunteers');

    if (titleInput) updateSummaryField('summaryTitle', titleInput.value || 'Title will appear here');
    if (locationInput) updateSummaryField('summaryLocation', locationInput.value || 'Location will appear here');
    if (maxVolunteersInput) {
        const count = maxVolunteersInput.value || 1;
        const text = count == 1 ? '1 volunteer needed' : `${count} volunteers needed`;
        updateSummaryField('summaryVolunteers', text);
    }
}

function updateDurationPreview() {
    const startDate = document.getElementById('StartDate');
    const endDate = document.getElementById('EndDate');
    const durationElement = document.getElementById('durationPreview');
    const durationText = document.getElementById('durationText');
    const summaryDates = document.getElementById('summaryDates');

    if (startDate && endDate && startDate.value && endDate.value) {
        const start = new Date(startDate.value);
        const end = new Date(endDate.value);
        const diffTime = Math.abs(end - start);
        const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

        if (diffDays >= 0) {
            const durationStr = diffDays === 0 ? 'Same day' :
                diffDays === 1 ? '1 day' : `${diffDays} days`;

            if (durationText) durationText.textContent = durationStr;
            if (durationElement) durationElement.style.display = 'block';

            // Update summary
            const startStr = start.toLocaleDateString();
            const endStr = end.toLocaleDateString();
            const summaryText = startStr === endStr ? startStr : `${startStr} - ${endStr}`;
            if (summaryDates) summaryDates.textContent = summaryText;
        } else {
            if (durationElement) durationElement.style.display = 'none';
        }
    }
}

// Character Counters
function initializeCharCounters() {
    const textareas = document.querySelectorAll('textarea[data-max-length], input[maxlength]');

    textareas.forEach(element => {
        const maxLength = parseInt(element.getAttribute('data-max-length') || element.getAttribute('maxlength'));
        const counterId = element.id + '-counter';
        const counterElement = document.getElementById(counterId);

        if (counterElement && maxLength) {
            const updateCounter = () => {
                const currentLength = element.value.length;
                counterElement.textContent = `${currentLength}/${maxLength}`;

                if (currentLength > maxLength * 0.9) {
                    counterElement.style.color = 'var(--warning-color)';
                } else if (currentLength >= maxLength) {
                    counterElement.style.color = 'var(--danger-color)';
                } else {
                    counterElement.style.color = 'var(--gray-400)';
                }
            };

            element.addEventListener('input', updateCounter);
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

    let isValid = true;
    let errorMessage = '';

    // Required field validation
    if (field.hasAttribute('required') && !value) {
        isValid = false;
        errorMessage = `${getFieldLabel(fieldName)} is required`;
    } else {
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
                    const startDate = document.getElementById('StartDate');
                    if (startDate && startDate.value) {
                        const start = new Date(startDate.value);
                        const end = new Date(value);

                        if (end <= start) {
                            isValid = false;
                            errorMessage = 'End date must be after start date';
                        }
                    }
                }
                break;

            case 'MaxVolunteers':
                const num = parseInt(value);
                if (isNaN(num) || num < 1) {
                    isValid = false;
                    errorMessage = 'At least 1 volunteer is required';
                } else if (num > 100) {
                    isValid = false;
                    errorMessage = 'Maximum 100 volunteers allowed';
                }
                break;
        }
    }

    if (isValid) {
        clearFieldError(field);
    } else {
        showFieldError(fieldName, errorMessage);
    }

    return isValid;
}

function showFieldError(fieldName, message) {
    const errorElement = document.getElementById(`${fieldName}-error`);
    const field = document.querySelector(`[name="${fieldName}"]`);

    if (errorElement) {
        errorElement.textContent = message;
        errorElement.style.display = 'block';
    }

    if (field) {
        field.classList.add('is-invalid');
    }
}

function clearFieldError(field) {
    const fieldName = field.name;
    const errorElement = document.getElementById(`${fieldName}-error`);

    if (errorElement) {
        errorElement.style.display = 'none';
    }

    field.classList.remove('is-invalid');
}

function getFieldLabel(fieldName) {
    const labelMap = {
        'Title': 'Title',
        'Description': 'Description',
        'Location': 'Location',
        'StartDate': 'Start Date',
        'EndDate': 'End Date',
        'MaxVolunteers': 'Volunteers Needed',
        'Category': 'Category'
    };

    return labelMap[fieldName] || fieldName;
}

// Number Adjusters
function initializeNumberAdjusters() {
    const numberInputs = document.querySelectorAll('.number-input');

    numberInputs.forEach(input => {
        input.addEventListener('change', () => {
            const min = parseInt(input.getAttribute('min')) || 1;
            const max = parseInt(input.getAttribute('max')) || 100;
            let value = parseInt(input.value);

            if (isNaN(value) || value < min) {
                input.value = min;
            } else if (value > max) {
                input.value = max;
            }

            // Trigger updates
            input.dispatchEvent(new Event('input'));
        });
    });
}

function adjustNumber(inputId, change) {
    const input = document.getElementById(inputId);
    if (!input) return;

    const min = parseInt(input.getAttribute('min')) || 1;
    const max = parseInt(input.getAttribute('max')) || 100;
    let currentValue = parseInt(input.value) || min;

    const newValue = currentValue + change;

    if (newValue >= min && newValue <= max) {
        input.value = newValue;
        input.dispatchEvent(new Event('input'));
        input.dispatchEvent(new Event('change'));
    }
}

// Auto-hide alerts
function autoHideAlerts() {
    const alerts = document.querySelectorAll('.alert-modern');
    alerts.forEach(alert => {
        setTimeout(() => {
            if (alert && alert.parentNode) {
                alert.style.transition = 'opacity 0.5s ease';
                alert.style.opacity = '0';
                setTimeout(() => {
                    if (alert.parentNode) {
                        alert.remove();
                    }
                }, 500);
            }
        }, 5000);
    });
}

// Form submission
function initializeFormSubmission() {
    const form = document.getElementById('opportunityForm');
    if (!form) return;

    form.addEventListener('submit', function (e) {
        // Validate all steps
        let isValid = true;

        for (let step = 1; step <= totalSteps; step++) {
            const stepElement = document.querySelector(`[data-step="${step}"]`);
            if (stepElement) {
                const requiredFields = stepElement.querySelectorAll('[required]');
                requiredFields.forEach(field => {
                    if (!validateField(field)) {
                        isValid = false;
                    }
                });
            }
        }

        if (!isValid) {
            e.preventDefault();
            showNotification('Please fix all errors before submitting', 'error');

            // Go to first step with error
            for (let step = 1; step <= totalSteps; step++) {
                const stepElement = document.querySelector(`[data-step="${step}"]`);
                if (stepElement && stepElement.querySelector('.is-invalid')) {
                    currentStep = step;
                    showStep(currentStep);
                    updateProgress();
                    updateStepIndicators();
                    updateNavigationButtons();
                    break;
                }
            }
            return;
        }

        // Clear draft on successful submission
        localStorage.removeItem('opportunityDraft');

        // Show loading state
        const submitBtn = document.getElementById('submitBtn');
        if (submitBtn) {
            submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Creating...';
            submitBtn.disabled = true;
        }
    });
}

// Save draft function
function saveDraft() {
    saveStepData();
    showNotification('Draft saved successfully!', 'success');
}

// Utility functions
function showNotification(message, type = 'info') {
    const notification = document.createElement('div');
    notification.className = `alert-modern ${type} animate__animated animate__fadeInDown`;
    notification.innerHTML = `
        <div class="alert-icon">
            <i class="fas fa-${type === 'success' ? 'check-circle' : type === 'error' ? 'exclamation-triangle' : 'info-circle'}"></i>
        </div>
        <div class="alert-content">
            <p>${message}</p>
        </div>
        <button class="alert-dismiss" onclick="this.parentElement.remove()">
            <i class="fas fa-times"></i>
        </button>
    `;

    const container = document.querySelector('.form-container');
    if (container) {
        container.insertBefore(notification, container.firstChild);

        // Auto-hide after 3 seconds
        setTimeout(() => {
            if (notification && notification.parentNode) {
                notification.style.transition = 'opacity 0.5s ease';
                notification.style.opacity = '0';
                setTimeout(() => {
                    if (notification.parentNode) {
                        notification.remove();
                    }
                }, 500);
            }
        }, 3000);
    }
}

// Keyboard navigation
document.addEventListener('keydown', function (e) {
    if (e.key === 'Enter' && e.ctrlKey) {
        if (currentStep < totalSteps) {
            nextStep();
        } else {
            document.getElementById('submitBtn')?.click();
        }
    } else if (e.key === 'ArrowLeft' && e.ctrlKey) {
        previousStep();
    } else if (e.key === 'ArrowRight' && e.ctrlKey) {
        nextStep();
    }
});

// Auto-save every 30 seconds
setInterval(() => {
    if (document.getElementById('opportunityForm')) {
        saveStepData();
    }
}, 30000);