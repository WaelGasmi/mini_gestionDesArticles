// ---------------------------------------------------------------
// Recherche : suggestions automatiques sous la barre de recherche
// ---------------------------------------------------------------
(function () {
    var input = document.getElementById("navSearchInput");
    var box = document.getElementById("searchSuggestions");

    if (!input || !box) {
        return;
    }

    var timer = null;

    function cacher() {
        box.hidden = true;
        box.innerHTML = "";
    }

    function formaterPrix(prix) {
        return prix.toLocaleString("fr-FR", {
            minimumFractionDigits: 3,
            maximumFractionDigits: 3
        });
    }

    function afficher(items) {
        if (!items || !items.length) {
            cacher();
            return;
        }

        box.innerHTML = "";

        items.forEach(function (item) {
            var lien = document.createElement("a");
            lien.className = "search-suggestion";
            lien.href = "/Product/Details/" + item.id;

            var img = document.createElement("img");
            img.src = "/images/" + (item.image || "noimage.jpg");
            img.alt = "";
            img.width = 36;
            img.height = 36;
            img.loading = "lazy";

            var corps = document.createElement("span");
            corps.className = "search-suggestion-body";

            var nom = document.createElement("span");
            nom.className = "search-suggestion-name";
            nom.textContent = item.name;

            var meta = document.createElement("span");
            meta.className = "search-suggestion-meta";
            meta.textContent = formaterPrix(item.price) + " TND · "
                + (item.stock > 0 ? "En stock" : "Rupture");

            corps.appendChild(nom);
            corps.appendChild(meta);

            lien.appendChild(img);
            lien.appendChild(corps);
            box.appendChild(lien);
        });

        box.hidden = false;
    }

    input.addEventListener("input", function () {
        var terme = input.value.trim();

        if (terme.length < 2) {
            cacher();
            return;
        }

        window.clearTimeout(timer);

        timer = window.setTimeout(function () {
            fetch("/Product/Autocomplete?term=" + encodeURIComponent(terme))
                .then(function (reponse) { return reponse.json(); })
                .then(afficher)
                .catch(function () { cacher(); });
        }, 180);
    });

    input.addEventListener("keydown", function (event) {
        var liens = box.querySelectorAll("a");
        if (!liens.length) {
            return;
        }

        var index = Array.prototype.indexOf.call(liens, document.activeElement);

        if (event.key === "ArrowDown") {
            event.preventDefault();
            var suivant = index < 0 ? 0 : Math.min(index + 1, liens.length - 1);
            liens[suivant].focus();
        }

        if (event.key === "ArrowUp") {
            event.preventDefault();
            var precedent = index < 0 ? liens.length - 1 : Math.max(index - 1, 0);
            liens[precedent].focus();
        }

        if (event.key === "Escape") {
            cacher();
            input.blur();
        }
    });

    document.addEventListener("click", function (event) {
        if (!box.contains(event.target) && event.target !== input) {
            cacher();
        }
    });
})();
