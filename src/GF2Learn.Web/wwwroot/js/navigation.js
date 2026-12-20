(() => {
  const panel = () => document.querySelector(".user-panel[open], .exercise-reading[open], .exercise-more[open]");
  const dialog = () => document.querySelector("#course-search");
  const normalize = value => value.toLocaleLowerCase("da").replaceAll("æ", "ae").replaceAll("ø", "oe").replaceAll("å", "aa");

  function filter(search) {
    const terms = normalize(search.querySelector("input").value.trim()).split(/\s+/);
    const results = search.querySelector("#search-results");
    let count = 0;
    for (const link of results.children) {
      const text = normalize(link.textContent + " " + (link.dataset.terms ?? ""));
      link.hidden = !terms.every(term => text.includes(term));
      if (!link.hidden) count++;
    }
    search.querySelector("[role=status]").textContent = count
      ? count + (count === 1 ? " resultat" : " resultater")
      : "Ingen resultater. Prøv et andet ord eller et kapitelnummer.";
    results.scrollTop = 0;
  }

  function showSearch() {
    const search = dialog();
    if (!search || search.open) return;
    panel()?.removeAttribute("open");
    search.showModal();
    const input = search.querySelector("input");
    input.value = "";
    input.focus();
    filter(search);
  }

  document.addEventListener("input", event => {
    if (event.target.matches("#course-search input")) filter(dialog());
  });

  document.addEventListener("focusin", event => {
    const menu = panel();
    if (menu && !menu.contains(event.target)) menu.open = false;
  });

  document.addEventListener("click", event => {
    const target = event.target;
    const menu = panel();
    if (menu && (!menu.contains(target) || target.closest("a, .exercise-more button"))) {
      menu.open = false;
      if (menu.contains(target)) menu.querySelector("summary").focus({ preventScroll: true });
    }
    if (target.closest("[data-search-open]")) showSearch();
    if (target.closest("[data-search-close], #search-results a")) dialog().close();
    if (target.matches("#course-search")) {
      const rect = target.getBoundingClientRect();
      if (event.clientX < rect.left || event.clientX > rect.right ||
          event.clientY < rect.top || event.clientY > rect.bottom) target.close();
    }
  });

  document.addEventListener("keydown", event => {
    const search = dialog();
    if (event.defaultPrevented || event.isComposing || !search) return;
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k"
        && !event.target.closest("textarea, [contenteditable=true], .monaco-editor")) {
      event.preventDefault();
      showSearch();
      return;
    }
    if (event.key === "Escape" && panel()) {
      const menu = panel();
      menu.open = false;
      menu.querySelector("summary").focus();
    }
    if (!search.open) return;
    if (event.key !== "Enter" && event.key !== "ArrowDown" && event.key !== "ArrowUp") return;
    const input = search.querySelector("input");
    const links = [...search.querySelectorAll("a:not([hidden])")];
    if (event.key === "Enter" && event.target === input) {
      event.preventDefault();
      links[0]?.click();
    }
    if (links.length && (event.key === "ArrowDown" || event.key === "ArrowUp")) {
      event.preventDefault();
      const items = [input, ...links];
      const index = items.indexOf(event.target) + (event.key === "ArrowDown" ? 1 : -1);
      items[(index + items.length) % items.length].focus();
    }
  });

  // Only remember a public lesson in this tab. The catalogue supplies the URL and title.
  function rememberLesson() {
    try {
      const links = document.querySelectorAll("#search-results a[data-terms]");
      const page = [...links].find(link => link.pathname === location.pathname);
      if (page) sessionStorage.setItem("gf2-recent", page.pathname);
      const resume = document.querySelector("[data-recent]");
      if (!resume) return;
      const path = sessionStorage.getItem("gf2-recent");
      const last = [...links].find(link => link.pathname === path);
      if (!last) return;
      resume.href = last.href;
      resume.querySelector("span").textContent = last.querySelector("span").textContent;
      resume.hidden = false;
    } catch { /* Private browsing can disable session storage. */ }
  }

  // The catalogue is already rendered. A slow embedded video can delay pageshow
  // until after the student has navigated away from the lesson.
  rememberLesson();
  window.addEventListener("pageshow", event => {
    if (event.persisted) rememberLesson();
  });
  window.addEventListener("gf2-enhanced-nav", rememberLesson);
})();
