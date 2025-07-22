using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClientMS.Data;
using ClientMS.Models;
using System.Text.Json;

namespace ClientMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClientController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClientController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Client>>> GetClients()
        {
            return await _context.Clients.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Client>> GetClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null) return NotFound();
            return client;
        }

        [HttpPost]
        public async Task<ActionResult<Client>> PostClient([FromBody] Client client)
        {
            _context.Clients.Add(client);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetClient), new { id = client.Id }, client);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutClient(int id, [FromBody] Client updated)
        {
            if (id != updated.Id) return BadRequest();
            var existing = await _context.Clients.FindAsync(id);
            if (existing == null) return NotFound();

            existing.DonneesJson = updated.DonneesJson;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteClient(int id)
        {
            var client = await _context.Clients.FindAsync(id);
            if (client == null) return NotFound();

            _context.Clients.Remove(client);
            await _context.SaveChangesAsync();
            return NoContent();
        }
        [HttpGet("search")]
        public async Task<IActionResult> SearchVendors()
        {
            var result = new List<object>();

            using (var connection = _context.Database.GetDbConnection())
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                SELECT 
                    Id, 
                    JSON_VALUE(DonneesJson, '$.Denomination') AS Denomination
                FROM dbo.Clients";

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Denomination = reader["Denomination"]?.ToString()
                            });
                        }
                    }
                }
            }

            return Ok(result);
        }
    }
}
