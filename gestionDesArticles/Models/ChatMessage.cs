namespace GestionDesArticles.Models
{
    // Un message de la conversation : role "user" (le visiteur) ou "assistant" (le chatbot)
    public class ChatMessage
    {
        public string Role { get; set; }
        public string Content { get; set; }
    }
}
