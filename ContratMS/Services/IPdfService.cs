namespace ContratMS.Services
{
    public interface IPdfService
    {
        byte[] GenererPdf(string html);
    }
}
