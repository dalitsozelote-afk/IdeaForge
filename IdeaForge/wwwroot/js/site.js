(() => {
    "use strict";

    const workflowContainer = document.getElementById("workflow-container");
    const feedback = document.getElementById("workflow-feedback");

    if (!workflowContainer || !feedback) {
        return;
    }

    const feedbackMessage = feedback.querySelector("[data-feedback-message]");
    const feedbackSpinner = feedback.querySelector(".loading-spinner");
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    let requestPending = false;
    let activeRequestId = 0;
    let activeController = null;
    let activeTrigger = null;

    function currentHistoryState() {
        return history.state && typeof history.state === "object" ? history.state : {};
    }

    if (!currentHistoryState().ideaForge) {
        history.replaceState(
            { ...currentHistoryState(), ideaForge: true, scrollY: window.scrollY },
            "",
            window.location.href);
    }

    function setFeedback(message, state = "status") {
        feedback.hidden = !message;
        feedback.classList.toggle("is-error", state === "error");
        feedback.classList.toggle("is-success", state === "success");
        feedback.setAttribute("role", state === "error" ? "alert" : "status");
        feedbackMessage.textContent = message;
        feedbackSpinner.hidden = state !== "loading";
    }

    function setTriggerBusy(trigger, loading, label = "Loading…") {
        if (!trigger) {
            return;
        }

        if (loading) {
            trigger.dataset.originalMarkup = trigger.innerHTML;
            trigger.setAttribute("aria-busy", "true");
            if (trigger instanceof HTMLButtonElement) {
                trigger.disabled = true;
            } else {
                trigger.setAttribute("aria-disabled", "true");
            }

            const spinner = document.createElement("span");
            spinner.className = "loading-spinner";
            spinner.setAttribute("aria-hidden", "true");

            const text = document.createElement("span");
            text.textContent = label;
            trigger.replaceChildren(spinner, text);
            return;
        }

        if (trigger.dataset.originalMarkup !== undefined) {
            trigger.innerHTML = trigger.dataset.originalMarkup;
            delete trigger.dataset.originalMarkup;
        }

        trigger.removeAttribute("aria-busy");
        trigger.removeAttribute("aria-disabled");
        if (trigger instanceof HTMLButtonElement) {
            trigger.disabled = false;
        }
    }

    function setBusy(isBusy) {
        workflowContainer.setAttribute("aria-busy", String(isBusy));
    }

    function scrollToWorkflow() {
        const target = workflowContainer.querySelector(".workflow-message, .workflow-panel");
        if (target) {
            target.scrollIntoView({
                behavior: reducedMotion ? "auto" : "smooth",
                block: "start"
            });
        }
    }

    function restoreScrollPosition(scrollY) {
        if (typeof scrollY !== "number") {
            scrollToWorkflow();
            return;
        }

        requestAnimationFrame(() => {
            window.scrollTo({ top: scrollY, behavior: "auto" });
        });
    }

    function replaceWorkflow(documentResponse) {
        const nextContainer = documentResponse.querySelector("#workflow-container");
        if (!nextContainer) {
            throw new Error("The response did not contain the invention workflow.");
        }

        const currentIdea = document.querySelector(".idea-box textarea");
        const nextIdea = documentResponse.querySelector(".idea-box textarea");
        if (currentIdea && nextIdea) {
            currentIdea.value = nextIdea.value;
        }

        workflowContainer.replaceChildren(
            ...Array.from(nextContainer.childNodes, node => document.importNode(node, true)));
    }

    async function loadWorkflow(url, options = {}) {
        if (requestPending) {
            return;
        }

        requestPending = true;
        const requestId = ++activeRequestId;
        const controller = new AbortController();
        activeController = controller;
        activeTrigger = options.trigger ?? null;

        setBusy(true);
        setFeedback(options.loadingMessage ?? "Loading your invention plan…", "loading");
        setTriggerBusy(activeTrigger, true, options.buttonLabel ?? "Loading…");

        try {
            const response = await fetch(url, {
                method: options.method ?? "GET",
                body: options.body,
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" },
                signal: controller.signal
            });

            if (!response.ok) {
                throw new Error(`Request failed with HTTP ${response.status}.`);
            }

            const responseText = await response.text();
            const responseDocument = new DOMParser().parseFromString(responseText, "text/html");
            replaceWorkflow(responseDocument);

            if (requestId !== activeRequestId) {
                return;
            }

            if (options.pushHistory) {
                const previousUrl = window.location.href;
                history.replaceState(
                    { ...currentHistoryState(), ideaForge: true, scrollY: window.scrollY },
                    "",
                    previousUrl);
                history.pushState(
                    { ideaForge: true, scrollY: 0, returnUrl: previousUrl },
                    "",
                    new URL(url, previousUrl).href);
            } else if (options.cleanAnalysisUrl) {
                const analysisUrl = new URL(window.location.href);
                analysisUrl.search = "";
                analysisUrl.searchParams.set("section", "analysis");
                history.replaceState(
                    { ...currentHistoryState(), ideaForge: true, scrollY: 0 },
                    "",
                    analysisUrl.href);
            }

            const serverMessage = workflowContainer.querySelector(".workflow-message");
            if (serverMessage?.classList.contains("is-error")) {
                setFeedback("", "status");
                serverMessage.scrollIntoView({
                    behavior: reducedMotion ? "auto" : "smooth",
                    block: "start"
                });
            } else if (options.restoreScroll !== undefined) {
                setFeedback("", "status");
                restoreScrollPosition(options.restoreScroll);
            } else if (options.kind === "analyze") {
                setFeedback("Your invention plan is ready.", "success");
                scrollToWorkflow();
                window.setTimeout(() => {
                    if (feedbackMessage.textContent === "Your invention plan is ready.") {
                        setFeedback("", "status");
                    }
                }, 5000);
            } else {
                setFeedback("", "status");
                if (options.scroll !== false) {
                    scrollToWorkflow();
                }
            }
        } catch (error) {
            if (error.name === "AbortError" || requestId !== activeRequestId) {
                return;
            }

            setFeedback(
                "We couldn't complete that action. Please check your connection and try again.",
                "error");
            feedback.scrollIntoView({
                behavior: reducedMotion ? "auto" : "smooth",
                block: "center"
            });
        } finally {
            if (requestId === activeRequestId) {
                requestPending = false;
                activeController = null;
                setBusy(false);
                setTriggerBusy(activeTrigger, false);
                activeTrigger = null;
            }
        }
    }

    document.addEventListener("submit", event => {
        const form = event.target.closest("form[data-async-form]");
        if (!form) {
            return;
        }

        event.preventDefault();
        if (requestPending) {
            return;
        }

        const isAnalysis = form.dataset.asyncForm === "analyze";
        void loadWorkflow(form.action || window.location.href, {
            method: "POST",
            body: new FormData(form),
            trigger: form.querySelector('button[type="submit"]'),
            kind: isAnalysis ? "analyze" : "save",
            cleanAnalysisUrl: isAnalysis,
            loadingMessage: isAnalysis
                ? "Analyzing your idea, arranging its design and materials, and checking available supplier prices…"
                : "Saving your project…",
            buttonLabel: isAnalysis ? "Generating plan…" : "Saving…"
        });
    });

    document.addEventListener("click", event => {
        const anchor = event.target.closest("a[data-history-back]");
        if (anchor) {
            event.preventDefault();
            if (requestPending) {
                return;
            }

            if (currentHistoryState().returnUrl) {
                history.back();
            } else {
                void loadWorkflow(anchor.href, {
                    trigger: anchor,
                    loadingMessage: "Returning to your previous section…"
                });
            }
            return;
        }

        const link = event.target.closest("a[data-async-navigation]");
        if (!link
            || event.button !== 0
            || event.metaKey
            || event.ctrlKey
            || event.shiftKey
            || event.altKey
            || link.target
            || new URL(link.href).origin !== window.location.origin) {
            return;
        }

        event.preventDefault();
        if (requestPending) {
            return;
        }

        if (new URL(link.href).href === window.location.href) {
            scrollToWorkflow();
            return;
        }

        void loadWorkflow(link.href, {
            trigger: link,
            pushHistory: true,
            loadingMessage: "Loading the selected section…"
        });
    });

    window.addEventListener("popstate", event => {
        if (activeController) {
            activeRequestId++;
            activeController.abort();
            activeController = null;
            requestPending = false;
            setBusy(false);
            setTriggerBusy(activeTrigger, false);
            activeTrigger = null;
        }

        void loadWorkflow(window.location.href, {
            scroll: false,
            restoreScroll: event.state?.scrollY
        });
    });
})();
