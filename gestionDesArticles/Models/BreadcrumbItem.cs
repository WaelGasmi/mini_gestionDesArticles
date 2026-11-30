namespace GestionDesArticles.Models
{
    // Un élément du fil d'Ariane (ex : Accueil / Articles / Jump Rope)
    public class BreadcrumbItem
    {
        public string Label { get; set; } = "";
        public string? Url { get; set; }

        public BreadcrumbItem()
        {
        }

        public BreadcrumbItem(string label, string? url = null)
        {
            Label = label;
            Url = url;
        }
    }
}
