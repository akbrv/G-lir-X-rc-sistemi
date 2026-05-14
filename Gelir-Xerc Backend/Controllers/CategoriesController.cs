using Gelir_Xerc_Backend.Data;
using Gelir_Xerc_Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Gelir_Xerc_Backend.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize] // TƏHLÜKƏSİZLİK: Yalnız giriş etmiş istifadəçilər kateqoriyalara baxa bilər
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    // Bütün kateqoriyaları gətirir
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
    {
        return await _context.Categories.ToListAsync();
    }

    // TİPƏ GÖRƏ FİLTRLƏMƏ
    [HttpGet("filter/{type}")]
    public async Task<ActionResult<IEnumerable<Category>>> GetFilteredCategories(string type)
    {
        // VALİDASİYA: Yalnız keçərli tipləri qəbul edirik
        if (type != "Income" && type != "Expense")
        {
            return BadRequest(new { message = "Tip yalnız 'Income' və ya 'Expense' ola bilər!" });
        }

        var categories = await _context.Categories
            .Where(c => c.type == type)
            .ToListAsync();

        return Ok(categories);
    }
}