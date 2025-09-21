// NGO Management JavaScript

document.addEventListener('DOMContentLoaded', function () {
    console.log('NGO Management page loaded');

    // Initialize event listeners
    initializeEventListeners();

    // Auto-hide alerts
    autoHideAlerts();
});

function initializeEventListeners() {
    // Filter buttons
    document.addEventListener('click', function (e) {
        if (e.target.closest('.filter-btn')) {
            handleFilterClick(e);
        }

        // NGO Details button
        if (e.target.closest('.btn-details')) {
            e.preventDefault();
            const button = e.target.closest('.btn-details');
            const ngoId = button.dataset.ngoId;
            viewNGODetails(ngoId);
        }

        // Approve button
        if (e.target.closest('.btn-approve')) {
            e.preventDefault();
            const button = e.target.closest('.btn-approve');
            const ngoId = button.dataset.ngoId;
            const ngoName = button.dataset.ngoName;
            showApproveModal(ngoId, ngoName);
        }

        // Reject button
        if (e.target.closest('.btn-reject')) {
            e.preventDefault();
            const button = e.target.closest('.btn-reject');
            const ngoId = button.dataset.ngoId;
            const ngoName = button.dataset.ngoName;
            showRejectModal(ngoId, ngoName);
        }
    });
}

function handleFilterClick(e) {
    const filterBtn = e.target.closest('.filter-btn');
    const filter = filterBtn.dataset.filter;

    // Update active filter button
    document.querySelectorAll('.filter-btn').forEach(btn => {
        btn.classList.remove('active');
    });
    filterBtn.classList.add('active');

    // Filter NGO cards
    filterNGOs(filter);
}

function filterNGOs(filter) {
    const ngoCards = document.querySelectorAll('.ngo-card');

    ngoCards.forEach(card => {
        const status = card.dataset.status;

        if (filter === 'all' || status === filter) {
            card.style.display = 'block';
            // Add fade-in animation
            card.style.opacity = '0';
            card.style.transform = 'translateY(20px)';
            setTimeout(() => {
                card.style.transition = 'all 0.3s ease';
                card.style.opacity = '1';
                card.style.transform = 'translateY(0)';
            }, 50);
        } else {
            card.style.display = 'none';
        }
    });

    // Update count display (optional)
    updateFilterCount(filter);
}

function updateFilterCount(filter) {
    const totalCards = document.querySelectorAll('.ngo-card').length;
    const visibleCards = document.querySelectorAll(`.ngo-card[data-status="${filter}"]`).length;

    if (filter === 'all') {
        console.log(`Showing all ${totalCards} NGOs`);
    } else {
        console.log(`Showing ${visibleCards} ${filter} NGOs`);
    }
}

function viewNGODetails(ngoId) {
    console.log('Viewing NGO details for ID:', ngoId);

    if (!ngoId) {
        console.error('No NGO ID provided');
        return;
    }

    // Show modal
    const modal = new bootstrap.Modal(document.getElementById('ngoDetailsModal'));
    modal.show();

    // Reset content to loading state
    document.getElementById('ngoDetailsContent').innerHTML = `
        <div class="text-center">
            <div class="spinner-border text-primary" role="status">
                <span class="visually-hidden">Loading...</span>
            </div>
            <p class="mt-2">Loading NGO details...</p>
        </div>
    `;

    // Fetch NGO details
    const url = `/Admin/GetNGODetails?ngoId=${encodeURIComponent(ngoId)}`;
    console.log('Fetching from:', url);

    fetch(url)
        .then(response => {
            console.log('Response status:', response.status);
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }
            return response.json();
        })
        .then(data => {
            console.log('NGO details response:', data);
            if (data.success) {
                displayNGODetails(data.ngo);
            } else {
                document.getElementById('ngoDetailsContent').innerHTML = `
                    <div class="text-center text-danger">
                        <i class="fas fa-exclamation-triangle fa-2x"></i>
                        <p class="mt-2">Error: ${data.message}</p>
                    </div>
                `;
            }
        })
        .catch(error => {
            console.error('Fetch error:', error);
            document.getElementById('ngoDetailsContent').innerHTML = `
                <div class="text-center text-danger">
                    <i class="fas fa-exclamation-triangle fa-2x"></i>
                    <p class="mt-2">Error: ${error.message}</p>
                    <small>Check console for details</small>
                </div>
            `;
        });
}

function displayNGODetails(ngo) {
    console.log('Displaying NGO details:', ngo);

    // Status badge HTML
    let statusHtml = '';
    if (ngo.isApproved) {
        statusHtml = `<span class="badge bg-success fs-6"><i class="fas fa-check-circle"></i> Approved</span>`;
    } else if (ngo.rejectionReason) {
        statusHtml = `<span class="badge bg-danger fs-6"><i class="fas fa-times-circle"></i> Rejected</span>`;
    } else {
        statusHtml = `<span class="badge bg-warning fs-6"><i class="fas fa-clock"></i> Pending</span>`;
    }

    // Build approval/rejection info
    let actionInfoHtml = '';
    if (ngo.isApproved) {
        actionInfoHtml = `
            <div class="alert alert-success">
                <h6><i class="fas fa-check-circle"></i> Approval Information</h6>
                <p><strong>Approved on:</strong> ${ngo.approvedAt}</p>
                <p><strong>Approved by:</strong> ${ngo.approvedBy}</p>
            </div>
        `;
    } else if (ngo.rejectionReason) {
        actionInfoHtml = `
            <div class="alert alert-danger">
                <h6><i class="fas fa-times-circle"></i> Rejection Information</h6>
                <p><strong>Reason:</strong> ${ngo.rejectionReason}</p>
                <p><strong>Rejected on:</strong> ${ngo.rejectedAt}</p>
                <p><strong>Rejected by:</strong> ${ngo.rejectedBy}</p>
            </div>
        `;
    }

    document.getElementById('ngoDetailsContent').innerHTML = `
        <div class="ngo-details-view">
            <!-- Header -->
            <div class="details-header">
                <div class="d-flex justify-content-between align-items-start mb-4">
                    <div>
                        <h3 class="mb-2">${ngo.organizationName}</h3>
                        ${statusHtml}
                    </div>
                    <div class="text-end">
                        <small class="text-muted">NGO ID: ${ngo.id}</small><br>
                        <small class="text-muted">Registered: ${ngo.createdAt}</small>
                    </div>
                </div>
            </div>
            
            <!-- Organization Info -->
            <div class="row mb-4">
                <div class="col-md-6">
                    <div class="info-section">
                        <h5><i class="fas fa-info-circle text-primary"></i> Organization Information</h5>
                        <div class="info-grid">
                            <div class="info-item">
                                <strong>Description:</strong>
                                <p>${ngo.description}</p>
                            </div>
                            <div class="info-item">
                                <strong>Mission:</strong>
                                <p>${ngo.mission}</p>
                            </div>
                            <div class="info-item">
                                <strong>Website:</strong>
                                <p>${ngo.website !== 'Not provided' ? `<a href="${ngo.website}" target="_blank">${ngo.website}</a>` : 'Not provided'}</p>
                            </div>
                        </div>
                    </div>
                </div>
                
                <div class="col-md-6">
                    <div class="info-section">
                        <h5><i class="fas fa-map-marker-alt text-success"></i> Location Information</h5>
                        <div class="info-grid">
                            <div class="info-item">
                                <strong>Address:</strong>
                                <p>${ngo.address}</p>
                            </div>
                            <div class="info-item">
                                <strong>City:</strong>
                                <p>${ngo.city}</p>
                            </div>
                            <div class="info-item">
                                <strong>Country:</strong>
                                <p>${ngo.country}</p>
                            </div>
                            <div class="info-item">
                                <strong>Postal Code:</strong>
                                <p>${ngo.postalCode}</p>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
            
            <!-- Contact Person Info -->
            <div class="info-section mb-4">
                <h5><i class="fas fa-user text-info"></i> Contact Person</h5>
                <div class="row">
                    <div class="col-md-3">
                        <strong>Name:</strong><br>
                        ${ngo.userInfo.name}
                    </div>
                    <div class="col-md-3">
                        <strong>Email:</strong><br>
                        <a href="mailto:${ngo.userInfo.email}">${ngo.userInfo.email}</a>
                    </div>
                    <div class="col-md-3">
                        <strong>Phone:</strong><br>
                        ${ngo.userInfo.phone}
                    </div>
                    <div class="col-md-3">
                        <strong>Registered:</strong><br>
                        ${ngo.userInfo.registeredAt}
                    </div>
                </div>
            </div>
            
            <!-- Action Info -->
            ${actionInfoHtml}
        </div>
    `;
}

function showApproveModal(ngoId, ngoName) {
    document.getElementById('ngoNameToApprove').textContent = ngoName;
    document.getElementById('approveForm').action = `/Admin/ApproveNGO?ngoId=${ngoId}`;
    document.getElementById('approvalComments').value = '';

    new bootstrap.Modal(document.getElementById('approveModal')).show();
}

function showRejectModal(ngoId, ngoName) {
    document.getElementById('ngoNameToReject').textContent = ngoName;
    document.getElementById('rejectForm').action = `/Admin/RejectNGO?ngoId=${ngoId}`;
    document.getElementById('rejectionReason').value = '';

    new bootstrap.Modal(document.getElementById('rejectModal')).show();
}

function autoHideAlerts() {
    const alerts = document.querySelectorAll('.alert');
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

// Additional CSS for the details modal (add to your CSS file)
const additionalStyles = `
.ngo-details-view .info-section {
    background: #f8f9fa;
    padding: 20px;
    border-radius: 10px;
    margin-bottom: 20px;
}

.ngo-details-view .info-section h5 {
    margin-bottom: 15px;
    color: #495057;
}

.ngo-details-view .info-grid {
    display: flex;
    flex-direction: column;
    gap: 15px;
}

.ngo-details-view .info-item strong {
    color: #495057;
    display: block;
    margin-bottom: 5px;
}

.ngo-details-view .info-item p {
    margin: 0;
    color: #6c757d;
    line-height: 1.5;
}

.details-header {
    border-bottom: 2px solid #dee2e6;
    padding-bottom: 20px;
    margin-bottom: 25px;
}
`;

// Inject additional styles
if (!document.getElementById('ngo-details-styles')) {
    const styleSheet = document.createElement('style');
    styleSheet.id = 'ngo-details-styles';
    styleSheet.textContent = additionalStyles;
    document.head.appendChild(styleSheet);
}