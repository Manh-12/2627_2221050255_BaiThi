(() => {
    const $ = (selector, root = document) => root.querySelector(selector);
    const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
    const token = () => $('[name="__RequestVerificationToken"]')?.value || "";
    const state = { faculties: [], majors: [], admissionYears: [], pages: {}, sorts: { faculties: "name", majors: "name", years: "code", classes: "code" }, modal: null, currentType: "" };
    const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({
        "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[char]);
    const label = (value) => escapeHtml(value || "—");

    function notify(message, success = false) {
        const element = $("#catalogNotice");
        element.className = `alert ${success ? "alert-success" : "alert-danger"}`;
        element.textContent = message;
        window.setTimeout(() => element.classList.add("d-none"), 5000);
    }

    async function request(url, options = {}) {
        const response = await fetch(url, { credentials: "same-origin", ...options });
        const contentType = response.headers.get("content-type") || "";
        const body = contentType.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const message = body?.errors ? Object.values(body.errors).flat().join(" ") : body?.message;
            throw new Error(message || `Request failed (${response.status}).`);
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

    function input(name, title, value = "", type = "text", required = false, hint = "") {
        return `<div class="col-md-6"><label class="form-label" for="catalog-${name}">${escapeHtml(title)}</label><input class="form-control" id="catalog-${name}" name="${name}" type="${type}" value="${escapeHtml(value ?? "")}" ${required ? "required" : ""} ${hint}>${type === "checkbox" ? "" : ""}</div>`;
    }

    function select(name, title, choices, value = "", required = true) {
        return `<div class="col-md-6"><label class="form-label" for="catalog-${name}">${escapeHtml(title)}</label><select class="form-select" id="catalog-${name}" name="${name}" ${required ? "required" : ""}>${choices.map(x => `<option value="${escapeHtml(x.value)}" ${String(x.value) === String(value) ? "selected" : ""}>${escapeHtml(x.label)}</option>`).join("")}</select></div>`;
    }

    function checkbox(name, title, checked = true) {
        return `<div class="col-md-6 d-flex align-items-end"><div class="form-check mb-2"><input class="form-check-input" id="catalog-${name}" name="${name}" type="checkbox" value="true" ${checked ? "checked" : ""}><input type="hidden" name="${name}" value="false"><label class="form-check-label" for="catalog-${name}">${escapeHtml(title)}</label></div></div>`;
    }

    function editorMarkup(type, item = {}) {
        const fields = [];
        if (type === "faculty") {
            fields.push(input("facultyCode", "Mã khoa", item.facultyCode, "text", true, 'maxlength="20"'));
            fields.push(input("facultyName", "Tên khoa", item.facultyName, "text", true, 'maxlength="150"'));
            fields.push(`<div class="col-12"><label class="form-label" for="catalog-description">Mô tả</label><textarea class="form-control" id="catalog-description" name="description" maxlength="1000">${escapeHtml(item.description)}</textarea></div>`);
            fields.push(checkbox("isActive", "Đang hoạt động", item.isActive ?? true));
        } else if (type === "major") {
            fields.push(input("majorCode", "Mã ngành", item.majorCode, "text", true, 'maxlength="30"'));
            fields.push(input("majorName", "Tên ngành", item.majorName, "text", true, 'maxlength="150"'));
            fields.push(select("facultyId", "Khoa quản lý", [{ value: "", label: "Chọn khoa" }, ...state.faculties.map(x => ({ value: x.id, label: `${x.code} · ${x.name}` }))], item.facultyId));
            fields.push(`<div class="col-12"><label class="form-label" for="catalog-description">Mô tả</label><textarea class="form-control" id="catalog-description" name="description" maxlength="1000">${escapeHtml(item.description)}</textarea></div>`);
            fields.push(checkbox("isActive", "Đang hoạt động", item.isActive ?? true));
        } else if (type === "year") {
            fields.push(input("yearCode", "Mã khóa", item.yearCode, "text", true, 'maxlength="20"'));
            fields.push(input("yearName", "Tên khóa", item.yearName, "text", true, 'maxlength="100"'));
            fields.push(input("enrollmentYear", "Năm tuyển sinh (nếu đã xác định)", item.enrollmentYear, "number", false, 'min="1900" max="2200"'));
            fields.push(checkbox("isActive", "Đang hoạt động", item.isActive ?? true));
        } else if (type === "class") {
            fields.push(input("classCode", "Mã lớp", item.classCode, "text", true, 'maxlength="30"'));
            fields.push(input("className", "Tên lớp", item.className, "text", true, 'maxlength="100"'));
            fields.push(select("majorId", "Ngành", [{ value: "", label: "Chọn ngành" }, ...state.majors.map(x => ({ value: x.id, label: `${x.majorCode} · ${x.majorName} — ${x.facultyName}${x.isActive ? "" : " (ngừng)"}` }))], item.majorId));
            fields.push(select("admissionYearId", "Khóa tuyển sinh", [{ value: "", label: "Chọn khóa" }, ...state.admissionYears.map(x => ({ value: x.id, label: `${x.yearCode} · ${x.yearName}${x.isSample ? " (mẫu)" : ""}${x.isActive ? "" : " (ngừng)"}` }))], item.admissionYearId));
            fields.push(`<div class="col-12"><label class="form-label" for="catalog-description">Mô tả</label><textarea class="form-control" id="catalog-description" name="description" maxlength="1000">${escapeHtml(item.description)}</textarea></div>`);
            fields.push(checkbox("isActive", "Đang hoạt động", item.isActive ?? true));
        }
        $("#catalogModalBody").innerHTML = `<input type="hidden" name="id" value="${escapeHtml(item.id)}"><div class="row g-3">${fields.join("")}</div>`;
    }

    const routes = {
        faculty: { get: "Faculty", save: "SaveFaculty", remove: "DeleteFaculty" },
        major: { get: "Major", save: "SaveMajor", remove: "DeleteMajor" },
        year: { get: "AdmissionYear", save: "SaveAdmissionYear", remove: "DeleteAdmissionYear" },
        class: { get: "Class", save: "SaveClass", remove: "DeleteClass" }
    };

    async function openEditor(type, id = null) {
        state.currentType = type;
        const item = id ? await request(`/AcademicCatalog/${routes[type].get}?id=${id}`) : {};
        $("#catalogModalTitle").textContent = ({
            faculty: "Thông tin khoa",
            major: "Thông tin ngành",
            year: "Thông tin khóa tuyển sinh",
            class: "Thông tin lớp hành chính"
        })[type];
        editorMarkup(type, item);
        state.modal.show();
    }

    async function saveItem(event) {
        event.preventDefault();
        const button = $("#catalogSaveButton");
        button.disabled = true;
        button.textContent = "Đang lưu…";
        try {
            const result = await post(`/AcademicCatalog/${routes[state.currentType].save}`, new FormData(event.currentTarget));
            state.modal.hide();
            notify(result.message, true);
            await loadLookups();
            await loadAll();
        } catch (error) {
            notify(error.message);
        } finally {
            button.disabled = false;
            button.textContent = "Lưu";
        }
    }

    async function deleteItem(type, id, button) {
        if (!window.confirm("Bạn chắc chắn muốn xóa mục này?")) return;
        const oldText = button.textContent;
        button.disabled = true;
        button.textContent = "Đang xóa…";
        try {
            const result = await post(`/AcademicCatalog/${routes[type].remove}`, { id });
            notify(result.message, true);
            await loadLookups();
            await loadAll();
        } catch (error) {
            notify(error.message);
        } finally {
            button.disabled = false;
            button.textContent = oldText;
        }
    }

    function renderPager(elementId, total, page, fetcher) {
        const count = Math.max(1, Math.ceil(total / 20));
        const target = $(`#${elementId}`);
        target.innerHTML = `<span class="small text-secondary">${total} bản ghi · trang ${page}/${count}</span><div class="btn-group btn-group-sm"><button class="btn btn-outline-secondary" data-page="${page - 1}" ${page <= 1 ? "disabled" : ""}>Trước</button><button class="btn btn-outline-secondary" data-page="${page + 1}" ${page >= count ? "disabled" : ""}>Sau</button></div>`;
        $$("[data-page]", target).forEach(button => button.addEventListener("click", () => fetcher(Number(button.dataset.page))));
    }

    function bindRowActions(type, bodyId) {
        $$(`[data-edit="${type}"],[data-delete="${type}"]`, $(`#${bodyId}`)).forEach(button => {
            button.addEventListener("click", () => button.dataset.edit
                ? openEditor(type, Number(button.dataset.id)).catch(error => notify(error.message))
                : deleteItem(type, Number(button.dataset.id), button));
        });
    }

    async function runImportButton(button, busyText, action) {
        const originalText = button.textContent;
        button.disabled = true;
        button.textContent = busyText;
        try {
            await action();
        } catch (error) {
            notify(error.message);
        } finally {
            button.disabled = button.hasAttribute("data-import-confirm")
                && !$("[data-import-file]", button.closest("[data-import-type]")).files[0];
            button.textContent = originalText;
        }
    }

    async function loadFaculties(page = 1) {
        state.pages.faculties = page;
        const params = new URLSearchParams({ page, search: $("#facultySearch").value, sort: state.sorts.faculties });
        const result = await request(`/AcademicCatalog/Faculties?${params}`);
        $("#facultyRows").innerHTML = result.rows.map(x => `<tr><td>${label(x.facultyCode)}</td><td><strong>${label(x.facultyName)}</strong>${x.description ? `<br><small>${label(x.description)}</small>` : ""}</td><td>${x.majorCount}</td><td>${x.classCount}</td><td>${x.studentCount}</td><td>${x.isActive ? "Hoạt động" : "Ngừng"}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="faculty" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="faculty" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="7" class="text-secondary">Không có khoa.</td></tr>`;
        renderPager("facultyPager", result.total, page, loadFaculties);
        bindRowActions("faculty", "facultyRows");
    }

    async function loadMajors(page = 1) {
        state.pages.majors = page;
        const params = new URLSearchParams({ page, search: $("#majorSearch").value, facultyId: $("#majorFacultyFilter").value, sort: state.sorts.majors });
        const result = await request(`/AcademicCatalog/Majors?${params}`);
        $("#majorRows").innerHTML = result.rows.map(x => `<tr><td>${label(x.majorCode)}</td><td><strong>${label(x.majorName)}</strong>${x.description ? `<br><small>${label(x.description)}</small>` : ""}</td><td>${label(x.facultyName)}</td><td>${x.classCount}</td><td>${x.isActive ? "Hoạt động" : "Ngừng"}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="major" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="major" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="6" class="text-secondary">Không có ngành. Chỉ nhập ngành đã được xác minh.</td></tr>`;
        renderPager("majorPager", result.total, page, loadMajors);
        bindRowActions("major", "majorRows");
    }

    async function loadYears(page = 1) {
        state.pages.years = page;
        const params = new URLSearchParams({ page, search: $("#yearSearch").value, sort: state.sorts.years });
        const result = await request(`/AcademicCatalog/AdmissionYears?${params}`);
        $("#yearRows").innerHTML = result.rows.map(x => `<tr><td>${label(x.yearCode)} ${x.isSample ? '<span class="badge text-bg-warning">Mẫu</span>' : ""}</td><td>${label(x.yearName)}</td><td>${x.enrollmentYear ?? "Chưa xác định"}</td><td>${x.classCount}</td><td>${x.isActive ? "Hoạt động" : "Ngừng"}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="year" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="year" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="6" class="text-secondary">Không có khóa tuyển sinh.</td></tr>`;
        renderPager("yearPager", result.total, page, loadYears);
        bindRowActions("year", "yearRows");
    }

    async function loadClasses(page = 1) {
        state.pages.classes = page;
        const params = new URLSearchParams({
            page,
            search: $("#classSearch").value,
            facultyId: $("#classFacultyFilter").value,
            majorId: $("#classMajorFilter").value,
            admissionYearId: $("#classYearFilter").value,
            sort: state.sorts.classes
        });
        const result = await request(`/AcademicCatalog/Classes?${params}`);
        $("#classRows").innerHTML = result.rows.map(x => `<tr><td>${label(x.classCode)}</td><td><strong>${label(x.className)}</strong>${x.description ? `<br><small>${label(x.description)}</small>` : ""}</td><td>${label(x.facultyName)} / ${label(x.majorName)}${x.majorCode ? `<br><small>${label(x.majorCode)}</small>` : ""}</td><td>${label(x.yearName)} ${x.yearCode ? `(${label(x.yearCode)})` : ""}</td><td>${x.studentCount}</td><td>${x.isActive ? "Hoạt động" : "Ngừng"}</td><td class="text-nowrap"><button class="btn btn-sm btn-outline-primary" data-edit="class" data-id="${x.id}">Sửa</button> <button class="btn btn-sm btn-outline-danger" data-delete="class" data-id="${x.id}">Xóa</button></td></tr>`).join("") || `<tr><td colspan="7" class="text-secondary">Không có lớp.</td></tr>`;
        renderPager("classPager", result.total, page, loadClasses);
        bindRowActions("class", "classRows");
    }

    async function loadLookups() {
        const result = await request("/AcademicCatalog/Lookup");
        state.faculties = result.faculties;
        state.majors = result.majors;
        state.admissionYears = result.admissionYears;
        const previousFaculty = $("#majorFacultyFilter").value;
        $("#majorFacultyFilter").innerHTML = `<option value="">Tất cả khoa</option>${state.faculties.map(x => `<option value="${x.id}">${label(x.code)} · ${label(x.name)}</option>`).join("")}`;
        $("#majorFacultyFilter").value = previousFaculty;
        const previousClassFaculty = $("#classFacultyFilter").value;
        $("#classFacultyFilter").innerHTML = `<option value="">Tất cả khoa</option>${state.faculties.map(x => `<option value="${x.id}">${label(x.code)} · ${label(x.name)}</option>`).join("")}`;
        $("#classFacultyFilter").value = previousClassFaculty;
        refreshMajorFilter();
        const previousYear = $("#classYearFilter").value;
        $("#classYearFilter").innerHTML = `<option value="">Tất cả khóa</option>${state.admissionYears.map(x => `<option value="${x.id}">${label(x.yearCode)} · ${label(x.yearName)}</option>`).join("")}`;
        $("#classYearFilter").value = previousYear;
    }

    function refreshMajorFilter() {
        const previousMajor = $("#classMajorFilter").value;
        const facultyId = $("#classFacultyFilter").value;
        const options = state.majors.filter(x => !facultyId || String(x.facultyId) === facultyId);
        $("#classMajorFilter").innerHTML = `<option value="">Tất cả ngành</option>${options.map(x => `<option value="${x.id}">${label(x.majorCode)} · ${label(x.majorName)}</option>`).join("")}`;
        if (options.some(x => String(x.id) === previousMajor)) $("#classMajorFilter").value = previousMajor;
    }

    async function loadAll() {
        await Promise.all([
            loadFaculties(state.pages.faculties || 1),
            loadMajors(state.pages.majors || 1),
            loadYears(state.pages.years || 1),
            loadClasses(state.pages.classes || 1)
        ]);
    }

    function displayPreview(container, result) {
        const rows = result.rows || [];
        const content = rows.map(x => `<tr class="${x.errors.length ? "table-danger" : "table-success"}"><td>${x.rowNumber}</td><td>${label(x.code)}</td><td>${label(x.name)}</td><td>${label(x.facultyCode || x.majorCode || x.yearCode)}</td><td>${x.errors.map(label).join("<br>") || "Hợp lệ"}</td></tr>`).join("");
        container.innerHTML = `<div class="small mb-2">Hợp lệ: ${result.validCount} · Lỗi: ${result.errorCount}</div><div class="table-responsive"><table class="table table-sm"><thead><tr><th>Dòng</th><th>Mã</th><th>Tên</th><th>Quan hệ</th><th>Kiểm tra</th></tr></thead><tbody>${content || '<tr><td colspan="5">Không có dữ liệu.</td></tr>'}</tbody></table></div>`;
    }

    async function previewImport(panel) {
        const file = $("[data-import-file]", panel).files[0];
        if (!file) throw new Error("Chọn file .xlsx trước khi xem trước.");
        const data = new FormData();
        data.append("file", file);
        data.append("type", panel.dataset.importType);
        data.append("mode", $("[data-import-mode]", panel).value);
        const result = await post("/AcademicCatalog/PreviewImport", data);
        displayPreview($("[data-import-results]", panel), result);
        $("[data-import-confirm]", panel).disabled = result.errorCount !== 0 || result.rows.length === 0;
    }

    async function confirmImport(panel) {
        const file = $("[data-import-file]", panel).files[0];
        if (!file) throw new Error("Chọn lại file .xlsx đã xem trước.");
        const data = new FormData();
        data.append("file", file);
        data.append("type", panel.dataset.importType);
        data.append("mode", $("[data-import-mode]", panel).value);
        const result = await post("/AcademicCatalog/ConfirmImport", data);
        notify(result.message, true);
        $("[data-import-results]", panel).innerHTML = "";
        $("[data-import-confirm]", panel).disabled = true;
        $("[data-import-file]", panel).value = "";
        await loadLookups();
        await loadAll();
    }

    document.addEventListener("DOMContentLoaded", async () => {
        state.modal = new bootstrap.Modal($("#catalogModal"));
        $("#catalogForm").addEventListener("submit", saveItem);
        try {
            await loadLookups();
            await loadAll();
        } catch (error) {
            notify(error.message);
        }
        $$("[data-catalog-editor]").forEach(button => button.addEventListener("click", () => openEditor(button.dataset.catalogEditor).catch(error => notify(error.message))));
        $("#facultySearchButton").addEventListener("click", () => loadFaculties(1).catch(error => notify(error.message)));
        $("#majorSearchButton").addEventListener("click", () => loadMajors(1).catch(error => notify(error.message)));
        $("#yearSearchButton").addEventListener("click", () => loadYears(1).catch(error => notify(error.message)));
        $("#classSearchButton").addEventListener("click", () => loadClasses(1).catch(error => notify(error.message)));
        $("#majorFacultyFilter").addEventListener("change", () => loadMajors(1).catch(error => notify(error.message)));
        $("#classFacultyFilter").addEventListener("change", () => {
            refreshMajorFilter();
            loadClasses(1).catch(error => notify(error.message));
        });
        $("#classMajorFilter").addEventListener("change", () => loadClasses(1).catch(error => notify(error.message)));
        $("#classYearFilter").addEventListener("change", () => loadClasses(1).catch(error => notify(error.message)));
        $$("[data-sort]").forEach(button => button.addEventListener("click", () => {
            const [type, field] = button.dataset.sort.split(":");
            state.sorts[type] = state.sorts[type] === field ? (field === "code" ? "name" : "code") : field;
            const loaders = { faculties: loadFaculties, majors: loadMajors, years: loadYears, classes: loadClasses };
            loaders[type](1).catch(error => notify(error.message));
        }));
        $$("[data-import-preview]").forEach(button => button.addEventListener("click", () => runImportButton(button, "Đang kiểm tra…", () => previewImport(button.closest("[data-import-type]")))));
        $$("[data-import-confirm]").forEach(button => button.addEventListener("click", () => runImportButton(button, "Đang lưu…", () => confirmImport(button.closest("[data-import-type]")))));
        $$("[data-import-file],[data-import-mode]").forEach(control => control.addEventListener("change", () => {
            const panel = control.closest("[data-import-type]");
            $("[data-import-confirm]", panel).disabled = true;
            $("[data-import-results]", panel).innerHTML = "";
        }));
    });
})();
