(() => {
    const $ = (selector) => document.querySelector(selector);
    const pages = {};
    let lookup = { students: [], exams: [], details: [], standards: [], faculties: [], classes: [] };
    let modal;
    let currentKind = "";
    let currentItem = null;
    const token = () => $('[name="__RequestVerificationToken"]')?.value ?? "";
    let participantsModal;
    const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({
        "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[char]);
    const text = (value) => escapeHtml(value || "—");

    function notice(message, success = false) {
        const element = $("#notice");
        if (!element) return;
        element.className = `alert ${success ? "alert-success" : "alert-danger"}`;
        element.textContent = message;
        window.setTimeout(() => element.classList.add("d-none"), 5000);
    }

    async function request(url, options = {}) {
        const response = await fetch(url, { credentials: "same-origin", ...options });
        const contentType = response.headers.get("content-type") || "";
        const body = contentType.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const details = body?.errors ? Object.values(body.errors).flat().join(" ") : body?.message;
            throw new Error(details || `Request failed (${response.status}).`);
        }
        return body;
    }

    async function post(url, data) {
        const formData = data instanceof FormData ? data : new FormData();
        if (!(data instanceof FormData)) {
            for (const [key, value] of Object.entries(data)) {
                if (value !== null && value !== undefined) formData.append(key, value);
            }
        }
        if (!formData.has("__RequestVerificationToken")) formData.append("__RequestVerificationToken", token());
        return request(url, { method: "POST", body: formData });
    }

    function field(name, label, value = "", type = "text", required = false, extra = "") {
        return `<div class="col-md-6"><label class="form-label" for="f-${name}">${escapeHtml(label)}</label><input class="form-control" id="f-${name}" name="${name}" type="${type}" value="${escapeHtml(value ?? "")}" ${required ? "required" : ""} ${extra}></div>`;
    }

    function select(name, label, options, value = "", required = false) {
        const choices = options.map((option) => {
            const selected = String(option.value) === String(value) ? "selected" : "";
            return `<option value="${escapeHtml(option.value)}" ${selected}>${escapeHtml(option.label)}</option>`;
        }).join("");
        return `<div class="col-md-6"><label class="form-label" for="f-${name}">${escapeHtml(label)}</label><select class="form-select" id="f-${name}" name="${name}" ${required ? "required" : ""}>${choices}</select></div>`;
    }

    function checkbox(name, label, checked) {
        return `<div class="col-md-6 d-flex align-items-end"><div class="form-check mb-2"><input class="form-check-input" id="f-${name}" name="${name}" type="checkbox" value="true" ${checked ? "checked" : ""}><input name="${name}" type="hidden" value="false"><label class="form-check-label" for="f-${name}">${escapeHtml(label)}</label></div></div>`;
    }

    function editorFields(kind, item) {
        const v = (name, fallback = "") => item?.[name] ?? fallback;
        const students = lookup.students.map((x) => ({ value: x.id, label: `${x.studentNumber} · ${x.fullName}` }));
        const standards = lookup.standards.map((x) => ({ value: x.id, label: `${x.code} · ${x.name}` }));
        const details = lookup.details.map((x) => ({ value: x.id, label: `${x.standard} · ${x.certificateType} / ${x.testFormat}` }));
        const faculties = lookup.faculties.map((x) => ({ value: x.id, label: x.name }));
        const exams = lookup.exams.map((x) => ({ value: x.id, label: `${x.name} · ${x.examDate}` }));
        let fields = "";

        if (kind === "standard") {
            fields += field("code", "Mã chuẩn", v("code"), "text", true);
            fields += field("name", "Tên chuẩn", v("name"), "text", true);
            fields += field("languageType", "Loại ngoại ngữ", v("languageType"), "text", true);
            fields += field("requiredLevel", "Trình độ yêu cầu", v("requiredLevel"), "text", true);
            fields += field("programCode", "Chương trình (* = mọi chương trình)", v("programCode", "*"), "text", true);
            fields += field("enrollmentYearFrom", "Khóa tuyển sinh từ", v("enrollmentYearFrom"), "number", false, 'min="1900" max="2200"');
            fields += field("enrollmentYearTo", "Khóa tuyển sinh đến", v("enrollmentYearTo"), "number", false, 'min="1900" max="2200"');
            fields += field("version", "Phiên bản", v("version", 1), "number", true, 'min="1"');
            fields += field("effectiveFrom", "Hiệu lực từ", v("effectiveFrom"), "date", true);
            fields += field("effectiveTo", "Hiệu lực đến", v("effectiveTo"), "date");
            fields += field("referenceDocument", "Văn bản / quyết định", v("referenceDocument"));
            fields += checkbox("isActive", "Đang áp dụng", v("isActive", true));
        } else if (kind === "detail") {
            fields += select("standardId", "Chuẩn ngoại ngữ", [{ value: "", label: "Chọn chuẩn" }, ...standards], v("standardId", $("#detailStandard")?.value), true);
            fields += field("certificateType", "Loại chứng chỉ", v("certificateType"), "text", true);
            fields += field("testFormat", "Hình thức kiểm tra", v("testFormat"), "text", true);
            fields += field("equivalentLevel", "Trình độ quy đổi", v("equivalentLevel"), "text", true);
            fields += field("minimumTotalScore", "Điểm tổng tối thiểu", v("minimumTotalScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("minimumListeningScore", "Nghe tối thiểu", v("minimumListeningScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("minimumSpeakingScore", "Nói tối thiểu", v("minimumSpeakingScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("minimumReadingScore", "Đọc tối thiểu", v("minimumReadingScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("minimumWritingScore", "Viết tối thiểu", v("minimumWritingScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("maximumScore", "Điểm tối đa", v("maximumScore"), "number", false, 'min="0" max="100" step="0.01"');
        } else if (kind === "exam") {
            fields += field("name", "Tên đợt thi", v("name"), "text", true);
            fields += field("examDate", "Ngày thi", v("examDate"), "date", true);
            fields += field("format", "Hình thức thi", v("format"), "text", true);
            fields += select("status", "Trạng thái", ["Planned", "Open", "Completed", "Cancelled"].map((x) => ({ value: x, label: x })), v("status", "Planned"), true);
            fields += field("location", "Địa điểm", v("location"));
        } else if (kind === "student") {
            fields += field("studentNumber", "Mã sinh viên", v("studentNumber"), "text", true);
            fields += field("fullName", "Họ tên", v("fullName"), "text", true);
            fields += field("enrollmentYear", "Khóa tuyển sinh", v("enrollmentYear"), "number", true, 'min="1900" max="2200"');
            fields += field("programCode", "Mã chương trình", v("programCode"), "text", true);
            fields += select("facultyId", "Khoa", [{ value: "", label: "Chọn khoa" }, ...faculties], v("facultyId"), true);
            fields += select("classId", "Lớp", [{ value: "", label: "Không chọn lớp" }, ...lookup.classes.filter((x) => !v("facultyId") || Number(x.facultyIdFromMajor) === Number(v("facultyId"))).map((x) => ({ value: x.id, label: x.majorCode ? `${x.name} · ${x.majorName}` : x.name }))], v("classId"));
            if (document.body.dataset.admin === "true") fields += field("identityUserId", "Identity user ID (chỉ Admin)", v("identityUserId"));
        } else if (kind === "faculty") {
            fields += field("code", "Mã khoa", v("code"), "text", true);
            fields += field("name", "Tên khoa", v("name"), "text", true);
        } else if (kind === "class") {
            fields += field("code", "Mã lớp", v("code"), "text", true);
            fields += field("name", "Tên lớp", v("name"), "text", true);
            fields += select("facultyId", "Khoa", [{ value: "", label: "Chọn khoa" }, ...faculties], v("facultyId"), true);
        } else if (kind === "result") {
            fields += select("studentId", "Sinh viên", [{ value: "", label: "Chọn sinh viên" }, ...students], v("studentId"), true);
            fields += select("examId", "Đợt thi", [{ value: "", label: "Chọn đợt thi" }, ...exams], v("examId"), true);
            fields += select("standardDetailId", "Chuẩn / loại bài thi", [{ value: "", label: "Chọn điều kiện" }, ...details], v("standardDetailId"), true);
            fields += field("totalScore", "Điểm tổng", v("totalScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("listeningScore", "Điểm nghe", v("listeningScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("speakingScore", "Điểm nói", v("speakingScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("readingScore", "Điểm đọc", v("readingScore"), "number", false, 'min="0" max="100" step="0.01"');
            fields += field("writingScore", "Điểm viết", v("writingScore"), "number", false, 'min="0" max="100" step="0.01"');
        } else if (kind === "certificate") {
            fields += select("studentId", "Sinh viên", [{ value: "", label: "Chọn sinh viên" }, ...students], v("studentId"), true);
            fields += select("standardDetailId", "Chuẩn / loại chứng chỉ", [{ value: "", label: "Chọn điều kiện" }, ...details], v("standardDetailId"), true);
            fields += field("certificateNumber", "Số hiệu chứng chỉ", v("certificateNumber"), "text", true);
            fields += field("issuingOrganization", "Đơn vị cấp", v("issuingOrganization"), "text", true);
            fields += field("issuedOn", "Ngày cấp", v("issuedOn"), "date", true);
            fields += field("expiresOn", "Ngày hết hạn", v("expiresOn"), "date");
            fields += `<div class="col-12"><label class="form-label" for="f-evidence">Tệp minh chứng (PDF/JPG/PNG, tối đa 10 MB)</label><input class="form-control" id="f-evidence" name="evidence" type="file" accept=".pdf,.jpg,.jpeg,.png" ${item ? "" : "required"}></div>`;
        } else if (kind === "exemption") {
            fields += select("studentId", "Sinh viên", [{ value: "", label: "Chọn sinh viên" }, ...students], v("studentId"), true);
            fields += `<div class="col-12"><label class="form-label" for="f-reason">Lý do miễn</label><textarea class="form-control" id="f-reason" name="reason" maxlength="1000" required>${escapeHtml(v("reason"))}</textarea></div>`;
            fields += `<div class="col-12"><label class="form-label" for="f-legalBasis">Căn cứ</label><textarea class="form-control" id="f-legalBasis" name="legalBasis" maxlength="500" required>${escapeHtml(v("legalBasis"))}</textarea></div>`;
            fields += `<div class="col-12"><label class="form-label" for="f-evidence">Tệp minh chứng (PDF/JPG/PNG, tối đa 10 MB)</label><input class="form-control" id="f-evidence" name="evidence" type="file" accept=".pdf,.jpg,.jpeg,.png" ${item ? "" : "required"}></div>`;
        }
        return `<div class="row g-3"><input type="hidden" name="id" value="${escapeHtml(v("id"))}">${fields}</div>`;
    }

    async function openEditor(kind, id = null) {
        currentKind = kind;
        currentItem = null;
        const canManage = document.body.contains($("#records"));
        if (!lookup.students.length || !lookup.details.length) {
            lookup = await request("/ForeignLanguage/Lookup");
        }
        if (id) {
            const controller = ["result", "certificate", "exemption"].includes(kind) ? "ForeignLanguageRecords" : "ForeignLanguage";
            currentItem = await request(`/${controller}/EditData?kind=${encodeURIComponent(kind)}&id=${id}`);
        }
        $("#recordModalTitle").textContent = ({
            standard: "Chuẩn ngoại ngữ",
            detail: "Điều kiện và thang điểm",
            exam: "Đợt thi",
            student: "Sinh viên",
            faculty: "Khoa",
            class: "Lớp",
            result: "Kết quả thi",
            certificate: "Chứng chỉ",
            exemption: "Đề nghị miễn chuẩn"
        })[kind] || "Thông tin";
        $("#recordModalBody").innerHTML = editorFields(kind, currentItem);
        const userIsStudent = document.querySelector("#student-docs") !== null && !canManage;
        if (userIsStudent) {
            const studentField = $("#f-studentId");
            if (studentField && lookup.students.length === 1) {
                studentField.value = String(lookup.students[0].id);
                studentField.closest(".col-md-6")?.classList.add("d-none");
            }
        }
        if (kind === "detail" && !id && $("#detailStandard")?.value) {
            $("#f-standardId").value = $("#detailStandard").value;
        }
        modal.show();
    }

    async function saveEditor(event) {
        event.preventDefault();
        const button = $("#recordSaveButton");
        button.disabled = true;
        button.textContent = "Đang lưu…";
        try {
            const data = new FormData(event.currentTarget);
            if (currentKind === "student" && !data.get("classId")) data.delete("classId");
            const routes = {
                standard: "/ForeignLanguage/SaveStandard",
                detail: "/ForeignLanguage/SaveStandardDetail",
                exam: "/ForeignLanguage/SaveExam",
                student: "/ForeignLanguage/SaveStudent",
                faculty: "/ForeignLanguage/SaveFaculty",
                class: "/ForeignLanguage/SaveClass",
                result: "/ForeignLanguageRecords/SaveResult",
                certificate: "/ForeignLanguageRecords/SaveCertificate",
                exemption: "/ForeignLanguageRecords/SaveExemption"
            };
            const result = await post(routes[currentKind], data);
            modal.hide();
            notice(result.message || "Đã lưu.", true);
            lookup = await request("/ForeignLanguage/Lookup");
            await refreshAll();
        } catch (error) {
            notice(error.message);
        } finally {
            button.disabled = false;
            button.textContent = "Lưu";
        }
    }

    async function remove(kind, id) {
        if (!window.confirm("Bạn chắc chắn muốn thực hiện thao tác này?")) return;
        let url;
        let data = { id };
        if (kind === "standard") url = "/ForeignLanguage/DeleteStandard";
        else if (kind === "detail") url = "/ForeignLanguage/DeleteStandardDetail";
        else if (kind === "exam") url = "/ForeignLanguage/DeleteExam";
        else if (kind === "student") url = "/ForeignLanguage/DeleteStudent";
        else if (kind === "faculty") url = "/ForeignLanguage/DeleteFaculty";
        else if (kind === "class") url = "/ForeignLanguage/DeleteClass";
        else if (kind === "result") {
            const reason = window.prompt("Nhập lý do hủy kết quả:");
            if (!reason) return;
            url = "/ForeignLanguageRecords/VoidResult";
            data = { id, reason };
        } else {
            const reason = window.prompt("Nhập lý do hủy hồ sơ:");
            if (!reason) return;
            url = `/ForeignLanguageRecords/Delete${kind === "certificate" ? "Certificate" : "Exemption"}`;
            data = { id, reason };
        }
        try {
            const result = await post(url, data);
            notice(result.message || "Đã xử lý.", true);
            await refreshAll();
        } catch (error) {
            notice(error.message);
        }
    }

    async function review(kind, id, approve) {
        const note = window.prompt("Ghi chú duyệt / từ chối (nếu có):", "");
        if (note === null) return;
        const action = kind === "certificate" ? "ReviewCertificate" : "ReviewExemption";
        try {
            const result = await post(`/ForeignLanguageRecords/${action}`, { id, approve, note });
            notice(result.message, true);
            await refreshAll();
        } catch (error) {
            notice(error.message);
        }
    }

    function setupPager(tableBodyId, pagerId, total, page, fetcher) {
        let pager = $(`#${pagerId}`);
        if (!pager) {
            pager = document.createElement("div");
            pager.id = pagerId;
            pager.className = "d-flex justify-content-between align-items-center mt-2";
            $(`#${tableBodyId}`)?.closest(".table-responsive")?.insertAdjacentElement("afterend", pager);
        }
        const pageCount = Math.max(1, Math.ceil(total / 20));
        pager.innerHTML = `<span class="small text-secondary">${total} bản ghi · trang ${page}/${pageCount}</span><div class="btn-group btn-group-sm"><button class="btn btn-outline-secondary" data-page="${page - 1}" ${page <= 1 ? "disabled" : ""}>Trước</button><button class="btn btn-outline-secondary" data-page="${page + 1}" ${page >= pageCount ? "disabled" : ""}>Sau</button></div>`;
        pager.querySelectorAll("[data-page]").forEach((button) => button.addEventListener("click", () => fetcher(Number(button.dataset.page))));
    }

    async function loadStandards(page = pages.standards || 1) {
        pages.standards = page;
        const params = new URLSearchParams({ page, sort: $("#standardSort")?.value || "date", search: $("#standardSearch")?.value || "" });
        const result = await request(`/ForeignLanguage/Standards?${params}`);
        const rows = result.rows || [];
        $("#standardsRows").innerHTML = rows.map((x) => `<tr><td><strong>${text(x.code)}</strong><br>${text(x.name)}<br><small>${text(x.languageType)} · ${text(x.requiredLevel)}</small></td><td>${text(x.programCode)}<br><small>${x.enrollmentYearFrom ?? "—"}–${x.enrollmentYearTo ?? "—"}</small></td><td>v${x.version} ${x.isActive ? "" : "(ngừng)"}</td><td>${text(x.effectiveFrom)} – ${text(x.effectiveTo)}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="standard" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="standard" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="5" class="text-secondary">Không có chuẩn.</td></tr>`;
        const selected = $("#detailStandard")?.value;
        if ($("#detailStandard")) {
            $("#detailStandard").innerHTML = lookup.standards.map((x) => `<option value="${x.id}">${text(x.code)} · ${text(x.name)}</option>`).join("");
            if (selected) $("#detailStandard").value = selected;
        }
        setupPager("standardsRows", "standardsPager", result.total, page, loadStandards);
        document.querySelectorAll('[data-edit="standard"],[data-delete="standard"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("standard", Number(button.dataset.id)) : remove("standard", Number(button.dataset.id))));
        await loadDetails();
    }

    async function loadDetails() {
        const standardId = $("#detailStandard")?.value;
        if (!standardId) {
            $("#detailsRows").innerHTML = `<tr><td colspan="3" class="text-secondary">Chọn chuẩn để xem điều kiện.</td></tr>`;
            return;
        }
        const rows = await request(`/ForeignLanguage/DetailsForStandard?standardId=${standardId}`);
        $("#detailsRows").innerHTML = rows.map((x) => `<tr><td>${text(x.certificateType)} / ${text(x.testFormat)}</td><td>${text(x.equivalentLevel)}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="detail" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="detail" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="3" class="text-secondary">Chưa cấu hình điều kiện.</td></tr>`;
        document.querySelectorAll('[data-edit="detail"],[data-delete="detail"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("detail", Number(button.dataset.id)) : remove("detail", Number(button.dataset.id))));
    }

    async function loadExams(page = pages.exams || 1) {
        pages.exams = page;
        const params = new URLSearchParams({ page, sort: $("#examSort")?.value || "date", search: $("#examSearch")?.value || "" });
        const result = await request(`/ForeignLanguage/Exams?${params}`);
        $("#examsRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.name)}<br><small>${text(x.status)} · ${text(x.location)}</small></td><td>${text(x.examDate)}<br>${text(x.format)}</td><td><button class="btn btn-link btn-sm p-0" data-participants="${x.id}">${x.participantCount}</button></td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="exam" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="exam" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="4" class="text-secondary">Không có đợt thi.</td></tr>`;
        setupPager("examsRows", "examsPager", result.total, page, loadExams);
        document.querySelectorAll('[data-edit="exam"],[data-delete="exam"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("exam", Number(button.dataset.id)) : remove("exam", Number(button.dataset.id))));
        document.querySelectorAll("[data-participants]").forEach((button) => button.addEventListener("click", () => loadParticipants(Number(button.dataset.participants)).catch((error) => notice(error.message))));
    }

    async function loadParticipants(examId) {
        const result = await request(`/ForeignLanguageRecords/Participants?examId=${examId}`);
        $("#participantsRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.studentNumber)}</td><td>${text(x.fullName)}</td><td>${x.enrollmentYear} / ${text(x.programCode)}</td><td>${x.totalScore ?? "—"}</td><td>${x.isPassed ? "Đạt" : "Chưa đạt"}</td></tr>`).join("") || `<tr><td colspan="5" class="text-secondary">Chưa có danh sách sinh viên.</td></tr>`;
        participantsModal.show();
    }

    async function loadStudents(page = pages.students || 1) {
        pages.students = page;
        const params = new URLSearchParams({ page, sort: $("#studentSort")?.value || "number", search: $("#studentSearch")?.value || "" });
        const result = await request(`/ForeignLanguage/Students?${params}`);
        $("#studentsRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.studentNumber)}</td><td>${text(x.fullName)}</td><td>${text(x.faculty)} / ${text(x.class)}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="student" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="student" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="4" class="text-secondary">Không có sinh viên.</td></tr>`;
        setupPager("studentsRows", "studentsPager", result.total, page, loadStudents);
        document.querySelectorAll('[data-edit="student"],[data-delete="student"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("student", Number(button.dataset.id)) : remove("student", Number(button.dataset.id))));
    }

    async function loadFaculties(page = pages.faculties || 1) {
        pages.faculties = page;
        const params = new URLSearchParams({ page, search: $("#facultySearch")?.value || "" });
        const result = await request(`/ForeignLanguage/Faculties?${params}`);
        $("#facultiesRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.code)}</td><td>${text(x.name)}</td><td>${x.studentCount} / ${x.classCount}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="faculty" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="faculty" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="4" class="text-secondary">Không có khoa.</td></tr>`;
        setupPager("facultiesRows", "facultiesPager", result.total, page, loadFaculties);
        document.querySelectorAll('[data-edit="faculty"],[data-delete="faculty"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("faculty", Number(button.dataset.id)) : remove("faculty", Number(button.dataset.id))));
    }

    async function loadClasses(page = pages.classes || 1) {
        pages.classes = page;
        const params = new URLSearchParams({ page, search: $("#classSearch")?.value || "" });
        const result = await request(`/ForeignLanguage/Classes?${params}`);
        $("#classesRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.code)}</td><td>${text(x.name)}</td><td>${text(x.faculty)}</td><td>${x.studentCount}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="class" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="class" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="5" class="text-secondary">Không có lớp.</td></tr>`;
        setupPager("classesRows", "classesPager", result.total, page, loadClasses);
        document.querySelectorAll('[data-edit="class"],[data-delete="class"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("class", Number(button.dataset.id)) : remove("class", Number(button.dataset.id))));
    }

    async function loadResults(page = pages.results || 1) {
        pages.results = page;
        const params = new URLSearchParams({ page, sort: $("#resultSort")?.value || "date", search: $("#resultSearch")?.value || "", passed: $("#resultPassed")?.value || "" });
        const result = await request(`/ForeignLanguageRecords/Results?${params}`);
        $("#resultsRows").innerHTML = result.rows.map((x) => `<tr><td>${text(x.studentNumber)}</td><td>${text(x.studentName)}</td><td>${text(x.examName)}</td><td>${text(x.standardCode)} / ${text(x.certificateType)}</td><td>${x.totalScore ?? "—"}</td><td>N:${x.listeningScore ?? "—"} · Nói:${x.speakingScore ?? "—"} · Đ:${x.readingScore ?? "—"} · V:${x.writingScore ?? "—"}</td><td><span class="badge text-bg-${x.isPassed ? "success" : "danger"}">${x.isPassed ? "Đạt" : "Chưa đạt"}</span></td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="result" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="result" data-id="${x.id}">Hủy</button></td></tr>`).join("") || `<tr><td colspan="8" class="text-secondary">Không có kết quả thi.</td></tr>`;
        setupPager("resultsRows", "resultsPager", result.total, page, loadResults);
        document.querySelectorAll('[data-edit="result"],[data-delete="result"]').forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor("result", Number(button.dataset.id)) : remove("result", Number(button.dataset.id))));
    }

    async function loadEvidence(kind, page = pages[kind] || 1) {
        pages[kind] = page;
        const upper = kind[0].toUpperCase() + kind.slice(1) + "s";
        const status = $(`#${kind}Status`)?.value || "";
        const sort = $(`#${kind}Sort`)?.value || "date";
        const search = $(`#${kind}Search`)?.value || "";
        const result = await request(`/ForeignLanguageRecords/${upper}?${new URLSearchParams({ page, sort, status, search })}`);
        const bodyId = kind === "certificate" ? "certificatesRows" : "exemptionsRows";
        $("#"+bodyId).innerHTML = result.rows.map((x) => {
            const evidenceKind = kind === "certificate" ? "certificate" : "exemption";
            const review = x.status === "Pending" ? `<button class="btn btn-sm btn-success" data-review="${kind}" data-approve="true" data-id="${x.id}">Duyệt</button> <button class="btn btn-sm btn-outline-danger" data-review="${kind}" data-approve="false" data-id="${x.id}">Từ chối</button>` : "";
            return `<tr><td>${text(x.studentNumber)}<br>${text(x.studentName)}</td><td><a href="/ForeignLanguageRecords/Evidence?kind=${evidenceKind}&id=${x.id}" target="_blank" rel="noopener">${text(x.type)}</a></td><td>${text(x.status)}<br><small>${text(x.reviewNote)}</small></td><td class="text-nowrap">${review} <button class="btn btn-sm btn-outline-primary" data-edit="${kind}" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="${kind}" data-id="${x.id}">Hủy</button></td></tr>`;
        }).join("") || `<tr><td colspan="4" class="text-secondary">Không có hồ sơ.</td></tr>`;
        setupPager(bodyId, `${kind}Pager`, result.total, page, (next) => loadEvidence(kind, next));
        document.querySelectorAll(`[data-review="${kind}"]`).forEach((button) => button.addEventListener("click", () => review(kind, Number(button.dataset.id), button.dataset.approve === "true")));
        document.querySelectorAll(`[data-edit="${kind}"],[data-delete="${kind}"]`).forEach((button) => button.addEventListener("click", () => button.dataset.edit ? openEditor(kind, Number(button.dataset.id)) : remove(kind, Number(button.dataset.id))));
    }

    async function loadMyDocuments() {
        const [results, certificates, exemptions] = await Promise.all([
            request("/ForeignLanguageRecords/Results?page=1&sort=date"),
            request("/ForeignLanguageRecords/Certificates?page=1&sort=date"),
            request("/ForeignLanguageRecords/Exemptions?page=1&sort=date")
        ]);
        $("#myResultsRows").innerHTML = results.rows.map((x) => `<tr><td>${text(x.examName)}</td><td>${text(x.standardCode)} · ${text(x.certificateType)}</td><td>${x.totalScore ?? "—"}</td><td>${x.isPassed ? "Đạt" : "Chưa đạt"}</td></tr>`).join("") || `<tr><td colspan="4" class="text-secondary">Chưa có kết quả thi.</td></tr>`;
        $("#myCertificatesRows").innerHTML = certificates.rows.map((x) => `<tr><td>${text(x.type)}</td><td>${text(x.status)}</td><td class="text-nowrap"><a href="/ForeignLanguageRecords/Evidence?kind=certificate&id=${x.id}" target="_blank" rel="noopener">Xem tệp</a> ${x.status === "Pending" ? `<button class="btn btn-sm btn-outline-primary" data-edit="certificate" data-id="${x.id}">Sửa</button>` : ""}</td></tr>`).join("") || `<tr><td colspan="3" class="text-secondary">Chưa nộp chứng chỉ.</td></tr>`;
        $("#myExemptionsRows").innerHTML = exemptions.rows.map((x) => `<tr><td>${text(x.type)}</td><td>${text(x.status)}</td><td class="text-nowrap"><a href="/ForeignLanguageRecords/Evidence?kind=exemption&id=${x.id}" target="_blank" rel="noopener">Xem tệp</a> ${x.status === "Pending" ? `<button class="btn btn-sm btn-outline-primary" data-edit="exemption" data-id="${x.id}">Sửa</button>` : ""}</td></tr>`).join("") || `<tr><td colspan="3" class="text-secondary">Chưa có đề nghị miễn.</td></tr>`;
        document.querySelectorAll('#myCertificatesRows [data-edit="certificate"],#myExemptionsRows [data-edit="exemption"]').forEach((button) => button.addEventListener("click", async () => {
            try { await openEditor(button.dataset.edit, Number(button.dataset.id)); } catch (error) { notice(error.message); }
        }));
    }

    async function refreshAll() {
        const tasks = [];
        if ($("#standardsRows")) tasks.push(loadStandards());
        if ($("#examsRows")) tasks.push(loadExams());
        if ($("#studentsRows")) tasks.push(loadStudents());
        if ($("#facultiesRows")) tasks.push(loadFaculties());
        if ($("#classesRows")) tasks.push(loadClasses());
        if ($("#resultsRows")) tasks.push(loadResults());
        if ($("#certificatesRows")) tasks.push(loadEvidence("certificate"));
        if ($("#exemptionsRows")) tasks.push(loadEvidence("exemption"));
        if ($("#myResultsRows")) tasks.push(loadMyDocuments());
        await Promise.all(tasks);
    }

    async function importResults(file) {
        const data = new FormData();
        data.append("file", file);
        try {
            const result = await post("/ForeignLanguageRecords/ImportResults", data);
            notice(`Đã nhập ${result.imported} kết quả.`, true);
            await loadResults();
        } catch (error) {
            notice(error.message);
        }
    }

    async function loadStatistics() {
        const result = await request("/ForeignLanguage/Statistics");
        const table = (title, rows) => `<div class="col-xl-3 col-lg-6"><div class="card h-100"><div class="card-body"><h3 class="h6">${title}</h3><div class="table-responsive"><table class="table table-sm mb-0"><thead><tr><th>Đơn vị</th><th>Tổng</th><th>Đạt</th><th>Chưa đạt</th><th>Chờ</th><th>Tỷ lệ</th></tr></thead><tbody>${rows.map((x) => `<tr><td>${text(x.name)}</td><td>${x.total}</td><td>${x.met}</td><td>${x.total - x.met - x.pending}</td><td>${x.pending}</td><td>${x.rate}%</td></tr>`).join("") || `<tr><td colspan="6" class="text-secondary">Không có dữ liệu.</td></tr>`}</tbody></table></div></div></div></div>`;
        $("#statisticsRows").innerHTML = table("Theo khoa", result.facultyRates)
            + table("Theo khóa tuyển sinh", result.yearRates)
            + table("Theo ngành", result.majorRates)
            + table("Theo lớp", result.classRates);
    }

    document.addEventListener("DOMContentLoaded", async () => {
        modal = new bootstrap.Modal($("#recordModal"));
        participantsModal = new bootstrap.Modal($("#participantsModal"));
        $("#recordEditor").addEventListener("submit", saveEditor);
        try {
            lookup = await request("/ForeignLanguage/Lookup");
            await refreshAll();
        } catch (error) {
            notice(error.message);
        }
        document.querySelectorAll("[data-editor]").forEach((button) => button.addEventListener("click", async () => {
            try { await openEditor(button.dataset.editor); } catch (error) { notice(error.message); }
        }));
        document.querySelectorAll('[data-evaluate]').forEach((button) => button.addEventListener("click", async () => {
            button.disabled = true;
            try {
                const result = await post("/ForeignLanguage/Evaluate", { studentId: button.dataset.evaluate });
                notice(result.message, true);
                window.location.reload();
            } catch (error) { notice(error.message); }
            finally { button.disabled = false; }
        }));
        $("#searchStandards")?.addEventListener("click", () => loadStandards(1));
        $("#standardSort")?.addEventListener("change", () => loadStandards(1));
        $("#detailStandard")?.addEventListener("change", loadDetails);
        $("#searchStudents")?.addEventListener("click", () => loadStudents(1));
        $("#searchFaculties")?.addEventListener("click", () => loadFaculties(1));
        $("#searchClasses")?.addEventListener("click", () => loadClasses(1));
        $("#studentSort")?.addEventListener("change", () => loadStudents(1));
        $("#searchExams")?.addEventListener("click", () => loadExams(1));
        $("#examSort")?.addEventListener("change", () => loadExams(1));
        $("#searchResults")?.addEventListener("click", () => loadResults(1));
        $("#resultSort")?.addEventListener("change", () => loadResults(1));
        $("#resultPassed")?.addEventListener("change", () => loadResults(1));
        $("#certificateStatus")?.addEventListener("change", () => loadEvidence("certificate", 1));
        $("#certificateSort")?.addEventListener("change", () => loadEvidence("certificate", 1));
        $("#certificateSearch")?.addEventListener("change", () => loadEvidence("certificate", 1));
        $("#exemptionStatus")?.addEventListener("change", () => loadEvidence("exemption", 1));
        $("#exemptionSort")?.addEventListener("change", () => loadEvidence("exemption", 1));
        $("#exemptionSearch")?.addEventListener("change", () => loadEvidence("exemption", 1));
        $("#statisticsPanel")?.addEventListener("toggle", () => {
            if ($("#statisticsPanel").open) loadStatistics().catch((error) => notice(error.message));
        });
        $("#importResultsFile")?.addEventListener("change", (event) => {
            const file = event.target.files?.[0];
            if (file) importResults(file);
            event.target.value = "";
        });
        $("#recordModalBody")?.addEventListener("change", (event) => {
            if (event.target.id === "f-facultyId" && $("#f-classId")) {
                const facultyId = Number(event.target.value);
                $("#f-classId").innerHTML = `<option value="">Không chọn lớp</option>` + lookup.classes.filter((x) => Number(x.facultyIdFromMajor) === facultyId).map((x) => `<option value="${x.id}">${text(x.name)}${x.majorCode ? ` · ${text(x.majorName)}` : ""}</option>`).join("");
            }
            if (event.target.id === "f-classId") {
                const classItem = lookup.classes.find((x) => Number(x.id) === Number(event.target.value));
                if (classItem) {
                    $("#f-facultyId").value = String(classItem.facultyIdFromMajor);
                    if (classItem.majorCode) $("#f-programCode").value = classItem.majorCode;
                    if (classItem.admissionYear) $("#f-enrollmentYear").value = classItem.admissionYear;
                }
            }
        });
        document.querySelectorAll('[data-bs-toggle="tab"]').forEach((tab) => tab.addEventListener("shown.bs.tab", () => {
            refreshAll().catch((error) => notice(error.message));
        }));
    });
})();
