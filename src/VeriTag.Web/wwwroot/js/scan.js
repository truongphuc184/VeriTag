(() => {
    "use strict";

    VeriTag.initShell("scan");

    const parts = window.location.pathname.split("/").filter(Boolean);
    const params = new URLSearchParams(window.location.search);
    const maTem = (
        parts.length >= 2 && parts[0].toLowerCase() === "s"
            ? decodeURIComponent(parts[1])
            : (params.get("maTem") || "")
    ).trim().toUpperCase();

    const heroCard = document.getElementById("scan-hero-card");
    const detailsSection = document.getElementById("product-details-section");
    const certBackdrop = document.getElementById("cert-modal-backdrop");
    const certModalTitle = document.getElementById("cert-modal-title");
    const certModalMeta = document.getElementById("cert-modal-meta");
    const certModalImg = document.getElementById("cert-modal-img");
    const pinSection = document.getElementById("pin-section");
    const pinFeedback = document.getElementById("pin-feedback");
    const historySection = document.getElementById("lich-su");
    const warrantySection = document.getElementById("bao-hanh");
    const pointsSection = document.getElementById("tich-diem");
    const sellersSection = document.getElementById("mua-chinh-hang");

    function closeCertModal() {
        certBackdrop.classList.add("vt-hidden");
    }

    document.getElementById("btn-close-cert-modal").addEventListener("click", closeCertModal);
    certBackdrop.addEventListener("click", (ev) => {
        if (ev.target === certBackdrop) closeCertModal();
    });

    function openCertModal(sp) {
        const safeUrl = (sp.chungNhanUrl && (sp.chungNhanUrl.startsWith("/") || sp.chungNhanUrl.startsWith("https://") || sp.chungNhanUrl.startsWith("http://")))
            ? sp.chungNhanUrl
            : "/images/certs/giay-chung-nhan-kiem-dinh.svg";
        certModalTitle.textContent = "Hồ sơ chứng nhận — " + sp.tenSanPham;
        certModalMeta.textContent =
            "Số công bố: " + (sp.soCongBo || "Đang cập nhật") +
            (sp.tieuChuanApDung ? (" • Tiêu chuẩn: " + sp.tieuChuanApDung) : "");
        certModalImg.src = safeUrl;
        certBackdrop.classList.remove("vt-hidden");
    }

    function buildAccordion(title, openByDefault, bodyNodes) {
        const details = VeriTag.el("details", { class: "vt-accordion" });
        if (openByDefault) details.open = true;
        details.appendChild(VeriTag.el("summary", { text: title }));
        details.appendChild(VeriTag.el("div", { class: "vt-accordion-body" }, bodyNodes));
        return details;
    }

    function renderProductDetails(sp) {
        VeriTag.clear(detailsSection);
        const hasAny = sp.quyCach || sp.thanhPhan || sp.moTa || sp.huongDanSuDung || sp.baoQuan ||
            sp.tieuChuanApDung || sp.soCongBo || sp.chungNhanUrl || sp.nhanBietThatGia;
        if (!hasAny) return;

        detailsSection.classList.remove("vt-hidden");

        // 1. Quy cách & Thành phần / Thông số kỹ thuật
        if (sp.quyCach || sp.thanhPhan || sp.moTa) {
            const nodes = [];
            if (sp.quyCach) {
                nodes.push(VeriTag.el("div", { style: "margin-bottom:8px;" }, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: "Quy cách đóng gói: " }),
                    document.createTextNode(sp.quyCach)
                ]));
            }
            if (sp.thanhPhan) {
                nodes.push(VeriTag.el("div", { style: "margin-bottom:8px;" }, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: "Thành phần / Thông số kỹ thuật: " }),
                    document.createTextNode(sp.thanhPhan)
                ]));
            }
            if (sp.moTa) {
                nodes.push(VeriTag.el("div", { class: "vt-muted vt-small", text: sp.moTa }));
            }
            detailsSection.appendChild(buildAccordion("1. Quy cách & Thành phần / Thông số kỹ thuật", true, nodes));
        }

        // 2. Hướng dẫn sử dụng & Bảo quản
        if (sp.huongDanSuDung || sp.baoQuan) {
            const nodes = [];
            if (sp.huongDanSuDung) {
                nodes.push(VeriTag.el("div", { style: "margin-bottom:8px;" }, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: "Hướng dẫn sử dụng: " }),
                    document.createTextNode(sp.huongDanSuDung)
                ]));
            }
            if (sp.baoQuan) {
                nodes.push(VeriTag.el("div", {}, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: "Bảo quản: " }),
                    document.createTextNode(sp.baoQuan)
                ]));
            }
            detailsSection.appendChild(buildAccordion("2. Hướng dẫn sử dụng & Bảo quản", true, nodes));
        }

        // 3. Tiêu chuẩn & Chứng nhận chất lượng
        if (sp.tieuChuanApDung || sp.soCongBo || sp.chungNhanUrl) {
            const nodes = [];
            if (sp.tieuChuanApDung) {
                const badges = sp.tieuChuanApDung
                    .split(/[·•,|]/)
                    .map((s) => s.trim())
                    .filter(Boolean)
                    .map((std) => VeriTag.el("span", { class: "vt-badge vt-badge-green", text: "✓ " + std }));
                nodes.push(VeriTag.el("div", { style: "display:flex; flex-wrap:wrap; gap:6px; margin-bottom:10px;" }, badges));
            }
            if (sp.soCongBo) {
                nodes.push(VeriTag.el("div", { style: "margin-bottom:10px;" }, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: "Số công bố / Hợp quy: " }),
                    VeriTag.el("span", { class: "vt-mono", text: sp.soCongBo })
                ]));
            }
            nodes.push(VeriTag.el("button", {
                type: "button",
                class: "vt-btn vt-btn-outline vt-btn-sm",
                text: "📄 Xem hồ sơ chứng nhận",
                onClick: () => openCertModal(sp)
            }));
            detailsSection.appendChild(buildAccordion("3. Tiêu chuẩn & Chứng nhận chất lượng", true, nodes));
        }

        // 4. Mẹo nhận biết hàng thật bằng mắt thường
        if (sp.nhanBietThatGia) {
            const lines = sp.nhanBietThatGia
                .split(/\r?\n/)
                .map((s) => s.replace(/^[-•*]\s*/, "").trim())
                .filter(Boolean);
            if (lines.length > 0) {
                const ul = VeriTag.el("ul", { class: "vt-check-list" },
                    lines.map((line) => VeriTag.el("li", { text: line }))
                );
                detailsSection.appendChild(buildAccordion("4. Mẹo nhận biết hàng thật bằng mắt thường", true, [ul]));
            }
        }
    }

    let currentScanData = null;
    let verificationToken = null;

    if (!maTem) {
        VeriTag.clear(heroCard);
        heroCard.appendChild(VeriTag.el("div", { class: "vt-status-box warn" }, [
            VeriTag.el("strong", { text: "Chưa có mã tem để xác thực." }),
            VeriTag.el("p", { class: "vt-small vt-mt-1", text: "Vui lòng quét QR hoặc mở đường dẫn dạng /s/VTDEMO0001." })
        ]));
        heroCard.appendChild(VeriTag.el("a", { href: "/quet-qr.html", class: "vt-btn vt-btn-primary vt-mt-2", text: "Mở công cụ Quét QR Online" }));
        return;
    }

    function renderStepper(statusCode) {
        const steps = [
            { code: "YEU_CAU", label: "1. Yêu cầu" },
            { code: "DANG_XU_LY", label: "2. Đang xử lý" },
            { code: "HOAN_THANH", label: "3. Hoàn thành" }
        ];
        const idxMap = { YEU_CAU: 0, DANG_XU_LY: 1, HOAN_THANH: 2 };
        const activeIdx = idxMap[statusCode] ?? -1;

        return VeriTag.el("div", { class: "vt-stepper" }, steps.map((st, idx) => {
            let cls = "vt-step";
            if (statusCode === "HOAN_THANH" || idx < activeIdx) cls += " done";
            else if (idx === activeIdx) cls += " current";
            return VeriTag.el("div", { class: cls, text: st.label });
        }));
    }

    function renderClaimResult(host, c) {
        VeriTag.clear(host);
        host.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "background:var(--vt-ice);" }, [
            VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:6px;" }, [
                VeriTag.el("strong", { style: "color:#0a2558;", text: "Phiếu bảo hành " + c.maYeuCau }),
                VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: VeriTag.labelClaimStatus(c.trangThai) })
            ]),
            renderStepper(c.trangThai),
            VeriTag.el("div", { class: "vt-small vt-muted", text: "Mô tả lỗi: " + c.moTaLoi }),
            VeriTag.el("div", { class: "vt-small vt-muted", text: "Điểm bảo hành: " + c.diemBaoHanh }),
            c.ghiChuXuLy ? VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Ghi chú kỹ thuật: " + c.ghiChuXuLy }) : null,
            VeriTag.el("div", { class: "vt-small vt-muted vt-mt-1", text: "Cập nhật: " + VeriTag.formatDateTime(c.ngayCapNhat || c.ngayTao) })
        ]));
    }

    async function lookupClaim(code) {
        if (!code) return;
        const host = document.getElementById("claim-track-result");
        const res = await VeriTag.apiFetch("/api/public/warranty-claims/" + encodeURIComponent(code));
        if (res.ok && res.data) {
            renderClaimResult(host, res.data);
        } else {
            VeriTag.clear(host);
            host.appendChild(VeriTag.el("div", { class: "vt-status-box warn", text: res.message }));
        }
    }

    function renderWarrantyPanel(bh) {
        const host = document.getElementById("warranty-panel");
        VeriTag.clear(host);

        if (!bh || !bh.hoTroBaoHanh) {
            host.appendChild(VeriTag.el("p", { class: "vt-small vt-muted", text: "Sản phẩm này không áp dụng chương trình bảo hành điện tử." }));
            return;
        }

        const expiryText = bh.daKichHoat
            ? ("Còn bảo hành đến " + VeriTag.formatDate(bh.ngayHetHan))
            : ("Thời hạn bảo hành chính hãng: " + bh.soThangBaoHanh + " tháng (chưa kích hoạt)");

        host.appendChild(VeriTag.el("div", { class: "warranty-blue-card" }, [
            VeriTag.el("div", { class: "vt-small", style: "opacity:0.85;", text: "🛡 Bảo hành điện tử VeriTag" }),
            VeriTag.el("div", { style: "font-size:1.15rem; font-weight:800; margin-top:4px;", text: expiryText }),
            VeriTag.el("div", {
                class: "vt-small vt-mt-1",
                style: "opacity:0.92;",
                text: bh.hoTenKhach
                    ? ("Chủ sở hữu: " + bh.hoTenKhach + " • SĐT: " + (bh.sdtChe || "—"))
                    : "Chưa gắn thông tin người mua — Bạn có thể tự kích hoạt ngay bên dưới."
            })
        ]));

        if (bh.choKhachTuKichHoat) {
            const nameInput = VeriTag.el("input", { type: "text", class: "vt-input", placeholder: "Họ tên người mua", required: true });
            const phoneInput = VeriTag.el("input", { type: "tel", class: "vt-input", placeholder: "Số điện thoại kích hoạt", required: true });
            const actBtn = VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-primary vt-btn-block", text: "Kích hoạt bảo hành điện tử ngay" });

            const form = VeriTag.el("form", {
                class: "vt-card-flat vt-mt-2",
                onSubmit: async (ev) => {
                    ev.preventDefault();
                    if (!verificationToken) {
                        VeriTag.toast("Vui lòng xác thực mã PIN 6 số trước khi kích hoạt bảo hành.", "warning");
                        return;
                    }
                    actBtn.disabled = true;
                    const res = await VeriTag.apiFetch("/api/public/warranty/activate", {
                        method: "POST",
                        body: {
                            verificationToken,
                            hoTenKhach: nameInput.value.trim(),
                            soDienThoai: phoneInput.value.trim()
                        }
                    });
                    actBtn.disabled = false;
                    if (res.ok && res.data) {
                        VeriTag.toast("Kích hoạt bảo hành thành công!", "success");
                        renderWarrantyPanel({
                            hoTroBaoHanh: true,
                            soThangBaoHanh: bh.soThangBaoHanh,
                            daKichHoat: true,
                            choKhachTuKichHoat: false,
                            hoTenKhach: res.data.hoTenKhach,
                            sdtChe: res.data.sdtChe,
                            ngayKichHoat: res.data.ngayKichHoat,
                            ngayHetHan: res.data.ngayHetHan
                        });
                    }
                }
            }, [
                VeriTag.el("strong", { style: "color:#0a2558; display:block; margin-bottom:10px;", text: "Tự kích hoạt bảo hành cho chủ sở hữu" }),
                VeriTag.el("div", { class: "vt-grid-2" }, [
                    VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Họ tên" }), nameInput]),
                    VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Số điện thoại" }), phoneInput])
                ]),
                actBtn
            ]);
            host.appendChild(form);
        }

        // Form gửi yêu cầu bảo hành khi đã kích hoạt
        if (bh.daKichHoat) {
            const errInput = VeriTag.el("textarea", { class: "vt-textarea", rows: 2, placeholder: "Mô tả hiện tượng lỗi sản phẩm...", required: true });
            const centerInput = VeriTag.el("input", {
                type: "text", class: "vt-input",
                value: "Trung tâm Bảo hành Chính Hãng VeriTag",
                required: true
            });
            const submitClaimBtn = VeriTag.el("button", { type: "submit", class: "vt-btn vt-btn-outline vt-btn-block", text: "Gửi yêu cầu bảo hành mới" });

            const claimForm = VeriTag.el("form", {
                class: "vt-card-flat vt-mt-2",
                onSubmit: async (ev) => {
                    ev.preventDefault();
                    submitClaimBtn.disabled = true;
                    const res = await VeriTag.apiFetch("/api/public/warranty-claims", {
                        method: "POST",
                        body: { maTem, moTaLoi: errInput.value.trim(), diemBaoHanh: centerInput.value.trim() }
                    });
                    submitClaimBtn.disabled = false;
                    if (res.ok && res.data) {
                        VeriTag.toast("Đã tạo yêu cầu bảo hành " + res.data.maYeuCau, "success");
                        document.getElementById("claim-code-input").value = res.data.maYeuCau;
                        renderClaimResult(document.getElementById("claim-track-result"), res.data);
                        errInput.value = "";
                    }
                }
            }, [
                VeriTag.el("strong", { style: "color:#0a2558; display:block; margin-bottom:10px;", text: "Gửi yêu cầu bảo hành" }),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Mô tả lỗi" }), errInput]),
                VeriTag.el("div", { class: "vt-field" }, [VeriTag.el("label", { text: "Điểm bảo hành tiếp nhận" }), centerInput]),
                submitClaimBtn
            ]);
            host.appendChild(claimForm);
        }

        if (bh.maYeuCauGanNhat) {
            document.getElementById("claim-code-input").value = bh.maYeuCauGanNhat;
            lookupClaim(bh.maYeuCauGanNhat);
        }
    }

    function renderPointsSection(sp) {
        if (!sp || sp.diemThuong <= 0) return;
        pointsSection.classList.remove("vt-hidden");
        document.getElementById("points-desc").textContent =
            "Sản phẩm này tặng +" + sp.diemThuong + " điểm thưởng (mỗi tem chỉ nhận 1 lần sau khi xác thực mã PIN 6 số).";

        const area = document.getElementById("points-action-area");
        VeriTag.clear(area);

        const auth = VeriTag.getAuth();
        if (!auth || auth.vaiTro !== "KHACH_HANG") {
            const ret = encodeURIComponent(window.location.pathname + window.location.search);
            area.appendChild(VeriTag.el("a", {
                href: "/login.html?returnUrl=" + ret,
                class: "vt-btn vt-btn-primary vt-btn-block",
                text: "Đăng nhập Khách hàng để nhận +" + sp.diemThuong + " điểm"
            }));
            return;
        }

        const btn = VeriTag.el("button", {
            type: "button",
            class: "vt-btn vt-btn-primary vt-btn-block",
            text: "Nhận +" + sp.diemThuong + " điểm vào ví cá nhân",
            onClick: async () => {
                btn.disabled = true;
                const res = await VeriTag.apiFetch("/api/customer/points/claim", {
                    method: "POST",
                    body: { maTem, verificationToken }
                });
                btn.disabled = false;
                if (res.ok && res.data) {
                    VeriTag.toast("Đã cộng +" + res.data.diemCong + " điểm! Số dư mới: " + res.data.diemHienCo + " điểm.", "success");
                    btn.textContent = "✓ Đã nhận điểm cho tem này";
                    btn.disabled = true;
                }
            }
        });
        area.appendChild(btn);
    }

    function renderSellers(data) {
        if (!data.sanPham || !data.diemBanChinhHang || data.diemBanChinhHang.length === 0) return;
        sellersSection.classList.remove("vt-hidden");
        const listHost = document.getElementById("sellers-list");
        const sel = document.getElementById("order-seller");
        VeriTag.clear(listHost);
        VeriTag.clear(sel);

        for (const s of data.diemBanChinhHang) {
            listHost.appendChild(VeriTag.el("div", { class: "seller-item" + (s.cungTinh ? " same-province" : "") }, [
                VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; gap:8px; flex-wrap:wrap;" }, [
                    VeriTag.el("strong", { style: "color:#0a2558;", text: s.tenDonVi }),
                    s.cungTinh ? VeriTag.el("span", { class: "vt-badge vt-badge-green", text: "Cùng tỉnh với bạn" }) : VeriTag.el("span", { class: "vt-badge vt-badge-navy", text: s.tinhThanh })
                ]),
                VeriTag.el("div", { class: "vt-small vt-muted vt-mt-1", text: "Địa chỉ: " + s.diaChi }),
                s.moTaGiaoHang ? VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Giao hàng: " + s.moTaGiaoHang }) : null,
                VeriTag.el("div", { class: "vt-small vt-mt-1", style: "font-weight:700; color:#0b5ed7;", text: "Giá tham khảo: " + VeriTag.formatMoney(s.giaThamKhao) + " / " + s.donViTinh })
            ]));

            sel.appendChild(VeriTag.el("option", {
                value: s.doiTacId,
                text: s.tenDonVi + " (" + s.tinhThanh + ")" + (s.cungTinh ? " — Cùng tỉnh" : "")
            }));
        }
    }

    async function loadScan() {
        const q = new URLSearchParams();
        if (params.get("tinh")) q.set("tinh", params.get("tinh"));
        if (params.get("khuVuc")) q.set("khuVuc", params.get("khuVuc"));
        if (params.get("viDo")) q.set("viDo", params.get("viDo"));
        if (params.get("kinhDo")) q.set("kinhDo", params.get("kinhDo"));

        const url = "/api/public/scan/" + encodeURIComponent(maTem) + (q.toString() ? "?" + q.toString() : "");
        const res = await VeriTag.apiFetch(url);
        VeriTag.clear(heroCard);

        if (!res.ok || !res.data) {
            heroCard.appendChild(VeriTag.el("div", { class: "vt-status-box danger", text: "Không thể tải kết quả xác thực lúc này." }));
            return;
        }

        const d = res.data;
        currentScanData = d;

        const statusClass = d.trangThaiXacThuc === "CHINH_HANG_LAN_DAU"
            ? "ok"
            : (d.trangThaiXacThuc === "NGHI_NGO_QUET_LAP" ? "warn" : "danger");

        const statusHeading = {
            CHINH_HANG_LAN_DAU: "✓ Hàng chính hãng — Quét hợp lệ lần đầu",
            NGHI_NGO_QUET_LAP: "⚠ Cảnh báo nghi ngờ — Tem đã được quét lặp (" + d.luotQuetThuMay + " lần)",
            BI_KHOA: "✕ Cảnh báo — Mã tem đã bị khóa",
            THU_HOI: "✕ Cảnh báo khẩn — Lô sản phẩm đã bị thu hồi",
            KHONG_TON_TAI: "✕ Không xác thực được — Mã tem không tồn tại",
            CHUA_KICH_HOAT: "⚠ Mã tem chưa được kích hoạt phát hành"
        }[d.trangThaiXacThuc] || d.trangThaiXacThuc;

        if (d.sanPham) {
            const sp = d.sanPham;
            const imgWrap = VeriTag.el("div", { class: "scan-prod-img-wrap" });
            if (sp.anhUrl && (sp.anhUrl.startsWith("/") || sp.anhUrl.startsWith("https://") || sp.anhUrl.startsWith("http://"))) {
                const img = VeriTag.el("img", {
                    src: sp.anhUrl,
                    alt: sp.tenSanPham,
                    class: "scan-prod-img"
                });
                img.addEventListener("error", () => {
                    img.style.display = "none";
                });
                imgWrap.appendChild(img);
            }
            if (sp.danhMuc) {
                imgWrap.appendChild(VeriTag.el("span", { class: "scan-cat-badge", text: sp.danhMuc }));
            }

            heroCard.appendChild(imgWrap);
            heroCard.appendChild(VeriTag.el("div", { style: "text-align:center; margin-bottom:14px;" }, [
                VeriTag.el("span", { class: "vt-verified-pill", text: "✓ Verified by VeriTag" }),
                VeriTag.el("h1", { style: "margin:10px 0 6px; font-size:1.3rem; line-height:1.25; color:#0a2558;", text: sp.tenSanPham }),
                VeriTag.el("div", { style: "display:flex; justify-content:center; align-items:center; gap:10px; flex-wrap:wrap; margin-top:6px;" }, [
                    VeriTag.el("span", { class: "scan-price-pill", text: VeriTag.formatMoney(sp.giaThamKhao) + " / " + sp.donViTinh }),
                    VeriTag.el("span", { class: "vt-badge vt-badge-blue", text: sp.thuongHieu })
                ])
            ]));
        }

        heroCard.appendChild(VeriTag.el("div", { class: "vt-status-box " + statusClass }, [
            VeriTag.el("strong", { style: "display:block; margin-bottom:4px;", text: statusHeading }),
            VeriTag.el("div", { class: "vt-small", text: d.thongBao })
        ]));

        if (d.sanPham && d.lo) {
            const sp = d.sanPham;
            heroCard.appendChild(VeriTag.el("div", { class: "vt-small vt-muted vt-mt-2", text: "📍 Vị trí ước tính (~1 km): " + (d.khuVucUocTinh || "Không chia sẻ tọa độ GPS") }));

            heroCard.appendChild(VeriTag.el("div", { class: "scan-meta-grid" }, [
                metaCell("Mã tem / Sê-ri", d.maTem + " • #" + d.soSeriTrongLo),
                metaCell("Thương hiệu", sp.thuongHieu),
                metaCell("Mã vạch EAN-13", sp.maVachEan13),
                metaCell("Xuất xứ", sp.xuatXu),
                metaCell("Đơn vị đăng ký & MST", sp.tenDoanhNghiep + " (MST: " + (sp.maSoThue || "—") + ")"),
                metaCell("Địa chỉ nhà sản xuất", (sp.diaChi || "—") + (sp.tinhThanh ? (", " + sp.tinhThanh) : "")),
                metaCell("Số lô", d.lo.soLo),
                metaCell("NSX / HSD", VeriTag.formatDate(d.lo.ngaySanXuat) + " — " + VeriTag.formatDate(d.lo.hanSuDung)),
                metaCell("Cấp độ tem", d.capDoTem || "Nâng cao (QR + Cào)"),
                metaCell("Lượt quét / Thiết bị ước tính", d.soLuotQuet + " lượt • ~" + d.soThietBiUocTinh + " thiết bị")
            ]));

            heroCard.appendChild(VeriTag.el("p", {
                class: "vt-small vt-muted vt-mt-2",
                style: "background:var(--vt-ice); padding:10px 12px; border-radius:10px; margin-bottom:0;",
                text: "Lưu ý minh bạch: Thông tin sản phẩm do đơn vị đăng ký khai báo. Tem hợp lệ không tự chứng minh chất lượng hay toàn bộ nguồn gốc."
            }));

            renderProductDetails(sp);

            if (d.trangThaiXacThuc !== "BI_KHOA" && d.trangThaiXacThuc !== "THU_HOI") {
                pinSection.classList.remove("vt-hidden");
            }
            if (d.sanPham.soThangBaoHanh > 0) {
                warrantySection.classList.remove("vt-hidden");
                const host = document.getElementById("warranty-panel");
                VeriTag.clear(host);
                host.appendChild(VeriTag.el("div", { class: "warranty-blue-card" }, [
                    VeriTag.el("div", { class: "vt-small", text: "🛡 Sản phẩm hỗ trợ bảo hành điện tử " + d.sanPham.soThangBaoHanh + " tháng" }),
                    VeriTag.el("div", { class: "vt-small vt-mt-1", style: "opacity:0.9;", text: "Hãy nhập mã PIN 6 số lớp cào ở trên để xem chi tiết thời hạn hoặc tự kích hoạt bảo hành." })
                ]));
            }

            renderPointsSection(d.sanPham);
            renderSellers(d);
        }
    }

    function metaCell(label, value) {
        return VeriTag.el("div", { class: "scan-meta-cell" }, [
            VeriTag.el("small", { text: label }),
            VeriTag.el("strong", { text: value || "—" })
        ]);
    }

    // Xác thực PIN 6 số
    document.getElementById("pin-verify-form").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const pin = document.getElementById("pin-input").value.trim();
        const btn = document.getElementById("btn-verify-pin");
        btn.disabled = true;
        const res = await VeriTag.apiFetch("/api/public/scan/" + encodeURIComponent(maTem) + "/verify-pin", {
            method: "POST",
            body: { pin }
        });
        btn.disabled = false;
        VeriTag.clear(pinFeedback);

        if (!res.ok || !res.data) {
            const cls = res.status === 429 ? "danger" : "warn";
            pinFeedback.appendChild(VeriTag.el("div", { class: "vt-status-box " + cls, text: res.message }));
            return;
        }

        const v = res.data;
        verificationToken = v.verificationToken;

        const pinMsg = v.laLanDauNhapPin
            ? "Mã bí mật đúng. Đây là lần đầu mã này được nhập."
            : ("Mã bí mật đúng, nhưng đã từng được nhập trước đó (" + v.soLanXacThucPin + " lần; lần đầu lúc " + VeriTag.formatDateTime(v.lanNhapPinDauLuc) + ").");

        pinFeedback.appendChild(VeriTag.el("div", { class: "vt-status-box " + (v.laLanDauNhapPin ? "ok" : "warn") }, [
            VeriTag.el("strong", { text: pinMsg }),
            VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Phiên xác thực kích hoạt bảo hành / nhận điểm có hiệu lực trong " + v.tokenHetHanPhut + " phút." })
        ]));

        // Mở Timeline hành trình
        historySection.classList.remove("vt-hidden");
        const timelineHost = document.getElementById("journey-timeline");
        VeriTag.clear(timelineHost);
        if (!v.hanhTrinh || v.hanhTrinh.length === 0) {
            timelineHost.appendChild(VeriTag.el("p", { class: "vt-small vt-muted", text: "Chưa có chặng hành trình nào được ghi nhận." }));
        } else {
            for (const step of v.hanhTrinh) {
                const badge = VeriTag.labelVerificationBadge(step.nhanXacThuc);
                timelineHost.appendChild(VeriTag.el("div", { class: "vt-timeline-item" }, [
                    VeriTag.el("div", { style: "display:flex; justify-content:space-between; align-items:center; gap:6px; flex-wrap:wrap;" }, [
                        VeriTag.el("strong", { style: "color:#0a2558; font-size:0.9rem;", text: step.hanhDong }),
                        VeriTag.el("span", { class: badge.cls, text: badge.text })
                    ]),
                    step.tenDonVi ? VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Đơn vị: " + step.tenDonVi }) : null,
                    step.diaDiem ? VeriTag.el("div", { class: "vt-small vt-muted", text: "Địa điểm: " + step.diaDiem }) : null,
                    step.moTa ? VeriTag.el("div", { class: "vt-small vt-mt-1", text: step.moTa }) : null,
                    VeriTag.el("div", { class: "vt-small vt-muted vt-mt-1", text: VeriTag.formatDateTime(step.thoiGian) })
                ]));
            }
        }

        // Lịch sử quét mã này
        const stats = v.thongKeQuet;
        document.getElementById("scan-history-summary").textContent =
            "Tem này đã được kiểm tra " + stats.tongLuotQuet + " lần từ khoảng " + stats.soThietBiUocTinh +
            " thiết bị, lần đầu lúc " + VeriTag.formatDateTime(stats.lanQuetDauLuc) + " (số thiết bị là con số gần đúng).";

        const scanListHost = document.getElementById("scan-history-list");
        VeriTag.clear(scanListHost);
        for (const row of (stats.quetGanNhat || [])) {
            scanListHost.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "padding:10px 12px; display:flex; justify-content:space-between; gap:8px; flex-wrap:wrap;" }, [
                VeriTag.el("span", { class: "vt-small", text: (row.khuVuc || "Không rõ khu vực") + " (" + row.ketQuaQuet + ")" }),
                VeriTag.el("span", { class: "vt-small vt-muted", text: VeriTag.formatDateTime(row.thoiGian) })
            ]));
        }

        // Mở thông tin bảo hành đầy đủ
        if (v.baoHanh && v.baoHanh.hoTroBaoHanh) {
            warrantySection.classList.remove("vt-hidden");
            renderWarrantyPanel(v.baoHanh);
        }
    });

    // Tra cứu yêu cầu bảo hành
    document.getElementById("claim-track-form").addEventListener("submit", (ev) => {
        ev.preventDefault();
        lookupClaim(document.getElementById("claim-code-input").value.trim());
    });

    // Đặt mua chuyển tiếp
    document.getElementById("forward-order-form").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        if (!currentScanData || !currentScanData.sanPham) return;
        const res = await VeriTag.apiFetch("/api/public/orders", {
            method: "POST",
            body: {
                sanPhamId: currentScanData.sanPham.sanPhamId,
                daiLyId: parseInt(document.getElementById("order-seller").value, 10),
                hoTenNguoiNhan: document.getElementById("order-name").value.trim(),
                soDienThoai: document.getElementById("order-phone").value.trim(),
                diaChiGiao: document.getElementById("order-address").value.trim(),
                soLuong: parseInt(document.getElementById("order-qty").value, 10) || 1
            }
        });
        const host = document.getElementById("order-submit-result");
        VeriTag.clear(host);
        if (res.ok && res.data) {
            VeriTag.toast("Đã chuyển đơn " + res.data.maDon + " tới đại lý!", "success");
            host.appendChild(VeriTag.el("div", { class: "vt-status-box ok" }, [
                VeriTag.el("strong", { text: "Đã tạo đơn chuyển tiếp: " + res.data.maDon }),
                VeriTag.el("div", { class: "vt-small vt-mt-1", text: res.data.message }),
                VeriTag.el("div", { class: "vt-small", text: "Dùng mã đơn " + res.data.maDon + " + 4 số cuối SĐT " + res.data.sdt4SoCuoi + " để theo dõi." })
            ]));
            document.getElementById("track-order-code").value = res.data.maDon;
            document.getElementById("track-order-last4").value = res.data.sdt4SoCuoi;
        }
    });

    // Theo dõi đơn đặt mua
    document.getElementById("order-track-form").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const code = document.getElementById("track-order-code").value.trim();
        const last4 = document.getElementById("track-order-last4").value.trim();
        const res = await VeriTag.apiFetch("/api/public/orders/track?maDon=" + encodeURIComponent(code) + "&sdt4SoCuoi=" + encodeURIComponent(last4));
        const host = document.getElementById("order-track-result");
        VeriTag.clear(host);
        if (res.ok && res.data) {
            const o = res.data;
            host.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "background:var(--vt-ice);" }, [
                VeriTag.el("strong", { style: "color:#0a2558;", text: "Đơn " + o.maDon + " — " + o.trangThai }),
                VeriTag.el("div", { class: "vt-small vt-mt-1", text: o.tenSanPham + " × " + o.soLuong + " (" + o.tenDaiLy + ")" }),
                VeriTag.el("div", { class: "vt-small vt-muted", text: "Người nhận: " + o.hoTenNguoiNhan + " (" + o.sdtChe + ")" }),
                VeriTag.el("div", { class: "vt-small vt-muted", text: "Địa chỉ: " + o.diaChiGiao })
            ]));
        } else {
            host.appendChild(VeriTag.el("div", { class: "vt-status-box warn", text: res.message }));
        }
    });

    // Gửi phản ánh khiếu nại
    document.getElementById("complaint-form").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const fd = new FormData();
        fd.append("maTem", maTem);
        fd.append("loaiPhanAnh", document.getElementById("comp-type").value);
        fd.append("tieuDe", document.getElementById("comp-title").value.trim());
        fd.append("noiDung", document.getElementById("comp-content").value.trim());
        fd.append("soDienThoai", document.getElementById("comp-phone").value.trim());
        const fileEl = document.getElementById("comp-image");
        if (fileEl.files && fileEl.files[0]) {
            fd.append("anhMinhChung", fileEl.files[0]);
        }

        const res = await VeriTag.apiFetch("/api/public/complaints", { method: "POST", body: fd });
        const host = document.getElementById("complaint-result");
        VeriTag.clear(host);
        if (res.ok && res.data) {
            VeriTag.toast("Đã tiếp nhận phản ánh " + res.data.maTicket, "success");
            host.appendChild(VeriTag.el("div", { class: "vt-status-box ok" }, [
                VeriTag.el("strong", { text: "Đã tiếp nhận mã phản ánh: " + res.data.maTicket }),
                VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Trạng thái: " + res.data.trangThai })
            ]));
            document.getElementById("ticket-code-input").value = res.data.maTicket;
            document.getElementById("complaint-form").reset();
        }
    });

    // Tra cứu ticket khiếu nại
    document.getElementById("ticket-track-form").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const code = document.getElementById("ticket-code-input").value.trim();
        if (!code) return;
        const res = await VeriTag.apiFetch("/api/public/complaints/" + encodeURIComponent(code));
        const host = document.getElementById("ticket-track-result");
        VeriTag.clear(host);
        if (res.ok && res.data) {
            const t = res.data;
            host.appendChild(VeriTag.el("div", { class: "vt-card-flat", style: "background:var(--vt-ice);" }, [
                VeriTag.el("strong", { style: "color:#0a2558;", text: t.maTicket + " — " + t.trangThai }),
                VeriTag.el("div", { class: "vt-small vt-mt-1", text: t.tieuDe }),
                VeriTag.el("div", { class: "vt-small vt-muted", text: t.noiDung }),
                t.ketLuan ? VeriTag.el("div", { class: "vt-small vt-mt-1", text: "Kết luận xử lý: " + t.ketLuan }) : null
            ]));
        } else {
            host.appendChild(VeriTag.el("div", { class: "vt-status-box warn", text: res.message }));
        }
    });

    loadScan();
})();
