namespace FacturationMS.Data
{
    // Utilisé pour récupérer le ClientId via un SELECT ... JOIN ... FIRST/TOP(1)
    // Mappé en Keyless dans OnModelCreating (ToView(null))
    public sealed class ClientIdLookup
    {
        public int ClientId { get; set; }
    }
}
