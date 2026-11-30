// ---------------------------------------------------------------
// GestionDesArticles — scripts globaux
// ---------------------------------------------------------------
document.addEventListener("DOMContentLoaded", function () {

    // -----------------------------------------------------------
    // Affichage / masquage du menu latéral des catégories
    // -----------------------------------------------------------
    var sidebar = document.getElementById("sidebar");
    var mainContent = document.getElementById("mainContent");
    var toggleButton = document.getElementById("toggleMenu");

    if (sidebar && toggleButton && mainContent) {
        toggleButton.addEventListener("click", function () {
            // classList.toggle renvoie true si la classe vient d'être ajoutée
            var ouverte = sidebar.classList.toggle("is-open");

            // On agrandit ou on rétrécit la zone de contenu
            mainContent.classList.toggle("col-lg-9", ouverte);
            mainContent.classList.toggle("col-xxl-10", ouverte);
            mainContent.classList.toggle("col-12", !ouverte);

            toggleButton.setAttribute("aria-expanded", ouverte ? "true" : "false");
        });
    }

    // -----------------------------------------------------------
    // Bouton "ouvrir l'assistant" (page d'accueil)
    // -----------------------------------------------------------
    document.addEventListener("click", function (event) {
        var bouton = event.target.closest("[data-open-chat]");

        if (!bouton) {
            return;
        }

        event.preventDefault();

        var launcher = document.getElementById("chatLauncher");

        if (launcher) {
            launcher.click();
        }
    });

    // -----------------------------------------------------------
    // En-tête : effet au défilement
    // -----------------------------------------------------------
    var enTete = document.getElementById("siteHeader");

    if (enTete) {
        var majEnTete = function () {
            enTete.classList.toggle("is-scrolled", window.scrollY > 8);
        };

        window.addEventListener("scroll", majEnTete, { passive: true });
        majEnTete();
    }

    // -----------------------------------------------------------
    // Raccourci clavier "/" : aller directement à la recherche
    // -----------------------------------------------------------
    var champRecherche = document.querySelector(".nav-search .form-control");

    document.addEventListener("keydown", function (event) {
        if (event.key !== "/" || event.ctrlKey || event.metaKey || event.altKey) {
            return;
        }

        var cible = event.target;

        if (cible && (cible.tagName === "INPUT" || cible.tagName === "TEXTAREA" || cible.isContentEditable)) {
            return;
        }

        if (champRecherche) {
            event.preventDefault();
            champRecherche.focus();
            champRecherche.select();
        }
    });

    // -----------------------------------------------------------
    // Thème clair / sombre
    // -----------------------------------------------------------
    var themeToggle = document.getElementById("themeToggle");

    if (themeToggle) {
        var appliquerEtat = function (sombre) {
            themeToggle.setAttribute("aria-pressed", sombre ? "true" : "false");
        };

        appliquerEtat(document.documentElement.getAttribute("data-theme") === "dark");

        themeToggle.addEventListener("click", function () {
            var sombre = document.documentElement.getAttribute("data-theme") === "dark";

            if (sombre) {
                document.documentElement.removeAttribute("data-theme");
            } else {
                document.documentElement.setAttribute("data-theme", "dark");
            }

            try {
                localStorage.setItem("gda-theme", sombre ? "light" : "dark");
            } catch (e) { }

            appliquerEtat(!sombre);
        });
    }

    // -----------------------------------------------------------
    // Confirmation avant une action sensible (bouton avec data-confirm)
    // -----------------------------------------------------------
    var modalElement = document.getElementById("confirmModal");

    if (modalElement && window.bootstrap) {
        var modal = new bootstrap.Modal(modalElement);
        var actionEnAttente = null;

        document.addEventListener("click", function (event) {
            var bouton = event.target.closest("[data-confirm]");

            if (!bouton) {
                return;
            }

            event.preventDefault();
            actionEnAttente = bouton;
            document.getElementById("confirmMessage").textContent = bouton.getAttribute("data-confirm");
            modal.show();
        });

        document.getElementById("confirmOk").addEventListener("click", function () {
            modal.hide();

            if (!actionEnAttente) {
                return;
            }

            var formulaire = actionEnAttente.closest("form");

            if (formulaire) {
                formulaire.submit();
            } else if (actionEnAttente.tagName === "A") {
                window.location.href = actionEnAttente.getAttribute("href");
            }

            actionEnAttente = null;
        });

        modalElement.addEventListener("hidden.bs.modal", function () {
            actionEnAttente = null;
        });
    }

    // -----------------------------------------------------------
    // Petit état "chargement" quand un formulaire est envoyé
    // -----------------------------------------------------------
    document.addEventListener("submit", function (event) {
        if (event.defaultPrevented) {
            return;
        }

        var formulaire = event.target;

        if (!(formulaire instanceof HTMLFormElement)
            || !formulaire.closest("main")
            || formulaire.classList.contains("chat-form")
            || formulaire.classList.contains("nav-search")) {
            return;
        }

        var bouton = formulaire.querySelector("button[type='submit'], input[type='submit']");

        if (!bouton || bouton.disabled) {
            return;
        }

        window.setTimeout(function () {
            bouton.disabled = true;

            if (bouton.tagName === "INPUT") {
                bouton.value = "Veuillez patienter...";
            } else {
                bouton.innerHTML = "<span class='btn-spinner' aria-hidden='true'></span> Veuillez patienter...";
            }
        }, 0);

        // Si la page ne change pas, on réactive le bouton au bout de 10 secondes
        window.setTimeout(function () {
            bouton.disabled = false;
        }, 10000);
    });

    // -----------------------------------------------------------
    // Apparition en douceur des images
    // -----------------------------------------------------------
    document.querySelectorAll("img[data-fade]").forEach(function (img) {
        if (img.complete) {
            img.classList.add("is-loaded");
        } else {
            img.addEventListener("load", function () {
                img.classList.add("is-loaded");
            });
            img.addEventListener("error", function () {
                img.classList.add("is-loaded");
            });
        }
    });
});

// ---------------------------------------------------------------
// Fonctionnalités Aurora : favoris, aperçu rapide, zoom
// ---------------------------------------------------------------
document.addEventListener("DOMContentLoaded", function () {
    // --- Favoris (wishlist) ---
    function getWishlist() {
        try { return JSON.parse(localStorage.getItem("gda-wishlist") || "[]"); }
        catch (e) { return []; }
    }
    function setWishlist(list) { localStorage.setItem("gda-wishlist", JSON.stringify(list)); }
    function syncWishlist() {
        var list = getWishlist();
        document.querySelectorAll("[data-wishlist]").forEach(function (btn) {
            var id = btn.getAttribute("data-wishlist");
            var actif = list.indexOf(id) !== -1;
            btn.classList.toggle("is-active", actif);
            var svg = btn.querySelector("svg");
            if (svg) svg.setAttribute("fill", actif ? "currentColor" : "none");
        });
        var count = document.getElementById("wishlistCount");
        if (count) { count.textContent = list.length; count.hidden = list.length === 0; }
    }
    document.addEventListener("click", function (event) {
        var btn = event.target.closest("[data-wishlist]");
        if (!btn) return;
        event.preventDefault();
        var id = btn.getAttribute("data-wishlist");
        var list = getWishlist();
        var idx = list.indexOf(id);
        if (idx === -1) list.push(id); else list.splice(idx, 1);
        setWishlist(list);
        syncWishlist();
        if (window.gdaToast) window.gdaToast(idx === -1 ? "Ajouté aux favoris" : "Retiré des favoris", "info");
    });
    syncWishlist();

    // --- Aperçu rapide (quick view) ---
    document.addEventListener("click", function (event) {
        var btn = event.target.closest("[data-quick-view]");
        if (!btn) return;
        event.preventDefault();
        var id = btn.getAttribute("data-quick-view");
        var modalEl = document.getElementById("quickViewModal");
        var body = document.getElementById("quickViewBody");
        if (!modalEl || !body || !window.bootstrap) return;
        body.innerHTML = '<div class="d-flex justify-content-center py-5"><div class="spinner-border text-primary" role="status"><span class="visually-hidden">Chargement…</span></div></div>';
        var modal = (typeof bootstrap.Modal.getOrCreateInstance === "function")
            ? bootstrap.Modal.getOrCreateInstance(modalEl)
            : new bootstrap.Modal(modalEl);
        modal.show();
        fetch("/Product/QuickView/" + encodeURIComponent(id), { headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (r) { return r.text(); })
            .then(function (html) { body.innerHTML = html; })
            .catch(function () { body.innerHTML = "<p class=\"text-danger\">Impossible de charger l'aperçu.</p>"; });
    });

    // --- Zoom (loupe) sur l'image principale ---
    var media = document.getElementById("detailMedia");
    if (media) {
        var img = media.querySelector("img[data-zoom]");
        var lens = document.getElementById("zoomLens");
        if (img && lens) {
            media.addEventListener("mousemove", function (e) {
                var rect = media.getBoundingClientRect();
                var x = e.clientX - rect.left;
                var y = e.clientY - rect.top;
                lens.style.left = x + "px";
                lens.style.top = y + "px";
                var px = (x / rect.width) * 100;
                var py = (y / rect.height) * 100;
                lens.style.backgroundImage = "url(" + img.currentSrc + ")";
                lens.style.backgroundSize = (rect.width * 2) + "px " + (rect.height * 2) + "px";
                lens.style.backgroundPosition = px + "% " + py + "%";
            });
        }
    }
});

// ---------------------------------------------------------------
// Notifications (toasts) — utilisables depuis n'importe quel script
// ---------------------------------------------------------------
window.gdaToast = function (message, type) {
    var stack = document.getElementById("toastStack");

    if (!stack || !message) {
        return;
    }

    var toast = document.createElement("div");
    toast.className = "toast toast-" + (type || "info");
    toast.setAttribute("role", "status");

    var texte = document.createElement("span");
    texte.className = "toast-msg";
    texte.textContent = message;

    var fermer = document.createElement("button");
    fermer.type = "button";
    fermer.className = "toast-close";
    fermer.setAttribute("aria-label", "Fermer la notification");
    fermer.innerHTML = "&times;";
    fermer.addEventListener("click", function () {
        fermerToast(toast);
    });

    toast.appendChild(texte);
    toast.appendChild(fermer);
    stack.appendChild(toast);

    requestAnimationFrame(function () {
        toast.classList.add("show");
    });

    window.setTimeout(function () {
        fermerToast(toast);
    }, 4000);

    function fermerToast(element) {
        element.classList.remove("show");
        window.setTimeout(function () {
            element.remove();
        }, 250);
    }
};
