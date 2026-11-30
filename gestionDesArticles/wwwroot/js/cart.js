// ---------------------------------------------------------------
// Panier : ajouts et quantités en AJAX (sans rechargement complet)
// ---------------------------------------------------------------
(function () {
    function jeton() {
        var champ = document.querySelector('input[name="__RequestVerificationToken"]');
        return champ ? champ.value : "";
    }

    function formater(montant) {
        return Number(montant).toLocaleString("fr-FR", {
            minimumFractionDigits: 3,
            maximumFractionDigits: 3
        });
    }

    function majCompteur(count) {
        var compteur = document.getElementById("navCartCount");
        if (!compteur) {
            return;
        }
        compteur.textContent = count;
        compteur.hidden = count <= 0;
    }

    function majTotal(total) {
        var totalApayer = document.getElementById("totalapayer");
        if (totalApayer) {
            totalApayer.textContent = formater(total);
        }
    }

    function majLigne(id, quantite, totalLigne) {
        var q = document.getElementById("quantite_" + id);
        var rq = document.getElementById("rquantite_" + id);
        var t = document.getElementById("total_" + id);

        if (q) { q.textContent = quantite; }
        if (rq) { rq.textContent = quantite; }
        if (t) { t.textContent = formater(totalLigne); }
    }

    function supprimerLigne(id) {
        var ligne = document.getElementById("row-" + id);
        if (ligne) {
            ligne.remove();
        }
    }

    function rafraichirMiniPanier() {
        var boite = document.querySelector(".mini-cart");
        if (!boite) {
            return;
        }

        fetch("/Panier/MiniCart")
            .then(function (reponse) { return reponse.text(); })
            .then(function (html) { boite.innerHTML = html; })
            .catch(function () { });
    }

    function post(url, id) {
        return fetch(url, {
            method: "POST",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "RequestVerificationToken": jeton()
            },
            body: "id=" + encodeURIComponent(id)
        }).then(function (reponse) { return reponse.json(); });
    }

    // -----------------------------------------------------------
    // Ajout depuis une carte produit
    // -----------------------------------------------------------
    document.addEventListener("click", function (event) {
        var lien = event.target.closest("[data-add-to-cart]");

        if (!lien) {
            return;
        }

        event.preventDefault();

        var id = lien.getAttribute("data-add-to-cart");

        if (!id) {
            return;
        }

        post("/Panier/AddProductAjax", id).then(function (data) {
            if (data.success) {
                majCompteur(data.count);
                majTotal(data.total);
                rafraichirMiniPanier();
                window.gdaToast(data.message, "success");
            } else {
                window.gdaToast(data.message, "danger");
            }
        }).catch(function () {
            window.gdaToast("Impossible de contacter le serveur.", "danger");
        });
    });

    // -----------------------------------------------------------
    // Quantités dans le panier
    // -----------------------------------------------------------
    document.addEventListener("click", function (event) {
        var plus = event.target.closest(".PlusProducts");
        var moins = event.target.closest(".MinProducts");
        var retire = event.target.closest(".RemoveLink");

        if (plus) {
            event.preventDefault();
            var idPlus = plus.getAttribute("data-id");

            post("/Panier/PlusProduct", idPlus).then(function (data) {
                if (data.ct === "1" || data.ct === 1) {
                    majLigne(idPlus, data.Quatite, data.TotalRow);
                    majTotal(data.Total);
                    majCompteur(data.count);
                    rafraichirMiniPanier();

                    if (data.maxReached) {
                        window.gdaToast("Stock maximum atteint pour cet article.", "danger");
                    }
                } else {
                    supprimerLigne(idPlus);
                    majTotal(data.total);
                    majCompteur(data.count);
                    rafraichirMiniPanier();
                }
            }).catch(function () {
                window.gdaToast("Impossible de mettre à jour le panier.", "danger");
            });
        }

        if (moins) {
            event.preventDefault();
            var idMoins = moins.getAttribute("data-id");

            post("/Panier/MinusProduct", idMoins).then(function (data) {
                if (data.ct === "1" || data.ct === 1) {
                    majLigne(idMoins, data.Quatite, data.TotalRow);
                } else {
                    supprimerLigne(idMoins);
                }

                majTotal(data.Total);
                majCompteur(data.count);
                rafraichirMiniPanier();

                if (!document.querySelector(".cart-item")) {
                    window.location.reload();
                }
            }).catch(function () {
                window.gdaToast("Impossible de mettre à jour le panier.", "danger");
            });
        }

        if (retire) {
            event.preventDefault();
            var idRetire = retire.getAttribute("data-id");

            post("/Panier/RemoveProduct", idRetire).then(function (data) {
                supprimerLigne(idRetire);
                majTotal(data.Total);
                majCompteur(data.count);
                rafraichirMiniPanier();
                window.gdaToast("Article retiré du panier.", "info");

                if (!document.querySelector(".cart-item")) {
                    window.location.reload();
                }
            }).catch(function () {
                window.gdaToast("Impossible de retirer l'article.", "danger");
            });
        }
    });
})();
