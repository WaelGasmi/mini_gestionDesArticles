using System.ComponentModel.DataAnnotations;

namespace GestionDesArticles.Models
{
    // Ce que le navigateur envoie au contrôleur Chat
    public class ChatRequest
    {
        // Le message tapé par le visiteur
        [Required]
        public string Message { get; set; }

        // Les messages déjà échangés, pour garder le fil de la conversation
        public List<ChatMessage> History { get; set; } = new List<ChatMessage>();
    }
}
