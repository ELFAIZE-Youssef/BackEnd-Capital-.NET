using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Fournisseur.Data;
using Fournisseur.Models;
using System.Text.Json;

namespace Fournisseur.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VendorController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VendorController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/vendor
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Vendor>>> GetVendors()
        {
            return await _context.Vendors.ToListAsync();
        }

        // GET: api/vendor/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Vendor>> GetVendor(int id)
        {
            var vendor = await _context.Vendors.FindAsync(id);
            if (vendor == null)
                return NotFound();

            return vendor;
        }

        // POST: api/vendor
        [HttpPost]
        public async Task<ActionResult<Vendor>> PostVendor([FromBody] Vendor vendor)
        {
            _context.Vendors.Add(vendor);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetVendor), new { id = vendor.Id }, vendor);
        }

        // PUT: api/vendor/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutVendor(int id, [FromBody] Vendor updatedVendor)
        {
            if (id != updatedVendor.Id)
                return BadRequest();

            var existingVendor = await _context.Vendors.FindAsync(id);
            if (existingVendor == null)
                return NotFound();

            // Met à jour les champs (ici seulement DonneesJson)
            existingVendor.DonneesJson = updatedVendor.DonneesJson;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/vendor/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVendor(int id)
        {
            var vendor = await _context.Vendors.FindAsync(id);
            if (vendor == null)
                return NotFound();

            _context.Vendors.Remove(vendor);
            await _context.SaveChangesAsync();

            return NoContent();
        }
        
    }
}
