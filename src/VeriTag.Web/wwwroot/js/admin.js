(() => {
    "use strict";

    const guardEl = document.getElementById("admin-guard");
    const shellEl = document.getElementById("admin-shell");
    const navEl = document.getElementById("admin-sb-nav");
    const titleEl = document.getElementById("admin-page-title");
    const subEl = document.getElementById("admin-subtitle");
    const contentEl = document.getElementById("admin-content");
    const modalBackdrop = document.getElementById("print-modal-backdrop");
    const modalEl = document.getElementById("print-modal");

    const auth = VeriTag.getAuth();
    if (!auth || auth.vaiTro !== "ADMIN") {
        guardEl.classList.remove("vt-hidden");
        guardEl.appendChild(VeriTag.el("div", { class: "vt-card" }, [
            VeriTag.el("h1", { style: "margin:0 0 8px; color:#0a2558; font-size:1.4rem;", text: "Khu vực dành riêng cho Quản trị viên (ADMIN)" }),
            VeriTag.el("p", { class: "vt-muted", text: "Vui lòng đăng nhập bằng tài khoản ADMIN (vd: admin@veritag.local)." }),
            VeriTag.el("a", { href: "/login.html?returnUrl=/admin.html", class: "vt-btn vt-btn-primary", text: "Đi tới Đăng nhập" })
        ]));
        return;
    }

    shellEl.classList.remove("vt-hidden");
    subEl.textContent = auth.hoTen + " • " + auth.email;

    document.getElementById("btn-admin-logout").addEventListener("click", () => {
        VeriTag.clearAuth();
        window.location.href = "/login.html";
    });

    const tabs = [
        { id: "overview", label: "📊 Tổng quan" },
        { id: "partners", label: "🏢 Duyệt Đối tác" },
        { id: "batches", label: "🏷 Thẩm định lô & Phát hành" },
        { id: "lookup-bulk", label: "🔍 Tra cứu nội bộ & Khóa mã" },
        { id: "invoices", label: "🧾 Hóa đơn dịch vụ GTGT" },
        { id: "rewards", label: "🎁 Quà tặng & E-Voucher" },
        { id: "alerts-audit", label: "🛡 Cảnh báo, Khiếu nại & Audit" }
    ];
    let activeTab = "overview";

    function renderSidebar() {
        VeriTag.clear(navEl);
        for (const t of tabs) {
            navEl.appendChild(VeriTag.el("button", {
                type: "button",
                class: "vt-sb-btn" + (t.id === activeTab ? " active" : ""),
                text: t.label,
                onClick: () => {
                    activeTab = t.id;
                    renderSidebar();
                    loadTab();
                }
            }));
        }
    }

    function kpiCard(label, value) {
        return VeriTag.el("div", { class: "vt-kpi-card" }, [
            VeriTag.el("div", { class: "vt-kpi-label", text: label }),
            VeriTag.el("div", { class: "vt-kpi-val", text: String(value ?? 0) })
        ]);
    }

    // ==================== 1. TỔNG QUAN ====================
    async function renderOverview() {
        titleEl.textContent = "Tổng quan toàn hệ thống VeriTag";
        VeriTag.clear(contentEl);
        const res = await VeriTag.apiFetch("/api/admin/dashboard");
        if (!res.ok || !res.data) return;

        const d = res.data;
        const k = d.kpi;

        contentEl.appendChild(VeriTag.el("div", { class: "vt-kpi-grid" }, [
            kpiCard("Tài khoản", k.tongTaiKhoan),
            kpiCard("Đối tác (Chờ duyệt: " + k.doiTacChoDuyet + ")", k.tongDoiTac),
            kpiCard("Sản phẩm", k.tongSanPham),
            kpiCard("Lô hàng (Chờ duyệt: " + k.loChoThamDinh + ")", k.tongLo),
            kpiCard("Tổng tem VT...", k.tongTem),
            kpiCard("Tổng lượt quét", k.tongLuotQuet),
            kpiCard("Cảnh báo mới", k.canhBaoMoi),
            kpiCard("Khiếu nại mới", k.khieuNaiMoi)
        ]));

        const scanChartHost = VeriTag.el("div");
        const statusChartHost = VeriTag.el("div");
        contentEl.appendChild(VeriTag.el("div", { class: "vt-grid-2" }, [
            VeriTag.el("section", { class: "vt-card" }, [
                VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Lượt quét 7 ngày gần nhất" }),
                scanChartHost
            ]),
            VeriTag.el("section", { class: "vt-card" }, [
                VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Phân bổ trạng thái tem" }),
                statusChartHost
            ])
        ]));

        VeriTag.renderBarChartSvg(scanChartHost, d.bieuDoQuet7Ngay, "ngay", "soLuotQuet", "#0B5ED7");
        VeriTag.renderBarChartSvg(statusChartHost, d.thongKeTrangThaiTem, "trangThai", "soLuong", "#0A2558");

        const alertList = VeriTag.el("div", { style: "display:flex; flex-wrap:wrap; gap:10px;" },
            (d.thongKeCanhBao || []).map((a) =>
                VeriTag.el("span", { class: "vt-badge vt-badge-amber", text: a.loaiCanhBao + " (" + a.trangThai + "): " + a.soLuong })
            )
        );
        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 10px; font-size:1.05rem;", text: "Thống kê cảnh báo gian lận" }),
            alertList
        ]));
    }

    // ==================== 2. DUYỆT ĐỐI TÁC ====================
    async function renderPartners() {
        titleEl.textContent = "Duyệt Đối tác & Quyền bán chính hãng";
        VeriTag.clear(contentEl);

        const res = await VeriTag.apiFetch("/api/admin/partners");
        const list = (res.ok && Array.isArray(res.data)) ? res.data : [];

        const tbody = VeriTag.el("tbody");
        for (const p of list) {
            const updatePartner = async (patch, msg) => {
                const r = await VeriTag.apiFetch("/api/admin/partners/" + p.id + "/approve", { method: "PATCH", body: patch });
                if (r.ok) {
                    VeriTag.toast(msg, "success");
                    renderPartners();
                }
            };

            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", {}, [
                    VeriTag.el("strong", { text: p.tenDonVi }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: p.email + " • MST: " + p.maSoThue }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: p.tinhThanh + " — " + p.diaChi })
                ]),
                VeriTag.el("td", {}, [
                    VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: p.loaiDoiTac }),
                    p.goiDichVu === "MUA_LE"
                        ? VeriTag.el("div", { class: "vt-mt-1" }, [
                            VeriTag.el("span", {
                                class: "vt-badge vt-badge-amber",
                                text: "Mua lẻ (MUA_LE)" + (p.soLuongMaDuKien ? (" • " + Number(p.soLuongMaDuKien).toLocaleString("vi-VN") + " mã") : "")
                            })
                        ])
                        : VeriTag.el("div", { class: "vt-small vt-muted vt-mt-1", text: "Gói: " + p.goiDichVu }),
                    (p.goiDichVu === "MUA_LE" && p.hoSoPhapLy && !p.hoSoPhapLy.startsWith("/"))
                        ? VeriTag.el("div", { class: "vt-small vt-muted vt-mt-1", text: p.hoSoPhapLy })
                        : null,
                    VeriTag.el("div", {
                        class: "vt-small vt-mt-1",
                        style: p.hanMucMaQr > 0 ? "color:#0a2558; font-weight:700;" : "color:#64748b;",
                        text: p.hanMucMaQr > 0
                            ? ("Hạn mức QR: còn " + Number(p.soMaConLai || 0).toLocaleString("vi-VN") + " / " + Number(p.hanMucMaQr || 0).toLocaleString("vi-VN") + " mã")
                            : "Hạn mức QR: 0 mã (chưa mua)"
                    })
                ]),
                VeriTag.el("td", {}, [
                    VeriTag.el("span", { class: p.daDuyet ? "vt-badge vt-badge-green" : "vt-badge vt-badge-amber", text: p.daDuyet ? "Đã duyệt" : "Chờ duyệt" }),
                    VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Bán chính hãng: " + (p.choPhepBanChinhHang ? "Bật" : "Tắt") }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: "Tài khoản: " + (p.dangHoatDong ? "Hoạt động" : "Đang khóa") })
                ]),
                VeriTag.el("td", {}, [
                    VeriTag.el("div", { class: "vt-cta-row" }, [
                        VeriTag.el("button", {
                            type: "button",
                            class: p.daDuyet ? "vt-btn vt-btn-ghost vt-btn-sm" : "vt-btn vt-btn-primary vt-btn-sm",
                            text: p.daDuyet ? "Thu hồi duyệt" : "Duyệt đối tác",
                            onClick: () => updatePartner({ daDuyet: !p.daDuyet }, "Đã cập nhật trạng thái duyệt cho " + p.tenDonVi)
                        }),
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-outline vt-btn-sm",
                            text: p.choPhepBanChinhHang ? "Tắt bán chính hãng" : "Bật bán chính hãng",
                            onClick: () => updatePartner({ choPhepBanChinhHang: !p.choPhepBanChinhHang }, "Đã đổi quyền bán chính hãng.")
                        }),
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-danger vt-btn-sm",
                            text: p.dangHoatDong ? "Khóa TK" : "Mở TK",
                            onClick: () => updatePartner({ dangHoatDong: !p.dangHoatDong }, "Đã cập nhật trạng thái tài khoản.")
                        })
                    ])
                ])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Danh sách hồ sơ đối tác (" + list.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Đơn vị / Hồ sơ" }),
                        VeriTag.el("th", { text: "Loại & Gói" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Thao tác quản trị" })
                    ])]),
                    tbody
                ])
            ])
        ]));
    }

    // ==================== 3. THẨM ĐỊNH LÔ & MODAL IN TEM 1 LẦN ====================
    function openOneTimePrintModal(genData) {
        VeriTag.clear(modalEl);
        const items = genData.items || [];

        const exportCsv = () => {
            const lines = ["SoSeri,MaTem,Pin6So,PinNhom,MaDongGoi,LinkQuet"];
            for (const it of items) {
                const url = window.location.origin + "/s/" + it.maTem;
                lines.push([it.soSeriTrongLo, it.maTem, it.pin6So, VeriTag.formatPinGroup(it.pin6So), it.maDongGoi || "", url].join(","));
            }
            const blob = new Blob(["\uFEFF" + lines.join("\r\n")], { type: "text/csv;charset=utf-8" });
            const url = URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            a.download = "veritag-" + genData.soLo + "-pins-ONCE.csv";
            a.click();
            setTimeout(() => URL.revokeObjectURL(url), 1000);
            VeriTag.toast("Đã xuất file CSV chứa mã tem và PIN 1 lần.", "success");
        };

        const headerRow = VeriTag.el("div", { class: "no-print", style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;" }, [
            VeriTag.el("h2", { style: "margin:0; font-size:1.2rem; color:#0a2558;", text: "Xuất & In bộ tem 1 lần — Lô " + genData.soLo }),
            VeriTag.el("div", { class: "vt-cta-row" }, [
                VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-primary vt-btn-sm", text: "⬇ Tải CSV ngay", onClick: exportCsv }),
                VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-navy vt-btn-sm", text: "🖨 In ngay", onClick: () => window.print() }),
                VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-ghost vt-btn-sm",
                    text: "Đóng",
                    onClick: () => modalBackdrop.classList.add("vt-hidden")
                })
            ])
        ]);

        const warningBox = VeriTag.el("div", { class: "vt-status-box danger no-print", style: "margin-bottom:14px;" }, [
            VeriTag.el("strong", { text: "⚠ CẢNH BÁO BẢO MẬT QUAN TRỌNG" }),
            VeriTag.el("div", {
                class: "vt-small vt-mt-1",
                text: "Hệ thống VeriTag chỉ lưu mã băm PBKDF2 của PIN vào CSDL và KHÔNG lưu bản rõ. Sau khi đóng cửa sổ này sẽ KHÔNG thể xem lại PIN 6 số. Hãy tải CSV hoặc in ngay."
            })
        ]);

        const grid = VeriTag.el("div", { class: "vt-print-grid-3" });
        for (const it of items) {
            const qrCanvas = VeriTag.el("canvas", { class: "vt-cut-qr" });
            const scanUrl = window.location.origin + "/s/" + it.maTem;
            grid.appendChild(VeriTag.el("div", { class: "vt-cut-card" }, [
                qrCanvas,
                VeriTag.el("div", { style: "min-width:0;" }, [
                    VeriTag.el("strong", { class: "vt-mono", style: "font-size:0.84rem; color:#0a2558; display:block;", text: it.maTem }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: "Lô " + genData.soLo + " • #" + it.soSeriTrongLo }),
                    VeriTag.el("div", { class: "vt-mono", style: "font-size:0.86rem; font-weight:800; color:#b91c1c; margin-top:3px;", text: "PIN: " + VeriTag.formatPinGroup(it.pin6So) }),
                    it.maDongGoi ? VeriTag.el("div", { class: "vt-small vt-muted", text: it.maDongGoi }) : null
                ])
            ]));
            try { VeriTag.renderQrToCanvas(qrCanvas, scanUrl, 180, "#0A2558", "#FFFFFF"); } catch {}
        }

        modalEl.appendChild(headerRow);
        modalEl.appendChild(warningBox);
        modalEl.appendChild(grid);
        modalBackdrop.classList.remove("vt-hidden");
    }

    async function renderBatches() {
        titleEl.textContent = "Thẩm định lô & Phát hành tem VT...";
        VeriTag.clear(contentEl);

        const res = await VeriTag.apiFetch("/api/admin/batches");
        const list = (res.ok && Array.isArray(res.data)) ? res.data : [];

        const tbody = VeriTag.el("tbody");
        for (const b of list) {
            const actions = VeriTag.el("div", { class: "vt-cta-row" });

            if (b.soTemDaSinh === 0 && b.trangThai !== "THU_HOI" && b.trangThai !== "TU_CHOI") {
                actions.appendChild(VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-primary vt-btn-sm",
                    text: "Duyệt & Sinh mã tem",
                    onClick: async () => {
                        const r = await VeriTag.apiFetch("/api/admin/batches/" + b.id + "/approve-and-generate", {
                            method: "POST",
                            body: { soLuongTem: b.soLuongTem }
                        });
                        if (r.ok && r.data) {
                            const remMsg = typeof r.data.hanMucConLai === "number"
                                ? (" • Hạn mức DN còn: " + Number(r.data.hanMucConLai).toLocaleString("vi-VN") + " mã")
                                : "";
                            VeriTag.toast("Đã sinh " + r.data.soLuongDaSinh + " mã tem cho lô " + b.soLo + remMsg, "success");
                            openOneTimePrintModal(r.data);
                            renderBatches();
                        }
                    }
                }));
            }

            if (b.trangThai === "CHO_THAM_DINH" && b.soTemDaSinh === 0) {
                actions.appendChild(VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-outline vt-btn-sm",
                    text: "Từ chối lô",
                    onClick: async () => {
                        const lyDo = window.prompt("Nhập lý do từ chối lô " + b.soLo + " (sẽ hoàn lại hạn mức tạm giữ):");
                        if (!lyDo || !lyDo.trim()) return;
                        const r = await VeriTag.apiFetch("/api/admin/batches/" + b.id + "/reject", {
                            method: "POST",
                            body: { lyDo: lyDo.trim() }
                        });
                        if (r.ok) {
                            VeriTag.toast(r.data.message, "warning");
                            renderBatches();
                        }
                    }
                }));
            }

            if (b.trangThai === "DA_DUYET") {
                actions.appendChild(VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-navy vt-btn-sm",
                    text: "Kích hoạt lô",
                    onClick: async () => {
                        const r = await VeriTag.apiFetch("/api/admin/batches/" + b.id + "/activate", { method: "POST" });
                        if (r.ok) {
                            VeriTag.toast(r.data.message, "success");
                            renderBatches();
                        }
                    }
                }));
            }

            if (b.trangThai !== "THU_HOI") {
                actions.appendChild(VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-danger vt-btn-sm",
                    text: "Thu hồi khẩn cấp",
                    onClick: async () => {
                        const lyDo = window.prompt("Nhập lý do thu hồi khẩn cấp lô " + b.soLo + ":");
                        if (!lyDo || !lyDo.trim()) return;
                        const r = await VeriTag.apiFetch("/api/admin/batches/" + b.id + "/recall", {
                            method: "POST",
                            body: { lyDo: lyDo.trim() }
                        });
                        if (r.ok) {
                            VeriTag.toast(r.data.message, "warning");
                            renderBatches();
                        }
                    }
                }));
            }

            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: b.soLo }),
                VeriTag.el("td", {}, [
                    VeriTag.el("strong", { text: b.tenSanPham }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: b.tenDoanhNghiep })
                ]),
                VeriTag.el("td", { class: "vt-small", text: VeriTag.formatDate(b.ngaySanXuat) + " → " + VeriTag.formatDate(b.hanSuDung) }),
                VeriTag.el("td", {}, [
                    VeriTag.el("div", { text: b.soTemDaSinh + " / " + b.soLuongTem }),
                    VeriTag.el("div", {
                        class: "vt-small",
                        style: (b.soTemDaSinh === 0 && (b.soMaConLai || 0) < b.soLuongTem) ? "color:#b91c1c; font-weight:700;" : "color:#64748b;",
                        text: "Hạn mức DN: còn " + Number(b.soMaConLai || 0).toLocaleString("vi-VN") + " / " + Number(b.hanMucMaQr || 0).toLocaleString("vi-VN")
                    })
                ]),
                VeriTag.el("td", {}, [VeriTag.el("span", {
                    class: b.trangThai === "THU_HOI" ? "vt-badge vt-badge-red" : (b.trangThai === "TU_CHOI" ? "vt-badge vt-badge-amber" : "vt-badge vt-badge-blue"),
                    text: b.trangThai
                })]),
                VeriTag.el("td", {}, [actions])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Danh sách lô sản phẩm (" + list.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Số lô" }),
                        VeriTag.el("th", { text: "Sản phẩm & Doanh nghiệp" }),
                        VeriTag.el("th", { text: "NSX → HSD" }),
                        VeriTag.el("th", { text: "Tem đã sinh" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Thao tác" })
                    ])]),
                    tbody
                ])
            ])
        ]));
    }

    // ==================== 4. TRA CỨU NỘI BỘ & KHÓA/MỞ MÃ HÀNG LOẠT ====================
    function renderLookupBulk() {
        titleEl.textContent = "Tra cứu nội bộ & Khóa/Mở mã hàng loạt";
        VeriTag.clear(contentEl);

        // A. Tra cứu nội bộ
        const lookupInput = VeriTag.el("input", {
            type: "text",
            class: "vt-input",
            placeholder: "Nhập mã Tem (VTKZD2GQJ9), Tờ (TO-SL2610-01-1) hoặc Thùng (THUNG-SL2610-01-3)..."
        });
        const lookupOut = VeriTag.el("div", { class: "vt-mt-2" });

        const lookupForm = VeriTag.el("form", {
            style: "display:flex; gap:10px;",
            onSubmit: async (ev) => {
                ev.preventDefault();
                const code = lookupInput.value.trim();
                if (!code) return;
                const res = await VeriTag.apiFetch("/api/admin/stamps/lookup/" + encodeURIComponent(code));
                VeriTag.clear(lookupOut);
                if (!res.ok || !res.data) {
                    lookupOut.appendChild(VeriTag.el("div", { class: "vt-status-box warn", text: res.message }));
                    return;
                }
                const d = res.data;
                if (d.loaiTraCuu === "TEM") {
                    const t = d.tem;
                    lookupOut.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "background:var(--vt-ice);" }, [
                        VeriTag.el("div", { style: "display:flex; justify-content:space-between; flex-wrap:wrap; gap:8px;" }, [
                            VeriTag.el("strong", { class: "vt-mono", style: "font-size:1.05rem; color:#0a2558;", text: t.maTem + " (Sê-ri #" + t.soSeriTrongLo + ")" }),
                            VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: t.trangThai + " • Lượt quét: " + t.soLuotQuet })
                        ]),
                        VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Sản phẩm: " + d.lo.tenSanPham + " • Lô: " + d.lo.soLo + " (" + d.lo.trangThai + ")" }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "Đóng gói: " + (t.maDongGoi || "—") + (t.maThungCha ? (" ⊂ " + t.maThungCha) : "") + " • Chủ sở hữu hiện tại: " + (t.donViHienTai || "—") }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "Xác thực PIN: " + t.soLanXacThucPin + " lần • Lần đầu: " + VeriTag.formatDateTime(t.lanXacThucPinDauLuc) })
                    ]));

                    // Bảng lượt quét gần nhất kèm IP (băm)
                    const scanBody = VeriTag.el("tbody");
                    for (const s of (d.luotQuetGanNhat || [])) {
                        scanBody.appendChild(VeriTag.el("tr", {}, [
                            VeriTag.el("td", { class: "vt-small", text: VeriTag.formatDateTime(s.thoiGian) }),
                            VeriTag.el("td", { class: "vt-small", text: s.khuVuc || "—" }),
                            VeriTag.el("td", {}, [VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: s.ketQuaQuet })]),
                            VeriTag.el("td", { class: "vt-mono vt-small", text: (s.ipHash || "").slice(0, 18) + "…" }),
                            VeriTag.el("td", { class: "vt-mono vt-small", text: (s.deviceHash || "").slice(0, 18) + "…" })
                        ]));
                    }
                    lookupOut.appendChild(VeriTag.el("div", { class: "vt-mt-2" }, [
                        VeriTag.el("h3", { style: "margin:0 0 8px; font-size:0.96rem;", text: "Lượt quét gần nhất (IP băm HMAC — tra cứu này không cộng lượt quét)" }),
                        VeriTag.el("div", { class: "vt-table-wrap" }, [
                            VeriTag.el("table", { class: "vt-data-table" }, [
                                VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                                    VeriTag.el("th", { text: "Thời gian" }),
                                    VeriTag.el("th", { text: "Khu vực" }),
                                    VeriTag.el("th", { text: "Kết quả" }),
                                    VeriTag.el("th", { text: "IP (băm)" }),
                                    VeriTag.el("th", { text: "Thiết bị (băm)" })
                                ])]),
                                scanBody
                            ])
                        ])
                    ]));

                    // Hành trình & Cảnh báo
                    if ((d.hanhTrinh || []).length > 0) {
                        const tl = VeriTag.el("div", { class: "vt-timeline vt-mt-2" }, d.hanhTrinh.map((h) => {
                            const b = VeriTag.labelVerificationBadge(h.nhanXacThuc);
                            return VeriTag.el("div", { class: "vt-timeline-item" }, [
                                VeriTag.el("strong", { class: "vt-small", text: h.hanhDong + " " }),
                                VeriTag.el("span", { class: b.cls, text: b.text }),
                                VeriTag.el("div", { class: "vt-small vt-muted", text: (h.tenDonVi || "") + " • " + (h.moTa || "") + " (" + VeriTag.formatDateTime(h.thoiGian) + ")" })
                            ]);
                        }));
                        lookupOut.appendChild(VeriTag.el("div", { class: "vt-mt-2" }, [
                            VeriTag.el("h3", { style: "margin:0 0 8px; font-size:0.96rem;", text: "Lịch sử hành trình (" + d.hanhTrinh.length + ")" }),
                            tl
                        ]));
                    }

                    if ((d.canhBao || []).length > 0 || (d.phanAnh || []).length > 0) {
                        lookupOut.appendChild(VeriTag.el("div", { class: "vt-status-box warn vt-mt-2" }, [
                            VeriTag.el("strong", { text: "Cảnh báo gian lận (" + d.canhBao.length + ") & Phản ánh (" + d.phanAnh.length + ")" }),
                            ...d.canhBao.map((a) => VeriTag.el("div", { class: "vt-small vt-mt-1", text: "• [" + a.loaiCanhBao + "] " + a.moTa })),
                            ...d.phanAnh.map((c) => VeriTag.el("div", { class: "vt-small vt-mt-1", text: "• [" + c.maTicket + "] " + c.tieuDe + " (" + c.trangThai + ")" }))
                        ]));
                    }
                } else {
                    lookupOut.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "background:var(--vt-ice);" }, [
                        VeriTag.el("strong", { class: "vt-mono", text: d.dongGoi.maDongGoi + " (" + d.dongGoi.loaiDongGoi + ")" }),
                        VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Sản phẩm: " + d.lo.tenSanPham + " • Lô: " + d.lo.soLo }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "Đơn vị hiện tại: " + (d.dongGoi.donViHienTai || "—") + " • Số tem thuộc đơn vị đóng gói: " + (d.danhSachTem || []).length }),
                        VeriTag.el("div", { class: "vt-small vt-mono vt-mt-1", text: (d.danhSachTem || []).map((x) => x.maTem + " (" + x.trangThai + ")").join(", ") })
                    ]));
                }
            }
        }, [
            lookupInput,
            VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary", style: "white-space:nowrap;", text: "Tra cứu nội bộ" })
        ]);

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 6px; font-size:1.05rem;", text: "Tra cứu nội bộ theo mã tem / tờ / thùng" }),
            VeriTag.el("p", { class: "vt-small vt-muted", style: "margin:0 0 12px;", text: "Tra cứu nội bộ KHÔNG cộng lượt quét người tiêu dùng, KHÔNG thêm vào LICH_SU_QUET và luôn tự động ghi AUDIT_LOG (VIEW_ADMIN_LOOKUP)." }),
            lookupForm,
            lookupOut
        ]));

        // B. Khóa/Mở mã hàng loạt (1..1.000 mã)
        const bulkTextarea = VeriTag.el("textarea", {
            class: "vt-textarea vt-mono",
            rows: 5,
            placeholder: "Dán từ 1 đến 1.000 mã tem (mỗi dòng 1 mã):\nVTBEB9WGXG\nVTSZU7PN28"
        });
        const countLabel = VeriTag.el("span", { class: "vt-small vt-muted", text: "0 / 1.000 mã" });
        bulkTextarea.addEventListener("input", () => {
            const lines = bulkTextarea.value.split(/\r?\n/).map((s) => s.trim()).filter(Boolean);
            countLabel.textContent = lines.length + " / 1.000 mã";
        });
        const reasonInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Bắt buộc nhập lý do khóa/mở mã...", required: true });
        const bulkOut = VeriTag.el("div", { class: "vt-mt-2" });

        async function submitBulk(actionCode) {
            const maTems = bulkTextarea.value.split(/\r?\n/).map((s) => s.trim()).filter(Boolean);
            const lyDo = reasonInput.value.trim();
            if (maTems.length === 0 || maTems.length > 1000) {
                VeriTag.toast("Vui lòng dán từ 1 đến 1.000 mã tem.", "warning");
                return;
            }
            if (!lyDo) {
                VeriTag.toast("Bắt buộc nhập lý do khóa/mở mã.", "warning");
                return;
            }
            const res = await VeriTag.apiFetch("/api/admin/stamps/bulk-status", {
                method: "POST",
                body: { maTems, hanhDong: actionCode, lyDo }
            });
            VeriTag.clear(bulkOut);
            if (res.ok && res.data) {
                VeriTag.toast(res.data.message, "success");
                bulkOut.appendChild(VeriTag.el("div", { class: "vt-status-box ok", text: res.data.message }));
            } else {
                bulkOut.appendChild(VeriTag.el("div", { class: "vt-status-box danger", text: res.message }));
            }
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center;" }, [
                VeriTag.el("h2", { style: "margin:0; font-size:1.05rem;", text: "Khóa / Mở khóa mã hàng loạt (1..1.000 mã / Transaction)" }),
                countLabel
            ]),
            VeriTag.el("div", { class: "vt-field vt-mt-2" }, [VeriTag.el("label", { text: "Danh sách mã tem (mỗi dòng 1 mã)" }), bulkTextarea]),
            VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Lý do thực hiện (bắt buộc — lưu LENH_KHOA_MO_MA & AUDIT_LOG)" }), reasonInput]),
            VeriTag.el("div", { class: "vt-cta-row" }, [
                VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-danger", text: "Khóa danh sách tem", onClick: () => submitBulk("KHOA_TEM") }),
                VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-primary", text: "Mở khóa danh sách tem", onClick: () => submitBulk("MO_KHOA_TEM") })
            ]),
            bulkOut
        ]));
    }

    // ==================== 5. QUẢN LÝ QUÀ TẶNG / E-VOUCHER ====================
    async function renderRewards() {
        titleEl.textContent = "Quản lý Quà tặng & E-Voucher đổi điểm";
        VeriTag.clear(contentEl);

        const res = await VeriTag.apiFetch("/api/admin/rewards");
        const list = (res.ok && Array.isArray(res.data)) ? res.data : [];

        let editingId = null;
        const rName = VeriTag.el("input", { type: "text", class: "vt-input", required: true });
        const rType = VeriTag.el("select", { class: "vt-select" }, [
            VeriTag.el("option", { value: "VOUCHER", text: "VOUCHER" }),
            VeriTag.el("option", { value: "THE_CAO", text: "THE_CAO" }),
            VeriTag.el("option", { value: "SAN_PHAM", text: "SAN_PHAM" })
        ]);
        const rPts = VeriTag.el("input", { type: "number", min: 1, value: "50", class: "vt-input", required: true });
        const rStock = VeriTag.el("input", { type: "number", min: 0, value: "100", class: "vt-input", required: true });
        const rVal = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "50.000đ", required: true });
        const rDays = VeriTag.el("input", { type: "number", min: 1, value: "30", class: "vt-input", required: true });
        const rDesc = VeriTag.el("input", { type: "text", class: "vt-input" });
        const rActive = VeriTag.el("input", { type: "checkbox", checked: true });
        const fTitle = VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Thêm quà tặng / E-Voucher mới" });

        const form = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                const payload = {
                    tenQua: rName.value.trim(),
                    loaiQua: rType.value,
                    diemCanDoi: parseInt(rPts.value, 10),
                    tonKho: parseInt(rStock.value, 10),
                    giaTriHienThi: rVal.value.trim(),
                    hanSuDungNgay: parseInt(rDays.value, 10),
                    moTa: rDesc.value.trim() || null,
                    dangHoatDong: rActive.checked
                };
                const url = editingId ? ("/api/admin/rewards/" + editingId) : "/api/admin/rewards";
                const method = editingId ? "PUT" : "POST";
                const r = await VeriTag.apiFetch(url, { method, body: payload });
                if (r.ok) {
                    VeriTag.toast("Đã lưu thông tin quà tặng.", "success");
                    renderRewards();
                }
            }
        }, [
            VeriTag.el("div", { class: "vt-grid-4" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Tên quà" }), rName]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Loại quà" }), rType]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Điểm cần đổi" }), rPts]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Tồn kho" }), rStock]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Giá trị hiển thị" }), rVal]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Hạn dùng (ngày)" }), rDays]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mô tả" }), rDesc]),
                VeriTag.el("div", { class: "vt-field" }, [
                    VeriTag.el("label", { text: "Trạng thái" }),
                    VeriTag.el("label", { style: "display:flex; align-items:center; gap:8px; margin-top:8px;" }, [rActive, document.createTextNode("Đang hoạt động")])
                ])
            ]),
            VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary", text: "Lưu quà tặng" })
        ]);

        const tbody = VeriTag.el("tbody");
        for (const q of list) {
            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { text: q.tenQua }),
                VeriTag.el("td", { text: q.loaiQua }),
                VeriTag.el("td", { text: q.diemCanDoi + " điểm" }),
                VeriTag.el("td", { text: String(q.tonKho) }),
                VeriTag.el("td", {}, [VeriTag.el("span", { class: q.dangHoatDong ? "vt-badge vt-badge-green" : "vt-badge vt-badge-navy", text: q.dangHoatDong ? "Đang bật" : "Đã tắt" })]),
                VeriTag.el("td", {}, [
                    VeriTag.el("div", { class: "vt-cta-row" }, [
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-outline vt-btn-sm",
                            text: "Sửa",
                            onClick: () => {
                                editingId = q.id;
                                fTitle.textContent = "Cập nhật quà #" + q.id;
                                rName.value = q.tenQua;
                                rType.value = q.loaiQua;
                                rPts.value = q.diemCanDoi;
                                rStock.value = q.tonKho;
                                rVal.value = q.giaTriHienThi;
                                rDays.value = q.hanSuDungNgay;
                                rDesc.value = q.moTa || "";
                                rActive.checked = !!q.dangHoatDong;
                            }
                        }),
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-danger vt-btn-sm",
                            text: "Tắt / Xóa",
                            onClick: async () => {
                                const r = await VeriTag.apiFetch("/api/admin/rewards/" + q.id, { method: "DELETE" });
                                if (r.ok) {
                                    VeriTag.toast(r.data.message, "info");
                                    renderRewards();
                                }
                            }
                        })
                    ])
                ])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [fTitle, form]));
        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Danh mục quà tặng (" + list.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Tên quà" }),
                        VeriTag.el("th", { text: "Loại" }),
                        VeriTag.el("th", { text: "Điểm" }),
                        VeriTag.el("th", { text: "Tồn kho" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Thao tác" })
                    ])]),
                    tbody
                ])
            ])
        ]));
    }

    // ==================== 6. CẢNH BÁO, KHIẾU NẠI & AUDIT LOG ====================
    async function renderAlertsAudit(filterAction = "") {
        titleEl.textContent = "Cảnh báo gian lận, Khiếu nại & Audit Log bất biến";
        VeriTag.clear(contentEl);

        const auditUrl = "/api/admin/audit-logs?limit=80" + (filterAction ? "&hanhDong=" + encodeURIComponent(filterAction) : "");
        const [aRes, cRes, logRes] = await Promise.all([
            VeriTag.apiFetch("/api/admin/alerts"),
            VeriTag.apiFetch("/api/admin/complaints"),
            VeriTag.apiFetch(auditUrl)
        ]);
        const alerts = (aRes.ok && Array.isArray(aRes.data)) ? aRes.data : [];
        const complaints = (cRes.ok && Array.isArray(cRes.data)) ? cRes.data : [];
        const logs = (logRes.ok && Array.isArray(logRes.data)) ? logRes.data : [];

        // Cảnh báo gian lận
        const aBody = VeriTag.el("tbody");
        for (const a of alerts) {
            const sel = VeriTag.el("select", { class: "vt-select", style: "padding:5px 8px; font-size:0.82rem;" }, [
                VeriTag.el("option", { value: "MOI", text: "Mới" }),
                VeriTag.el("option", { value: "DANG_KIEM_TRA", text: "Đang kiểm tra" }),
                VeriTag.el("option", { value: "DA_XU_LY", text: "Đã xử lý" }),
                VeriTag.el("option", { value: "BO_QUA", text: "Bỏ qua" })
            ]);
            sel.value = a.trangThai;
            aBody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", {}, [VeriTag.el("span", { class: "vt-badge vt-badge-red", text: a.loaiCanhBao })]),
                VeriTag.el("td", { class: "vt-mono vt-small", text: a.maTem || a.soLo || "—" }),
                VeriTag.el("td", { class: "vt-small", text: a.moTa }),
                VeriTag.el("td", { class: "vt-small vt-muted", text: VeriTag.formatDateTime(a.thoiGianPhatHien) }),
                VeriTag.el("td", {}, [
                    VeriTag.el("div", { style: "display:flex; gap:6px;" }, [
                        sel,
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-primary vt-btn-sm",
                            text: "Lưu",
                            onClick: async () => {
                                const r = await VeriTag.apiFetch("/api/admin/alerts/" + a.id, { method: "PATCH", body: { trangThai: sel.value } });
                                if (r.ok) {
                                    VeriTag.toast("Đã cập nhật cảnh báo #" + a.id, "success");
                                    renderAlertsAudit(filterAction);
                                }
                            }
                        })
                    ])
                ])
            ]));
        }

        // Khiếu nại
        const cBody = VeriTag.el("tbody");
        for (const c of complaints) {
            const sel = VeriTag.el("select", { class: "vt-select", style: "padding:5px 8px; font-size:0.82rem;" }, [
                VeriTag.el("option", { value: "MOI_TIEP_NHAN", text: "Mới tiếp nhận" }),
                VeriTag.el("option", { value: "DANG_XAC_MINH", text: "Đang xác minh" }),
                VeriTag.el("option", { value: "DA_XU_LY", text: "Đã xử lý" }),
                VeriTag.el("option", { value: "TU_CHOI", text: "Từ chối" })
            ]);
            sel.value = c.trangThai;
            const kl = VeriTag.el("input", { type: "text", class: "vt-input", style: "padding:5px 8px; font-size:0.82rem;", value: c.ketLuan || "", placeholder: "Kết luận xử lý..." });
            cBody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: c.maTicket }),
                VeriTag.el("td", {}, [
                    VeriTag.el("strong", { class: "vt-small", text: c.tieuDe }),
                    VeriTag.el("div", { class: "vt-small vt-muted", text: (c.maTem || "—") + " • " + c.loaiPhanAnh })
                ]),
                VeriTag.el("td", {}, [kl]),
                VeriTag.el("td", {}, [
                    VeriTag.el("div", { style: "display:flex; gap:6px;" }, [
                        sel,
                        VeriTag.el("button", {
                            type: "button",
                            class: "vt-btn vt-btn-navy vt-btn-sm",
                            text: "Lưu",
                            onClick: async () => {
                                const r = await VeriTag.apiFetch("/api/admin/complaints/" + c.id, {
                                    method: "PATCH",
                                    body: { trangThai: sel.value, ketLuan: kl.value.trim() || null }
                                });
                                if (r.ok) {
                                    VeriTag.toast("Đã cập nhật phản ánh " + c.maTicket, "success");
                                    renderAlertsAudit(filterAction);
                                }
                            }
                        })
                    ])
                ])
            ]));
        }

        // Audit Log bất biến
        const filterInput = VeriTag.el("input", {
            type: "text",
            class: "vt-input",
            style: "max-width:260px;",
            value: filterAction,
            placeholder: "Lọc hành động (vd: VIEW_ADMIN_LOOKUP)"
        });
        const lBody = VeriTag.el("tbody");
        for (const l of logs) {
            lBody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-small", text: VeriTag.formatDateTime(l.thoiGian) }),
                VeriTag.el("td", { class: "vt-small", text: (l.email || "SYSTEM") + " (" + (l.vaiTro || "—") + ")" }),
                VeriTag.el("td", {}, [VeriTag.el("span", { class: "vt-badge vt-badge-navy", text: l.hanhDong })]),
                VeriTag.el("td", { class: "vt-mono vt-small", text: l.doiTuong + (l.doiTuongId ? (":" + l.doiTuongId) : "") }),
                VeriTag.el("td", { class: "vt-small", text: l.chiTiet || "—" })
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Cảnh báo gian lận (" + alerts.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Loại" }),
                        VeriTag.el("th", { text: "Đối tượng" }),
                        VeriTag.el("th", { text: "Mô tả" }),
                        VeriTag.el("th", { text: "Thời gian" }),
                        VeriTag.el("th", { text: "Xử lý" })
                    ])]),
                    aBody
                ])
            ])
        ]));

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem;", text: "Phản ánh & Khiếu nại (" + complaints.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Ticket" }),
                        VeriTag.el("th", { text: "Tiêu đề" }),
                        VeriTag.el("th", { text: "Kết luận" }),
                        VeriTag.el("th", { text: "Trạng thái" })
                    ])]),
                    cBody
                ])
            ])
        ]));

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;" }, [
                VeriTag.el("h2", { style: "margin:0; font-size:1.05rem;", text: "AUDIT_LOG bất biến (chặn UPDATE/DELETE bằng trigger 50001)" }),
                VeriTag.el("div", { style: "display:flex; gap:8px;" }, [
                    filterInput,
                    VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-outline vt-btn-sm", text: "Lọc", onClick: () => renderAlertsAudit(filterInput.value.trim()) })
                ])
            ]),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Thời gian" }),
                        VeriTag.el("th", { text: "Người thực hiện" }),
                        VeriTag.el("th", { text: "Hành động" }),
                        VeriTag.el("th", { text: "Đối tượng" }),
                        VeriTag.el("th", { text: "Chi tiết" })
                    ])]),
                    lBody
                ])
            ])
        ]));
    }

    // ==================== 5B. HÓA ĐƠN DỊCH VỤ GTGT ====================
    async function renderInvoices() {
        titleEl.textContent = "Quản lý Đơn mua gói & Hóa đơn điện tử GTGT";
        VeriTag.clear(contentEl);

        const res = await VeriTag.apiFetch("/api/billing/my-invoices");
        const data = (res.ok && res.data) ? res.data : { items: [], tongDoanhThu: 0, soDaThanhToan: 0, soChoThanhToan: 0 };
        const items = Array.isArray(data.items) ? data.items : [];

        contentEl.appendChild(VeriTag.el("div", { class: "vt-kpi-grid" }, [
            kpiCard("Tổng doanh thu (đã xuất HĐ)", VeriTag.formatMoney(data.tongDoanhThu || 0)),
            kpiCard("Hóa đơn đã phát hành", data.soDaThanhToan || 0),
            kpiCard("Đơn chờ thanh toán", data.soChoThanhToan || 0)
        ]));

        const tbody = VeriTag.el("tbody");
        if (items.length === 0) {
            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { colspan: "7", class: "vt-muted", text: "Chưa có hóa đơn dịch vụ nào." })
            ]));
        } else {
            for (const inv of items) {
                const isPaid = inv.trangThaiThanhToan === "DA_THANH_TOAN";
                const isCancelled = inv.trangThaiThanhToan === "DA_HUY";
                const actions = [
                    VeriTag.el("a", {
                        href: "/hoa-don.html?ma=" + encodeURIComponent(inv.maHoaDon),
                        target: "_blank",
                        class: "vt-btn vt-btn-primary vt-btn-sm",
                        text: isPaid ? "Xem / In HĐ" : "Bản nháp"
                    })
                ];
                if (!isPaid && inv.trangThaiThanhToan === "CHO_THANH_TOAN") {
                    actions.push(VeriTag.el("button", {
                        type: "button",
                        class: "vt-btn vt-btn-outline vt-btn-sm",
                        text: "Duyệt thanh toán & Xuất HĐ",
                        onClick: async () => {
                            const r = await VeriTag.apiFetch("/api/billing/orders/" + encodeURIComponent(inv.maHoaDon) + "/confirm-payment", {
                                method: "POST",
                                body: {}
                            });
                            if (r.ok) {
                                VeriTag.toast("Đã duyệt thanh toán & xuất HĐ " + inv.soHoaDon, "success");
                                renderInvoices();
                            }
                        }
                    }));
                    actions.push(VeriTag.el("button", {
                        type: "button",
                        class: "vt-btn vt-btn-danger vt-btn-sm",
                        text: "Hủy đơn",
                        onClick: async () => {
                            const lyDo = window.prompt("Nhập lý do hủy đơn " + inv.maHoaDon + " (tùy chọn):");
                            if (lyDo === null) return;
                            const r = await VeriTag.apiFetch("/api/billing/orders/" + encodeURIComponent(inv.maHoaDon) + "/cancel", {
                                method: "POST",
                                body: { lyDo: lyDo.trim() || null }
                            });
                            if (r.ok) {
                                VeriTag.toast(r.data.message, "warning");
                                renderInvoices();
                            }
                        }
                    }));
                }

                tbody.appendChild(VeriTag.el("tr", {}, [
                    VeriTag.el("td", {}, [
                        VeriTag.el("strong", { text: inv.maHoaDon }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "Số: " + inv.soHoaDon + " (" + inv.kyHieuHoaDon + ")" })
                    ]),
                    VeriTag.el("td", {}, [
                        VeriTag.el("strong", { text: inv.tenDonViMua }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "MST: " + (inv.maSoThueMua || "—") + " • " + inv.emailNhanHoaDon })
                    ]),
                    VeriTag.el("td", {}, [
                        VeriTag.el("div", { text: inv.goiDichVu + " (" + Number(inv.soLuongMa).toLocaleString("vi-VN") + " mã)" }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: inv.kemInTem ? "Kèm in tem phủ cào" : "File QR / Gói hệ thống" })
                    ]),
                    VeriTag.el("td", { text: VeriTag.formatMoney(inv.tongThanhToan) }),
                    VeriTag.el("td", {}, [
                        VeriTag.el("span", {
                            class: "vt-badge " + (isPaid ? "vt-badge-green" : (isCancelled ? "vt-badge-red" : "vt-badge-amber")),
                            text: isPaid ? "Đã xuất HĐ GTGT" : (isCancelled ? "Đã hủy" : "Chờ thanh toán")
                        })
                    ]),
                    VeriTag.el("td", { text: VeriTag.formatDateTime(inv.ngayXuatHoaDon || inv.ngayTao) }),
                    VeriTag.el("td", {}, [VeriTag.el("div", { class: "vt-cta-row" }, actions)])
                ]));
            }
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:14px;" }, [
                VeriTag.el("h2", { style: "margin:0; font-size:1.05rem;", text: "Tất cả Hóa đơn dịch vụ GTGT" }),
                VeriTag.el("a", { href: "/mua-goi.html", class: "vt-btn vt-btn-primary vt-btn-sm", text: "+ Tạo đơn mua gói mới" })
            ]),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Mã / Số HĐ" }),
                        VeriTag.el("th", { text: "Đơn vị mua hàng" }),
                        VeriTag.el("th", { text: "Gói & Số lượng" }),
                        VeriTag.el("th", { text: "Tổng (gồm VAT)" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Ngày lập" }),
                        VeriTag.el("th", { text: "Thao tác" })
                    ])]),
                    tbody
                ])
            ])
        ]));
    }

    function loadTab() {
        if (activeTab === "overview") renderOverview();
        else if (activeTab === "partners") renderPartners();
        else if (activeTab === "batches") renderBatches();
        else if (activeTab === "lookup-bulk") renderLookupBulk();
        else if (activeTab === "invoices") renderInvoices();
        else if (activeTab === "rewards") renderRewards();
        else if (activeTab === "alerts-audit") renderAlertsAudit();
    }

    renderSidebar();
    loadTab();
})();
