using CraMicroService.Migrations;
using FacturationMS.DTOs;
using FacturationMS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

[ApiController]
[Route("api/factures")]
public class FactureController : ControllerBase
{
    private readonly IFacturationService _svc;

    private readonly IConfiguration _configuration;

    public FactureController(IConfiguration configuration, IFacturationService svc)
    {
        _svc = svc;
        _configuration = configuration;
    }

    [HttpGet("unpaid-overdue")]
    public async Task<IActionResult> GetUnpaid()
    {
        const string sql = @"
        SELECT
            EstSigner,
            c.id AS craId,
            c.Mois AS [DateDebut],
            DATEADD(DAY, c.NombreJours - 1, c.Mois) AS [DateFin],
            CONCAT(
                JSON_VALUE(p.DonneesJson, '$.prenom'), ' ',
                JSON_VALUE(p.DonneesJson, '$.nom')
            ) AS [Nom complet],
            JSON_VALUE(cl.DonneesJson, '$.Denomination') AS ClientDenomination,
            p.IdFournisseur,
            JSON_VALUE(v.DonneesJson, '$.Denomination')  AS VendorDenomination
        FROM dbo.crats AS c
        INNER JOIN ClientProfils AS cp ON c.AffectationId = cp.id
        INNER JOIN Profils      AS p  ON p.Id = cp.ProfilId
        INNER JOIN Clients      AS cl ON cp.ClientId = cl.Id
        LEFT  JOIN Vendors      AS v  ON v.id = p.IdFournisseur
        WHERE DATEADD(DAY, c.NombreJours - 1, c.Mois) < CAST(GETDATE() AS DATE)
          AND c.EstPaye = 0;
    "
        ;

        using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        using var cmd = new SqlCommand(sql, conn);

        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();

        var results = new List<object>();
        while (await reader.ReadAsync())
        {
            results.Add(new
            {
                CraId = reader["craId"],
                DateDebut = reader["DateDebut"],
                DateFin = reader["DateFin"],
                NomComplet = reader["Nom complet"],
                ClientDenomination = reader["ClientDenomination"],
                IdFournisseur = reader["IdFournisseur"],
                VendorDenomination = reader["VendorDenomination"],
                EstSigner= reader["EstSigner"]
            });
        }

        return Ok(results);
    }

    [HttpPost("mark-paid/{craId:int}")]
    public async Task<IActionResult> MarkPaid(int craId)
    {
        const string sql = @"
UPDATE dbo.Crats
   SET EstPaye = 1
 WHERE Id = @CraId
   AND EstPaye = 0;";

        using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@CraId", craId);

        await conn.OpenAsync();
        var rows = await cmd.ExecuteNonQueryAsync();

        if (rows == 0)
            return NotFound(new { message = "CRA introuvable ou déjà marqué payé." });

        return NoContent();
    }



    [HttpPost("{craId:long}/draft")]
    public async Task<IActionResult> CreateDraft(long craId)
    {
        var inv = await _svc.CreateDraftInvoiceAsync(craId);
        // on donne le FileName comme identifiant
        return CreatedAtAction(
          nameof(GetUnpaid),
          new { invoiceId = inv.FileName },
          inv
        );

    }

    [HttpPut("{invoiceId}/lines")]
    public async Task<IActionResult> UpdateLines(Guid invoiceId, [FromBody] LineInputDto[] lines)
    {
        await _svc.UpdateLinesAsync(invoiceId, lines);
        return NoContent();
    }

    [HttpPost("{invoiceId}/generate")]
    public async Task<IActionResult> Generate(Guid invoiceId)
    {
        var res = await _svc.GeneratePdfAsync(invoiceId);
        return File(res.PdfBytes, res.ContentType ?? "application/pdf", res.FileName);
    }

}