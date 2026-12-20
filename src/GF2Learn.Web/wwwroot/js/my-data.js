(() => {
  const format = new Intl.DateTimeFormat("da-DK", { dateStyle: "medium", timeStyle: "short" });
  const stamp = date => format.format(new Date(date));
  const normalize = value => value.toLocaleLowerCase("da").replaceAll("ø", "oe").replaceAll("å", "aa").replaceAll("æ", "ae");
  const plain = text => text.replace(/\x60([^\x60]+)\x60/g, "$1").replace(/\*\*(.+?)\*\*/g, "$1");
  const labels = {
    exercises: ["Opgaver", "Opgave", "Din kode og versionshistorik vises her, når du arbejder i editoren.", "/exercises"],
    quiz: ["Quizsvar", "Spørgsmål", "Besvar en quiz i pensum for at se dine valg her.", "/curriculum"],
    reading: ["Læst pensum", "Kapitel", "Vælg Markér som læst, når du er færdig med et kapitel.", "/curriculum"]
  };

  function init() {
    const page = document.querySelector("[data-my-data]");
    if (!page || page.dataset.active) return;
    page.dataset.active = "true";
    const find = selector => page.querySelector(selector);
    const token = document.querySelector('meta[name="request-verification-token"]')?.content;
    const notice = find("[data-notice]");
    const tiles = [...page.querySelectorAll("[data-kind]")];
    const search = find("input[type=search]");
    const list = find("[data-list]");
    const empty = find(".data-empty");
    const dialog = find("dialog");
    const input = dialog.querySelector("input");
    const plan = find(".import-plan");
    const result = find("[data-result]");
    const apply = find("[data-apply]");
    const download = find("[data-export]");
    const upload = find("[data-import]");
    let data, ticket, kind = "exercises", importing = false;

    async function request(path, file, preview) {
      const headers = { RequestVerificationToken: token, Accept: "application/json" };
      if (file) headers["Content-Type"] = "application/json";
      if (preview) headers["X-Import-Preview"] = preview;
      const response = await fetch(gf2Api.url("/api/progress/" + path), {
        method: file ? "POST" : "GET", headers, body: file, credentials: "same-origin", cache: "no-store", signal: AbortSignal.timeout(60000)
      });
      if (response.status === 404) throw Error("Dine data er ikke tilgængelige lige nu. Prøv igen senere.");
      if (response.status === 413) throw Error("Filen er for stor.");
      if (response.status === 409) throw Error("Dine data er ændret, eller tiden er udløbet. Vælg filen igen.");
      const json = response.headers.get("content-type")?.includes("application/json");
      if (response.redirected || response.status === 401 || response.status === 403)
        throw Error("Log ind igen for at se dine data.");
      if (response.status >= 500) throw Error("Serveren kunne ikke behandle forespørgslen. Prøv igen.");
      if (!response.ok || !json) {
        if (response.status === 400 && json) {
          const info = await response.json();
          if (info.detail) throw Error(info.detail);
        }
        throw Error(file ? "Filen kunne ikke læses. Vælg en GF2 Learn-eksport fra din konto." :
          "Dine data kunne ikke hentes. Prøv igen.");
      }
      return response;
    }

    function entry(item) {
      const slug = encodeURIComponent(item.slug);
      if (kind === "exercises") {
        const dates = [item.draftAt, item.verifiedAt, item.versions[0]?.savedAt].filter(Boolean);
        const versions = item.versions.length;
        const state = item.draft !== null ? "Kladde" : versions ? versions === 1 ? "1 version" : versions + " versioner" : "";
        return {
          item, title: item.title, subtitle: item.chapter + ", opgave " + (item.partIndex + 1),
          state: [item.verifiedAt && "Godkendt", state].filter(Boolean).join(" – "),
          tone: item.verifiedAt ? "good" : "", time: Math.max(...dates.map(Date.parse)),
          url: "/exercises/" + slug + "#del-" + (item.partIndex + 1), action: "Åbn opgave"
        };
      }
      if (kind === "quiz") return {
        item, title: plain(item.question), subtitle: item.chapter + ", spørgsmål " + (item.questionIndex + 1),
        state: item.isCorrect ? "Rigtigt" : "Forkert", tone: item.isCorrect ? "good" : "retry",
        time: Date.parse(item.answeredAt), url: "/curriculum/" + slug + "#quiz-" + (item.questionIndex + 1),
        action: "Åbn spørgsmål"
      };
      return {
        item, title: item.chapter, subtitle: "Kapitel " + Number(item.slug.split("-")[0]),
        state: "Læst", tone: "good", time: Date.parse(item.readAt), url: "/curriculum/" + slug, action: "Åbn kapitel"
      };
    }

    function showCode(box, item) {
      const history = item.versions.map((v, i) => ({ code: v.code, name: "Version " + (item.versions.length - i) + " – " + stamp(v.savedAt) }));
      if (item.draft !== null) history.unshift({ code: item.draft, name: "Kladde – " + stamp(item.draftAt) });
      if (!history.length) {
        box.textContent = "Godkendt uden gemt kode.";
        return;
      }
      box.append(find("[data-code]").content.cloneNode(true));
      const select = box.querySelector("select");
      const copy = box.querySelector("button");
      const code = box.querySelector("code");
      history.forEach((v, i) => select.add(new Option(v.name, i)));
      function choose() {
        code.textContent = history[select.value].code || (item.draft === "" && select.value === "0" ? "Tom kladde" : "Ingen kode");
        copy.disabled = !history[select.value].code;
        copy.querySelector("span").textContent = "Kopiér kode";
      }
      select.addEventListener("change", choose);
      copy.addEventListener("click", async () => {
        try {
          await navigator.clipboard.writeText(history[select.value].code);
          copy.querySelector("span").textContent = "Kopieret";
        } catch {
          copy.querySelector("span").textContent = "Markér og kopiér manuelt";
        }
      });
      choose();
    }

    function render() {
      const [title, column, hint, href] = labels[kind];
      find("#data-title").textContent = title;
      find("[data-name]").textContent = column;
      search.placeholder = "Søg i " + title.toLocaleLowerCase("da");
      const terms = normalize(search.value.trim()).split(/\s+/);
      const rows = data[kind].map(entry).filter(row => {
        const text = normalize([row.title, row.subtitle, row.state, row.item.answer].join(" "));
        return terms.every(t => text.includes(t));
      }).sort((a,b) => b.time - a.time);
      list.replaceChildren();
      find(".data-table").hidden = !rows.length;
      empty.hidden = rows.length > 0;
      if (!rows.length) {
        const filtering = search.value.trim().length > 0;
        empty.querySelector("h3").textContent = filtering ? "Ingen resultater" :
          ({ exercises: "Ingen gemte opgaver endnu", quiz: "Ingen quizsvar endnu", reading: "Ingen læste kapitler endnu" })[kind];
        empty.querySelector("p").textContent = filtering ? "Prøv et andet søgeord." : hint;
        const link = empty.querySelector("a");
        link.href = href;
        link.hidden = filtering;
        link.textContent = kind === "exercises" ? "Gå til opgaver" : "Gå til pensum";
      }
      for (const row of rows) {
        const detail = find("[data-row]").content.firstElementChild.cloneNode(true);
        const set = (selector, value) => { detail.querySelector(selector).textContent = value; };
        set("strong", row.title);
        set("small", row.subtitle);
        set("time", stamp(row.time));
        detail.querySelector("time").dateTime = new Date(row.time).toISOString();
        set(".entry-state", row.state);
        detail.querySelector(".entry-state").dataset.tone = row.tone;
        detail.querySelector(".entry-open").href = row.url;
        set(".entry-open span", row.action);
        detail.addEventListener("toggle", () => {
          if (!detail.open) return;
          const box = detail.querySelector(".entry-preview");
          if (box.hasChildNodes()) return;
          if (kind === "exercises") showCode(box, row.item);
          else box.textContent = kind === "quiz" ? "Dit svar var ”" + plain(row.item.answer) + "”." :
            "Markeret som læst " + stamp(row.item.readAt);
        });
        list.append(detail);
      }
    }

    function message(text, error = false) {
      notice.textContent = text;
      notice.hidden = !text;
      notice.classList.toggle("failed", error);
    }

    async function refresh(success = "") {
      find("[data-retry]").hidden = true;
      find("[data-refresh]").disabled = true;
      upload.disabled = download.disabled = true;
      message(success || "Henter dine besvarelser…");
      try {
        const summary = await (await request("mine")).json();
        data = summary.data;
        const totals = [summary.totalExercises, summary.totalQuestions, summary.totalChapters];
        const approved = data.exercises.filter(x => x.verifiedAt).length;
        const correct = data.quiz.filter(x => x.isCorrect).length;
        const info = [approved + (approved === 1 ? " godkendt" : " godkendte"),
          correct + (correct === 1 ? " rigtigt" : " rigtige"),
          Math.max(0, summary.totalChapters - data.reading.length) + " tilbage"];
        tiles.forEach((tile, i) => {
          const count = data[tile.dataset.kind].length;
          tile.querySelector("strong").textContent = count;
          tile.querySelector(".data-num span").textContent = "af " + totals[i];
          tile.querySelector(".data-detail").textContent = info[i];
          tile.querySelector("progress").max = totals[i] || 1;
          tile.querySelector("progress").value = count;
          tile.setAttribute("aria-pressed", String(tile.dataset.kind === kind));
        });
        render();
        message(success);
        find("[data-content]").hidden = false;
        upload.disabled = download.disabled = false;
      } catch (e) {
        message((success ? success + " " : "") + (e instanceof TypeError || e.name === "TimeoutError" ? "Ingen forbindelse. Prøv igen." : e.message), true);
        find("[data-content]").hidden = true;
        find("[data-retry]").hidden = false;
      } finally {
        find("[data-refresh]").disabled = false;
      }
    }

    for (const tile of tiles) tile.addEventListener("click", () => {
      if (kind === tile.dataset.kind) return;
      kind = tile.dataset.kind;
      for (const t of tiles) t.setAttribute("aria-pressed", String(t === tile));
      search.value = "";
      render();
    });
    search.addEventListener("input", render);
    find("[data-retry]").addEventListener("click", () => refresh());
    find("[data-refresh]").addEventListener("click", () => refresh());
    download.addEventListener("click", async () => {
      download.disabled = true;
      message("Forbereder eksport…");
      try {
        const blob = await (await request("export")).blob();
        const link = document.createElement("a");
        link.href = URL.createObjectURL(blob);
        link.download = "gf2-learn-" + new Date().toISOString().slice(0,10) + ".json";
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 30000);
        message("Eksport klar. Behold filen uændret, så den kan importeres igen.");
      } catch { message("Eksporten kunne ikke hentes. Prøv igen.", true); }
      finally { download.disabled = false; }
    });

    upload.addEventListener("click", () => {
      result.textContent = input.value = "";
      plan.hidden = apply.disabled = true;
      ticket = null;
      apply.textContent = "Importér";
      dialog.showModal();
    });

    async function importFile(confirm) {
      const file = input.files[0];
      if (!file || importing || (confirm && !ticket)) return;
      importing = input.disabled = apply.disabled = true;
      for (const btn of dialog.querySelectorAll("button[type=submit]")) btn.disabled = true;
      plan.hidden = true;
      if (!confirm) apply.textContent = "Importér";
      result.textContent = confirm ? "Gemmer data…" : "Kontrollerer filen…";
      try {
        const res = await request("import/" + (confirm ? "confirm" : "preview"), file, confirm ? ticket : null);
        const outcome = await res.json();
        if (confirm) {
          dialog.close();
          await refresh("Import gennemført. " + outcome.summary.additions + " tilføjet.");
          return;
        }
        const keys = {versions:"Kodeversioner",drafts:"Kladder",approvals:"Godkendelser",answers:"Quizsvar",
          readings:"Læsemarkeringer",duplicates:"Findes allerede",skipped:"Udeladt ved ændringer"};
        plan.replaceChildren();
        for (const [key,label] of Object.entries(keys)) {
          const dt = document.createElement("dt"), dd = document.createElement("dd");
          dt.textContent = label;
          dd.textContent = outcome.summary[key];
          plan.append(dt,dd);
        }
        ticket = outcome.ticket;
        result.textContent = outcome.summary.additions ? "Eksport fra " + stamp(outcome.exportedAt) : "Ingen nye data at importere.";
        apply.textContent = outcome.summary.additions ? "Importér " + outcome.summary.additions : "Importér";
        apply.disabled = !outcome.summary.additions;
        plan.hidden = false;
      } catch (e) {
        result.textContent = e instanceof TypeError || e.name === "TimeoutError" ? "Forbindelsen blev afbrudt. Vælg filen igen." : e.message;
        ticket = null;
        input.value = "";
      } finally {
        importing = input.disabled = false;
        for (const btn of dialog.querySelectorAll("button[type=submit]")) btn.disabled = false;
      }
    }
    input.addEventListener("change", () => importFile(false));
    apply.addEventListener("click", () => importFile(true));
    dialog.addEventListener("cancel", e => { if (importing) e.preventDefault(); });
    refresh();
  }
  window.addEventListener("gf2-enhanced-nav", init);
  window.addEventListener("pageshow", e => { if (e.persisted && document.querySelector("[data-my-data]")) location.reload(); });
  init();
})();
