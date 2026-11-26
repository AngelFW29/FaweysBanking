namespace FaweysBankingApp.Core.Domain.Common
{
    public class BasicEntity<Tkey>
    {
        public Tkey Id { get; set; } = default!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
