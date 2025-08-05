using ContratMS.Models;

namespace ContratMS.Services
{
    public interface IContratGenerator
    {
        string GenererContrat(
            List<Article> articles,
            ContratData data,
            InfosSociete clientInfos,
            InfosSociete? fournisseurInfos // Nullable car parfois sans fournisseur
        );
    }
}
