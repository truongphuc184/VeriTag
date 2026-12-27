(() => {
    "use strict";

    const AUTH_KEY = "veritag_auth_session";

    function el(tag, attrs, children) {
        const node = document.createElement(tag);
        if (attrs) {
            for (const [key, val] of Object.entries(attrs)) {
                if (val === undefined || val === null || val === false) continue;
                if (key === "class") {
                    node.className = val;
                } else if (key === "text") {
                    node.textContent = String(val);
                } else if (key.startsWith("on") && typeof val === "function") {
                    node.addEventListener(key.slice(2).toLowerCase(), val);
                } else if (key === "dataset" && typeof val === "object") {
                    for (const [dk, dv] of Object.entries(val)) {
                        node.dataset[dk] = String(dv);
                    }
                } else {
                    node.setAttribute(key, String(val));
                }
            }
        }
        if (children !== undefined && children !== null) {
            const list = Array.isArray(children) ? children : [children];
            for (const child of list) {
                if (child === undefined || child === null || child === false) continue;
                if (typeof child === "string" || typeof child === "number") {
                    node.appendChild(document.createTextNode(String(child)));
                } else {
                    node.appendChild(child);
                }
            }
        }
        return node;
    }

    function clear(node) {
        if (node) {
            node.replaceChildren();
        }
    }

    function getAuth() {
        try {
            const raw = localStorage.getItem(AUTH_KEY);
            return raw ? JSON.parse(raw) : null;
        } catch {
            return null;
        }
    }

    function setAuth(data) {
        localStorage.setItem(AUTH_KEY, JSON.stringify(data));
    }

    function clearAuth() {
        localStorage.removeItem(AUTH_KEY);
    }

    function getToken() {
        const auth = getAuth();
        return auth && auth.accessToken ? auth.accessToken : null;
    }

    function getPortalMeta(role) {
        if (role === "ADMIN") return { label: "Cổng Admin", href: "/admin.html" };
        if (role === "DOI_TAC") return { label: "Cổng Đối tác", href: "/partner.html" };
        return { label: "Cổng Cá nhân", href: "/customer.html" };
    }

    let toastContainer = null;
    function toast(message, type = "info", durationMs = 4000) {
        if (!toastContainer) {
            toastContainer = el("div", { class: "vt-toast-wrap", role: "status", "aria-live": "polite" });
            document.body.appendChild(toastContainer);
        }
        const item = el("div", { class: "vt-toast " + type, text: message });
        toastContainer.appendChild(item);
        setTimeout(() => {
            item.remove();
        }, durationMs);
    }

    async function apiFetch(url, options = {}) {
        const headers = Object.assign({}, options.headers || {});
        const token = getToken();
        if (token && !headers.Authorization) {
            headers.Authorization = "Bearer " + token;
        }

        const isForm = typeof FormData !== "undefined" && options.body instanceof FormData;
        if (options.body && !isForm && typeof options.body !== "string") {
            headers["Content-Type"] = "application/json; charset=utf-8";
            options.body = JSON.stringify(options.body);
        }

        let response;
        try {
            response = await fetch(url, Object.assign({}, options, { headers }));
        } catch (err) {
            const msg = "Không thể kết nối máy chủ VeriTag. Vui lòng kiểm tra mạng.";
            if (!options.silentError) toast(msg, "error");
            return { ok: false, status: 0, data: null, message: msg };
        }

        const contentType = response.headers.get("content-type") || "";
        let data = null;
        if (contentType.includes("application/json")) {
            try {
                data = await response.json();
            } catch {
                data = null;
            }
        } else {
            const text = await response.text();
            data = text ? { message: text } : null;
        }

        const msg = (data && (data.message || data.title)) || ("Lỗi HTTP " + response.status);

        if (!response.ok && !options.silentError) {
            if (response.status === 401) {
                if (token && !url.includes("/api/auth/login") && !url.includes("/verify-pin")) {
                    clearAuth();
                    toast("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.", "warning");
                } else {
                    toast(msg, "error");
                }
            } else if (response.status === 403) {
                toast(msg || "Bạn không có quyền thực hiện thao tác này.", "error");
            } else if (response.status === 429) {
                toast(msg || "Bạn thao tác quá số lần cho phép (HTTP 429). Vui lòng thử lại sau.", "warning", 6000);
            } else {
                toast(msg, "error");
            }
        }

        return { ok: response.ok, status: response.status, data, message: msg };
    }

    function formatMoney(val) {
        if (val === undefined || val === null || Number.isNaN(Number(val))) return "0đ";
        return Number(val).toLocaleString("vi-VN") + "đ";
    }

    function formatDate(val) {
        if (!val) return "—";
        const d = new Date(val);
        if (Number.isNaN(d.getTime())) return String(val);
        return d.toLocaleDateString("vi-VN");
    }

    function formatDateTime(val) {
        if (!val) return "—";
        const d = new Date(val);
        if (Number.isNaN(d.getTime())) return String(val);
        return d.toLocaleString("vi-VN");
    }

    function labelVerificationBadge(code) {
        if (code === "DOANH_NGHIEP_TU_KHAI") return { text: "Doanh nghiệp tự khai", cls: "vt-badge vt-badge-amber" };
        if (code === "DOI_TAC_CHUOI_XAC_NHAN") return { text: "Đối tác trong chuỗi xác nhận", cls: "vt-badge vt-badge-blue" };
        if (code === "HE_THONG_XAC_NHAN") return { text: "Hệ thống xác nhận", cls: "vt-badge vt-badge-green" };
        return { text: code || "Hệ thống", cls: "vt-badge vt-badge-navy" };
    }

    function labelClaimStatus(code) {
        switch (code) {
            case "YEU_CAU": return "Yêu cầu";
            case "DANG_XU_LY": return "Đang xử lý";
            case "HOAN_THANH": return "Hoàn thành";
            case "TU_CHOI": return "Từ chối";
            default: return code || "—";
        }
    }

    function labelStampStatus(code) {
        switch (code) {
            case "BINH_THUONG": return "Đang lưu hành";
            case "DA_BAN": return "Đã bán";
            case "CHUA_KICH_HOAT": return "Chưa kích hoạt";
            case "BI_KHOA": return "Đã bị khóa";
            case "THU_HOI": return "Đã thu hồi";
            default: return code || "—";
        }
    }

    function buildDropdown(title, items) {
        const li = el("li", { class: "vt-nav-item" });
        const trigger = el("button", {
            type: "button",
            class: "vt-nav-trigger",
            text: title + " ▾",
            onClick: (ev) => {
                ev.stopPropagation();
                li.classList.toggle("open");
            }
        });
        const menu = el("div", { class: "vt-dropdown" }, items.map((it) =>
            el("a", { href: it.href }, [
                document.createTextNode(it.label),
                it.sub ? el("span", { class: "vt-dropdown-sub", text: it.sub }) : null
            ])
        ));
        li.appendChild(trigger);
        li.appendChild(menu);
        return li;
    }

    function renderNavbar(activeKey) {
        const host = document.getElementById("vt-header-mount");
        if (!host) return;
        clear(host);

        const nav = el("header", { class: "vt-navbar" });
        const inner = el("div", { class: "vt-container vt-nav-inner" });

        const brand = el("a", { class: "vt-brand", href: "/index.html" }, [
            el("span", { class: "vt-brand-mark", text: "VT" }),
            el("span", {}, [
                document.createTextNode("VeriTag"),
                el("span", { class: "vt-brand-tag", text: "Xác thực & Truy xuất nguồn gốc" })
            ])
        ]);

        const auth = getAuth();
        const mobileActions = el("div", { class: "vt-mobile-actions" });
        if (auth && auth.accessToken) {
            const pQuick = getPortalMeta(auth.vaiTro);
            mobileActions.appendChild(el("a", {
                class: "vt-btn vt-btn-primary vt-btn-sm vt-mobile-portal-btn",
                href: pQuick.href,
                text: pQuick.label
            }));
        }
        mobileActions.appendChild(el("button", {
            type: "button",
            class: "vt-mobile-toggle",
            text: "☰ Menu",
            onClick: () => nav.classList.toggle("mobile-open")
        }));

        const links = el("ul", { class: "vt-nav-links" }, [
            el("li", { class: "vt-nav-item" }, [
                el("a", { class: "vt-nav-link" + (activeKey === "home" ? " active" : ""), href: "/index.html", text: "Trang chủ" })
            ]),
            buildDropdown("Giải pháp", [
                { label: "Quét QR chống giả", sub: "Xác thực 2 lớp QR + PIN lớp cào", href: "/index.html#giai-phap-chong-gia" },
                { label: "Truy xuất nguồn gốc", sub: "Nhật ký hành trình chuỗi cung ứng", href: "/index.html#truy-xuat-nguon-goc" },
                { label: "Bảo hành điện tử 3 bước", sub: "Kích hoạt & theo dõi tiến độ sửa chữa", href: "/s/VT2GK3DBKU#bao-hanh" },
                { label: "Tích điểm & E-Voucher", sub: "Đổi quà bằng mã QR dùng 1 lần", href: "/customer.html" }
            ]),
            buildDropdown("Công cụ", [
                { label: "Quét QR Online", sub: "Quét camera hoặc tải ảnh không cần app", href: "/quet-qr.html" },
                { label: "Tạo mã QR miễn phí", sub: "Xuất PNG sắc nét & SVG trực tiếp", href: "/tao-qr.html" }
            ]),
            el("li", { class: "vt-nav-item" }, [
                el("a", { class: "vt-nav-link" + (activeKey === "in-tem" ? " active" : ""), href: "/in-tem.html", text: "In tem" })
            ]),
            el("li", { class: "vt-nav-item" }, [
                el("a", { class: "vt-nav-link" + (activeKey === "pricing" ? " active" : ""), href: "/bang-gia.html", text: "Bảng giá" })
            ])
        ]);

        const authBox = el("div", { class: "vt-nav-auth" });
        if (auth && auth.accessToken) {
            const portal = getPortalMeta(auth.vaiTro);
            authBox.appendChild(el("span", { class: "vt-user-pill", text: auth.hoTen || auth.email }));
            authBox.appendChild(el("a", { class: "vt-btn vt-btn-primary vt-btn-sm", href: portal.href, text: portal.label }));
            authBox.appendChild(el("button", {
                type: "button",
                class: "vt-btn vt-btn-ghost vt-btn-sm",
                text: "Đăng xuất",
                onClick: () => {
                    clearAuth();
                    toast("Đã đăng xuất khỏi hệ thống VeriTag.", "info");
                    window.location.href = "/index.html";
                }
            }));
        } else {
            authBox.appendChild(el("a", { class: "vt-btn vt-btn-outline vt-btn-sm", href: "/login.html", text: "Đăng nhập" }));
            authBox.appendChild(el("a", { class: "vt-btn vt-btn-primary vt-btn-sm", href: "/login.html?tab=customer-register", text: "Đăng ký" }));
        }

        inner.appendChild(brand);
        inner.appendChild(mobileActions);
        inner.appendChild(links);
        inner.appendChild(authBox);
        nav.appendChild(inner);
        host.appendChild(nav);

        document.addEventListener("click", () => {
            nav.querySelectorAll(".vt-nav-item.open").forEach((n) => n.classList.remove("open"));
        });
    }

    function renderFooter() {
        const host = document.getElementById("vt-footer-mount");
        if (!host) return;
        clear(host);

        const footer = el("footer", { class: "vt-footer" }, [
            el("div", { class: "vt-container" }, [
                el("div", { class: "vt-grid-4" }, [
                    el("div", {}, [
                        el("h4", { text: "VeriTag" }),
                        el("p", { text: "Nền tảng tem xác thực điện tử 2 lớp, truy xuất nguồn gốc minh bạch, bảo hành điện tử 3 bước và tích điểm E-Voucher không cần cài app." })
                    ]),
                    el("div", {}, [
                        el("h4", { text: "Giải pháp" }),
                        el("p", {}, [el("a", { href: "/in-tem.html", text: "Dịch vụ in tem chống giả" })]),
                        el("p", {}, [el("a", { href: "/bang-gia.html", text: "Bảng giá gói dịch vụ" })]),
                        el("p", {}, [el("a", { href: "/mua-goi.html", text: "Mua gói & Xuất hóa đơn GTGT" })]),
                        el("p", {}, [el("a", { href: "/s/VT6P2Q7V5D", text: "Thử quét tem VT6P2Q7V5D" })])
                    ]),
                    el("div", {}, [
                        el("h4", { text: "Công cụ miễn phí" }),
                        el("p", {}, [el("a", { href: "/quet-qr.html", text: "Quét QR & mã vạch online" })]),
                        el("p", {}, [el("a", { href: "/tao-qr.html", text: "Tạo mã QR miễn phí (PNG/SVG)" })])
                    ]),
                    el("div", {}, [
                        el("h4", { text: "Cổng truy cập" }),
                        el("p", {}, [el("a", { href: "/customer.html", text: "Cổng Khách hàng" })]),
                        el("p", {}, [el("a", { href: "/login.html?tab=partner-register", text: "Đăng ký Đối tác" })]),
                        el("p", {}, [el("a", { href: "/swagger", text: "Tài liệu API (Swagger)" })])
                    ])
                ]),
                el("div", { class: "vt-footer-bottom" }, [
                    el("span", { text: "© 2026 VeriTag — Hệ thống tem xác thực điện tử & truy xuất nguồn gốc." }),
                    el("span", { text: "Bảo mật chuẩn PBKDF2 / HMAC-SHA256 • Không lưu IP & PIN bản rõ" })
                ])
            ])
        ]);

        host.appendChild(footer);
    }

    function encodeUtf8Bytes(str) {
        const text = String(str ?? "");
        if (typeof TextEncoder !== "undefined") {
            return Array.from(new TextEncoder().encode(text));
        }
        if (window.qrcode && window.qrcode.stringToBytesFuncs && window.qrcode.stringToBytesFuncs["UTF-8"]) {
            return window.qrcode.stringToBytesFuncs["UTF-8"](text);
        }
        throw new Error("Trình duyệt không hỗ trợ mã hóa UTF-8.");
    }

    function ensureQrUtf8Mode() {
        if (typeof window.qrcode === "function") {
            window.qrcode.stringToBytes = encodeUtf8Bytes;
        }
    }

    ensureQrUtf8Mode();

    function createQrMatrix(text, eccLevel = "M") {
        if (typeof window.qrcode !== "function") {
            throw new Error("Thư viện tạo mã QR chưa được tải.");
        }
        ensureQrUtf8Mode();
        const qr = window.qrcode(0, eccLevel);
        qr.addData(String(text ?? ""), "Byte");
        qr.make();
        return qr;
    }

    function renderQrToCanvas(canvas, text, sizePx = 512, fgColor = "#0A2558", bgColor = "#FFFFFF") {
        const qr = createQrMatrix(text, "M");
        const count = qr.getModuleCount();
        const margin = 4;
        const totalModules = count + margin * 2;
        canvas.width = sizePx;
        canvas.height = sizePx;
        const ctx = canvas.getContext("2d");
        ctx.fillStyle = bgColor;
        ctx.fillRect(0, 0, sizePx, sizePx);

        const cell = sizePx / totalModules;
        ctx.fillStyle = fgColor;
        for (let r = 0; r < count; r++) {
            for (let c = 0; c < count; c++) {
                if (qr.isDark(r, c)) {
                    const x = Math.floor((c + margin) * cell);
                    const y = Math.floor((r + margin) * cell);
                    const x2 = Math.floor((c + margin + 1) * cell);
                    const y2 = Math.floor((r + margin + 1) * cell);
                    ctx.fillRect(x, y, Math.max(1, x2 - x), Math.max(1, y2 - y));
                }
            }
        }
    }

    function buildQrSvgString(text, fgColor = "#0A2558", bgColor = "#FFFFFF") {
        const qr = createQrMatrix(text, "M");
        const count = qr.getModuleCount();
        const margin = 4;
        const total = count + margin * 2;
        const rects = [];
        for (let r = 0; r < count; r++) {
            for (let c = 0; c < count; c++) {
                if (qr.isDark(r, c)) {
                    rects.push('<rect x="' + (c + margin) + '" y="' + (r + margin) + '" width="1" height="1" fill="' + fgColor + '"/>');
                }
            }
        }
        return '<?xml version="1.0" encoding="UTF-8"?>' +
            '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + total + ' ' + total + '" shape-rendering="crispEdges">' +
            '<rect width="100%" height="100%" fill="' + bgColor + '"/>' +
            rects.join("") +
            "</svg>";
    }

    function renderBarChartSvg(container, items, labelKey, valueKey, barColor = "#0B5ED7") {
        clear(container);
        if (!items || items.length === 0) {
            container.appendChild(el("p", { class: "vt-small vt-muted", text: "Chưa có dữ liệu biểu đồ." }));
            return;
        }
        const NS = "http://www.w3.org/2000/svg";
        const width = 620;
        const height = 210;
        const padLeft = 36;
        const padBottom = 34;
        const padTop = 24;
        const padRight = 16;
        const chartW = width - padLeft - padRight;
        const chartH = height - padTop - padBottom;
        const maxVal = Math.max(1, ...items.map((x) => Number(x[valueKey] || 0)));

        const svg = document.createElementNS(NS, "svg");
        svg.setAttribute("viewBox", "0 0 " + width + " " + height);
        svg.setAttribute("style", "width:100%; height:auto; display:block;");

        // Grid lines
        for (let g = 0; g <= 4; g++) {
            const y = padTop + (chartH * g) / 4;
            const line = document.createElementNS(NS, "line");
            line.setAttribute("x1", String(padLeft));
            line.setAttribute("x2", String(width - padRight));
            line.setAttribute("y1", String(y));
            line.setAttribute("y2", String(y));
            line.setAttribute("stroke", "#E2E8F0");
            line.setAttribute("stroke-dasharray", g === 4 ? "0" : "4 4");
            svg.appendChild(line);

            const val = Math.round(maxVal * (1 - g / 4));
            const tick = document.createElementNS(NS, "text");
            tick.setAttribute("x", String(padLeft - 6));
            tick.setAttribute("y", String(y + 4));
            tick.setAttribute("text-anchor", "end");
            tick.setAttribute("font-size", "11");
            tick.setAttribute("fill", "#64748B");
            tick.textContent = String(val);
            svg.appendChild(tick);
        }

        const slotW = chartW / items.length;
        const barW = Math.min(44, Math.max(16, slotW * 0.56));

        items.forEach((item, idx) => {
            const val = Number(item[valueKey] || 0);
            const h = (val / maxVal) * chartH;
            const x = padLeft + idx * slotW + (slotW - barW) / 2;
            const y = padTop + chartH - h;

            const rect = document.createElementNS(NS, "rect");
            rect.setAttribute("x", String(x));
            rect.setAttribute("y", String(y));
            rect.setAttribute("width", String(barW));
            rect.setAttribute("height", String(Math.max(2, h)));
            rect.setAttribute("rx", "6");
            rect.setAttribute("fill", barColor);
            svg.appendChild(rect);

            const vText = document.createElementNS(NS, "text");
            vText.setAttribute("x", String(x + barW / 2));
            vText.setAttribute("y", String(y - 6));
            vText.setAttribute("text-anchor", "middle");
            vText.setAttribute("font-size", "11");
            vText.setAttribute("font-weight", "700");
            vText.setAttribute("fill", "#0F172A");
            vText.textContent = String(val);
            svg.appendChild(vText);

            const rawLabel = String(item[labelKey] || "");
            const shortLabel = rawLabel.length === 10 && rawLabel[4] === "-" ? rawLabel.slice(5) : rawLabel;
            const lText = document.createElementNS(NS, "text");
            lText.setAttribute("x", String(x + barW / 2));
            lText.setAttribute("y", String(height - 10));
            lText.setAttribute("text-anchor", "middle");
            lText.setAttribute("font-size", "11");
            lText.setAttribute("fill", "#475569");
            lText.textContent = shortLabel;
            svg.appendChild(lText);
        });

        container.appendChild(svg);
    }

    function formatPinGroup(pin) {
        const s = String(pin || "").replace(/\D/g, "");
        return s.length === 6 ? (s.slice(0, 3) + " " + s.slice(3)) : s;
    }

    window.VeriTag = {
        el,
        clear,
        getAuth,
        setAuth,
        clearAuth,
        getToken,
        getPortalMeta,
        toast,
        apiFetch,
        formatMoney,
        formatDate,
        formatDateTime,
        formatPinGroup,
        labelVerificationBadge,
        labelClaimStatus,
        labelStampStatus,
        initShell: (activeKey) => {
            renderNavbar(activeKey);
            renderFooter();
        },
        renderQrToCanvas,
        buildQrSvgString,
        renderBarChartSvg
    };
})();
