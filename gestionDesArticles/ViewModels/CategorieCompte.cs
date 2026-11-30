namespace GestionDesArticles.ViewModels
{
    // Une catégorie et le nombre d'articles qu'elle contient
    public class CategorieCompte
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public int NbArticles { get; set; }
    }
}
