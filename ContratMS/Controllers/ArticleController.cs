using ContratMS.Data;
using ContratMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContratMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ArticleController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ArticleController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/article
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Article>>> GetAll()
        {
            return await _context.Articles
                .OrderBy(a => a.Ordre)
                .ToListAsync();
        }

        // GET: api/article/type/{type}
        [HttpGet("type/{type}")]
        public async Task<ActionResult<IEnumerable<Article>>> GetByType(string type)
        {
            var norm = NormalizeType(type);
            return await _context.Articles
                .Where(a => a.Type == norm)
                .OrderBy(a => a.Ordre)
                .ToListAsync();
        }

        // Raccourcis conservés
        // GET: api/article/client
        [HttpGet("client")]
        public Task<ActionResult<IEnumerable<Article>>> GetClientArticles()
            => GetByType("client");

        // GET: api/article/fournisseur
        [HttpGet("fournisseur")]
        public Task<ActionResult<IEnumerable<Article>>> GetFournisseurArticles()
            => GetByType("fournisseur");

        // GET: api/article/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Article>> GetById(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null) return NotFound();
            return article;
        }

        // POST: api/article
        [HttpPost]
        public async Task<ActionResult<Article>> Create(Article article)
        {
            // Normaliser Type pour cohérence et pour profiter de l'index (Type, Ordre)
            article.Type = NormalizeType(article.Type);

            // Vérif applicative d'unicité (Type, Ordre)
            var exists = await _context.Articles
                .AnyAsync(a => a.Type == article.Type && a.Ordre == article.Ordre);

            if (exists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Ordre déjà utilisé pour ce type",
                    Detail = $"Un article de type '{article.Type}' avec l'ordre {article.Ordre} existe déjà.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            _context.Articles.Add(article);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Filet de sécurité si la contrainte unique DB déclenche (course/concurrence)
                return Conflict(new ProblemDetails
                {
                    Title = "Contrainte d'unicité violée",
                    Detail = $"Le couple (Type='{article.Type}', Ordre={article.Ordre}) doit être unique.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            return CreatedAtAction(nameof(GetById), new { id = article.Id }, article);
        }

        // PUT: api/article/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, Article input)
        {
            if (id != input.Id) return BadRequest();

            var article = await _context.Articles.FindAsync(id);
            if (article == null) return NotFound();

            // Normalisation + mapping des champs modifiables
            article.Type = NormalizeType(input.Type);
            article.Ordre = input.Ordre;
            // TODO: mapper ici les autres propriétés modifiables si nécessaire

            // Vérif applicative d'unicité en excluant l'entité courante
            var exists = await _context.Articles
                .AnyAsync(a => a.Id != id && a.Type == article.Type && a.Ordre == article.Ordre);

            if (exists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Ordre déjà utilisé pour ce type",
                    Detail = $"Un autre article de type '{article.Type}' a déjà l'ordre {article.Ordre}.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Contrainte d'unicité violée",
                    Detail = $"Le couple (Type='{article.Type}', Ordre={article.Ordre}) doit être unique.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            return NoContent();
        }

        // DELETE: api/article/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null) return NotFound();

            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private static string NormalizeType(string? type)
            => string.IsNullOrWhiteSpace(type)
                ? string.Empty
                : type.Trim().ToLowerInvariant();
    }
}