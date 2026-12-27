(() => {
    "use strict";

    function createEl(tag, className, text) {
        const el = document.createElement(tag);
        if (className) {
            el.className = className;
        }
        if (text !== undefined && text !== null) {
            el.textContent = String(text);
        }
        return el;
    }

    async function loadSystemHealth() {
        const statusEl = document.getElementById("system-status");
        const gridEl = document.getElementById("stats-grid");
        try {
            const response = await fetch("/api/system/health");
            if (!response.ok) {
                throw new Error("HTTP " + response.status);
            }
            const data = await response.json();
            statusEl.textContent = "Trạng thái: " + data.status + " — " + data.framework;
            gridEl.replaceChildren();

            const items = [
                ["Tài khoản", data.totalAccounts],
                ["Đối tác", data.totalPartners],
                ["Sản phẩm", data.totalProducts],
                ["Lô hàng", data.totalBatches],
                ["Tem xác thực", data.totalTags],
                ["Quà / Voucher", data.totalRewards],
                ["Cảnh báo", data.totalAlerts]
            ];

            for (const [label, value] of items) {
                const box = createEl("div", "vt-stat-box");
                box.appendChild(createEl("div", "vt-stat-value", value));
                box.appendChild(createEl("div", "vt-stat-label", label));
                gridEl.appendChild(box);
            }
        } catch (err) {
            statusEl.textContent = "Không thể kết nối API hệ thống: " + err.message;
        }
    }

    async function loadDemoTags() {
        const tbody = document.getElementById("demo-tags-body");
        try {
            const response = await fetch("/api/system/demo-tags");
            if (!response.ok) {
                throw new Error("HTTP " + response.status);
            }
            const rows = await response.json();
            tbody.replaceChildren();

            for (const row of rows) {
                const tr = document.createElement("tr");
                tr.appendChild(createEl("td", "", row.maTem));
                tr.appendChild(createEl("td", "", row.tenSanPham));
                tr.appendChild(createEl("td", "", row.soLo));
                tr.appendChild(createEl("td", "", row.trangThai));
                tr.appendChild(createEl("td", "", row.soLuotQuet));
                tr.appendChild(createEl("td", "", row.ghiChuDemo || ""));
                tbody.appendChild(tr);
            }
        } catch (err) {
            const tr = document.createElement("tr");
            const td = createEl("td", "", "Lỗi tải dữ liệu tem demo: " + err.message);
            td.colSpan = 6;
            tr.appendChild(td);
            tbody.replaceChildren(tr);
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        loadSystemHealth();
        loadDemoTags();
    });
})();
