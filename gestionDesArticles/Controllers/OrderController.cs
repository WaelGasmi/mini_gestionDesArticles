using GestionDesArticles.Models.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GestionDesArticles.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        readonly IOrderRepository orders;
        readonly UserManager<IdentityUser> users;

        public OrderController(IOrderRepository orders, UserManager<IdentityUser> users)
        {
            this.orders = orders;
            this.users = users;
        }

        // GET: /Order — les commandes de l'utilisateur connecté
        public async Task<IActionResult> Index()
        {
            var user = await users.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            var liste = orders.GetByUserId(user.Id);
            return View(liste);
        }

        // GET: /Order/Details/5
        public IActionResult Details(int id)
        {
            var order = orders.GetById(id);

            if (order == null)
            {
                return NotFound();
            }

            string? userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (order.UserId != userId && !User.IsInRole("Admin"))
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
