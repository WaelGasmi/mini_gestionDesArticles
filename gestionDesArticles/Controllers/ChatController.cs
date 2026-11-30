using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GestionDesArticles.Models;
using GestionDesArticles.Models.Help;
using GestionDesArticles.Models.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace GestionDesArticles.Controllers
{
    public class ChatController : Controller
    {
        readonly HttpClient httpClient;
        readonly IConfiguration Configuration;
        readonly IProductRepository Products;
        readonly ICategorieRepository Categories;
        readonly ICartService Cart;

        public ChatController(
            HttpClient httpClient,
            IConfiguration configuration,
            IProductRepository products,
            ICategorieRepository categories,
            ICartService cart)
        {
            this.httpClient = httpClient;
            Configuration = configuration;
            Products = products;
            Categories = categories;
            Cart = cart;
        }

        // POST: /Chat/Send
        [HttpPost]
        public async Task<IActionResult> Send([FromBody] ChatRequest request)
        {
            // 1. Questions courantes : on répond directement avec les données de la base
            //    (plus rapide et toujours exact : aucune invention possible)
            string reponseDirecte = ReponseDirecte(request.Message);

            if (reponseDirecte != null)
            {
                return Json(new { success = true, reply = reponseDirecte });
            }

            // 2. On lit la configuration du chatbot.
            //    La variable d'environnement GROQ_API_KEY est préférée : elle n'est pas
            //    stockée dans le dépôt et évite de publier une vraie clé.
            string? apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey = Configuration["Chatbot:ApiKey"];
            }
            string model = Configuration["Chatbot:Model"];
            string baseUrl = Configuration["Chatbot:BaseUrl"];
            string systemPrompt = Configuration["Chatbot:SystemPrompt"];

            // 3. Sans clé valide, on répond depuis la base sans appeler Groq
            //    (plus de message "401 - clé refusée" pendant la démo).
            if (!EstUneCleGroqValide(apiKey))
            {
                return Json(new { success = true, reply = ReponseSansApi(request.Message) });
            }

            // 4. On prépare les messages à envoyer à Groq
            var messages = new List<Dictionary<string, string>>();

            // Le message système : le rôle du chatbot + le catalogue lu dans la base
            messages.Add(new Dictionary<string, string>
            {
                { "role", "system" },
                { "content", systemPrompt + "\n\n" + ConstruireContexte(request.Message) }
            });

            // L'historique de la conversation, pour qu'il se souvienne
            if (request.History != null)
            {
                foreach (var message in request.History)
                {
                    messages.Add(new Dictionary<string, string>
                    {
                        { "role", message.Role },
                        { "content", message.Content }
                    });
                }
            }

            // Le message courant du visiteur
            messages.Add(new Dictionary<string, string>
            {
                { "role", "user" },
                { "content", request.Message }
            });

            // 5. On appelle l'API Groq (format compatible OpenAI)
            var payload = new
            {
                model = model,
                messages = messages,
                stream = false
            };

            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var reponse = await httpClient.PostAsJsonAsync(baseUrl + "/chat/completions", payload);
            var contenu = await reponse.Content.ReadAsStringAsync();

            // 6. Si l'API renvoie une erreur, on l'affiche dans le chat
            if (!reponse.IsSuccessStatusCode)
            {
                return Json(new
                {
                    success = false,
                    reply = "Erreur de l'API chatbot (code " + (int)reponse.StatusCode + "). " + GetErreur((int)reponse.StatusCode, model)
                });
            }

            // 7. On lit la réponse de Groq : choices[0].message.content
            string texte = "";
            try
            {
                using var document = JsonDocument.Parse(contenu);
                texte = document.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();
            }
            catch (Exception e)
            {
                return Json(new { success = false, reply = "Réponse illisible du chatbot." });
            }

            return Json(new { success = true, reply = texte });
        }

        // ---------------------------------------------------------------
        //  Questions courantes : réponse immédiate avec les données de la base
        // ---------------------------------------------------------------
        string ReponseDirecte(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return null;
            }

            string q = Normaliser(question);
            var produits = Products.GetAll();
            var categories = Categories.GetAll();

            // 1) Le panier du visiteur
            if (Contient(q, "panier", "combien jai", "combien jai dans", "jachete", "total de ma commande"))
            {
                var items = Cart.GetItems();

                if (items.Count == 0)
                {
                    return "Votre panier est vide pour le moment. Ajoutez un article depuis le catalogue et je vous dirai le total.";
                }

                var lignes = items.Select(i =>
                    $"- **{i.Prod.Name}** : {i.quantite} × {Prix(i.Prod.Price)} = **{Prix(i.TotalPrice)}**");

                return "**Votre panier**\n\n"
                    + string.Join("\n", lignes)
                    + $"\n\n**Total à payer : {Prix(Cart.GetSubTotal())}**";
            }

            // 2) Le catalogue complet
            if (Contient(q, "catalogue", "liste des articles", "liste des produits", "quels articles",
                          "quels produits", "quel article avez", "articles vous avez", "produits vous avez",
                          "combien darticles", "combien de produits", "tout le catalogue"))
            {
                if (produits.Count == 0)
                {
                    return "Le catalogue est vide pour le moment.";
                }

                var lignes = produits.Select(p =>
                    $"- **{p.Name}** — {Prix(p.Price)} — stock : {p.QteStock} — catégorie : {p.Category?.CategoryName ?? "-"}");

                return $"**Le catalogue ({produits.Count} article(s))**\n\n"
                    + string.Join("\n", lignes)
                    + "\n\nVous voulez le détail d'un article ?";
            }

            // 3) Les catégories
            if (Contient(q, "categorie", "categories", "type darticle", "types darticles"))
            {
                if (categories.Count == 0)
                {
                    return "Il n'y a pas encore de catégorie dans la boutique.";
                }

                var lignes = categories.Select(c =>
                    $"- **{c.CategoryName}** : {produits.Count(p => p.CategoryId == c.CategoryId)} article(s)");

                return "**Catégories de la boutique**\n\n" + string.Join("\n", lignes);
            }

            // 4) Le prix ou le stock d'un article dont le visiteur cite le nom
            var article = TrouverArticle(question, produits);

            if (article != null)
            {
                if (Contient(q, "stock", "rupture", "disponible", "disponibilite", "reste", "epuise", "quantite"))
                {
                    return $"**{article.Name}**\n\n"
                        + $"- Prix : {Prix(article.Price)}\n"
                        + $"- Stock : {article.QteStock} unité(s)\n"
                        + $"- Catégorie : {article.Category?.CategoryName ?? "-"}";
                }

                if (Contient(q, "prix", "combien", "coute", "cout", "tarif", "prix de"))
                {
                    string stock = article.QteStock > 0
                        ? $"Il reste {article.QteStock} unité(s) en stock."
                        : "Cet article est en rupture de stock.";

                    return $"**{article.Name}** est à **{Prix(article.Price)}**.\n\n{stock}";
                }

                return $"**{article.Name}**\n\n"
                    + $"- Prix : {Prix(article.Price)}\n"
                    + $"- Stock : {article.QteStock} unité(s)\n"
                    + $"- Catégorie : {article.Category?.CategoryName ?? "-"}";
            }

            // 5) Les articles en rupture de stock
            if (Contient(q, "rupture", "epuise", "epuises", "indisponible", "reste"))
            {
                var ruptures = produits.Where(p => p.QteStock <= 0).ToList();

                if (ruptures.Count == 0)
                {
                    return "Tous les articles du catalogue sont disponibles en stock.";
                }

                var lignes = ruptures.Select(p => $"- **{p.Name}** ({p.Category?.CategoryName ?? "-"})");

                return "**Articles en rupture de stock**\n\n" + string.Join("\n", lignes);
            }

            return null;
        }

        // ---------------------------------------------------------------
        //  Le catalogue est envoyé au modèle pour qu'il réponde avec les vraies données
        // ---------------------------------------------------------------
        string ConstruireContexte(string question)
        {
            var produits = Products.GetAll();
            var categories = Categories.GetAll();
            var texte = new StringBuilder();

            // Les articles qui correspondent le mieux à la question en premier
            var article = TrouverArticle(question, produits);
            var ordonnes = produits
                .OrderByDescending(p => article != null && p.ProductId == article.ProductId ? 1 : 0)
                .ThenBy(p => p.Name)
                .Take(20)
                .ToList();

            texte.AppendLine("=== DONNÉES DE LA BASE DE DONNÉES (source de vérité) ===");
            texte.AppendLine($"Nombre total d'articles : {produits.Count}");
            texte.AppendLine("Catégories : "
                + string.Join(", ", categories.Select(c =>
                    $"{c.CategoryName} ({produits.Count(p => p.CategoryId == c.CategoryId)} article(s))")));
            texte.AppendLine();
            texte.AppendLine("Articles :");

            foreach (var p in ordonnes)
            {
                texte.AppendLine($"- {p.Name} | prix : {Prix(p.Price)} | stock : {p.QteStock} | catégorie : {p.Category?.CategoryName ?? "-"}");
            }

            texte.AppendLine();
            texte.AppendLine("Règles : utilise uniquement ces données pour les prix, le stock et les catégories. "
                + "Si l'information demandée n'y figure pas, dis-le clairement. "
                + "Écris les prix comme 9,990 TND. Réponds en français, de façon courte et claire.");

            return texte.ToString();
        }

        // L'article dont le nom est cité dans la question (le meilleur correspondance)
        Product TrouverArticle(string question, IList<Product> produits)
        {
            if (string.IsNullOrWhiteSpace(question) || produits.Count == 0)
            {
                return null;
            }

            string q = Normaliser(question);
            var mots = q.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(m => m.Length >= 3 && !MotsGeneriques.Contains(m))
                .ToList();

            Product meilleur = null;
            int meilleurScore = 0;

            foreach (var p in produits)
            {
                string nom = Normaliser(p.Name);
                string categorie = Normaliser(p.Category?.CategoryName ?? "");

                int score = mots.Count(m => nom.Contains(m)) * 2
                         + mots.Count(m => categorie.Contains(m));

                if (score > meilleurScore)
                {
                    meilleurScore = score;
                    meilleur = p;
                }
            }

            return meilleurScore > 0 ? meilleur : null;
        }

        // Les mots trop vagues pour retrouver un article
        static readonly string[] MotsGeneriques = new[]
        {
            "prix", "stock", "article", "articles", "produit", "produits", "combien", "coute",
            "cout", "disponible", "disponibilite", "rupture", "categorie", "categories", "panier",
            "avez", "vous", "est", "quelle", "quel", "quelles", "quels", "dans", "pour", "avec",
            "achat", "acheter", "commande", "total", "liste", "catalogue", "y", "il"
        };

        // Un prix formaté comme sur le site : 9,990 TND
        static string Prix(float montant)
        {
            return montant.ToString("N3", CultureInfo.GetCultureInfo("fr-FR")) + " TND";
        }

        // Met la question en minuscules, sans accents, pour pouvoir la comparer
        static string Normaliser(string texte)
        {
            string resultat = texte.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();

            foreach (char c in resultat)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        // Vrai si la question contient au moins un des mots cherchés
        static bool Contient(string question, params string[] mots)
        {
            foreach (string mot in mots)
            {
                if (question.Contains(mot))
                {
                    return true;
                }
            }

            return false;
        }

        // Une clé Groq commence par "gsk_". Les placeholders sont ignorés pour
        // éviter d'appeler l'API avec une clé invalide (erreur 401).
        static bool EstUneCleGroqValide(string? apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey)) return false;

            string cle = apiKey.Trim();
            return cle.StartsWith("gsk_", StringComparison.OrdinalIgnoreCase) && cle.Length > 20;
        }

        // Réponse quand aucune clé API n'est disponible : on utilise seulement
        // les données de la base, sans appel réseau.
        string ReponseSansApi(string question)
        {
            string q = Normaliser(question ?? "");

            if (Contient(q, "bonjour", "salut", "hello", "coucou", "aide", "aider",
                            "que peux", "que pouvez", "comment ca marche"))
            {
                return "Bonjour ! Je suis l'assistant de la boutique **GestionDesArticles**. "
                     + "Je peux vous aider à trouver un article, connaître son prix et son stock, "
                     + "lister les catégories ou calculer le total de votre panier.\n\n"
                     + "Essayez : « Quel est le prix de ... ? », « Quelles sont vos catégories ? » "
                     + "ou « Qu'y a-t-il dans mon panier ? ».";
            }

            var produits = Products.GetAll();
            var categories = Categories.GetAll();

            var noms = categories.Take(8).Select(c => c.CategoryName).ToList();
            var lignes = produits.OrderBy(p => p.Name).Take(5)
                .Select(p => $"- **{p.Name}** — {Prix(p.Price)} — stock : {p.QteStock}").ToList();

            string texte = "Je réponds à partir du catalogue de la boutique (mode local).\n\n";
            if (noms.Count > 0) texte += "**Catégories** : " + string.Join(", ", noms) + "\n\n";
            if (lignes.Count > 0) texte += "**Quelques articles**\n" + string.Join("\n", lignes) + "\n\n";
            texte += "Dites-moi le nom d'un article pour son prix et son stock, ou demandez "
                   + "« le catalogue », « les catégories », « le stock » ou « mon panier ».";

            return texte;
        }

        // Un message d'erreur lisible selon le code renvoyé par Groq
        string GetErreur(int code, string model)
        {
            if (code == 401)
            {
                return "Clé API refusée. Vérifiez \"ApiKey\" dans appsettings.json.";
            }
            if (code == 404)
            {
                return "Modèle \"" + model + "\" introuvable. Changez \"Model\" dans appsettings.json.";
            }
            if (code == 429)
            {
                return "Quota Groq épuisé. Réessayez plus tard.";
            }
            return "Réessayez plus tard.";
        }
    }
}
