$(document).ready(function () {

    // ---------------------------------------------------------------
    // Historique de la conversation (conservé entre les visites)
    // ---------------------------------------------------------------
    var CLE_HISTOIRE = "gda-chat-history";
    var MessageAccueil = "Bonjour 👋 Je suis l'assistant de la boutique GestionDesArticles. "
        + "Posez-moi une question sur le catalogue, les prix, le stock ou votre panier : "
        + "je réponds directement avec les données de la base.";

    function chargerHistoire() {
        try {
            var brut = localStorage.getItem(CLE_HISTOIRE);
            var données = brut ? JSON.parse(brut) : [];
            return Array.isArray(données) ? données : [];
        } catch (e) {
            return [];
        }
    }

    function sauvegarderHistoire() {
        try {
            localStorage.setItem(CLE_HISTOIRE, JSON.stringify(historique));
        } catch (e) { }
    }

    var historique = chargerHistoire();

    // ---------------------------------------------------------------
    // Ouvrir et fermer la fenêtre du chat
    // ---------------------------------------------------------------
    var lanceur = $("#chatLauncher");
    var panneau = $("#chatPanel");

    function OuvrirChat() {
        panneau.addClass("show");
        lanceur.addClass("is-open").attr("aria-expanded", "true");
        $("#chatInput").trigger("focus");
        DefilerEnBas();
    }

    function FermerChat() {
        panneau.removeClass("show");
        lanceur.removeClass("is-open").attr("aria-expanded", "false");
        // On rend le focus au bouton qui a ouvert l'assistant
        lanceur.trigger("focus");
    }

    lanceur.click(function () {
        if (panneau.hasClass("show")) {
            FermerChat();
        } else {
            OuvrirChat();
        }
    });

    $("#chatClose").click(FermerChat);

    // La touche Échap ferme aussi le chat
    $(document).on("keydown", function (event) {
        if (event.key === "Escape" && panneau.hasClass("show")) {
            FermerChat();
        }
    });

    // -----------------------------------------------------------
    // Piège de focus : Tab reste dans la fenêtre tant qu'elle est ouverte
    // -----------------------------------------------------------
    document.addEventListener("keydown", function (event) {
        if (event.key !== "Tab" || !panneau.hasClass("show")) {
            return;
        }

        var focusables = panneau.find("button, [href], input, select, textarea, [tabindex]:not([tabindex='-1'])");
        var visibles = [];

        focusables.each(function () {
            if (this.offsetParent !== null && !this.disabled) {
                visibles.push(this);
            }
        });

        if (!visibles.length) {
            return;
        }

        var premier = visibles[0];
        var dernier = visibles[visibles.length - 1];

        if (event.shiftKey && document.activeElement === premier) {
            event.preventDefault();
            dernier.focus();
        } else if (!event.shiftKey && document.activeElement === dernier) {
            event.preventDefault();
            premier.focus();
        }
    }, true);

    // ---------------------------------------------------------------
    // Envoyer un message
    // ---------------------------------------------------------------
    $("#chatForm").submit(function (event) {
        event.preventDefault();

        var message = $("#chatInput").val().trim();

        // Rien à envoyer, ou une réponse est déjà en cours
        if (message === "" || $("#chatSend").prop("disabled")) {
            return;
        }

        // On affiche le message du visiteur
        AfficherMessage(message, "user");
        historique.push({ role: "user", content: message });
        sauvegarderHistoire();

        // Les suggestions ne servent plus une fois la conversation commencée
        $("#chatQuick").addClass("is-hidden");

        $("#chatInput").val("");
        $("#chatSend").prop("disabled", true);
        AfficherAttente();

        $.ajax({
            url: "/Chat/Send",
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify({ message: message, history: historique })
        }).done(function (data) {
            EnleverAttente();

            if (data.success) {
                historique.push({ role: "assistant", content: data.reply });
                sauvegarderHistoire();
            }

            AfficherMessage(data.reply, "bot");
        }).fail(function () {
            EnleverAttente();
            AfficherMessage("Erreur : impossible de contacter le chatbot.", "bot");
        }).always(function () {
            $("#chatSend").prop("disabled", false);
            $("#chatInput").trigger("focus");
        });
    });

    // ---------------------------------------------------------------
    // Effacer la conversation
    // ---------------------------------------------------------------
    $("#chatClear").click(function () {
        historique = [];
        sauvegarderHistoire();
        $("#chatMessages").empty();
        $("#chatQuick").removeClass("is-hidden");
        AfficherMessage(MessageAccueil, "bot");
    });

    // ---------------------------------------------------------------
    // Affichage des messages
    // ---------------------------------------------------------------
    function AfficherMessage(texte, qui) {
        var ligne = $("<div class='chat-msg chat-msg-" + qui + "'></div>");
        var bulle = $("<div class='chat-bubble'></div>");

        if (qui === "bot") {
            // Le chatbot répond souvent en markdown : on le met en forme
            bulle.html(Formater(texte));

            // Bouton "copier" sur les réponses de l'assistant
            var copier = $("<button type='button' class='chat-copy' title='Copier la réponse' "
                + "aria-label='Copier la réponse'>"
                + "<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.7' "
                + "stroke-linecap='round' stroke-linejoin='round' aria-hidden='true'>"
                + "<rect x='9' y='9' width='11' height='11' rx='2' />"
                + "<path d='M5 15V5a2 2 0 0 1 2-2h10' />"
                + "</svg></button>");

            copier.on("click", function () {
                navigator.clipboard.writeText(texte || "").then(function () {
                    copier.addClass("is-copied");
                    window.setTimeout(function () { copier.removeClass("is-copied"); }, 1500);
                });
            });

            bulle.append(copier);
        } else {
            // Le message du visiteur est affiché tel quel, sans HTML
            bulle.text(texte);
        }

        ligne.append(bulle);
        $("#chatMessages").append(ligne);
        DefilerEnBas();
    }

    // Les 3 points animés pendant que le chatbot réfléchit
    function AfficherAttente() {
        $("#chatMessages").append(
            "<div id='chatAttente' class='chat-msg chat-msg-bot'>" +
            "<div class='chat-bubble chat-typing'><span></span><span></span><span></span></div>" +
            "</div>"
        );
        DefilerEnBas();
    }

    function EnleverAttente() {
        $("#chatAttente").remove();
    }

    function DefilerEnBas() {
        var zone = $("#chatMessages");
        zone.stop().animate({ scrollTop: zone[0].scrollHeight }, 220);
    }

    // ---------------------------------------------------------------
    // Mise en forme légère du markdown renvoyé par le chatbot
    // ---------------------------------------------------------------
    function Formater(texte) {
        if (!texte) {
            return "";
        }

        // 1) On échappe le HTML : le texte ne doit jamais être exécuté
        var html = $("<div>").text(texte).html();

        // 2) On met les blocs de code ```...``` de côté
        var codes = [];
        html = html.replace(/```[a-zA-Z0-9+#-]*\r?\n?([\s\S]*?)```/g, function (tout, code) {
            codes.push(code.replace(/\r?\n$/, ""));
            return "\n@@CODE" + (codes.length - 1) + "@@\n";
        });

        var lignes = html.split(/\r?\n/);
        var sortie = [];
        var i = 0;

        while (i < lignes.length) {
            var ligne = lignes[i];

            // Bloc de code
            var code = ligne.match(/^\s*@@CODE(\d+)@@\s*$/);
            if (code) {
                sortie.push("<pre class='chat-code'><code>" + codes[code[1]] + "</code></pre>");
                i++;
                continue;
            }

            // Tableau markdown
            if (/^\s*\|.*\|\s*$/.test(ligne)) {
                var bloc = [];
                while (i < lignes.length && /^\s*\|.*\|\s*$/.test(lignes[i])) {
                    bloc.push(lignes[i]);
                    i++;
                }
                sortie.push(ConstruireTableau(bloc));
                continue;
            }

            // Titre (## Titre)
            var titre = ligne.match(/^\s*#{1,6}\s+(.*)$/);
            if (titre) {
                sortie.push("<div class='chat-h'>" + EnLigne(titre[1]) + "</div>");
                i++;
                continue;
            }

            // Liste à puces ou numérotée
            if (/^\s*([-*•]|\d+\.)\s+/.test(ligne)) {
                var numerotee = /^\s*\d+\.\s+/.test(ligne);
                var modele = numerotee ? /^\s*\d+\.\s+(.*)$/ : /^\s*[-*•]\s+(.*)$/;
                var items = [];

                while (i < lignes.length && modele.test(lignes[i])) {
                    items.push("<li>" + EnLigne(lignes[i].match(modele)[1]) + "</li>");
                    i++;
                }

                var balise = numerotee ? "ol" : "ul";
                sortie.push("<" + balise + " class='chat-list'>" + items.join("") + "</" + balise + ">");
                continue;
            }

            // Ligne vide
            if (/^\s*$/.test(ligne)) {
                sortie.push("<div class='chat-gap'></div>");
                i++;
                continue;
            }

            // Paragraphe normal
            var paragraphe = [];
            while (i < lignes.length
                && !/^\s*$/.test(lignes[i])
                && !/^\s*\|/.test(lignes[i])
                && !/^\s*#{1,6}\s/.test(lignes[i])
                && !/^\s*([-*•]|\d+\.)\s+/.test(lignes[i])
                && !/^\s*@@CODE\d+@@\s*$/.test(lignes[i])) {
                paragraphe.push(EnLigne(lignes[i]));
                i++;
            }
            sortie.push("<p>" + paragraphe.join("<br>") + "</p>");
        }

        return sortie.join("");
    }

    // Un tableau markdown devient un vrai <table> HTML
    function ConstruireTableau(lignes) {
        var html = "<div class='chat-table-wrap'><table class='chat-table'>";
        var entete = true;

        for (var i = 0; i < lignes.length; i++) {
            var ligne = lignes[i].trim();

            // La ligne |---|---| sépare l'en-tête du contenu : on l'ignore
            if (/^\|[\s:|-]+\|$/.test(ligne)) {
                continue;
            }

            var cellules = ligne.replace(/^\|/, "").replace(/\|$/, "").split("|");
            var balise = entete ? "th" : "td";

            html += "<tr>";
            for (var j = 0; j < cellules.length; j++) {
                html += "<" + balise + ">" + EnLigne(cellules[j].trim()) + "</" + balise + ">";
            }
            html += "</tr>";

            entete = false;
        }

        return html + "</table></div>";
    }

    // Gras, italique, code et barré à l'intérieur d'une ligne
    function EnLigne(texte) {
        texte = texte.replace(/`([^`]+)`/g, "<code class='chat-inline-code'>$1</code>");
        texte = texte.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");
        texte = texte.replace(/~~([^~]+)~~/g, "<del>$1</del>");
        texte = texte.replace(/(^|[^*])\*([^*\n]+)\*/g, "$1<em>$2</em>");
        return texte;
    }

    // ---------------------------------------------------------------
    // Suggestions cliquables (elles interrogent la base de données)
    // ---------------------------------------------------------------
    $("#chatQuick").on("click", ".chat-chip", function () {
        $("#chatInput").val($(this).data("question"));
        $("#chatForm").submit();
    });

    // ---------------------------------------------------------------
    // Message de bienvenue (ou reprise de la conversation)
    // ---------------------------------------------------------------
    if (historique.length > 0) {
        historique.forEach(function (message) {
            AfficherMessage(message.content, message.role === "user" ? "user" : "bot");
        });
        $("#chatQuick").addClass("is-hidden");
    } else {
        AfficherMessage(MessageAccueil, "bot");
    }
});
