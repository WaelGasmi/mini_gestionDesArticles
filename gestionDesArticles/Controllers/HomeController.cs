using System.Diagnostics;
using GestionDesArticles.Models;
using GestionDesArticles.Models.Help;
using GestionDesArticles.Models.Repositories;
using GestionDesArticles.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace GestionDesArticles.Controllers
{
    public class HomeController : Controller
    {
        readonly IProductRepository Products;
        readonly ICategorieRepository Categories;
        readonly ICartService Cart;

        public HomeController(IProductRepository products, ICategorieRepository categories, ICartService cart)
        {
            Products = products;
            Categories = categories;
            Cart = cart;
        }

        public IActionResult Index()
        {
            // Les cellules de la page d'accueil sont alimentées par la base de données
            var produits = Products.GetAll();
            var categories = Categories.GetAll();

            ViewBag.Produits = produits.OrderByDescending(p => p.ProductId).Take(3).ToList();
            ViewBag.Categories = categories
                .Select(c => new CategorieCompte
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    NbArticles = produits.Count(p => p.CategoryId == c.CategoryId)
                })
                .ToList();
            ViewBag.NbArticles = produits.Count;
            ViewBag.NbCategories = categories.Count;
            ViewBag.EnStock = produits.Count(p => p.QteStock > 0);
            ViewBag.TotalStock = produits.Sum(p => p.QteStock);

            // Le panier du visiteur
            var panier = Cart.GetItems();
            ViewBag.PanierArticles = Cart.GetCount();
            ViewBag.PanierTotal = Cart.GetSubTotal();

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
