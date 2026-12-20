(() => {
    const normalize = value => value.toLocaleLowerCase("da")
        .replaceAll("ø", "oe").replaceAll("æ", "ae").replaceAll("å", "aa");

    function filterCatalog(catalog, filter, save) {
        const input = catalog.querySelector(".catalog-search input");
        const filters = catalog.querySelectorAll("[data-filter]");
        const url = new URL(location.href);
        if (!save) {
            input.value = url.searchParams.get("q") || "";
            filter = url.searchParams.get("vis") || "";
            if (![...filters].some(button => button.dataset.filter === filter)) filter = "";
        } else {
            for (const [name, value] of [["q", input.value.trim()], ["vis", filter]]) {
                if (value) url.searchParams.set(name, value);
                else url.searchParams.delete(name);
            }
            history.replaceState(history.state, "", url);
        }

        for (const button of filters) {
            button.setAttribute("aria-pressed", String(button.dataset.filter === filter));
        }

        const words = normalize(input.value.trim()).split(/\s+/);
        let count = 0;
        for (const group of catalog.querySelectorAll("[data-group]")) {
            let visible = 0;
            for (const item of group.querySelectorAll("[data-category]")) {
                const terms = normalize(group.dataset.group + " " + item.dataset.terms);
                item.hidden = (filter !== "" && item.dataset.category !== filter)
                    || !words.every(word => terms.includes(word));
                if (!item.hidden) visible++;
            }
            group.hidden = visible === 0;
            count += visible;
        }

        catalog.querySelector(".catalog-empty").hidden = count > 0;
        catalog.querySelector(".catalog-result-count").textContent =
            count === 1 ? "1 resultat" : count + " resultater";
    }

    function showCurrentChapter() {
        const panel = document.getElementById("chapter-links");
        const active = panel?.querySelector('[aria-current="page"]');
        if (!active || !panel.clientHeight) return;
        const offset = active.getBoundingClientRect().top - panel.getBoundingClientRect().top;
        if (offset < 0 || offset + active.offsetHeight > panel.clientHeight)
            panel.scrollTop += offset - panel.clientHeight / 2;
    }

    function enhance() {
        const catalog = document.querySelector("[data-learning-catalog]");
        const tools = catalog?.querySelector(".catalog-tools");
        if (tools) {
            tools.hidden = false;
            filterCatalog(catalog);
        }

        const toggle = document.querySelector(".sidebar-toggle");
        if (toggle) {
            toggle.hidden = false;
            showCurrentChapter();
        }
    }

    document.addEventListener("input", event => {
        if (!event.target.matches(".catalog-search input")) return;
        const catalog = event.target.closest("[data-learning-catalog]");
        filterCatalog(catalog, catalog.querySelector('[data-filter][aria-pressed="true"]').dataset.filter, true);
    });

    document.addEventListener("click", event => {
        const toggle = event.target.closest(".sidebar-toggle");
        if (toggle) {
            toggle.setAttribute("aria-expanded", String(toggle.getAttribute("aria-expanded") !== "true"));
            showCurrentChapter();
            return;
        }

        const control = event.target.closest(".catalog-tools [data-filter], .catalog-empty [data-reset]");
        if (!control) return;
        const catalog = control.closest("[data-learning-catalog]");
        if (control.hasAttribute("data-reset")) {
            const input = catalog.querySelector(".catalog-search input");
            input.value = "";
            input.focus();
        }
        filterCatalog(catalog, control.dataset.filter || "", true);
    });

    window.addEventListener("gf2-enhanced-nav", enhance);
    window.addEventListener("pageshow", enhance);
    enhance();
})();
