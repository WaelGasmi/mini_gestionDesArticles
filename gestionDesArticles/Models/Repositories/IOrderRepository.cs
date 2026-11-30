using GestionDesArticles.Models;

namespace GestionDesArticles.Models.Repositories
{
    public interface IOrderRepository
    {
        Order GetById(int Id);
        IList<Order> GetAll();
        IList<Order> GetByUserId(string userId);
        void Add(Order o);
    }
}