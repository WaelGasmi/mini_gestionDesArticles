using GestionDesArticles.Models;
using GestionDesArticles.Models.Help;
using GestionDesArticles.Models.Repositories;
using GestionDesArticles.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GestionDesArticles.Controllers
{
    public class PanierController : Controller
    {
        readonly IProductRepository productRepository;
        readonly IOrderRepository orderRepository;
        readonly ICartService cart;
        private readonly UserManager<IdentityUser> userManager;

        public PanierController(IProductRepository productRepository,
                                IOrderRepository orderRepository,
                                ICartService cart,
                                UserManager<IdentityUser> userManager)
        {
            this.productRepository = productRepository;
            this.orderRepository = orderRepository;
            this.cart = cart;
            this.userManager = userManager;
        }

        public ActionResult Index()
        {
            ViewBag.Liste = cart.GetItems();
            ViewBag.total = cart.GetSubTotal();
            return View();
        }

        // Partiel rafraîchi en AJAX dans le menu du header
        public IActionResult MiniCart()
        {
            return PartialView("_MiniCart");
        }

        // Ajout depuis la fiche ou la carte produit (navigation normale)
        public ActionResult AddProduct(int id)
        {
            Product? product = productRepository.GetById(id);

            if (product == null)
            {
                return NotFound();
            }

            if (!cart.Add(id))
            {
                TempData["ErrorMessage"] = product.QteStock <= 0
                    ? $"« {product.Name} » est en rupture de stock."
                    : $"Le stock de « {product.Name} » est insuffisant.";
            }
            else
            {
                TempData["SuccessMessage"] = $"« {product.Name} » a été ajouté au panier.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Ajout en AJAX depuis les cartes produits
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddProductAjax(int id)
        {
            Product? product = productRepository.GetById(id);

            if (product == null)
            {
                return Json(new { success = false, message = "Article introuvable." });
            }

            if (product.QteStock <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = $"« {product.Name} » est en rupture de stock.",
                    count = cart.GetCount(),
                    total = cart.GetSubTotal()
                });
            }

            if (!cart.Add(id))
            {
                return Json(new
                {
                    success = false,
                    message = $"Stock insuffisant (maximum {product.QteStock} unité(s)).",
                    count = cart.GetCount(),
                    total = cart.GetSubTotal()
                });
            }

            return Json(new
            {
                success = true,
                message = $"« {product.Name} » ajouté au panier.",
                count = cart.GetCount(),
                total = cart.GetSubTotal()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PlusProduct(int id)
        {
            bool ajouté = cart.Plus(id);

            var article = cart.GetItems().FirstOrDefault(a => a.Prod.ProductId == id);

            if (article == null)
            {
                return Json(new { ct = 0, count = cart.GetCount(), total = cart.GetSubTotal() });
            }

            return Json(new
            {
                ct = 1,
                Total = cart.GetSubTotal(),
                Quatite = article.quantite,
                TotalRow = article.TotalPrice,
                Count = cart.GetCount(),
                total = cart.GetSubTotal(),
                count = cart.GetCount(),
                maxReached = !ajouté
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MinusProduct(int id)
        {
            cart.Minus(id);

            var article = cart.GetItems().FirstOrDefault(a => a.Prod.ProductId == id);

            if (article == null)
            {
                return Json(new
                {
                    ct = 0,
                    Total = cart.GetSubTotal(),
                    total = cart.GetSubTotal(),
                    count = cart.GetCount(),
                    Count = cart.GetCount()
                });
            }

            return Json(new
            {
                ct = 1,
                Total = cart.GetSubTotal(),
                Quatite = article.quantite,
                TotalRow = article.TotalPrice,
                total = cart.GetSubTotal(),
                count = cart.GetCount(),
                Count = cart.GetCount()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveProduct(int id)
        {
            cart.Remove(id);

            return Json(new
            {
                Total = cart.GetSubTotal(),
                total = cart.GetSubTotal(),
                count = cart.GetCount(),
                Count = cart.GetCount()
            });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Request.Path });
            }

            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Request.Path });
            }

            var cartItems = cart.GetItems().ToList();
            var totalAmount = cart.GetSubTotal();

            var viewModel = new OrderViewModel
            {
                CartItems = cartItems.Select(item => new CartItemViewModel
                {
                    ProductName = item.Prod.Name,
                    Quantity = item.quantite,
                    Price = item.Prod.Price
                }).ToList(),
                TotalAmount = totalAmount
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(OrderViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = userManager.GetUserAsync(User).Result;
                if (user == null)
                {
                    TempData["ErrorMessage"] = "Utilisateur non authentifié.";
                    return RedirectToAction("Login", "Account", new { returnUrl = Request.Path });
                }

                var cartItems = cart.GetItems().ToList();
                model.CartItems = cartItems.Select(item => new CartItemViewModel
                {
                    ProductName = item.Prod.Name,
                    Quantity = item.quantite,
                    Price = item.Prod.Price
                }).ToList();
                model.TotalAmount = cart.GetSubTotal();

                var order = new Order
                {
                    CustomerName = user.UserName,
                    Email = user.Email,
                    Address = model.Address,
                    TotalAmount = model.TotalAmount,
                    OrderDate = DateTime.Now,
                    UserId = user.Id,
                    Items = model.CartItems.Select(item => new OrderItem
                    {
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        Price = item.Price
                    }).ToList()
                };

                orderRepository.Add(order);
                cart.Clear();

                TempData["SuccessMessage"] = "Votre commande a été passée avec succès.";
                return RedirectToAction("Confirmation", new { orderId = order.Id });
            }

            TempData["ErrorMessage"] = "Une erreur est survenue. Veuillez vérifier les informations.";
            return View(model);
        }

        public IActionResult Confirmation(int orderId)
        {
            var order = orderRepository.GetById(orderId);
            return View(order);
        }
    }
}
