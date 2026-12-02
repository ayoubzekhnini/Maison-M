namespace Core.Entities
{
    // Mesure d'audience ANONYME : uniquement des compteurs. Aucune adresse IP, aucun cookie,
    // aucun identifiant durable n'est enregistré.

    /// <summary>Visiteurs uniques et pages vues d'une journée.</summary>
    public class DailyStat
    {
        public DateOnly Date { get; set; }
        public int Visitors { get; set; }
        public int PageViews { get; set; }
    }

    /// <summary>Nombre d'ouvertures de la fiche d'un produit sur une journée.</summary>
    public class ProductDailyView
    {
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public DateOnly Date { get; set; }
        public int Views { get; set; }
    }

    /// <summary>
    /// Empreinte irréversible d'un visiteur du jour (HMAC avec un sel quotidien), pour ne le compter
    /// qu'une fois. Supprimée dès un jour suivant, comme le sel : elle ne permet aucun suivi.
    /// </summary>
    public class VisitorHash
    {
        public DateOnly Date { get; set; }
        public string Hash { get; set; } = string.Empty;
    }

    public class DailySalt
    {
        public DateOnly Date { get; set; }
        public byte[] Salt { get; set; } = [];
    }
}
