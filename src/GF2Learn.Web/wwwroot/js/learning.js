(() => {
    const normalize = value => value.toLocaleLowerCase("da")
        .replaceAll("ø", "oe").replaceAll("æ", "ae").replaceAll("å", "aa");

    function filterParts(section, words, filter) {
        if (!section) return 0;
        if (!words.length) {
            section.hidden = true;
            return 0;
        }

        const list = section.querySelector(".index-list");
        const matches = [];
        for (const link of list.children) {
            const title = normalize(link.querySelector("strong").textContent);
            const chapter = normalize(link.querySelector(".index-subtitle").textContent);
            const terms = title + " " + normalize(link.dataset.terms);
            // Match at least one word in the exercise itself. A chapter name alone
            // should keep leading to the chapter, not expand all of its exercises.
            link.hidden = (filter && link.dataset.category !== filter)
                || !words.some(word => terms.includes(word))
                || !words.every(word => terms.includes(word) || chapter.includes(word));
            if (link.hidden) continue;

            const tokens = title.split(/[^\p{L}\p{N}_]+/u);
            const score = words.reduce((sum, word) =>
                sum + (tokens.includes(word) ? 2 : title.includes(word) ? 1 : 0), 0);
            matches.push({ link, score });
        }

        // Keep the keyboard and visual order identical, with exact title hits first.
        matches.sort((a, b) => b.score - a.score ||
            a.link.href.localeCompare(b.link.href, "da", { numeric: true }));
        list.append(...matches.map(match => match.link));
        section.querySelector("[data-part-count]").textContent = matches.length;
        section.hidden = matches.length === 0;
        return matches.length;
    }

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

        const words = normalize(input.value.trim()).split(/\s+/).filter(Boolean);
        const parts = filterParts(catalog.querySelector(".catalog-matches"), words, filter);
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

        catalog.querySelector(".catalog-empty").hidden = count + parts > 0;
        catalog.querySelector(".catalog-result-count").textContent =
            parts ? parts + (parts === 1 ? " opgave" : " opgaver") +
                (count ? ", " + count + (count === 1 ? " kapitel" : " kapitler") : "") :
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

    async function saveReading(button) {
        const page = button.closest(".curriculum-page");
        const contentSlug = page?.dataset.activityContentSlug;
        if (!contentSlug || button.getAttribute("aria-disabled") === "true") return;

        const controls = page.querySelectorAll("[data-reading-toggle]");
        const action = button.closest(".reading-action");
        const message = action.querySelector(".reading-message");
        const isRead = button.getAttribute("aria-pressed") !== "true";
        for (const control of controls) {
            // Keep the initiating button focused while both copies are locked.
            control.setAttribute("aria-disabled", "true");
            control.setAttribute("aria-busy", "true");
        }
        for (const status of page.querySelectorAll(".reading-message")) {
            status.textContent = "";
            status.classList.remove("visually-hidden");
        }
        for (const login of page.querySelectorAll(".reading-relogin")) login.hidden = true;

        try {
            const response = await window.gf2Api.postJson("/api/progress/reading", { contentSlug, isRead }, 15000);
            if (!page.isConnected || page.dataset.activityContentSlug !== contentSlug) return;
            if (response.status === 401 || response.status === 403) {
                message.textContent = "Markeringen blev ikke gemt.";
                action.querySelector(".reading-relogin").hidden = false;
                return;
            }
            if (response.status === 400) {
                message.textContent = "Genindlæs siden, og prøv igen.";
                return;
            }
            if (!response.ok || JSON.parse(response.body)?.isRead !== isRead) {
                message.textContent = "Kunne ikke bekræfte ændringen. Tryk igen for at prøve på ny.";
                return;
            }
            for (const control of controls) control.setAttribute("aria-pressed", String(isRead));
            const active = document.querySelector('.sidebar-link[aria-current="page"]');
            const icon = active?.querySelector(".sidebar-reading");
            if (icon && active.dataset.curriculumSlug === contentSlug) icon.hidden = !isRead;
            message.classList.add("visually-hidden");
            message.textContent = isRead ? "Kapitlet er markeret som læst." : "Læsemarkeringen er fjernet.";
        } catch {
            message.textContent = "Kunne ikke bekræfte ændringen. Tryk igen for at prøve på ny.";
        } finally {
            for (const control of controls) {
                control.removeAttribute("aria-disabled");
                control.removeAttribute("aria-busy");
            }
        }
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

    document.addEventListener("keydown", event => {
        if (event.defaultPrevented || event.isComposing || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (!["Enter", "ArrowDown", "ArrowUp"].includes(event.key)) return;
        const catalog = event.target.closest("[data-learning-catalog]");
        if (!catalog?.querySelector(".catalog-matches")) return;
        const input = catalog.querySelector(".catalog-search input");
        if (!input.value.trim()) return;
        const links = [...catalog.querySelectorAll(".catalog-group:not([hidden]) a.index-item:not([hidden])")];
        if (!links.length) return;
        if (event.key === "Enter") {
            if (event.target !== input) return;
            event.preventDefault();
            links[0].click();
            return;
        }
        const items = [input, ...links];
        const index = items.indexOf(event.target);
        if (index < 0) return;
        event.preventDefault();
        const step = event.key === "ArrowDown" ? 1 : -1;
        items[(index + step + items.length) % items.length].focus();
    });

    document.addEventListener("click", event => {
        const reading = event.target.closest("[data-reading-toggle]");
        if (reading) {
            saveReading(reading);
            return;
        }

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
