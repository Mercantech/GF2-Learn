(function (global) {
  function isGuest() {
    return document.querySelector('meta[name="gf2-authenticated"]')?.content === "false";
  }

  function showLoginHint(section) {
    if (section.dataset.kcLoginHintShown === "1") return;
    section.dataset.kcLoginHintShown = "1";
    var hint = document.createElement("p");
    hint.className = "kc-login-hint";
    hint.textContent = "Log ind for at gemme dine svar på tværs af enheder.";
    section.querySelector(".kc-heading").after(hint);
  }

  function apiUrl(path) {
    var base = document.querySelector("base");
    var href = base ? base.getAttribute("href") || "/" : "/";
    if (!href.endsWith("/")) href += "/";
    return href + path.replace(/^\//, "");
  }

  function normalizeAnswer(answer) {
    return {
      questionIndex: answer.questionIndex ?? answer.QuestionIndex,
      selectedIndex: answer.selectedIndex ?? answer.SelectedIndex,
      isCorrect: answer.isCorrect ?? answer.IsCorrect
    };
  }

  function readBootstrapAnswers(contentSlug) {
    var el = document.getElementById("kc-bootstrap-" + contentSlug);
    if (!el || !el.textContent) return null;

    try {
      var parsed = JSON.parse(el.textContent);
      return Array.isArray(parsed) ? parsed : null;
    } catch (e) {
      console.warn("Knowledge check: kunne ikke læse gemte svar fra siden.", e);
      return null;
    }
  }

  function shuffleOptions(question) {
    if (question.dataset.kcShuffled === "1") return;
    question.dataset.kcShuffled = "1";

    var list = question.querySelector(".kc-options");
    if (!list) return;

    var items = Array.from(list.children);
    for (var i = items.length - 1; i > 0; i--) {
      var j = Math.floor(Math.random() * (i + 1));
      var temp = items[i];
      items[i] = items[j];
      items[j] = temp;
    }

    items.forEach(function (item) {
      list.appendChild(item);
    });
  }

  function applyAnswer(question, selectedOriginalIndex, isCorrect, isPersisted) {
    var correctOriginal = parseInt(question.dataset.correct, 10);
    var feedback = question.querySelector(".kc-feedback");
    var verdict = question.querySelector(".kc-verdict");
    var resetButton = question.querySelector(".kc-reset");
    var buttons = question.querySelectorAll(".kc-option");

    question.classList.add("kc-answered");
    if (isPersisted) question.dataset.kcPersisted = "1";

    buttons.forEach(function (option) {
      var originalIndex = parseInt(option.dataset.originalIndex, 10);
      option.disabled = true;
      if (originalIndex === correctOriginal) {
        option.classList.add("kc-correct");
        option.setAttribute("aria-label", "Rigtigt svar. " + option.textContent);
      } else if (originalIndex === selectedOriginalIndex && !isCorrect) {
        option.classList.add("kc-wrong");
        option.setAttribute("aria-label", "Dit svar. " + option.textContent);
      }
    });

    verdict.textContent = isCorrect
      ? "Det er rigtigt!"
      : "Ikke helt. Se det rigtige svar ovenfor.";
    verdict.className = "kc-verdict " + (isCorrect ? "kc-verdict-ok" : "kc-verdict-no");
    feedback.hidden = false;
    if (!isPersisted) feedback.setAttribute("role", "status");
    if (resetButton && question.closest(".knowledge-check--slide")) {
      resetButton.hidden = false;
    }
  }

  function clearAnswer(question, section) {
    var feedback = question.querySelector(".kc-feedback");
    var verdict = question.querySelector(".kc-verdict");
    var resetButton = question.querySelector(".kc-reset");

    question.classList.remove("kc-answered");
    delete question.dataset.kcPersisted;

    question.querySelectorAll(".kc-option").forEach(function (option) {
      option.disabled = false;
      option.removeAttribute("aria-label");
      option.classList.remove("kc-correct", "kc-wrong");
    });

    if (feedback) feedback.hidden = true;
    if (verdict) {
      verdict.textContent = "";
      verdict.className = "kc-verdict";
    }
    if (resetButton) {
      resetButton.hidden = true;
      resetButton.disabled = false;
      resetButton.textContent = "Fjern svar";
    }

    section.querySelectorAll(".kc-reset-error").forEach(function (error) {
      error.remove();
    });
    updateProgressLabel(section);
  }

  function removeBootstrapAnswer(contentSlug, questionIndex) {
    var el = document.getElementById("kc-bootstrap-" + contentSlug);
    if (!el || !el.textContent) return;

    try {
      var answers = JSON.parse(el.textContent);
      if (!Array.isArray(answers)) return;
      el.textContent = JSON.stringify(answers.filter(function (raw) {
        return normalizeAnswer(raw).questionIndex !== questionIndex;
      }));
    } catch { /* bootstrap-data er kun en optimering */ }
  }

  function deleteAnswer(contentSlug, questionIndex) {
    return fetch(apiUrl(
      "/api/progress/knowledge-check/" + encodeURIComponent(contentSlug) + "/" + questionIndex
    ), {
      method: "DELETE",
      credentials: "include",
      headers: { Accept: "application/json" }
    });
  }

  function showResetError(section) {
    if (section.querySelector(".kc-reset-error")) return;

    var error = document.createElement("p");
    error.className = "kc-login-hint kc-save-error kc-reset-error";
    error.textContent = "Kunne ikke fjerne svaret lige nu. Prøv igen om lidt.";
    section.querySelector(".kc-heading").after(error);
  }

  function markChapterCompleteInNav(contentSlug) {
    if (!contentSlug) return;

    document.querySelectorAll('[data-curriculum-slug="' + contentSlug + '"]').forEach(function (link) {
      if (link.querySelector(".sidebar-check, .index-check")) return;

      if (link.classList.contains("sidebar-link")) {
        var check = document.createElement("span");
        check.className = "sidebar-check";
        check.setAttribute("aria-label", "Fuldført");
        check.setAttribute("title", "Alle spørgsmål besvaret");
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
        indexCheck.setAttribute("title", "Alle spørgsmål besvaret");
        indexCheck.textContent = "✓";
        link.appendChild(indexCheck);
      }
    });
  }

  function updateProgressLabel(section) {
    var progressEl = section.querySelector(".kc-progress");
    if (!progressEl) return;

    var total = section.querySelectorAll(".kc-question").length;
    var answered = section.querySelectorAll(".kc-question.kc-answered").length;
    if (total === 0) {
      progressEl.hidden = true;
      return;
    }

    // A quiz slide contains one question. Keep the chapter position from the renderer.
    if (!section.classList.contains("knowledge-check--slide")) {
      progressEl.textContent = answered + " af " + total + " besvaret";
    }
    progressEl.hidden = false;

    if (answered === total) {
      maybeMarkChapterComplete(section);
    }
  }

  function maybeMarkChapterComplete(section) {
    var contentSlug = section.dataset.contentSlug;
    if (!contentSlug) return;

    if (section.classList.contains("knowledge-check--slide")) {
      var totalQuestions = parseInt(section.dataset.totalQuestions, 10);
      if (!totalQuestions) return;

      loadAnswers(contentSlug).then(function (answers) {
        if (answers.length >= totalQuestions) {
          markChapterCompleteInNav(contentSlug);
        }
      });
      return;
    }

    markChapterCompleteInNav(contentSlug);
  }

  function saveAnswer(contentSlug, questionIndex, selectedOriginalIndex, isCorrect) {
    return fetch(apiUrl("/api/progress/knowledge-check"), {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        contentSlug: contentSlug,
        questionIndex: questionIndex,
        selectedIndex: selectedOriginalIndex,
        isCorrect: isCorrect
      })
    });
  }

  function loadAnswers(contentSlug) {
    if (isGuest()) return Promise.resolve([]);
    return fetch(apiUrl("/api/progress/knowledge-check/" + encodeURIComponent(contentSlug)), {
      credentials: "include",
      headers: { Accept: "application/json" }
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

  function wireQuestion(question, section) {
    if (question.dataset.kcWired === "1") return;
    question.dataset.kcWired = "1";

    var contentSlug = section.dataset.contentSlug;
    var questionIndex = parseInt(question.dataset.questionIndex, 10);
    var correctOriginal = parseInt(question.dataset.correct, 10);
    var buttons = question.querySelectorAll(".kc-option");
    var resetButton = question.querySelector(".kc-reset");

    buttons.forEach(function (button) {
      button.addEventListener("click", function () {
        if (question.classList.contains("kc-answered")) return;

        var selectedOriginal = parseInt(button.dataset.originalIndex, 10);
        var isCorrect = selectedOriginal === correctOriginal;
        applyAnswer(question, selectedOriginal, isCorrect, false);
        updateProgressLabel(section);

        if (!contentSlug) return;
        if (isGuest()) {
          showLoginHint(section);
          return;
        }

        question.dataset.kcSaving = "1";
        if (resetButton) {
          resetButton.disabled = true;
          resetButton.textContent = "Gemmer…";
        }

        saveAnswer(contentSlug, questionIndex, selectedOriginal, isCorrect).then(function (response) {
          delete question.dataset.kcSaving;
          if (resetButton) {
            resetButton.disabled = false;
            resetButton.textContent = "Fjern svar";
          }

          if (response.ok) {
            question.dataset.kcPersisted = "1";
            if (section.querySelectorAll(".kc-question:not(.kc-answered)").length === 0) {
              maybeMarkChapterComplete(section);
            }
            return;
          }

          if (response.status === 401) {
            showLoginHint(section);
            return;
          }

          if (section.dataset.kcSaveErrorShown !== "1") {
            section.dataset.kcSaveErrorShown = "1";
            var errorHint = document.createElement("p");
            errorHint.className = "kc-login-hint kc-save-error";
            errorHint.textContent = "Kunne ikke gemme dit svar lige nu. Prøv igen om lidt.";
            section.querySelector(".kc-heading").after(errorHint);
          }
        }).catch(function () {
          delete question.dataset.kcSaving;
          if (resetButton) {
            resetButton.disabled = false;
            resetButton.textContent = "Fjern svar";
          }

          if (section.dataset.kcSaveErrorShown !== "1") {
            section.dataset.kcSaveErrorShown = "1";
            var errorHint = document.createElement("p");
            errorHint.className = "kc-login-hint kc-save-error";
            errorHint.textContent = "Kunne ikke gemme dit svar lige nu. Prøv igen om lidt.";
            section.querySelector(".kc-heading").after(errorHint);
          }
        });
      });
    });

    if (resetButton && section.classList.contains("knowledge-check--slide")) {
      resetButton.addEventListener("click", function () {
        if (!question.classList.contains("kc-answered")) return;

        if (question.dataset.kcPersisted !== "1" || !contentSlug) {
          clearAnswer(question, section);
          return;
        }

        resetButton.disabled = true;
        resetButton.textContent = "Fjerner…";

        deleteAnswer(contentSlug, questionIndex).then(function (response) {
          if (!response.ok) {
            resetButton.disabled = false;
            resetButton.textContent = "Fjern svar";
            showResetError(section);
            return;
          }

          removeBootstrapAnswer(contentSlug, questionIndex);
          clearAnswer(question, section);
        }).catch(function () {
          resetButton.disabled = false;
          resetButton.textContent = "Fjern svar";
          showResetError(section);
        });
      });
    }
  }

  function restoreAnswers(section, answers) {
    if (!answers || !answers.length) return;

    answers.forEach(function (raw) {
      var answer = normalizeAnswer(raw);
      if (answer.questionIndex === undefined || answer.selectedIndex === undefined) return;

      var question = section.querySelector('.kc-question[data-question-index="' + answer.questionIndex + '"]');
      if (!question || question.classList.contains("kc-answered")) return;
      applyAnswer(question, answer.selectedIndex, !!answer.isCorrect, true);
    });

    updateProgressLabel(section);
  }

  function initSection(section) {
    if (section.dataset.kcInitialized === "1") return;
    section.dataset.kcInitialized = "1";

    var contentSlug = section.dataset.contentSlug;
    if (!contentSlug) return;

    section.querySelectorAll(".kc-question").forEach(shuffleOptions);

    function finishInit(answers) {
      restoreAnswers(section, answers);
      if (!answers.length) updateProgressLabel(section);
      section.querySelectorAll(".kc-question").forEach(function (question) {
        wireQuestion(question, section);
      });
    }

    var bootstrap = readBootstrapAnswers(contentSlug);
    if (bootstrap) {
      finishInit(bootstrap);
      return;
    }

    loadAnswers(contentSlug).then(finishInit);
  }

  function initKnowledgeCheck(root) {
    root = root || document;
    root.querySelectorAll(".knowledge-check").forEach(initSection);
  }

  function scheduleInit(root) {
    requestAnimationFrame(function () {
      requestAnimationFrame(function () {
        initKnowledgeCheck(root);
      });
    });
  }

  function wire() {
    scheduleInit(document);
    global.addEventListener("gf2-enhanced-nav", function () {
      scheduleInit(document);
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", wire);
  } else {
    wire();
  }

  global.gf2KnowledgeCheck = { init: initKnowledgeCheck };
})(window);
