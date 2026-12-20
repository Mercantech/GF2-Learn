(function (global) {
  const endpoint = "/api/progress/knowledge-check";
  const meta = name => document.querySelector('meta[name="' + name + '"]')?.content;
  const guest = () => meta("gf2-authenticated") !== "true";
  const loads = new WeakMap();
  class ExpiredPage extends Error {}

  // Capture the page's token when mounting, so a later account change in a
  // different tab can never associate this selection with the new account.
  async function request(token, method, suffix, body) {
    if (!token) throw new ExpiredPage();
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 15000);
    try {
      const headers = { Accept: "application/json", RequestVerificationToken: token };
      if (body) headers["Content-Type"] = "application/json";
      const response = await fetch(global.gf2Api.url(endpoint + suffix), {
        credentials: "same-origin", redirect: "error", cache: "no-store",
        method, headers, signal: controller.signal, keepalive: method !== "GET",
        body: body && JSON.stringify(body)
      });
      if (response.status === 409) return { conflict: true };
      if ([400, 401, 403].includes(response.status)) throw new ExpiredPage();
      if (method === "DELETE" && response.status === 204) return {};
      if (method === "DELETE" || response.status !== 200 || !response.headers.get("content-type")?.includes("application/json"))
        throw new Error("Intet gyldigt svar");
      return { data: await response.json() };
    } finally {
      clearTimeout(timer);
    }
  }

  function loadAnswers(section, token) {
    const slug = section.dataset.contentSlug;
    // All quiz slides for a chapter share the same initial read.
    const host = section.closest(".slide-deck, .curriculum-page") || section;
    if (loads.has(host)) return loads.get(host);
    const el = document.getElementById("kc-bootstrap-" + slug);
    if (el) {
      try {
        const answers = JSON.parse(el.textContent);
        if (Array.isArray(answers)) return Promise.resolve(answers);
      } catch { /* Reload from the server. */ }
    }
    const pending = request(token, "GET", "/" + encodeURIComponent(slug))
      .then(({ data }) => {
        if (!Array.isArray(data)) throw new Error("Ugyldige svar");
        return data;
      })
      .finally(() => loads.delete(host));
    loads.set(host, pending);
    return pending;
  }

  function shuffleOptions(question) {
    const list = question.querySelector(".kc-options");
    const items = Array.from(list.children);
    for (let i = items.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [items[i], items[j]] = [items[j], items[i]];
    }
    list.append(...items);
  }

  function updateProgress(section) {
    const questions = section.querySelectorAll(".kc-question");
    const answered = section.querySelectorAll(".kc-answered").length;
    if (!section.classList.contains("knowledge-check--slide")) {
      const progress = section.querySelector(".kc-progress");
      progress.textContent = answered + " af " + questions.length + " besvaret";
      progress.hidden = false;
    }

    // Only confirmed answers count towards the chapter checkmark.
    if (guest()) return;
    const slug = CSS.escape(section.dataset.contentSlug);
    const link = document.querySelector('.sidebar-link[data-curriculum-slug="' + slug + '"]');
    if (!link) return;
    const complete = !document.querySelector('.knowledge-check[data-content-slug="' + slug + '"] .kc-question:not([data-kc-persisted])');
    const mark = link.querySelector(".sidebar-check");
    if (!complete) {
      mark?.remove();
    } else if (!mark) {
      const check = document.createElement("span");
      check.className = "sidebar-check";
      check.setAttribute("role", "img");
      check.setAttribute("aria-label", "Quiz besvaret");
      check.title = "Quiz besvaret";
      check.textContent = "✓";
      link.append(check);
    }
  }

  function wireQuestion(question, section, token, saved) {
    const contentSlug = section.dataset.contentSlug;
    const questionIndex = Number(question.dataset.questionIndex);
    const correct = Number(question.dataset.correct);
    const options = question.querySelectorAll(".kc-option");
    const feedback = question.querySelector(".kc-feedback");
    const verdict = question.querySelector(".kc-verdict");
    const reset = question.querySelector(".kc-reset");
    const retry = question.querySelector(".kc-retry");
    const status = question.querySelector(".kc-status");
    let selection;
    let version;
    let saving = false;

    function announce(text, error = false) {
      status.textContent = text;
      status.classList.toggle("kc-save-error", error);
    }

    function display(answer, restored = false) {
      selection = answer?.selectedIndex;
      version = answer?.version;
      const answered = selection !== undefined;
      question.classList.toggle("kc-answered", answered);
      if (version) question.dataset.kcPersisted = "1";
      else delete question.dataset.kcPersisted;

      options.forEach(option => {
        const index = Number(option.dataset.originalIndex);
        const right = answered && index === correct;
        const chosen = answered && index === selection;
        option.disabled = answered;
        option.classList.toggle("kc-correct", right);
        option.classList.toggle("kc-wrong", chosen && !right);
        if (right || chosen)
          option.setAttribute("aria-label", (chosen ? "Dit svar. " : "") + (right ? "Rigtigt svar. " : "Forkert svar. ") + option.textContent);
        else option.removeAttribute("aria-label");
      });

      if (!restored) feedback.setAttribute("role", "status");
      const ok = selection === correct;
      verdict.textContent = !answered ? "" : ok ? "Det er rigtigt!" : "Ikke helt. Se det rigtige svar ovenfor.";
      verdict.className = "kc-verdict " + (ok ? "kc-verdict-ok" : "kc-verdict-no");
      feedback.hidden = !answered;
      reset.hidden = !answered;
      announce(version ? "Gemt" : "");
      updateProgress(section);
    }

    async function sync() {
      if (saving) return;
      const deleting = !!version;
      saving = true;
      question.dataset.kcSaving = "1";
      retry.hidden = true;
      reset.disabled = true;
      announce(deleting ? "Fjerner…" : "Gemmer…");
      try {
        const slug = "/" + encodeURIComponent(contentSlug);
        const result = deleting
          ? await request(token, "DELETE", slug + "/" + questionIndex + "?version=" + encodeURIComponent(version))
          : await request(token, "POST", "", { contentSlug, questionIndex, selectedIndex: selection });

        if (result.conflict) {
          const { data } = await request(token, "GET", slug);
          const current = data.find(a => a.questionIndex === questionIndex);
          display(current);
          announce(current ? "Viser det svar, der allerede er gemt." : "Svaret er fjernet på en anden enhed.");
        } else if (deleting) {
          display(null);
          announce("Svar fjernet");
          options[0].focus({ preventScroll: true });
        } else {
          const answer = result.data;
          if (!answer?.version || answer.questionIndex !== questionIndex || answer.selectedIndex !== selection)
            throw new Error("Ingen bekræftelse");
          display(answer);
        }
        delete question.dataset.kcPending;
      } catch (error) {
        // Keep the selection and version for an idempotent retry, including when
        // the connection dropped after the server committed the change.
        question.dataset.kcPending = "1";
        const message = deleting ? "Fjernelse ikke bekræftet." : "Gemning ikke bekræftet.";
        announce(error instanceof ExpiredPage ? message + " Genindlæs siden." : message, true);
        retry.hidden = false;
      } finally {
        saving = false;
        delete question.dataset.kcSaving;
        reset.disabled = !retry.hidden;
      }
    }

    options.forEach(option => option.addEventListener("click", () => {
      if (saving || selection !== undefined) return;
      display({ selectedIndex: Number(option.dataset.originalIndex) });
      if (token) sync();
    }));
    reset.addEventListener("click", () => {
      if (saving || selection === undefined) return;
      if (token) sync();
      else {
        display(null);
        options[0].focus({ preventScroll: true });
      }
    });
    retry.addEventListener("click", sync);
    display(saved, true);
    question.dataset.kcWired = "1";
  }

  async function initSection(section) {
    if (section.dataset.kcInitialized || !section.dataset.contentSlug) return;
    section.dataset.kcInitialized = "1";
    const questions = section.querySelectorAll(".kc-question");
    const canSave = !guest() && meta("gf2-activity-enabled") !== "false";
    const token = canSave ? meta("request-verification-token") : null;
    questions.forEach(question => {
      shuffleOptions(question);
      question.querySelectorAll(".kc-option").forEach(option => option.disabled = true);
    });

    let answers = [];
    if (canSave) {
      try {
        answers = await loadAnswers(section, token);
      } catch (reason) {
        const expired = reason instanceof ExpiredPage;
        const error = document.createElement("div");
        error.className = "kc-load-error";
        error.setAttribute("role", "alert");
        error.textContent = expired ? "Siden er udløbet." : "Kunne ikke hente dine svar.";
        const button = document.createElement("button");
        button.type = "button";
        button.className = "kc-retry";
        button.textContent = expired ? "Genindlæs siden" : "Prøv igen";
        button.addEventListener("click", () => {
          if (expired) return global.location.reload();
          error.remove();
          delete section.dataset.kcInitialized;
          initSection(section);
        });
        error.append(button);
        section.querySelector(".kc-heading").after(error);
        return;
      }
    } else {
      const hint = document.createElement("p");
      hint.className = "kc-login-hint";
      hint.textContent = guest() ? "Log ind for at gemme dine svar." : "Quizsvar kan ikke gemmes lige nu.";
      section.querySelector(".kc-heading").after(hint);
    }
    questions.forEach(question => {
      const saved = answers.find(a => a.questionIndex === Number(question.dataset.questionIndex));
      wireQuestion(question, section, token, saved);
    });
  }

  function init(root = document) {
    root.querySelectorAll(".knowledge-check").forEach(initSection);
  }

  global.addEventListener("online", () => {
    document.querySelectorAll(".kc-question[data-kc-pending] .kc-retry:not([hidden])").forEach(button => button.click());
  });
  global.addEventListener("beforeunload", event => {
    if (!document.querySelector(".kc-question[data-kc-saving], .kc-question[data-kc-pending]")) return;
    event.preventDefault();
    event.returnValue = true;
  });
  const boot = () => requestAnimationFrame(() => init());
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", boot);
  else boot();
  global.addEventListener("gf2-enhanced-nav", boot);
  global.gf2KnowledgeCheck = { init };
})(window);
