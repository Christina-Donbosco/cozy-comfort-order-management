// ==========================================
// COZY COMFORT - MAIN SCRIPT FILE
// ==========================================

// API Configuration - CHANGE THIS TO YOUR ACTUAL PORT
const API_BASE_URL = "https://localhost:7152/api";  // ← UPDATE THIS PORT!

// ==========================================
// UTILITY FUNCTIONS
// ==========================================

// Show alert messages
function showAlert(message, type = 'success') {
    let alertContainer = document.getElementById('alertContainer');
    if (!alertContainer) {
        alertContainer = document.createElement('div');
        alertContainer.id = 'alertContainer';
        alertContainer.style.position = 'fixed';
        alertContainer.style.top = '20px';
        alertContainer.style.right = '20px';
        alertContainer.style.zIndex = '9999';
        document.body.appendChild(alertContainer);
    }

    const alert = document.createElement('div');
    alert.className = `alert alert-${type}`;
    alert.innerHTML = `
        <i class="fas ${type === 'success' ? 'fa-check-circle' : 'fa-exclamation-circle'}"></i>
        ${message}
    `;

    alertContainer.appendChild(alert);

    setTimeout(() => {
        alert.remove();
    }, 3000);
}

// Get auth token from localStorage
function getAuthToken() {
    return localStorage.getItem('token');
}

// Get user role
function getUserRole() {
    return localStorage.getItem('userRole');
}

// Get status class for badges
function getStatusClass(status) {
    switch (status?.toLowerCase()) {
        case 'pending': return 'status-pending';
        case 'approved': return 'status-approved';
        case 'shipped': return 'status-shipped';
        case 'delivered': return 'status-delivered';
        case 'rejected': return 'status-rejected';
        case 'cancelled': return 'status-rejected';
        default: return 'status-pending';
    }
}

// Format date
function formatDate(dateString) {
    if (!dateString) return 'N/A';
    const date = new Date(dateString);
    return date.toLocaleDateString('en-US', {
        year: 'numeric',
        month: 'short',
        day: 'numeric'
    });
}

// ==========================================
// PRODUCT CRUD FUNCTIONS
// ==========================================

// READ - Get all products
async function getProducts() {
    const productList = document.getElementById('productList');
    if (!productList) return;

    try {
        // Show loading
        productList.innerHTML = `
            <tr>
                <td colspan="7" class="text-center">
                    <div class="loading">
                        <i class="fas fa-spinner fa-spin"></i>
                        <p>Loading products...</p>
                    </div>
                </td>
            </tr>
        `;

        const response = await fetch(`${API_BASE_URL}/Products`);

        if (!response.ok) {
            throw new Error('Failed to fetch products');
        }

        const products = await response.json();
        console.log('Products loaded:', products);

        if (!products || products.length === 0) {
            productList.innerHTML = `
                <tr>
                    <td colspan="7" class="text-center">No products found</td>
                </tr>
            `;
            return;
        }

        let html = '';
        products.forEach(product => {
            const stockColor = product.stockQuantity < 10 ? '#B87D7D' : '#86A789';
            const productName = product.productName || product.name || 'N/A';
            const price = parseFloat(product.price).toFixed(2);

            html += `
                <tr>
                    <td>${product.id || 'N/A'}</td>
                    <td>${productName}</td>
                    <td>${product.category || 'Blanket'}</td>
                    <td>$${price}</td>
                    <td><span style="color: ${stockColor};">${product.stockQuantity || 0}</span></td>
                    <td>${product.material || 'N/A'}</td>
                    <td>
                        <button class="btn btn-warning btn-sm" onclick="editProduct(${product.id})">
                            <i class="fas fa-edit"></i> Edit
                        </button>
                        <button class="btn btn-danger btn-sm" onclick="deleteProduct(${product.id})">
                            <i class="fas fa-trash"></i> Delete
                        </button>
                    </td>
                </tr>
            `;
        });

        productList.innerHTML = html;

    } catch (error) {
        console.error('Error loading products:', error);
        productList.innerHTML = `
            <tr>
                <td colspan="7" class="text-center text-danger">
                    Error loading products: ${error.message}
                </td>
            </tr>
        `;
    }
}

// CREATE - Add new product
async function addProduct() {
    const name = document.getElementById('productNameInput')?.value;
    const category = document.getElementById('categoryInput')?.value;
    const price = document.getElementById('priceInput')?.value;
    const stock = document.getElementById('stockInput')?.value;
    const material = document.getElementById('materialInput')?.value;
    const color = document.getElementById('colorInput')?.value;
    const description = document.getElementById('descriptionInput')?.value;

    if (!name || !price) {
        showAlert('Please enter product name and price', 'error');
        return;
    }

    const productData = {
        productName: name,
        category: category || 'Blanket',
        price: parseFloat(price),
        stockQuantity: parseInt(stock) || 0,
        material: material || '',
        color: color || '',
        description: description || ''
    };

    try {
        const response = await fetch(`${API_BASE_URL}/Products`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${getAuthToken()}`
            },
            body: JSON.stringify(productData)
        });

        if (!response.ok) {
            const error = await response.text();
            throw new Error(error || 'Failed to add product');
        }

        showAlert('Product added successfully!', 'success');

        // Clear form
        document.getElementById('productNameInput').value = '';
        document.getElementById('priceInput').value = '';
        document.getElementById('stockInput').value = '';
        document.getElementById('materialInput').value = '';
        document.getElementById('colorInput').value = '';
        document.getElementById('descriptionInput').value = '';

        getProducts();

    } catch (error) {
        console.error('Error adding product:', error);
        showAlert('Error adding product: ' + error.message, 'error');
    }
}

// EDIT - Show edit form with product data
async function editProduct(id) {
    try {
        const response = await fetch(`${API_BASE_URL}/Products/${id}`);

        if (!response.ok) {
            throw new Error('Product not found');
        }

        const product = await response.json();

        document.getElementById('editProductId').value = product.id;
        document.getElementById('editProductName').value = product.productName || product.name;
        document.getElementById('editCategory').value = product.category || 'Blanket';
        document.getElementById('editPrice').value = product.price;
        document.getElementById('editStock').value = product.stockQuantity;
        document.getElementById('editMaterial').value = product.material || '';
        document.getElementById('editDescription').value = product.description || '';

        document.getElementById('editProductModal').classList.add('active');

    } catch (error) {
        console.error('Error loading product:', error);
        showAlert('Error loading product: ' + error.message, 'error');
    }
}

// UPDATE - Save edited product
async function updateProduct() {
    const id = document.getElementById('editProductId').value;
    const productData = {
        id: parseInt(id),
        productName: document.getElementById('editProductName').value,
        category: document.getElementById('editCategory').value,
        price: parseFloat(document.getElementById('editPrice').value),
        stockQuantity: parseInt(document.getElementById('editStock').value),
        material: document.getElementById('editMaterial').value,
        description: document.getElementById('editDescription').value
    };

    try {
        const response = await fetch(`${API_BASE_URL}/Products/${id}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${getAuthToken()}`
            },
            body: JSON.stringify(productData)
        });

        if (!response.ok) {
            throw new Error('Failed to update product');
        }

        showAlert('Product updated successfully!', 'success');
        closeEditModal();
        getProducts();

    } catch (error) {
        console.error('Error updating product:', error);
        showAlert('Error updating product: ' + error.message, 'error');
    }
}

// DELETE - Remove product
async function deleteProduct(id) {
    if (!confirm('Are you sure you want to delete this product?')) {
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/Products/${id}`, {
            method: 'DELETE',
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) {
            throw new Error('Failed to delete product');
        }

        showAlert('Product deleted successfully!', 'success');
        getProducts();

    } catch (error) {
        console.error('Error deleting product:', error);
        showAlert('Error deleting product: ' + error.message, 'error');
    }
}

// Close edit modal
function closeEditModal() {
    document.getElementById('editProductModal').classList.remove('active');
}

// ==========================================
// ORDER CRUD FUNCTIONS
// ==========================================

// READ - Get all orders
async function loadOrders(type = 'all') {
    const ordersTable = document.getElementById('ordersTable');
    if (!ordersTable) return;

    try {
        ordersTable.innerHTML = `
            <tr>
                <td colspan="8" class="text-center">
                    <div class="loading">
                        <i class="fas fa-spinner fa-spin"></i>
                        <p>Loading orders...</p>
                    </div>
                </td>
            </tr>
        `;

        let url = `${API_BASE_URL}/Orders`;
        if (type !== 'all') {
            url = `${API_BASE_URL}/Orders/bytype/${type}`;
        }

        const response = await fetch(url);

        if (!response.ok) {
            throw new Error('Failed to fetch orders');
        }

        const orders = await response.json();
        console.log('Orders loaded:', orders);

        if (!orders || orders.length === 0) {
            ordersTable.innerHTML = `
                <tr>
                    <td colspan="8" class="text-center">No orders found</td>
                </tr>
            `;
            return;
        }

        let html = '';
        orders.forEach(order => {
            const statusClass = getStatusClass(order.status);

            html += `
                <tr>
                    <td>#${order.id}</td>
                    <td>${order.customerName || 'N/A'}</td>
                    <td>${order.productName || 'N/A'}</td>
                    <td>${order.quantity || 0}</td>
                    <td><span class="status-badge ${statusClass}">${order.status || 'Pending'}</span></td>
                    <td>${order.orderType || 'Seller'}</td>
                    <td>${formatDate(order.orderDate)}</td>
                    <td>
                        <button class="btn btn-warning btn-sm" onclick="editOrder(${order.id})">
                            <i class="fas fa-edit"></i>
                        </button>
                        <button class="btn btn-danger btn-sm" onclick="deleteOrder(${order.id})">
                            <i class="fas fa-trash"></i>
                        </button>
                        <button class="btn btn-info btn-sm" onclick="updateOrderStatus(${order.id})">
                            <i class="fas fa-sync-alt"></i>
                        </button>
                    </td>
                </tr>
            `;
        });

        ordersTable.innerHTML = html;

    } catch (error) {
        console.error('Error loading orders:', error);
        ordersTable.innerHTML = `
            <tr>
                <td colspan="8" class="text-center text-danger">
                    Error loading orders: ${error.message}
                </td>
            </tr>
        `;
    }
}

// CREATE - Create new order
async function createOrder() {
    const orderType = document.getElementById('orderType')?.value;
    const customerName = document.getElementById('customerName')?.value;
    const productSelect = document.getElementById('productSelect');
    const productId = productSelect?.value;
    const quantity = document.getElementById('orderQuantity')?.value;
    const address = document.getElementById('customerAddress')?.value;
    const phone = document.getElementById('customerPhone')?.value;

    if (!customerName || !productId || !quantity || !address || !phone) {
        showAlert('Please fill in all fields', 'error');
        return;
    }

    const orderData = {
        productId: parseInt(productId),
        quantity: parseInt(quantity),
        customerName: customerName,
        customerAddress: address,
        customerPhone: phone,
        orderType: orderType || 'Seller',
        status: 'Pending'
    };

    try {
        const response = await fetch(`${API_BASE_URL}/Orders`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${getAuthToken()}`
            },
            body: JSON.stringify(orderData)
        });

        if (!response.ok) {
            const error = await response.text();
            throw new Error(error || 'Failed to create order');
        }

        showAlert('Order created successfully!', 'success');

        document.getElementById('customerName').value = '';
        document.getElementById('orderQuantity').value = '1';
        document.getElementById('customerAddress').value = '';
        document.getElementById('customerPhone').value = '';

        loadOrders();

    } catch (error) {
        console.error('Error creating order:', error);
        showAlert('Error creating order: ' + error.message, 'error');
    }
}

// EDIT - Show edit order modal
async function editOrder(id) {
    try {
        const response = await fetch(`${API_BASE_URL}/Orders/${id}`);

        if (!response.ok) {
            throw new Error('Order not found');
        }

        const order = await response.json();

        document.getElementById('editOrderId').value = order.id;
        document.getElementById('editCustomerName').value = order.customerName || '';
        document.getElementById('editProductName').value = order.productName || '';
        document.getElementById('editQuantity').value = order.quantity || 1;
        document.getElementById('editStatus').value = order.status || 'Pending';

        document.getElementById('editOrderModal').classList.add('active');

    } catch (error) {
        console.error('Error loading order:', error);
        showAlert('Error loading order: ' + error.message, 'error');
    }
}

// UPDATE - Save edited order
async function updateOrder() {
    const id = document.getElementById('editOrderId').value;
    const orderData = {
        id: parseInt(id),
        customerName: document.getElementById('editCustomerName').value,
        productName: document.getElementById('editProductName').value,
        quantity: parseInt(document.getElementById('editQuantity').value),
        status: document.getElementById('editStatus').value
    };

    try {
        const response = await fetch(`${API_BASE_URL}/Orders/${id}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${getAuthToken()}`
            },
            body: JSON.stringify(orderData)
        });

        if (!response.ok) {
            throw new Error('Failed to update order');
        }

        showAlert('Order updated successfully!', 'success');
        closeEditOrderModal();
        loadOrders();

    } catch (error) {
        console.error('Error updating order:', error);
        showAlert('Error updating order: ' + error.message, 'error');
    }
}

// UPDATE STATUS - Update just the status
async function updateOrderStatus(id) {
    const newStatus = prompt('Enter new status (Pending/Approved/Shipped/Delivered/Cancelled):');
    if (!newStatus) return;

    try {
        const response = await fetch(`${API_BASE_URL}/Orders/${id}/status?status=${encodeURIComponent(newStatus)}`, {
            method: 'PUT',
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) {
            throw new Error('Failed to update status');
        }

        showAlert('Status updated successfully!', 'success');
        loadOrders();

    } catch (error) {
        console.error('Error updating status:', error);
        showAlert('Error updating status: ' + error.message, 'error');
    }
}

// DELETE - Remove order
async function deleteOrder(id) {
    if (!confirm('Are you sure you want to delete this order?')) {
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/Orders/${id}`, {
            method: 'DELETE',
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) {
            throw new Error('Failed to delete order');
        }

        showAlert('Order deleted successfully!', 'success');
        loadOrders();

    } catch (error) {
        console.error('Error deleting order:', error);
        showAlert('Error deleting order: ' + error.message, 'error');
    }
}

// Close edit order modal
function closeEditOrderModal() {
    document.getElementById('editOrderModal').classList.remove('active');
}

// ==========================================
// LOAD PRODUCTS FOR DROPDOWN
// ==========================================

async function loadProductsForDropdown() {
    const select = document.getElementById('productSelect');
    if (!select) return;

    try {
        const response = await fetch(`${API_BASE_URL}/Products`);

        if (!response.ok) {
            throw new Error('Failed to load products');
        }

        const products = await response.json();

        let options = '<option value="">Select a product</option>';
        products.forEach(product => {
            const productName = product.productName || product.name || 'Unknown';
            options += `<option value="${product.id}">${productName} - $${product.price}</option>`;
        });

        select.innerHTML = options;

    } catch (error) {
        console.error('Error loading products:', error);
        select.innerHTML = '<option value="">Error loading products</option>';
    }
}

// ==========================================
// SEARCH FUNCTION
// ==========================================

function searchOrders() {
    const searchTerm = document.getElementById('searchOrder')?.value.toLowerCase();
    const rows = document.querySelectorAll('#ordersTable tr');

    if (!searchTerm) {
        rows.forEach(row => row.style.display = '');
        return;
    }

    rows.forEach(row => {
        const text = row.textContent.toLowerCase();
        row.style.display = text.includes(searchTerm) ? '' : 'none';
    });
}

// ==========================================
// TAB SWITCHING
// ==========================================

function switchOrderTab(type) {
    const tabs = document.querySelectorAll('.tab-btn');
    tabs.forEach(btn => btn.classList.remove('active'));
    event.target.classList.add('active');
    loadOrders(type);
}

// ==========================================
// LOGIN FUNCTION
// ==========================================

async function handleLogin(event) {
    event.preventDefault();

    const email = document.getElementById('loginEmail')?.value;
    const password = document.getElementById('loginPassword')?.value;

    if (!email || !password) {
        showAlert('Please enter email and password', 'error');
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/Auth/login`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                username: email,
                password: password
            })
        });

        if (!response.ok) {
            throw new Error('Invalid credentials');
        }

        const data = await response.json();

        localStorage.setItem('token', data.token);
        localStorage.setItem('userRole', data.role);
        localStorage.setItem('userName', data.username);

        showAlert('Login successful!', 'success');

        setTimeout(() => {
            if (data.role === 'Seller') {
                window.location.href = 'seller-dashboard.html';
            } else if (data.role === 'Distributor') {
                window.location.href = 'distributor-dashboard.html';
            } else if (data.role === 'Manufacturer') {
                window.location.href = 'manufacturer-dashboard.html';
            } else {
                window.location.href = 'index.html';
            }
        }, 1000);

    } catch (error) {
        console.error('Login error:', error);
        showAlert('Login failed: ' + error.message, 'error');
    }
}

// ==========================================
// SELLER DASHBOARD FUNCTIONS
// ==========================================

async function loadSellerProducts() {
    try {
        const response = await fetch(`${API_BASE_URL}/Seller/products`, {
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) throw new Error('Failed to load products');
        const products = await response.json();
        console.log('Seller products:', products);

    } catch (error) {
        console.error('Error:', error);
    }
}

async function loadSellerOrders() {
    try {
        const response = await fetch(`${API_BASE_URL}/Seller/my-orders`, {
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) throw new Error('Failed to load orders');
        const orders = await response.json();
        console.log('Seller orders:', orders);

    } catch (error) {
        console.error('Error:', error);
    }
}

// ==========================================
// DISTRIBUTOR FUNCTIONS
// ==========================================

async function loadLowStockAlerts() {
    try {
        const response = await fetch(`${API_BASE_URL}/Distributor/low-stock-alerts`, {
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) throw new Error('Failed to load alerts');
        const alerts = await response.json();
        console.log('Low stock alerts:', alerts);

    } catch (error) {
        console.error('Error:', error);
    }
}

// ==========================================
// MANUFACTURER FUNCTIONS
// ==========================================

async function loadProductionQueue() {
    try {
        const response = await fetch(`${API_BASE_URL}/Manufacturer/incoming-orders`, {
            headers: {
                'Authorization': `Bearer ${getAuthToken()}`
            }
        });

        if (!response.ok) throw new Error('Failed to load production queue');
        const orders = await response.json();
        console.log('Production queue:', orders);

    } catch (error) {
        console.error('Error:', error);
    }
}

// ==========================================
// PAGE INITIALIZATION
// ==========================================

document.addEventListener('DOMContentLoaded', function () {
    console.log('Page loaded, API URL:', API_BASE_URL);

    // Products page
    if (document.getElementById('productList')) {
        getProducts();
    }

    // Orders page
    if (document.getElementById('ordersTable')) {
        loadOrders();
        loadProductsForDropdown();
    }

    // Seller dashboard
    if (window.location.pathname.includes('seller-dashboard')) {
        loadSellerProducts();
        loadSellerOrders();
    }

    // Distributor dashboard
    if (window.location.pathname.includes('distributor-dashboard')) {
        loadLowStockAlerts();
    }

    // Manufacturer dashboard
    if (window.location.pathname.includes('manufacturer-dashboard')) {
        loadProductionQueue();
    }

    // Update username in header
    const userNameSpan = document.getElementById('userName');
    if (userNameSpan) {
        const name = localStorage.getItem('userName');
        if (name) userNameSpan.textContent = name;
    }

    // Search functionality
    const searchInput = document.getElementById('searchOrder');
    if (searchInput) {
        searchInput.addEventListener('keyup', function (e) {
            if (e.key === 'Enter') searchOrders();
        });
    }
});