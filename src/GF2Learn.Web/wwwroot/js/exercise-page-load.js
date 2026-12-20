(function (global) {
  var POLL_MS = 100;
  var FORCE_READY_MS = 8000;

  var pollTimer = null;
  var forceTimer = null;
  var hostObserver = null;

  function pendingPage() {
    return document.querySelector(".exercise-page.exercise-page--pending");
  }

  function hostsIn(page) {
    return page.querySelectorAll(".playground-editor-host");
  }

  function hostIsReady(host) {
    if (!host) return false;
    if (host.dataset.editorReady === "1") return true;
    if (host.id && global.gf2Playground && global.gf2Playground.isReady(host.id)) {
      return true;
    }
    return (
      !!host.querySelector(".monaco-editor") &&
      !host.classList.contains("playground-editor-host-loading")
    );
  }

  function allEditorsReady(page) {
    var hosts = hostsIn(page);
    if (!hosts.length) return false;
    for (var i = 0; i < hosts.length; i++) {
      if (!hostIsReady(hosts[i])) return false;
    }
    return true;
  }

  function markReady(page, timedOut) {
    if (!page || !page.classList.contains("exercise-page--pending")) return;

    if (timedOut) page.classList.add("exercise-page--timeout");
    page.classList.remove("exercise-page--pending");
    page.classList.add("exercise-page--ready");
    page.removeAttribute("aria-busy");

    var loader = page.querySelector(".exercise-page-loader");
    if (loader) loader.setAttribute("aria-hidden", "true");

    stopWatching();
    global.dispatchEvent(new CustomEvent("gf2-exercise-page-ready"));
  }

  function stopWatching() {
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
    if (forceTimer) {
      clearTimeout(forceTimer);
      forceTimer = null;
    }
    if (hostObserver) {
      hostObserver.disconnect();
      hostObserver = null;
    }
  }

  function checkReady() {
    var page = pendingPage();
    if (!page) {
      stopWatching();
      return true;
    }
    if (allEditorsReady(page)) {
      markReady(page, false);
      return true;
    }
    return false;
  }

  function watchForHosts(page) {
    if (hostObserver) hostObserver.disconnect();
    var root = page.querySelector(".exercise-page-body") || page;
    hostObserver = new MutationObserver(function () {
      checkReady();
    });
    hostObserver.observe(root, { childList: true, subtree: true });
  }

  function startWatching() {
    stopWatching();

    var page = pendingPage();
    if (!page) return;

    page.setAttribute("aria-busy", "true");
    watchForHosts(page);
    if (checkReady()) return;

    pollTimer = setInterval(checkReady, POLL_MS);

    forceTimer = setTimeout(function () {
      var p = pendingPage();
      if (p) markReady(p, true);
    }, FORCE_READY_MS);
  }

  function release() {
    var page = pendingPage();
    if (page) markReady(page, false);
  }

  var onHashChange;

  function disconnect() {
    if (onHashChange) global.removeEventListener("hashchange", onHashChange);
    onHashChange = null;
  }

  function connect(host) {
    disconnect();
    onHashChange = function () {
      host.invokeMethodAsync("OnHashChanged", location.hash);
    };
    global.addEventListener("hashchange", onHashChange);
    startWatching();
  }

  function focusTask() {
    var nav = document.querySelector(".exercise-jumps");
    var part = document.querySelector(".exercise-part:not([hidden])");
    if (!nav || !part) return;
    part.querySelector("h2")?.focus({ preventScroll: true });
    if (nav.getBoundingClientRect().top < parseFloat(getComputedStyle(nav).scrollMarginTop))
      nav.scrollIntoView({ behavior: "instant" });
    var id = part.querySelector(".playground-editor-host")?.id;
    var editor = global.gf2Playground?.editors[id];
    if (editor) {
      editor.layout();
      global.gf2Playground.updateHeight(id);
    }
  }

  // Carry only the guest's active, edited answer through an explicit login in this tab.
  // Never save it to an account automatically or replace a stored version.
  var draftKey = "gf2-exercise-login";
  document.addEventListener("click", function (event) {
    var login = event.target.closest(".exercise-ide-login");
    if (!login || !global.gf2ExerciseProgress?.isGuest()) return;
    var part = login.closest(".exercise-part");
    var host = part?.querySelector(".playground-editor-host");
    if (!host) return;
    var code = global.gf2Playground.getValue(host.id);
    try {
      sessionStorage.removeItem(draftKey);
      if (code && code !== global.gf2Playground.decodePendingCode(host.dataset.pendingCode)) {
        sessionStorage.setItem(draftKey, JSON.stringify({
          slug: part.dataset.contentSlug,
          index: Number(part.dataset.partIndex),
          code: code,
          time: Date.now()
        }));
      }
    } catch {
      if (!global.confirm("Browseren kan ikke huske koden under login. Fortsæt uden kladden?"))
        event.preventDefault();
    }
  });

  function takeDraft(slug, index) {
    try {
      var draft = JSON.parse(sessionStorage.getItem(draftKey));
      if (!draft) return null;
      sessionStorage.removeItem(draftKey);
      if (draft.slug === slug && draft.index === index && Date.now() - draft.time < 600000)
        return draft.code;
    } catch { /* Storage can be disabled. */ }
    return null;
  }

  function revealOutput(id) {
    var editor = document.getElementById(id)?.closest(".code-playground");
    var output = editor?.querySelector(".playground-output-panel");
    if (!output || !output.offsetWidth) return;
    // Disabling Kør while compiling returns focus to the document body in Chrome.
    if (document.activeElement !== document.body && !editor.contains(document.activeElement)) return;
    if (editor.getBoundingClientRect().top >= global.innerHeight) return;
    var area = output.getBoundingClientRect();
    var bottom = global.visualViewport?.height || global.innerHeight;
    // Keep as much code as possible above the first lines of a long result.
    var distance = area.top + Math.min(area.height, bottom * 0.38) + 16 - bottom;
    if (distance > 0) global.scrollBy({ top: distance, behavior: "instant" });
  }

  global.gf2ExercisePage = {
    takeDraft: takeDraft,
    revealOutput: revealOutput,
    connect: connect,
    disconnect: disconnect,
    currentHash: function () { return location.hash; },
    goTo: function (number) { location.hash = "del-" + number; },
    focusTask: focusTask,
    checkReady: checkReady,
    startWatching: startWatching,
    release: release
  };

  // Only device preferences live here. Code and progress have their own storage.
  const layout = { focus: false, x: 69, y: 64 };
  const limits = {
    x: { min: 32, max: 78, initial: layout.x },
    y: { min: 36, max: 74, initial: layout.y }
  };
  const layoutKey = "gf2.exercise.layout.";

  function remember(key) {
    try { localStorage.setItem(layoutKey + key, String(layout[key])); }
    catch { /* The in-memory choice still applies to every task on this page. */ }
  }

  function applySplit(studio, axis, percent) {
    const { min, max } = limits[axis];
    const value = Math.max(min, Math.min(max, Math.round(percent * 10) / 10));
    layout[axis] = value;
    studio.style.setProperty("--editor-" + axis, value + "fr");
    studio.style.setProperty("--console-" + axis, (100 - value).toFixed(1) + "fr");
  }

  function applyFocus(studio, focus) {
    studio.classList.toggle("is-focused", layout.focus);
    focus.setAttribute("aria-pressed", String(layout.focus));
    focus.title = layout.focus ? "Afslut fokus" : "Fokusvisning";
  }

  function restoreLayout(studio, focus) {
    try {
      layout.focus = localStorage.getItem(layoutKey + "focus") === "true";
      for (const axis of ["x", "y"]) {
        const saved = Number(localStorage.getItem(layoutKey + axis));
        const { min, max, initial } = limits[axis];
        layout[axis] = saved >= min && saved <= max ? saved : initial;
      }
    } catch { /* Storage may be disabled. */ }
    applyFocus(studio, focus);
    applySplit(studio, "x", layout.x);
    applySplit(studio, "y", layout.y);
  }

  // Blazor mounts a separator only after a run. Let grid choose the orientation
  // and update the existing Monaco host without re-creating it during a drag.
  class ExerciseSplitter extends HTMLElement {
    connectedCallback() {
      this.studio = this.closest(".exercise-studio");
      this.observer = new ResizeObserver(() => this.describe());
      this.observer.observe(this);
      this.onpointerdown = event => {
        if (!event.isPrimary || event.button !== 0) return;
        event.preventDefault();
        this.focus({ preventScroll: true });
        this.setPointerCapture(event.pointerId);
        const axis = this.axis;
        const size = axis === "x" ? "offsetWidth" : "offsetHeight";
        this.drag = {
          id: event.pointerId, axis, value: layout[axis],
          start: axis === "x" ? event.clientX : event.clientY,
          length: this.previousElementSibling[size] + this.nextElementSibling[size]
        };
        this.classList.add("is-resizing");
      };
      this.onpointermove = event => {
        if (event.pointerId !== this.drag?.id) return;
        const { axis, value, start, length } = this.drag;
        const position = axis === "x" ? event.clientX : event.clientY;
        this.resize(axis, value + (position - start) * 100 / length);
      };
      this.onlostpointercapture = event => {
        if (event.pointerId !== this.drag?.id) return;
        remember(this.drag.axis);
        this.drag = null;
        this.classList.remove("is-resizing");
      };
      this.ondblclick = () => this.resize(this.axis, limits[this.axis].initial);
      this.onkeydown = event => {
        const axis = this.axis;
        const step = event.shiftKey ? 10 : 2;
        const { min, max } = limits[axis];
        const keys = {
          [axis === "x" ? "ArrowLeft" : "ArrowUp"]: layout[axis] - step,
          [axis === "x" ? "ArrowRight" : "ArrowDown"]: layout[axis] + step,
          Home: min, End: max
        };
        if (!Object.hasOwn(keys, event.key)) return;
        event.preventDefault();
        this.resize(axis, keys[event.key]);
      };
    }

    disconnectedCallback() {
      this.observer.disconnect();
    }

    get axis() {
      return this.offsetHeight > this.offsetWidth ? "x" : "y";
    }

    resize(axis, value) {
      applySplit(this.studio, axis, value);
      this.describeValue(axis);
      if (!this.drag) remember(axis);
    }

    describe() {
      if (!this.offsetWidth) return;
      const axis = this.axis;
      this.setAttribute("aria-orientation", axis === "x" ? "vertical" : "horizontal");
      this.setAttribute("aria-valuemin", limits[axis].min);
      this.setAttribute("aria-valuemax", limits[axis].max);
      this.describeValue(axis);
    }

    describeValue(axis) {
      this.setAttribute("aria-valuenow", layout[axis]);
      this.setAttribute("aria-valuetext", Math.round(layout[axis]) + " % til editoren");
    }
  }
  customElements.define("gf2-splitter", ExerciseSplitter);

  function initWorkspace() {
    const studio = document.querySelector(".exercise-studio");
    const drawer = studio?.querySelector("#exercise-drawer");
    const open = studio?.querySelector(".exercise-drawer-toggle");
    const focus = studio?.querySelector(".exercise-focus-toggle");
    if (!drawer || !open || !focus) return;
    restoreLayout(studio, focus);
    if (open.dataset.wired) return;
    open.dataset.wired = "true";

    open.addEventListener("click", () => {
      studio.querySelector(".exercise-reading")?.removeAttribute("open");
      drawer.showModal();
      open.setAttribute("aria-expanded", "true");
      const nav = drawer.querySelector("nav");
      const current = nav?.querySelector('[aria-current="page"]');
      if (current) {
        const offset = current.getBoundingClientRect().top - nav.getBoundingClientRect().top;
        if (offset < 0 || offset + current.offsetHeight > nav.clientHeight)
          nav.scrollTop += offset - (nav.clientHeight - current.offsetHeight) / 2;
      }
    });
    drawer.querySelector(".exercise-drawer-close").addEventListener("click", () => drawer.close());
    // Avoid dismissing the drawer when a drag starts inside it.
    const outside = event => event.target === drawer && event.clientX >= drawer.getBoundingClientRect().right;
    let onBackdrop = false;
    drawer.addEventListener("pointerdown", event => { onBackdrop = outside(event); });
    drawer.addEventListener("click", event => {
      if (onBackdrop && outside(event)) drawer.close();
      const current = event.target.closest('a[aria-current="page"]');
      if (current && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) {
        event.preventDefault();
        drawer.close();
      }
    });
    drawer.addEventListener("close", () => {
      open.setAttribute("aria-expanded", "false");
      open.focus({ preventScroll: true });
    });
    focus.addEventListener("click", () => {
      layout.focus = !layout.focus;
      applyFocus(studio, focus);
      remember("focus");
    });
  }

  function boot() {
    initWorkspace();
    startWatching();
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", boot);
  } else {
    boot();
  }

  global.addEventListener("pageshow", event => { if (event.persisted) initWorkspace(); });
  global.addEventListener("gf2-enhanced-nav", boot);
})(window);
