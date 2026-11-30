using GestionDesArticles.Models;
using GestionDesArticles.Models.Repositories;
using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace GestionDesArticles.Models.Help
{
    /// <summary>
    /// Panier rattaché à la session de l'utilisateur (et non plus partagé
    /// entre tous les visiteurs comme l'ancienne instance statique).
    /// </summary>
    public interface ICartService
    {
        IList<Item> GetItems();
        int GetCount();
        float GetSubTotal();
        int GetQuantity(int productId);

        /// <summary>Ajoute 1 unité si le stock le permet. Retourne false si impossible.</summary>
        bool Add(int productId);

        /// <summary>Incrémente si le stock le permet. Retourne false si plafond atteint.</summary>
        bool Plus(int productId);

        /// <summary>Décrémente, et retire l'article si la quantité tombe à 0.</summary>
        void Minus(int productId);

        void Remove(int productId);
        void Clear();
    }

    public class CartService : ICartService
    {
        private const string SessionKey = "GdaCart";

        private readonly IProductRepository products;
        private readonly ISession? session;

        public CartService(IProductRepository products, IHttpContextAccessor accessor)
        {
            this.products = products;
            this.session = accessor.HttpContext?.Session;
        }

        // -----------------------------------------------------------
        // Persistance : dictionnaire productId -> quantité, en session
        // -----------------------------------------------------------
        private Dictionary<int, int> Load()
        {
            string? raw = session?.GetString(SessionKey);

            if (string.IsNullOrWhiteSpace(raw))
            {
                return new Dictionary<int, int>();
            }

            try
            {
                return JsonSerializer.Deserialize<Dictionary<int, int>>(raw)
                       ?? new Dictionary<int, int>();
            }
            catch (JsonException)
            {
                return new Dictionary<int, int>();
            }
        }

        private void Save(Dictionary<int, int> cart)
        {
            session?.SetString(SessionKey, JsonSerializer.Serialize(cart));
        }

        // -----------------------------------------------------------
        // Lecture
        // -----------------------------------------------------------
        public IList<Item> GetItems()
        {
            var cart = Load();
            var items = new List<Item>();

            foreach (var pair in cart.OrderBy(c => c.Key))
            {
                Product? product = products.GetById(pair.Key);

                if (product == null || pair.Value <= 0)
                {
                    continue;
                }

                items.Add(new Item(product) { quantite = pair.Value });
            }

            return items;
        }

        public int GetCount()
        {
            return Load().Where(c => c.Value > 0).Sum(c => c.Value);
        }

        public float GetSubTotal()
        {
            float total = 0;

            foreach (Item item in GetItems())
            {
                total += item.TotalPrice;
            }

            return total;
        }

        public int GetQuantity(int productId)
        {
            var cart = Load();
            return cart.TryGetValue(productId, out int qty) ? qty : 0;
        }

        // -----------------------------------------------------------
        // Modification
        // -----------------------------------------------------------
        public bool Add(int productId)
        {
            return Plus(productId);
        }

        public bool Plus(int productId)
        {
            Product? product = products.GetById(productId);

            if (product == null || product.QteStock <= 0)
            {
                return false;
            }

            var cart = Load();
            int actuelle = cart.TryGetValue(productId, out int qty) ? qty : 0;

            // On ne dépasse jamais le stock disponible
            if (actuelle + 1 > product.QteStock)
            {
                return false;
            }

            cart[productId] = actuelle + 1;
            Save(cart);
            return true;
        }

        public void Minus(int productId)
        {
            var cart = Load();

            if (!cart.TryGetValue(productId, out int qty))
            {
                return;
            }

            qty--;

            if (qty <= 0)
            {
                cart.Remove(productId);
            }
            else
            {
                cart[productId] = qty;
            }

            Save(cart);
        }

        public void Remove(int productId)
        {
            var cart = Load();
            cart.Remove(productId);
            Save(cart);
        }

        public void Clear()
        {
            Save(new Dictionary<int, int>());
        }
    }
}
