let total = 0;
let editId = null;

// Load all expenses on page load
document.addEventListener("DOMContentLoaded", () => {
    fetchExpenses();
});

// Form submit
document.getElementById("expenseForm").addEventListener("submit", handleSubmit);

// Search input
document.getElementById("search").addEventListener("input", handleSearch);

function parseAspNetDate(dateStr) {
    if (!dateStr) return "";

    // Match /Date(1765959209177)/ and extract milliseconds
    const match = /\/Date\((\d+)\)\//.exec(dateStr);
    if (match) {
        const ms = parseInt(match[1], 10);
        const d = new Date(ms);
        return d.toLocaleDateString(); // format as you like
    }

    // fallback
    return dateStr;
}

function handleSubmit(event) {
    event.preventDefault();

    const title = document.getElementById("title").value.trim();
    const category = document.getElementById("category").value;
    const amount = parseFloat(document.getElementById("amount").value);
    const dateValue = document.getElementById("date").value;

    if (!title || !category || isNaN(amount) || amount <= 0 || !dateValue) {
        alert("Please enter valid details");
        return;
    }

    const expense = {
        Id: editId,
        Title: title,
        Category: category,
        Amount: amount,
        Date: dateValue // YYYY-MM-DD format
    };

    if (editId === null) {
        addExpense(expense);
    } else {
        updateExpense(expense);
    }

    event.target.reset();
}

function handleSearch(event) {
    const query = event.target.value.toLowerCase();
    fetch('/Expenses/GetAll')
        .then(res => res.json())
        .then(data => {
            const filtered = data.filter(exp => exp.Title.toLowerCase().includes(query));
            renderExpenses(filtered);
        });
}

function fetchExpenses() {
    fetch('/Expenses/GetAll')
        .then(res => res.json())
        .then(data => renderExpenses(data))
        .catch(err => console.error(err));
}

function addExpense(expense) {
    fetch('/Expenses/Add', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(expense)
    })
        .then(res => res.json())
        .then(res => { if (res.success) fetchExpenses(); })
        .catch(err => console.error(err));
}

function updateExpense(expense) {
    fetch('/Expenses/Update', { // call Update instead of Add
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(expense)
    })
        .then(res => res.json())
        .then(res => {
            if (res.success) {
                editId = null;
                document.querySelector("#expenseForm button[type='submit']").innerText = "Add Expense";
                document.getElementById("editIndicator").innerText = "";
                fetchExpenses();
            }
        })
        .catch(err => console.error(err));
}

function deleteExpense(id) {
    if (!confirm("Are you sure you want to delete this expense?")) return;

    fetch('/Expenses/Delete', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ id })
    })
        .then(res => res.json())
        .then(res => { if (res.success) fetchExpenses(); })
        .catch(err => console.error(err));
}

function editExpense(id) {
    fetch('/Expenses/GetAll')
        .then(res => res.json())
        .then(data => {
            const exp = data.find(e => e.Id === id);
            if (!exp) return;

            document.getElementById("title").value = exp.Title;
            document.getElementById("category").value = exp.Category;
            document.getElementById("amount").value = exp.Amount;
            document.getElementById("date").value = exp.Date.split("T")[0]; // ISO date

            editId = id;
            document.querySelector("#expenseForm button[type='submit']").innerText = "Update Expense";
            document.getElementById("editIndicator").innerText = `Editing Expense: ${exp.Title}`;
        });
}

document.getElementById("filterBtn").addEventListener("click", () => {
    const start = document.getElementById("startDate").value;
    const end = document.getElementById("endDate").value;

    fetch(`/Expenses/GetFiltered?startDate=${start}&endDate=${end}`)
        .then(res => res.json())
        .then(data => renderExpenses(data))
        .catch(err => console.error(err));
});

function downloadInvoice(id) {
    window.location.href = `/Expenses/DownloadInvoice?id=${id}`;
}

function renderExpenses(expenses) {
    const list = document.getElementById("list");
    const categoryList = document.getElementById("categoryTotals");

    list.innerHTML = "";
    categoryList.innerHTML = "";
    total = 0;

    const categoryTotals = {};

    expenses.forEach(exp => {
        total += exp.Amount;
        categoryTotals[exp.Category] = (categoryTotals[exp.Category] || 0) + exp.Amount;

        const li = document.createElement("li");
        li.className = "list-group-item d-flex justify-content-between align-items-start";

        const left = document.createElement("div");
        left.innerHTML = `
            <div class="fw-semibold">${exp.Title}</div>
            <small class="text-muted">${exp.Category} &bull; ${parseAspNetDate(exp.Date)}</small>


        `;

        const right = document.createElement("div");
        right.className = "text-end";
        right.innerHTML = `
            <div class="fw-semibold">&#8377;${exp.Amount.toFixed(2)}</div>
            <div class="mt-1">
                <span class="bi bi-pencil text-primary me-2 action-icon cursor-pointer" onclick="editExpense(${exp.Id})"></span>
                <span class="bi bi-trash text-danger action-icon cursor-pointer" onclick="deleteExpense(${exp.Id})"></span>
                <span class="bi bi-download text-success ms-2 action-icon cursor-pointer"
      onclick="downloadInvoice(${exp.Id})" 
      title="Download Invoice"></span>


            </div>
        `;

        li.appendChild(left);
        li.appendChild(right);

        if (editId === exp.Id) li.classList.add("border", "border-warning", "bg-warning-subtle");

        list.appendChild(li);
    });

    document.getElementById("total").innerText = total.toFixed(2);

    for (const cat in categoryTotals) {
        const li = document.createElement("li");
        li.className = "list-group-item d-flex justify-content-between";
        li.innerHTML = `<span>${cat}</span>
                        <span class="fw-semibold">&#8377;${categoryTotals[cat].toFixed(2)}</span>`;
        categoryList.appendChild(li);
    }
}
