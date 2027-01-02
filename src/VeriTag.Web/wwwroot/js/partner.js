(() => {
    "use strict";

    const guardEl = document.getElementById("partner-guard");
    const shellEl = document.getElementById("partner-shell");
    const navEl = document.getElementById("partner-sb-nav");
    const titleEl = document.getElementById("partner-page-title");
    const subEl = document.getElementById("partner-subtitle");
    const contentEl = document.getElementById("partner-content");

    const auth = VeriTag.getAuth();
    if (!auth || (auth.vaiTro !== "DOI_TAC" && auth.vaiTro !== "ADMIN")) {
        guardEl.classList.remove("vt-hidden");
        guardEl.appendChild(VeriTag.el("div", { class: "vt-card" }, [
            VeriTag.el("h1", { style: "margin:0 0 8px; color:#0a2558; font-size:1.4rem;", text: "Yêu cầu đăng nhập Cổng Đối tác" }),
            VeriTag.el("p", { class: "vt-muted", text: "Vui lòng đăng nhập bằng tài khoản Doanh nghiệp sản xuất, Nhà phân phối hoặc Đại lý bán lẻ đã được duyệt." }),
            VeriTag.el("a", { href: "/login.html?returnUrl=/partner.html", class: "vt-btn vt-btn-primary", text: "Đi tới Đăng nhập" })
        ]));
        return;
    }

    if (auth.vaiTro === "DOI_TAC" && auth.daDuyet === false) {
        guardEl.classList.remove("vt-hidden");
        guardEl.appendChild(VeriTag.el("div", { class: "vt-card" }, [
            VeriTag.el("span", { class: "vt-badge vt-badge-amber", text: "ĐANG CHỜ DUYỆT" }),
            VeriTag.el("h1", { style: "margin:10px 0 8px; color:#0a2558; font-size:1.35rem;", text: "Hồ sơ đối tác chưa được quản trị viên phê duyệt" }),
            VeriTag.el("p", { class: "vt-muted", text: "Tài khoản " + auth.email + " đang ở trạng thái chờ duyệt. Sau khi Admin phê duyệt, bạn có thể đăng nhập lại để sử dụng đầy đủ tính năng." }),
            VeriTag.el("a", { href: "/index.html", class: "vt-btn vt-btn-outline", text: "Về trang chủ" })
        ]));
        return;
    }

    shellEl.classList.remove("vt-hidden");

    const isManufacturer = auth.vaiTro === "ADMIN" || auth.loaiDoiTac === "DOANH_NGHIEP_SX";
    const roleLabelMap = {
        DOANH_NGHIEP_SX: "Doanh nghiệp sản xuất",
        NHA_PHAN_PHOI: "Nhà phân phối",
        DAI_LY_BAN_LE: "Đại lý bán lẻ chính hãng"
    };
    document.getElementById("sb-partner-role").textContent =
        auth.vaiTro === "ADMIN" ? "Admin (Chế độ đối tác)" : (roleLabelMap[auth.loaiDoiTac] || auth.loaiDoiTac || "Đối tác");
    subEl.textContent = auth.hoTen + " • " + auth.email;

    document.getElementById("btn-partner-logout").addEventListener("click", () => {
        VeriTag.clearAuth();
        window.location.href = "/login.html";
    });

    const tabs = [
        { id: "overview", label: "📊 Tổng quan", visible: true },
        { id: "products-batches", label: "📦 Sản phẩm & Lô hàng", visible: isManufacturer },
        { id: "handovers", label: "🚚 Giao nhận đa cấp", visible: true },
        { id: "pos-voucher", label: "🏷 Bán POS & E-Voucher", visible: true },
        { id: "orders-warranty", label: "🛡 Đơn & Bảo hành 3 bước", visible: true },
        { id: "invoices", label: "🧾 Gói dịch vụ & Hóa đơn", visible: true }
    ].filter((t) => t.visible);

    let activeTab = "overview";
    let voucherScanner = null;
    let voucherCameraRunning = false;

    async function stopVoucherCamera() {
        if (voucherScanner && voucherCameraRunning) {
            try { await voucherScanner.stop(); } catch {}
        }
        voucherCameraRunning = false;
    }

    function renderSidebar() {
        VeriTag.clear(navEl);
        for (const t of tabs) {
            navEl.appendChild(VeriTag.el("button", {
                type: "button",
                class: "vt-sb-btn" + (t.id === activeTab ? " active" : ""),
                text: t.label,
                onClick: async () => {
                    await stopVoucherCamera();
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

    async function renderOverview() {
        titleEl.textContent = "Tổng quan hoạt động chuỗi cung ứng";
        VeriTag.clear(contentEl);
        contentEl.appendChild(VeriTag.el("p", { class: "vt-muted", text: "Đang tải số liệu KPI..." }));

        const res = await VeriTag.apiFetch("/api/partner/dashboard");
        VeriTag.clear(contentEl);
        if (!res.ok || !res.data) return;

        const d = res.data;
        const k = d.kpi;
        if (d.doiTac) {
            subEl.textContent = d.doiTac.tenDonVi + " (" + d.doiTac.goiDichVu + ") • " + auth.email;
            contentEl.appendChild(VeriTag.el("section", {
                class: "vt-card",
                style: "background:linear-gradient(135deg,#0a2558,#0b5ed7); color:#fff; margin-bottom:16px;"
            }, [
                VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:14px;" }, [
                    VeriTag.el("div", {}, [
                        VeriTag.el("div", { class: "vt-small", style: "color:#bfdbfe; font-weight:700; letter-spacing:0.04em;", text: "HẠN MỨC MÃ QR CHỐNG GIẢ HIỆN CÓ" }),
                        VeriTag.el("div", { style: "font-size:1.75rem; font-weight:900; margin:4px 0;", text: Number(k.soMaConLai || 0).toLocaleString("vi-VN") + " mã còn lại" }),
                        VeriTag.el("div", {
                            class: "vt-small",
                            style: "color:#dbeafe;",
                            text: "Tổng đã mua: " + Number(k.hanMucMaQr || 0).toLocaleString("vi-VN") + " mã • Đã phát hành: " + Number(k.soMaDaDung || 0).toLocaleString("vi-VN") + " mã • Gói: " + d.doiTac.goiDichVu
                        })
                    ]),
                    VeriTag.el("div", { class: "vt-cta-row" }, [
                        VeriTag.el("a", { href: "/mua-goi.html", class: "vt-btn vt-btn-gold", text: "+ Mua thêm mã QR" }),
                        VeriTag.el("a", { href: "/bang-gia.html", class: "vt-btn vt-btn-outline", style: "color:#fff; border-color:rgba(255,255,255,0.45);", text: "Xem bảng giá" })
                    ])
                ])
            ]));
        }

        contentEl.appendChild(VeriTag.el("div", { class: "vt-kpi-grid" }, [
            kpiCard("Sản phẩm quản lý", k.tongSanPham),
            kpiCard("Lô sản phẩm", k.tongLo),
            kpiCard("Tem liên quan / Tồn kho", k.tongTemLienQuan),
            kpiCard("Phiếu giao chờ xác nhận", k.phieuGiaoChoXacNhan),
            kpiCard("Đơn chuyển tiếp mới", k.donChuyenTiepMoi),
            kpiCard("Lượt quét 7 ngày", k.luotQuet7Ngay)
        ]));

        const chartHost = VeriTag.el("div");
        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Biểu đồ lượt quét 7 ngày gần nhất" }),
            chartHost
        ]));
        VeriTag.renderBarChartSvg(chartHost, d.bieuDoQuet7Ngay, "ngay", "soLuotQuet", "#0B5ED7");
    }

    async function renderProductsBatches() {
        titleEl.textContent = "Sản phẩm & Khai báo lô đóng gói Thùng/Tờ";
        VeriTag.clear(contentEl);

        const [pRes, bRes, dashRes] = await Promise.all([
            VeriTag.apiFetch("/api/partner/products"),
            VeriTag.apiFetch("/api/partner/batches"),
            VeriTag.apiFetch("/api/partner/dashboard", { silentError: true })
        ]);
        const products = (pRes.ok && Array.isArray(pRes.data)) ? pRes.data : [];
        const batches = (bRes.ok && Array.isArray(bRes.data)) ? bRes.data : [];
        const partnerQuota = (dashRes.ok && dashRes.data && dashRes.data.doiTac) ? dashRes.data.doiTac : null;

        // Form thêm/sửa sản phẩm
        let editingProductId = null;
        const fEan = VeriTag.el("input", { type: "text", class: "vt-input", required: true, placeholder: "89360..." });
        const fName = VeriTag.el("input", { type: "text", class: "vt-input", required: true });
        const fBrand = VeriTag.el("input", { type: "text", class: "vt-input", required: true });
        const fOrigin = VeriTag.el("input", { type: "text", class: "vt-input", value: "Việt Nam", required: true });
        const fUnit = VeriTag.el("input", { type: "text", class: "vt-input", value: "Chai 500ml", required: true });
        const fPrice = VeriTag.el("input", { type: "number", min: 0, class: "vt-input", value: "100000", required: true });
        const fWarranty = VeriTag.el("input", { type: "number", min: 0, class: "vt-input", value: "0", required: true });
        const fPoints = VeriTag.el("input", { type: "number", min: 0, class: "vt-input", value: "10", required: true });
        const fCategory = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: Đồ uống, Thực phẩm, Sơn & Vật liệu, Điện gia dụng" });
        const fSpec = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: Chai PET 500ml · Thùng 24 chai" });
        const fImgUrl = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "/images/products/nuoc-500ml.svg" });
        const fCertUrl = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "/images/certs/giay-chung-nhan-kiem-dinh.svg" });
        const fStandards = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: ISO 22000:2018 · QCVN 6-1:2010/BYT" });
        const fDeclaration = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: 02/VIETXANH-AQUA/2026" });
        const fDesc = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Mô tả ngắn sản phẩm..." });
        const fIngredients = VeriTag.el("textarea", { class: "vt-textarea", rows: 2, placeholder: "Thành phần hoặc cấu tạo / thông số kỹ thuật chính..." });
        const fUsage = VeriTag.el("textarea", { class: "vt-textarea", rows: 2, placeholder: "Hướng dẫn sử dụng chi tiết..." });
        const fStorage = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Điều kiện bảo quản sản phẩm..." });
        const fAntiFake = VeriTag.el("textarea", { class: "vt-textarea", rows: 3, placeholder: "Mỗi dòng 1 dấu hiệu nhận biết hàng thật bằng mắt thường..." });
        const prodFormTitle = VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Thêm sản phẩm mới" });
        const prodSubmitBtn = VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary", text: "Lưu sản phẩm" });
        const prodCancelBtn = VeriTag.el("button", {
            type: "button",
            class: "vt-btn vt-btn-ghost vt-hidden",
            text: "Hủy sửa",
            onClick: () => {
                editingProductId = null;
                prodFormTitle.textContent = "Thêm sản phẩm mới";
                prodCancelBtn.classList.add("vt-hidden");
                prodForm.reset();
            }
        });

        const prodForm = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                const payload = {
                    maVachEan13: fEan.value.trim(),
                    tenSanPham: fName.value.trim(),
                    thuongHieu: fBrand.value.trim(),
                    xuatXu: fOrigin.value.trim(),
                    donViTinh: fUnit.value.trim(),
                    giaThamKhao: Number(fPrice.value) || 0,
                    soThangBaoHanh: parseInt(fWarranty.value, 10) || 0,
                    diemThuong: parseInt(fPoints.value, 10) || 0,
                    anhUrl: fImgUrl.value.trim() || null,
                    chungNhanUrl: fCertUrl.value.trim() || null,
                    moTa: fDesc.value.trim() || null,
                    danhMuc: fCategory.value.trim() || null,
                    quyCach: fSpec.value.trim() || null,
                    thanhPhan: fIngredients.value.trim() || null,
                    huongDanSuDung: fUsage.value.trim() || null,
                    baoQuan: fStorage.value.trim() || null,
                    tieuChuanApDung: fStandards.value.trim() || null,
                    soCongBo: fDeclaration.value.trim() || null,
                    nhanBietThatGia: fAntiFake.value.trim() || null
                };
                const url = editingProductId ? ("/api/partner/products/" + editingProductId) : "/api/partner/products";
                const method = editingProductId ? "PUT" : "POST";
                const res = await VeriTag.apiFetch(url, { method, body: payload });
                if (res.ok) {
                    VeriTag.toast(editingProductId ? "Cập nhật sản phẩm thành công." : "Đã thêm sản phẩm mới.", "success");
                    renderProductsBatches();
                }
            }
        }, [
            VeriTag.el("div", { class: "vt-small", style: "font-weight:700; color:#0b5ed7; margin-bottom:8px;", text: "1. Thông tin định danh & Giá niêm yết" }),
            VeriTag.el("div", { class: "vt-grid-3" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mã vạch EAN-13" }), fEan]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Tên sản phẩm" }), fName]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Danh mục" }), fCategory]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Thương hiệu" }), fBrand]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Xuất xứ" }), fOrigin]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Đơn vị tính" }), fUnit]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Giá tham khảo (đ)" }), fPrice]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Bảo hành (tháng)" }), fWarranty]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Điểm thưởng" }), fPoints])
            ]),
            VeriTag.el("div", { class: "vt-small", style: "font-weight:700; color:#0b5ed7; margin:10px 0 8px;", text: "2. Quy cách, Hình ảnh & Chứng nhận chất lượng" }),
            VeriTag.el("div", { class: "vt-grid-3" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Quy cách đóng gói" }), fSpec]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Tiêu chuẩn áp dụng" }), fStandards]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số công bố / Hợp quy" }), fDeclaration]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "URL ảnh sản phẩm" }), fImgUrl]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "URL ảnh chứng nhận" }), fCertUrl]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mô tả ngắn" }), fDesc])
            ]),
            VeriTag.el("div", { class: "vt-small", style: "font-weight:700; color:#0b5ed7; margin:10px 0 8px;", text: "3. Thông số kỹ thuật, HDSD & Nhận biết thật/giả" }),
            VeriTag.el("div", { class: "vt-grid-2" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Thành phần / Thông số kỹ thuật" }), fIngredients]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Hướng dẫn sử dụng" }), fUsage])
            ]),
            VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Hướng dẫn bảo quản" }), fStorage]),
            VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mẹo nhận biết hàng thật bằng mắt thường (mỗi dòng 1 ý)" }), fAntiFake]),
            VeriTag.el("div", { class: "vt-cta-row" }, [prodSubmitBtn, prodCancelBtn])
        ]);

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [prodFormTitle, prodForm]));

        // Bảng sản phẩm
        const pTbody = VeriTag.el("tbody");
        for (const p of products) {
            pTbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: p.maVachEan13 }),
                VeriTag.el("td", {}, [
                    VeriTag.el("strong", { text: p.tenSanPham }),
                    p.danhMuc ? VeriTag.el("div", { class: "vt-small vt-muted", text: p.danhMuc + (p.soCongBo ? (" • " + p.soCongBo) : "") }) : null
                ]),
                VeriTag.el("td", { text: p.donViTinh }),
                VeriTag.el("td", { text: VeriTag.formatMoney(p.giaThamKhao) }),
                VeriTag.el("td", { text: p.soThangBaoHanh + " tháng" }),
                VeriTag.el("td", { text: "+" + p.diemThuong }),
                VeriTag.el("td", {}, [
                    VeriTag.el("button", {
                        type: "button",
                        class: "vt-btn vt-btn-outline vt-btn-sm",
                        text: "Sửa",
                        onClick: () => {
                            editingProductId = p.id;
                            prodFormTitle.textContent = "Cập nhật sản phẩm #" + p.id;
                            fEan.value = p.maVachEan13;
                            fName.value = p.tenSanPham;
                            fCategory.value = p.danhMuc || "";
                            fBrand.value = p.thuongHieu;
                            fOrigin.value = p.xuatXu;
                            fUnit.value = p.donViTinh;
                            fPrice.value = p.giaThamKhao;
                            fWarranty.value = p.soThangBaoHanh;
                            fPoints.value = p.diemThuong;
                            fSpec.value = p.quyCach || "";
                            fStandards.value = p.tieuChuanApDung || "";
                            fDeclaration.value = p.soCongBo || "";
                            fImgUrl.value = p.anhUrl || "";
                            fCertUrl.value = p.chungNhanUrl || "";
                            fDesc.value = p.moTa || "";
                            fIngredients.value = p.thanhPhan || "";
                            fUsage.value = p.huongDanSuDung || "";
                            fStorage.value = p.baoQuan || "";
                            fAntiFake.value = p.nhanBietThatGia || "";
                            prodCancelBtn.classList.remove("vt-hidden");
                            window.scrollTo({ top: 0, behavior: "smooth" });
                        }
                    })
                ])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Danh mục sản phẩm (" + products.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "EAN-13" }),
                        VeriTag.el("th", { text: "Tên sản phẩm" }),
                        VeriTag.el("th", { text: "ĐVT" }),
                        VeriTag.el("th", { text: "Giá" }),
                        VeriTag.el("th", { text: "BH" }),
                        VeriTag.el("th", { text: "Điểm" }),
                        VeriTag.el("th", { text: "Thao tác" })
                    ])]),
                    pTbody
                ])
            ])
        ]));

        // Form khai báo lô & xin cấp tem
        const bProdSel = VeriTag.el("select", { class: "vt-select", required: true },
            products.map((p) => VeriTag.el("option", { value: p.id, text: p.tenSanPham + " (" + p.maVachEan13 + ")" }))
        );
        const bSoLo = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "LO-2026-...", required: true });
        const bNsx = VeriTag.el("input", { type: "date", class: "vt-input", value: "2026-12-01", required: true });
        const bHsd = VeriTag.el("input", { type: "date", class: "vt-input", value: "2028-12-01", required: true });
        const bQty = VeriTag.el("input", { type: "number", min: 1, max: 5000, value: "20", class: "vt-input", required: true });
        const bThung = VeriTag.el("input", { type: "number", min: 1, max: 100, value: "1", class: "vt-input", required: true });
        const bTo = VeriTag.el("input", { type: "number", min: 0, max: 50, value: "2", class: "vt-input", required: true });
        const bNote = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Ghi chú lô sản xuất..." });

        const batchForm = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                const res = await VeriTag.apiFetch("/api/partner/batches", {
                    method: "POST",
                    body: {
                        sanPhamId: parseInt(bProdSel.value, 10),
                        soLo: bSoLo.value.trim(),
                        ngaySanXuat: bNsx.value,
                        hanSuDung: bHsd.value,
                        soLuongTem: parseInt(bQty.value, 10),
                        soThung: parseInt(bThung.value, 10),
                        soToMoiThung: parseInt(bTo.value, 10),
                        ghiChu: bNote.value.trim() || null
                    }
                });
                if (res.ok) {
                    VeriTag.toast("Đã khai báo lô " + res.data.soLo + " (tự ghi mốc DOANH_NGHIEP_TU_KHAI) và gửi Admin duyệt cấp tem.", "success");
                    renderProductsBatches();
                }
            }
        }, [
            VeriTag.el("div", { class: "vt-grid-4" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Sản phẩm" }), bProdSel]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số lô" }), bSoLo]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Ngày SX" }), bNsx]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Hạn SD" }), bHsd]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số tem xin cấp" }), bQty]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số Thùng" }), bThung]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số Tờ / Thùng" }), bTo]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Ghi chú" }), bNote])
            ]),
            VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-navy", text: "Khai báo lô & Xin cấp tem" })
        ]);

        const bTbody = VeriTag.el("tbody");
        for (const b of batches) {
            const pkgs = (b.dongGoi || []).map((d) => d.maDongGoi + " (" + d.loaiDongGoi + ")").join(", ");
            bTbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: b.soLo }),
                VeriTag.el("td", { text: b.tenSanPham }),
                VeriTag.el("td", { text: VeriTag.formatDate(b.ngaySanXuat) + " → " + VeriTag.formatDate(b.hanSuDung) }),
                VeriTag.el("td", { text: String(b.soLuongTem) }),
                VeriTag.el("td", {}, [VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: b.trangThai })]),
                VeriTag.el("td", { class: "vt-small vt-muted", text: pkgs || "—" })
            ]));
        }

        const pendingBatchStamps = batches
            .filter((b) => b.trangThai === "CHO_THAM_DINH")
            .reduce((sum, b) => sum + (Number(b.soLuongTem) || 0), 0);
        const quotaBanner = partnerQuota
            ? (() => {
                const avail = Math.max(0, (Number(partnerQuota.soMaConLai) || 0) - pendingBatchStamps);
                const boxCls = avail > 0 ? "vt-status-box ok" : "vt-status-box warn";
                return VeriTag.el("div", {
                    class: boxCls,
                    style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:14px;"
                }, [
                    VeriTag.el("div", { class: "vt-small" }, [
                        VeriTag.el("strong", { text: "Hạn mức mã QR khả dụng: " + avail.toLocaleString("vi-VN") + " mã" }),
                        VeriTag.el("span", {
                            text: " (Tổng đã mua: " + Number(partnerQuota.hanMucMaQr || 0).toLocaleString("vi-VN") +
                                " • Đã phát hành: " + Number(partnerQuota.soMaDaDung || 0).toLocaleString("vi-VN") +
                                (pendingBatchStamps > 0 ? (" • Chờ duyệt: " + pendingBatchStamps.toLocaleString("vi-VN")) : "") + ")"
                        })
                    ]),
                    VeriTag.el("a", { href: "/mua-goi.html", class: "vt-btn vt-btn-primary vt-btn-sm", text: "+ Mua thêm mã QR" })
                ]);
            })()
            : null;

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Khai báo lô sản phẩm & đóng gói Thùng/Tờ" }),
            quotaBanner,
            batchForm,
            VeriTag.el("div", { class: "vt-table-wrap vt-mt-3" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Số lô" }),
                        VeriTag.el("th", { text: "Sản phẩm" }),
                        VeriTag.el("th", { text: "NSX → HSD" }),
                        VeriTag.el("th", { text: "SL Tem" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Đóng gói Thùng / Tờ" })
                    ])]),
                    bTbody
                ])
            ])
        ]));
    }

    async function renderHandovers() {
        titleEl.textContent = "Giao nhận đa cấp (Thùng / Tờ / Tem) & Tồn kho";
        VeriTag.clear(contentEl);

        const [hRes, cpRes] = await Promise.all([
            VeriTag.apiFetch("/api/partner/handovers"),
            VeriTag.apiFetch("/api/partner/counterparties")
        ]);
        const handovers = (hRes.ok && Array.isArray(hRes.data)) ? hRes.data : [];
        const counterparties = (cpRes.ok && Array.isArray(cpRes.data)) ? cpRes.data : [];

        const recSel = VeriTag.el("select", { class: "vt-select", required: true },
            counterparties.map((c) => VeriTag.el("option", { value: c.id, text: c.tenDonVi + " (" + c.loaiDoiTac + " — " + c.tinhThanh + ")" }))
        );
        const pkgInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: THUNG-SL2610-01-4, TO-TS2610-02-2 (cách nhau dấu phẩy)" });
        const tagInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "VD: VTSZU7PN28 (cách nhau dấu phẩy)" });
        const noteInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Ghi chú bàn giao..." });

        const createForm = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                const maDongGois = pkgInput.value.split(",").map((s) => s.trim()).filter(Boolean);
                const maTems = tagInput.value.split(",").map((s) => s.trim()).filter(Boolean);
                const res = await VeriTag.apiFetch("/api/partner/handovers", {
                    method: "POST",
                    body: {
                        benNhanId: parseInt(recSel.value, 10),
                        maDongGois,
                        maTems,
                        ghiChu: noteInput.value.trim() || null
                    }
                });
                if (res.ok) {
                    VeriTag.toast("Đã tạo phiếu giao " + res.data.maPhieu + " chờ bên nhận xác nhận.", "success");
                    renderHandovers();
                }
            }
        }, [
            VeriTag.el("div", { class: "vt-grid-2" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Đơn vị nhận hàng" }), recSel]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Ghi chú phiếu giao" }), noteInput]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mã Thùng / Tờ đang sở hữu" }), pkgInput]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Hoặc danh sách mã Tem lẻ" }), tagInput])
            ]),
            VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary", text: "Tạo phiếu giao hàng" })
        ]);

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Tạo phiếu giao nhận mới" }),
            createForm
        ]));

        const tbody = VeriTag.el("tbody");
        for (const h of handovers) {
            const canRespond = h.trangThai === "CHO_XAC_NHAN" && (auth.vaiTro === "ADMIN" || h.benNhanId === auth.doiTacId);
            const itemsTxt = (h.chiTiets || []).map((c) => c.maDongGoi || c.maTem).filter(Boolean).join(", ");

            const actionCell = VeriTag.el("td");
            if (canRespond) {
                const respond = async (actionCode, label) => {
                    const note = actionCode === "XAC_NHAN" ? "Đủ hàng theo chứng từ." : (window.prompt("Nhập ghi chú " + label + ":") || label);
                    const r = await VeriTag.apiFetch("/api/partner/handovers/" + h.id + "/respond", {
                        method: "PATCH",
                        body: { hanhDong: actionCode, ghiChu: note }
                    });
                    if (r.ok) {
                        VeriTag.toast(r.data.message, "success");
                        renderHandovers();
                    }
                };
                actionCell.appendChild(VeriTag.el("div", { class: "vt-cta-row" }, [
                    VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-primary vt-btn-sm", text: "Xác nhận nhận hàng", onClick: () => respond("XAC_NHAN", "Xác nhận") }),
                    VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-outline vt-btn-sm", text: "Báo sai lệch", onClick: () => respond("SAI_LECH", "Báo sai lệch") }),
                    VeriTag.el("button", { type: "button", class: "vt-btn vt-btn-danger vt-btn-sm", text: "Trả hàng ngược", onClick: () => respond("TRA_LAI", "Trả lại") })
                ]));
            } else {
                actionCell.textContent = h.ngayXacNhan ? ("Đã xử lý " + VeriTag.formatDateTime(h.ngayXacNhan)) : "Đang chờ bên nhận";
            }

            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: h.maPhieu }),
                VeriTag.el("td", { text: h.tenBenGiao + " → " + h.tenBenNhan }),
                VeriTag.el("td", { class: "vt-small", text: itemsTxt }),
                VeriTag.el("td", {}, [VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: h.trangThai })]),
                actionCell
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Danh sách phiếu giao nhận (" + handovers.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Mã phiếu" }),
                        VeriTag.el("th", { text: "Bên giao → Bên nhận" }),
                        VeriTag.el("th", { text: "Thùng / Tờ / Tem" }),
                        VeriTag.el("th", { text: "Trạng thái" }),
                        VeriTag.el("th", { text: "Phản hồi phiếu đến" })
                    ])]),
                    tbody
                ])
            ])
        ]));
    }

    function renderPosAndVoucher() {
        titleEl.textContent = "Bán hàng POS & Xác thực E-Voucher QR 1 lần";
        VeriTag.clear(contentEl);

        // 1. Bán POS
        const posTag = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Nhập mã tem VT...", required: true });
        const posWarr = VeriTag.el("input", { type: "checkbox" });
        const posName = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Tùy chọn: để trống nếu khách tự kích hoạt" });
        const posPhone = VeriTag.el("input", { type: "tel", class: "vt-input", placeholder: "090..." });
        const posResult = VeriTag.el("div", { class: "vt-mt-2" });

        const posForm = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                const res = await VeriTag.apiFetch("/api/partner/pos/sell", {
                    method: "POST",
                    body: {
                        maTem: posTag.value.trim(),
                        kichHoatBaoHanhTaiCuaHang: posWarr.checked,
                        hoTenKhach: posName.value.trim() || null,
                        soDienThoai: posPhone.value.trim() || null
                    }
                });
                VeriTag.clear(posResult);
                if (res.ok && res.data) {
                    VeriTag.toast("Ghi nhận bán POS thành công!", "success");
                    posResult.appendChild(VeriTag.el("div", { class: "vt-status-box ok", text: res.data.message + " (" + res.data.maTem + " -> " + res.data.trangThai + ")" }));
                    posTag.value = "";
                } else {
                    posResult.appendChild(VeriTag.el("div", { class: "vt-status-box danger", text: res.message }));
                }
            }
        }, [
            VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mã tem sản phẩm bán tại quầy" }), posTag]),
            VeriTag.el("div", { class: "vt-field" }, [
                VeriTag.el("label", { style: "display:flex; align-items:center; gap:8px; cursor:pointer;" }, [
                    posWarr,
                    document.createTextNode("Khởi tạo bảo hành điện tử ngay tại cửa hàng")
                ])
            ]),
            VeriTag.el("div", { class: "vt-grid-2" }, [
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Tên khách hàng (tùy chọn)" }), posName]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "SĐT khách hàng (tùy chọn)" }), posPhone])
            ]),
            VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary vt-btn-block", text: "Xác nhận bán POS (DA_BAN)" }),
            posResult
        ]);

        // 2. Xác thực E-Voucher QR 1 lần
        const vInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Nhập hoặc quét mã VTV... (vd: VTVDEMO0001)", required: true });
        const vResult = VeriTag.el("div", { class: "vt-mt-2" });
        const vReaderHost = VeriTag.el("div", { id: "partner-voucher-qr-reader", class: "vt-hidden vt-mt-2" });
        const vStopBtn = VeriTag.el("button", {
            type: "button",
            class: "vt-btn vt-btn-danger vt-btn-sm vt-hidden",
            text: "Tắt camera",
            onClick: async () => {
                await stopVoucherCamera();
                vReaderHost.classList.add("vt-hidden");
                vStopBtn.classList.add("vt-hidden");
            }
        });

        async function submitVoucherRedeem(code) {
            const res = await VeriTag.apiFetch("/api/partner/vouchers/redeem", {
                method: "POST",
                body: { maVoucher: code.trim() }
            });
            VeriTag.clear(vResult);
            if (res.ok && res.data) {
                VeriTag.toast("Áp dụng E-Voucher " + res.data.maVoucher + " thành công!", "success");
                vResult.appendChild(VeriTag.el("div", { class: "vt-status-box ok" }, [
                    VeriTag.el("strong", { text: "✓ Đã xác nhận sử dụng 1 lần: " + res.data.maVoucher }),
                    VeriTag.el("div", { class: "vt-small vt-mt-1", text: res.data.tenQua + " (" + res.data.giaTriHienThi + ") • Khách: " + res.data.khachHang })
                ]));
            } else {
                vResult.appendChild(VeriTag.el("div", { class: "vt-status-box danger", text: res.message }));
            }
        }

        const vForm = VeriTag.el("form", {
            onSubmit: async (ev) => {
                ev.preventDefault();
                await submitVoucherRedeem(vInput.value);
            }
        }, [
            VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mã E-Voucher khách đưa (VTV...)" }), vInput]),
            VeriTag.el("div", { class: "vt-cta-row" }, [
                VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-navy", text: "Xác nhận dùng 1 lần" }),
                VeriTag.el("button", {
                    type: "button",
                    class: "vt-btn vt-btn-outline",
                    text: "📷 Quét QR E-Voucher",
                    onClick: async () => {
                        if (typeof window.Html5Qrcode !== "function") {
                            VeriTag.toast("Thư viện camera chưa sẵn sàng.", "warning");
                            return;
                        }
                        vReaderHost.classList.remove("vt-hidden");
                        vStopBtn.classList.remove("vt-hidden");
                        try {
                            voucherScanner = new Html5Qrcode("partner-voucher-qr-reader");
                            await voucherScanner.start(
                                { facingMode: "environment" },
                                { fps: 10, qrbox: { width: 220, height: 220 } },
                                async (decoded) => {
                                    await stopVoucherCamera();
                                    vReaderHost.classList.add("vt-hidden");
                                    vStopBtn.classList.add("vt-hidden");
                                    vInput.value = decoded.trim().toUpperCase();
                                    await submitVoucherRedeem(vInput.value);
                                },
                                () => {}
                            );
                            voucherCameraRunning = true;
                        } catch (err) {
                            vReaderHost.classList.add("vt-hidden");
                            vStopBtn.classList.add("vt-hidden");
                            VeriTag.toast("Không bật được camera (yêu cầu HTTPS/quyền camera). Hãy nhập mã thủ công.", "warning");
                        }
                    }
                }),
                vStopBtn
            ]),
            vReaderHost,
            vResult
        ]);

        contentEl.appendChild(VeriTag.el("div", { class: "vt-grid-2" }, [
            VeriTag.el("section", { class: "vt-card" }, [
                VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Bán hàng POS tại quầy" }),
                posForm
            ]),
            VeriTag.el("section", { class: "vt-card" }, [
                VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Xác thực E-Voucher QR 1 lần (VTV...)" }),
                VeriTag.el("p", { class: "vt-small vt-muted", style: "margin:0 0 12px;", text: "Quét mã QR từ ví E-Voucher của khách để đánh dấu ĐÃ DÙNG duy nhất 1 lần (quét lại lần 2 báo lỗi 409)." }),
                vForm
            ])
        ]));
    }

    async function renderOrdersWarranty() {
        titleEl.textContent = "Đơn đặt mua chuyển tiếp & Bảo hành điện tử 3 bước";
        VeriTag.clear(contentEl);

        const [oRes, wRes] = await Promise.all([
            VeriTag.apiFetch("/api/partner/orders"),
            VeriTag.apiFetch("/api/partner/warranty-claims")
        ]);
        const orders = (oRes.ok && Array.isArray(oRes.data)) ? oRes.data : [];
        const claims = (wRes.ok && Array.isArray(wRes.data)) ? wRes.data : [];

        // Đơn chuyển tiếp
        const oBody = VeriTag.el("tbody");
        for (const o of orders) {
            const sel = VeriTag.el("select", { class: "vt-select", style: "padding:6px 8px; font-size:0.84rem;" }, [
                VeriTag.el("option", { value: "MOI_CHUYEN", text: "Mới chuyển" }),
                VeriTag.el("option", { value: "DAI_LY_DA_LIEN_HE", text: "Đã liên hệ khách" }),
                VeriTag.el("option", { value: "HOAN_TAT", text: "Hoàn tất" }),
                VeriTag.el("option", { value: "DA_HUY", text: "Đã hủy" })
            ]);
            sel.value = o.trangThai;
            const saveBtn = VeriTag.el("button", {
                type: "button",
                class: "vt-btn vt-btn-primary vt-btn-sm",
                text: "Lưu",
                onClick: async () => {
                    const r = await VeriTag.apiFetch("/api/partner/orders/" + o.id, {
                        method: "PATCH",
                        body: { trangThai: sel.value }
                    });
                    if (r.ok) {
                        VeriTag.toast("Đã cập nhật đơn " + o.maDon, "success");
                        renderOrdersWarranty();
                    }
                }
            });

            oBody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: o.maDon }),
                VeriTag.el("td", { text: o.tenSanPham + " × " + o.soLuong }),
                VeriTag.el("td", { text: o.hoTenNguoiNhan + " (" + o.sdtChe + ")" }),
                VeriTag.el("td", { class: "vt-small", text: o.diaChiGiao }),
                VeriTag.el("td", {}, [VeriTag.el("div", { style: "display:flex; gap:6px;" }, [sel, saveBtn])])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Đơn đặt mua chuyển tiếp (" + orders.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Mã đơn" }),
                        VeriTag.el("th", { text: "Sản phẩm" }),
                        VeriTag.el("th", { text: "Khách hàng" }),
                        VeriTag.el("th", { text: "Địa chỉ giao" }),
                        VeriTag.el("th", { text: "Trạng thái" })
                    ])]),
                    oBody
                ])
            ])
        ]));

        // Bảo hành 3 bước
        const wBody = VeriTag.el("tbody");
        for (const c of claims) {
            const sel = VeriTag.el("select", { class: "vt-select", style: "padding:6px 8px; font-size:0.84rem;" }, [
                VeriTag.el("option", { value: "YEU_CAU", text: "1. Yêu cầu" }),
                VeriTag.el("option", { value: "DANG_XU_LY", text: "2. Đang xử lý" }),
                VeriTag.el("option", { value: "HOAN_THANH", text: "3. Hoàn thành" }),
                VeriTag.el("option", { value: "TU_CHOI", text: "Từ chối" })
            ]);
            sel.value = c.trangThai;
            const note = VeriTag.el("input", {
                type: "text",
                class: "vt-input",
                style: "padding:6px 8px; font-size:0.84rem;",
                value: c.ghiChuXuLy || "",
                placeholder: "Ghi chú xử lý..."
            });
            const saveBtn = VeriTag.el("button", {
                type: "button",
                class: "vt-btn vt-btn-navy vt-btn-sm",
                text: "Cập nhật",
                onClick: async () => {
                    const r = await VeriTag.apiFetch("/api/partner/warranty-claims/" + c.id + "/status", {
                        method: "PATCH",
                        body: { trangThai: sel.value, ghiChuXuLy: note.value.trim() || null }
                    });
                    if (r.ok) {
                        VeriTag.toast("Đã cập nhật phiếu bảo hành " + c.maYeuCau, "success");
                        renderOrdersWarranty();
                    }
                }
            });

            wBody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { class: "vt-mono", text: c.maYeuCau }),
                VeriTag.el("td", { text: c.maTem + " — " + c.tenSanPham }),
                VeriTag.el("td", { class: "vt-small", text: c.moTaLoi }),
                VeriTag.el("td", {}, [note]),
                VeriTag.el("td", {}, [VeriTag.el("div", { style: "display:flex; gap:6px;" }, [sel, saveBtn])])
            ]));
        }

        contentEl.appendChild(VeriTag.el("section", { class: "vt-card" }, [
            VeriTag.el("h2", { style: "margin:0 0 12px; font-size:1.05rem; color:#0f172a;", text: "Phiếu yêu cầu bảo hành 3 bước (" + claims.length + ")" }),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Mã phiếu" }),
                        VeriTag.el("th", { text: "Tem / Sản phẩm" }),
                        VeriTag.el("th", { text: "Mô tả lỗi" }),
                        VeriTag.el("th", { text: "Ghi chú kỹ thuật" }),
                        VeriTag.el("th", { text: "Tiến độ 3 bước" })
                    ])]),
                    wBody
                ])
            ])
        ]));
    }

    async function renderInvoices() {
        titleEl.textContent = "Gói dịch vụ & Hóa đơn điện tử GTGT";
        VeriTag.clear(contentEl);
        const res = await VeriTag.apiFetch("/api/billing/my-invoices");
        const data = (res.ok && res.data) ? res.data : { items: [], tongDoanhThu: 0, soDaThanhToan: 0, soChoThanhToan: 0 };
        const items = Array.isArray(data.items) ? data.items : [];

        const kpiItems = [
            kpiCard("Hóa đơn đã xuất", data.soDaThanhToan || 0),
            kpiCard("Đơn chờ thanh toán", data.soChoThanhToan || 0),
            kpiCard("Tổng đã thanh toán", VeriTag.formatMoney(data.tongDoanhThu || 0))
        ];
        if (data.hanMuc) {
            kpiItems.push(kpiCard(
                "Hạn mức mã QR còn lại",
                Number(data.hanMuc.soMaConLai || 0).toLocaleString("vi-VN") + " / " + Number(data.hanMuc.hanMucMaQr || 0).toLocaleString("vi-VN")
            ));
        }
        contentEl.appendChild(VeriTag.el("div", { class: "vt-kpi-grid" }, kpiItems));

        const tbody = VeriTag.el("tbody");
        if (items.length === 0) {
            tbody.appendChild(VeriTag.el("tr", {}, [
                VeriTag.el("td", { colspan: "6", class: "vt-muted", text: "Chưa có hóa đơn dịch vụ nào. Bấm 'Mua gói / Mua lẻ mã QR' để tạo đơn và xuất hóa đơn GTGT." })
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
                        text: isPaid ? "Xem & In HĐ GTGT" : "Xem bản nháp"
                    })
                ];
                if (!isPaid && inv.trangThaiThanhToan === "CHO_THANH_TOAN") {
                    actions.push(VeriTag.el("button", {
                        type: "button",
                        class: "vt-btn vt-btn-outline vt-btn-sm",
                        text: "Xác nhận thanh toán",
                        onClick: async () => {
                            const r = await VeriTag.apiFetch("/api/billing/orders/" + encodeURIComponent(inv.maHoaDon) + "/confirm-payment", {
                                method: "POST",
                                body: {}
                            });
                            if (r.ok) {
                                const qMsg = (r.data && r.data.hanMuc)
                                    ? (" • Hạn mức mới: còn " + Number(r.data.hanMuc.soMaConLai).toLocaleString("vi-VN") + " mã QR")
                                    : "";
                                VeriTag.toast("Đã xuất hóa đơn GTGT cho " + inv.maHoaDon + qMsg, "success");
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
                        VeriTag.el("div", { class: "vt-small vt-muted", text: "Số HĐ: " + inv.soHoaDon + " • " + inv.kyHieuHoaDon })
                    ]),
                    VeriTag.el("td", {}, [
                        VeriTag.el("div", { text: inv.tenGoiHienThi }),
                        VeriTag.el("div", { class: "vt-small vt-muted", text: Number(inv.soLuongMa).toLocaleString("vi-VN") + " mã QR" })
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
                VeriTag.el("h2", { style: "margin:0; font-size:1.05rem;", text: "Danh sách Hóa đơn GTGT điện tử" }),
                VeriTag.el("a", { href: "/mua-goi.html", class: "vt-btn vt-btn-primary vt-btn-sm", text: "+ Mua gói / Mua lẻ mã QR" })
            ]),
            VeriTag.el("div", { class: "vt-table-wrap" }, [
                VeriTag.el("table", { class: "vt-data-table" }, [
                    VeriTag.el("thead", {}, [VeriTag.el("tr", {}, [
                        VeriTag.el("th", { text: "Mã / Số HĐ" }),
                        VeriTag.el("th", { text: "Gói dịch vụ" }),
                        VeriTag.el("th", { text: "Tổng tiền (gồm VAT)" }),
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
        else if (activeTab === "products-batches") renderProductsBatches();
        else if (activeTab === "handovers") renderHandovers();
        else if (activeTab === "pos-voucher") renderPosAndVoucher();
        else if (activeTab === "orders-warranty") renderOrdersWarranty();
        else if (activeTab === "invoices") renderInvoices();
    }

    renderSidebar();
    loadTab();
})();
