using Gelir_Xerc_Backend.Data;
using Gelir_Xerc_Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Gelir_Xerc_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Yalnız giriş etmiş istifadəçilər öz hesablarını idarə edə bilər
    public class AccountsController : ControllerBase
    {   
        private readonly AppDbContext _context;

        public AccountsController(AppDbContext context)
        {
            _context = context;
        }

        // TƏHLÜKƏSİZLİK ÜÇÜN HELPER - int.TryParse ilə təhlükəsiz parse
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            return int.TryParse(userIdClaim, out var id) ? id : 0;
        }

        // İstifadəçinin bütün hesablarını gətirir
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Account>>> GetUserAccounts(int userId)
        {
            int currentUserId = GetCurrentUserId();
            if (currentUserId != userId)
            {
                // IDOR QARŞISI ALINDI - Kimsə başqasının hesab siyahısına baxa bilməz!
                return StatusCode(403, new { message = "İcazə rədd edildi: Bu məlumat sizə aid deyil!" });
            }

            return await _context.Accounts
                .Where(a => a.userid == userId)
                .OrderBy(a => a.id)
                .ToListAsync();
        }

        // Yeni hesab yaradır (Məs: "Maaş Kartı")
        [HttpPost]
        public async Task<ActionResult<Account>> CreateAccount(Account account)
        {
            // VALİDASİYA: Boş ad yoxlanışı
            if (string.IsNullOrWhiteSpace(account.name))
            {
                return BadRequest(new { message = "Hesab adı boş ola bilməz!" });
            }

            // TƏHLÜKƏSİZLİK: Front-dən gələn saxta ID-lərin qarşısını almaq üçün tokendəki həqiqi ID istifadə olunur
            account.userid = GetCurrentUserId();
            account.created_at = DateTime.Now;

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            return Ok(account);
        }

        // Hesabı silir
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            var account = await _context.Accounts.FindAsync(id);
            if (account == null) return NotFound();

            // TƏHLÜKƏSİZLİK: Hesabın bu istifadəçiyə aid olub-olmadığını yoxlayırıq!
            if (account.userid != GetCurrentUserId())
            {
                return StatusCode(403, new { message = "Siz yalnız öz hesablarınızı silə bilərsiniz!" });
            }

            // YETİM DATA YOXLANIŞI: Əgər bu hesaba aid tranzaksiya varsa, xəbərdarlıq edirik
            var hasTransactions = await _context.Transactions.AnyAsync(t => t.accountid == id);
            if (hasTransactions)
            {
                return BadRequest(new { message = "Bu hesaba aid əməliyyatlar var! Əvvəlcə əməliyyatları silin və ya başqa hesaba köçürün." });
            }

            _context.Accounts.Remove(account);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Hesab silindi" });
        }
    }
}