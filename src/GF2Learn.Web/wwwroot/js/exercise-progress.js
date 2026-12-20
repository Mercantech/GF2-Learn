(function (global) {
  function isGuest() {
    return document.querySelector('meta[name="gf2-authenticated"]')?.content === "false";
  }

  function apiUrl(path) {
    if (global.gf2Api) return global.gf2Api.url(path);
    var base = document.querySelector("base");
    var href = base ? base.getAttribute("href") || "/" : "/";
    if (!href.endsWith("/")) href += "/";
    return href + path.replace(/^\//, "");
  }

  function verificationToken() {
    return document.querySelector('meta[name="request-verification-token"]')?.content || "";
  }

  async function request(path, token, body) {
    if (!token) return { status: 401 };
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), 15000);
    try {
      const json = body && JSON.stringify(body);
      const response = await fetch(apiUrl(path), {
        method: body ? "POST" : "GET",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
          RequestVerificationToken: token
        },
        credentials: "same-origin",
        cache: "no-store",
        redirect: "error",
        body: json,
        keepalive: !!body && new Blob([json]).size <= 64000,
        signal: controller.signal
      });
      if (!response.ok) return { status: response.status };
      return { status: response.status, data: await response.json() };
    } catch {
      return { status: 0 };
    } finally {
      clearTimeout(timeout);
    }
  }

  const editors = new Map();
  const pending = new Set();
  const endpoint = "/api/progress/exercise";

  function beforeUnload(event) {
    flushPending();
    event.preventDefault();
    event.returnValue = true;
  }

  function protect(id, needed) {
    if (needed) pending.add(id);
    else pending.delete(id);
    if (pending.size) global.addEventListener("beforeunload", beforeUnload);
    else global.removeEventListener("beforeunload", beforeUnload);
  }

  function flushPending() {
    return Promise.all(Array.from(pending, id => editors.get(id)?.flush()));
  }

  global.addEventListener("hashchange", flushPending);
  global.addEventListener("online", flushPending);
  document.addEventListener("visibilitychange", () => {
    if (document.hidden) flushPending();
  });

  // Let ordinary links wait for the pending draft instead of dropping the edit
  // during enhanced navigation. A failed save keeps the unload warning active.
  document.addEventListener("click", async event => {
    if (!pending.size || event.defaultPrevented || event.button || event.ctrlKey ||
      event.metaKey || event.shiftKey || event.altKey) return;
    const link = event.target.closest("a[href]");
    if (!link || link.matches('#exercise-drawer [aria-current="page"]') ||
      link.target || link.hasAttribute("download") || link.origin !== location.origin ||
      (link.pathname === location.pathname && link.search === location.search && link.hash)) return;
    event.preventDefault();
    const destination = link.href;
    await flushPending();
    location.assign(destination);
  }, true);

  function untrack(id) {
    editors.get(id)?.dispose();
    editors.delete(id);
    protect(id, false);
  }

  // An editor has one revision and one writer. Manual versions capture the code
  // at click time. Queued autosaves always take the latest available text.
  function track(id, owner, contentSlug, partIndex, revision, initial, initialStatus) {
    const editor = global.gf2Playground.editors[id];
    if (!editor) return false;
    untrack(id);
    const token = verificationToken();
    const normalize = code => code.replace(/\r\n?/g, "\n");
    let confirmed = normalize(initial);
    let confirmedStatus = initialStatus;
    let timer, disposed = false, conflict = false, edited = false;
    let saving = false, queuedDraft = false, queuedVersion = null;
    let lastState, writer = Promise.resolve();

    function show(state, status = 0) {
      if (disposed || lastState === state + status) return;
      lastState = state + status;
      owner.invokeMethodAsync("ProgressChangedAsync", state, status).catch(() => {});
    }

    function dirty() {
      return edited && normalize(editor.getValue()) !== confirmed;
    }

    function reconcile() {
      if (disposed) return;
      protect(id, conflict || saving || queuedVersion !== null || dirty());
      if (conflict || saving || queuedVersion !== null) return;
      if (!dirty()) {
        clearTimeout(timer);
        show(confirmedStatus);
      } else {
        show("dirty");
        clearTimeout(timer);
        timer = setTimeout(flush, 850);
      }
    }

    async function write(version) {
      if (disposed || conflict) return false;
      const answerText = version ? queuedVersion : editor.getValue();
      if (version) queuedVersion = null;
      else if (!dirty()) return true;
      const fail = status => {
        if (status === 409) conflict = true;
        if (!disposed) protect(id, queuedVersion !== null || dirty() || conflict);
        show(version ? "versionError" : "draftError", status);
        return false;
      };
      if (answerText.length > 16000) return fail(413);
      if (version && !answerText.trim()) return fail(422);
      saving = true;
      protect(id, true);
      show(version ? "savingVersion" : "savingDraft");
      const { status, data } = await request(endpoint + (version ? "" : "/draft"), token,
        { contentSlug, partIndex, answerText, revision });
      saving = false;
      if (disposed) return false;
      if (!data || !Number.isSafeInteger(data.revision) || data.revision < revision ||
          typeof data.isDraft !== "boolean" || (version && data.isDraft) ||
          typeof data.answerText !== "string" || normalize(data.answerText) !== normalize(answerText))
        return fail(status);
      revision = data.revision;
      confirmed = normalize(answerText);
      confirmedStatus = data.isDraft ? "draft" : "version";
      reconcile();
      return true;
    }

    function flush() {
      clearTimeout(timer);
      if (!queuedDraft && !conflict && (dirty() || saving || queuedVersion !== null)) {
        queuedDraft = true;
        writer = writer.then(() => {
          queuedDraft = false;
          return write(false);
        });
      }
      return writer;
    }

    function saveVersion() {
      if (conflict || queuedVersion !== null) return false;
      // Empty text is valid as a draft only. Ctrl+S must not cancel that save.
      if (!editor.getValue().trim() && dirty()) return flush().then(() => false);
      clearTimeout(timer);
      queuedVersion = editor.getValue();
      protect(id, true);
      writer = writer.then(() => write(true));
      return writer;
    }

    async function reload() {
      if (!conflict) return false;
      const local = editor.getValue();
      const result = await request(endpoint + "/" + encodeURIComponent(contentSlug), token);
      const current = Array.isArray(result.data) && result.data.find(row => row.partIndex === partIndex);
      if (disposed || local !== editor.getValue() || !current ||
        typeof current.answerText !== "string" || !Number.isSafeInteger(current.revision)) return false;
      revision = current.revision;
      confirmed = normalize(current.answerText);
      confirmedStatus = current.isDraft ? "draft" : "version";
      conflict = false;
      queuedVersion = null;
      global.gf2Playground.setValue(id, current.answerText);
      reconcile();
      return true;
    }

    function changed() {
      edited = true;
      clearTimeout(timer);
      reconcile();
      if (saving && !conflict) timer = setTimeout(flush, 850);
    }

    const listener = editor.onDidChangeModelContent(changed);
    editors.set(id, {
      saveVersion, flush, reload,
      dispose() {
        disposed = true;
        clearTimeout(timer);
        listener.dispose();
      }
    });
    if (normalize(editor.getValue()) !== confirmed) changed();
    return true;
  }

  function normalizePart(raw) {
    return {
      partIndex: raw.partIndex ?? raw.PartIndex,
      answerText: raw.answerText ?? raw.AnswerText ?? "",
      revision: raw.revision ?? raw.Revision ?? 0,
      completedAt: raw.completedAt ?? raw.CompletedAt
    };
  }

  function normalizeVerification(raw) {
    return {
      partIndex: raw.partIndex ?? raw.PartIndex,
      isSolved: raw.isSolved ?? raw.IsSolved ?? false,
      verifiedAt: raw.verifiedAt ?? raw.VerifiedAt
    };
  }

  function readBootstrapAnswers(contentSlug) {
    var el = document.getElementById("exercise-bootstrap-" + contentSlug);
    if (!el || !el.textContent) return null;

    try {
      var parsed = JSON.parse(el.textContent);
      return Array.isArray(parsed) ? parsed : null;
    } catch (e) {
      console.warn("Exercise progress: kunne ikke læse gemte svar.", e);
      return null;
    }
  }

  function readBootstrapVerifications(contentSlug) {
    var el = document.getElementById("exercise-verifications-bootstrap-" + contentSlug);
    if (!el || !el.textContent) return null;

    try {
      var parsed = JSON.parse(el.textContent);
      return Array.isArray(parsed) ? parsed : null;
    } catch (e) {
      console.warn("Exercise progress: kunne ikke læse Vatson-godkendelser.", e);
      return null;
    }
  }

  function markExerciseCompleteInNav(contentSlug) {
    if (!contentSlug) return;

    document.querySelectorAll('[data-exercise-slug="' + contentSlug + '"]').forEach(function (link) {
      if (link.querySelector(".sidebar-check, .index-check")) return;

      if (link.classList.contains("sidebar-link")) {
        var check = document.createElement("span");
        check.className = "sidebar-check";
        check.setAttribute("aria-label", "Fuldført");
        check.setAttribute("title", "Alle opgavedele godkendt af Vatson");
        check.textContent = "✓";
        link.appendChild(check);
        return;
      }

      if (link.classList.contains("index-item")) {
        var arrow = link.querySelector(".index-arrow");
        if (arrow) arrow.remove();
        var indexCheck = document.createElement("span");
        indexCheck.className = "index-check";
        indexCheck.setAttribute("aria-label", "Fuldført");
        indexCheck.setAttribute("title", "Alle opgavedele godkendt af Vatson");
        indexCheck.textContent = "✓";
        link.appendChild(indexCheck);
      }
    });
  }

  function updateProgressSummary(root) {
    var summary = root.querySelector(".exercise-progress-summary");
    if (!summary) return;

    var total = root.querySelectorAll(".exercise-part").length;
    var done = root.querySelectorAll(".exercise-part.exercise-part-complete").length;
    if (total === 0) {
      summary.hidden = true;
      return;
    }

    summary.textContent = done + " af " + total + " opgavedele godkendt af Vatson";
    summary.hidden = false;

    if (done === total) {
      markExerciseCompleteInNav(root.dataset.contentSlug);
    }
  }

  function applySavedPart(part, answerText) {
    var textarea = part.querySelector(".exercise-answer-input");
    var badge = part.querySelector(".exercise-saved-badge");
    if (textarea && answerText && !textarea.value) textarea.value = answerText;
    if (badge) badge.hidden = false;
  }

  function applyVerifiedPart(part) {
    part.classList.add("exercise-part-complete");
  }

  function markPartComplete(contentSlug, partIndex) {
    var root = document.querySelector('.exercise-page[data-content-slug="' + contentSlug + '"]');
    if (!root) return;

    var part = root.querySelector('.exercise-part[data-part-index="' + partIndex + '"]');
    if (part) applyVerifiedPart(part);

    updateProgressSummary(root);
  }

  function loadAnswers(contentSlug) {
    return fetch(apiUrl("/api/progress/exercise/" + encodeURIComponent(contentSlug)), {
      credentials: "include",
      headers: { Accept: "application/json", RequestVerificationToken: verificationToken() }
    }).then(function (response) {
      if (response.status === 401) return [];
      if (!response.ok) return [];
      var contentType = response.headers.get("content-type") || "";
      if (contentType.indexOf("application/json") === -1) return [];
      return response.json().then(function (data) {
        return Array.isArray(data) ? data : [];
      });
    }).catch(function () {
      return [];
    });
  }

  function loadVerifications(contentSlug) {
    return fetch(apiUrl("/api/progress/exercise/" + encodeURIComponent(contentSlug) + "/verifications"), {
      credentials: "include",
      headers: { Accept: "application/json", RequestVerificationToken: verificationToken() }
    }).then(function (response) {
      if (response.status === 401) return [];
      if (!response.ok) return [];
      var contentType = response.headers.get("content-type") || "";
      if (contentType.indexOf("application/json") === -1) return [];
      return response.json().then(function (data) {
        return Array.isArray(data) ? data : [];
      });
    }).catch(function () {
      return [];
    });
  }

  function showLoginHint(root) {
    if (root.dataset.exerciseLoginHintShown === "1") return;
    root.dataset.exerciseLoginHintShown = "1";
    var hint = document.createElement("p");
    hint.className = "exercise-login-hint";
    var returnUrl = encodeURIComponent(window.location.href);
    hint.innerHTML =
      '<a href="/auth/login?returnUrl=' +
      returnUrl +
      '">Log ind</a> for at gemme dine løsninger på tværs af enheder.';
    var summary = root.querySelector(".exercise-progress-summary");
    if (summary) summary.after(hint);
    else root.prepend(hint);
  }

  function wirePart(part, root) {
    if (part.dataset.exerciseWired === "1") return;
    part.dataset.exerciseWired = "1";

    var contentSlug = root.dataset.contentSlug || part.dataset.contentSlug;
    var partIndex = parseInt(part.dataset.partIndex, 10);
    var btn = part.querySelector(".exercise-save-btn");
    var textarea = part.querySelector(".exercise-answer-input");
    if (!btn || !textarea) return;

    textarea.addEventListener("input", function () {
      const badge = part.querySelector(".exercise-saved-badge");
      if (badge) badge.hidden = true;
    });

    btn.addEventListener("click", function () {
      var answerText = textarea.value;
      if (!answerText.trim()) {
        textarea.focus();
        return;
      }

      if (isGuest()) return showLoginHint(root);
      if (!contentSlug) return;

      btn.disabled = true;
      var revision = Number(part.dataset.revision || 0);
      request(endpoint, verificationToken(), { contentSlug, partIndex, answerText, revision }).then(function (result) {
        btn.disabled = false;
        if (result.data && Number.isSafeInteger(result.data.revision)) {
          part.dataset.revision = result.data.revision;
          if (textarea.value === answerText) applySavedPart(part, answerText);
        }
        if (result.status === 401) showLoginHint(root);
      });
    });
  }

  function restoreParts(root, answers) {
    if (!answers || !answers.length) return;

    answers.forEach(function (raw) {
      var part = normalizePart(raw);
      if (part.partIndex === undefined) return;
      var el = root.querySelector('.exercise-part[data-part-index="' + part.partIndex + '"]');
      if (!el) return;
      el.dataset.revision = part.revision;
      applySavedPart(el, part.answerText || "");
    });
  }

  function restoreVerifications(root, verifications) {
    if (!verifications || !verifications.length) return;

    verifications.forEach(function (raw) {
      var item = normalizeVerification(raw);
      if (item.partIndex === undefined || !item.isSolved) return;
      var el = root.querySelector('.exercise-part[data-part-index="' + item.partIndex + '"]');
      if (!el) return;
      applyVerifiedPart(el);
    });

    updateProgressSummary(root);
  }

  function initExercisePage(root) {
    if (root.hasAttribute("data-exercise-interactive")) return;
    var contentSlug = root.dataset.contentSlug;
    if (!contentSlug) return;

    root.querySelectorAll(".exercise-part").forEach(function (part) {
      wirePart(part, root);
    });

    function finishInit(answers, verifications) {
      restoreParts(root, answers);
      restoreVerifications(root, verifications);
    }

    var bootstrapAnswers = readBootstrapAnswers(contentSlug);
    var bootstrapVerifications = readBootstrapVerifications(contentSlug);

    if (bootstrapAnswers || bootstrapVerifications) {
      finishInit(bootstrapAnswers || [], bootstrapVerifications || []);
      return;
    }

    if (isGuest()) return;
    Promise.all([loadAnswers(contentSlug), loadVerifications(contentSlug)]).then(function (results) {
      finishInit(results[0], results[1]);
    });
  }

  function initExerciseProgress(scope) {
    scope = scope || document;
    scope.querySelectorAll(".exercise-page[data-content-slug]").forEach(initExercisePage);
  }

  function scheduleInit(scope) {
    requestAnimationFrame(function () {
      requestAnimationFrame(function () {
        initExerciseProgress(scope);
      });
    });
  }

  function wire() {
    scheduleInit(document);
    global.addEventListener("gf2-enhanced-nav", function () {
      scheduleInit(document);
    });
    global.addEventListener("gf2-exercise-page-ready", function () {
      scheduleInit(document);
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", wire);
  } else {
    wire();
  }

  global.gf2ExerciseProgress = {
    isGuest: isGuest,
    init: initExerciseProgress,
    verificationToken,
    track,
    untrack,
    saveVersion: id => editors.get(id)?.saveVersion() ?? false,
    retryDraft: id => editors.get(id)?.flush() ?? false,
    reload: id => editors.get(id)?.reload() ?? false,
    markExerciseCompleteInNav: markExerciseCompleteInNav,
    markPartComplete: markPartComplete
  };
})(window);
