using Gelir_Xerc_Backend.Data;
using Gelir_Xerc_Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Gelir_Xerc_Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Mütləq Token lazımdır
    public class TransactionsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TransactionsController(AppDbContext context)
        {
            _context = context;
        }

        // TƏHLÜKƏSİZLİK ÜÇÜN HELPER - int.TryParse ilə təhlükəsiz parse
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value;
            return int.TryParse(userIdClaim, out var id) ? id : 0;
        }

        // Bütün əməliyyatları gətirir (yalnız login olan istifadəçinin)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Transaction>>> GetTransactions()
        {
            int currentUserId = GetCurrentUserId();
            return await _context.Transactions
                         .Where(t => t.userid == currentUserId)
                         .Include(t => t.Category).ToListAsync();
        }

        // YENİ ƏMƏLİYYAT ƏLAVƏ ETMƏK
        [HttpPost]
        public async Task<ActionResult<Transaction>> PostTransaction(Transaction transaction)
        {
            int currentUserId = GetCurrentUserId();

            // 1. MƏBLƏĞ YOXLANIŞI
            if (transaction.amount <= 0)
            {
                return BadRequest(new { message = "Məbləğ 0-dan böyük olmalıdır!" });
            }

            // 2. TİP YOXLANIŞI
            if (transaction.type != "Income" && transaction.type != "Expense")
            {
                return BadRequest(new { message = "Tip yalnız 'Income' və ya 'Expense' ola bilər!" });
            }

            // 3. HESAB YOXLANIŞI
            if (transaction.accountid == null || transaction.accountid <= 0)
            {
                return BadRequest(new { message = "Zəhmət olmasa əməliyyatın aid olduğu hesabı seçin!" });
            }

            // 4. IDOR VƏ IDENTITY YOXLANIŞI - Front-end-dən nəsə göndərilsə belə əzib tokenin ID-sini yazırıq
            transaction.userid = currentUserId;
            transaction.id = 0; // EF Core xətası (Identity_Insert) verməməsi üçün sıfırlayırıq

            // 5. HESABIN İSTİFADƏÇİYƏ AİD OLMA YOXLANIŞI
            var accountExists = await _context.Accounts.AnyAsync(a => a.id == transaction.accountid && a.userid == currentUserId);
            if (!accountExists)
            {
                return StatusCode(403, new { message = "Seçdiyiniz hesab sizə aid deyil!" });
            }

            // Tarix göndərilməyibsə və ya sıfırdırsa (0001-01-01), indiki vaxtı qoyuruq ki, SqlDateTime overflow xətası verməsin
            if (transaction.date == default)
            {
                transaction.date = DateTime.Now;
            }

            // Category obyektini null edirik ki, EF bazaya yeni kateqoriya əlavə etməyə çalışmasın
            transaction.Category = null!;
            transaction.created_at = DateTime.Now;

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();
            return Ok(transaction);
        }

        // İSTİFADƏÇİNİN BÜTÜN ƏMƏLİYYATLARINI GƏTİRİR
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetUserTransactions(int userId)
        {
            // Təhlükəsizlik Yoxlanışı: Yalnız öz tranzaksiyalarına baxa bilər
            if (GetCurrentUserId() != userId)
            {
                return StatusCode(403, new { message = "İcazə rədd edildi: Bu məlumat sizə aid deyil!" });
            }

            var transactions = await _context.Transactions
                                 .Where(t => t.userid == userId)
                                 .Include(t => t.Category)
                                 .OrderByDescending(t => t.date)
                                 .Select(t => new {
                                     id = t.id,
                                     amount = t.amount,
                                     type = t.type,
                                     description = t.description,
                                     date = t.date,
                                     accountid = t.accountid,
                                     categoryName = t.Category != null ? t.Category.name : "Naməlum"
                                 })
                                 .ToListAsync();

            return Ok(transactions);
        }

        // KONKRET BİR HESABIN ƏMƏLİYYATLARINI GƏTİRİR
        [HttpGet("account/{accountId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetAccountTransactions(int accountId)
        {
            // Təhlükəsizlik Yoxlanışı: Bu hesab doğrudanmı loqin olmuş adamındır?
            var accountExists = await _context.Accounts.AnyAsync(a => a.id == accountId && a.userid == GetCurrentUserId());
            if (!accountExists)
            {
                return StatusCode(403, new { message = "İcazə rədd edildi: Bu hesab sizə aid deyil!" });
            }

            var transactions = await _context.Transactions
                                 .Where(t => t.accountid == accountId)
                                 .Include(t => t.Category)
                                 .OrderByDescending(t => t.date)
                                 .ToListAsync();

            return Ok(transactions);
        }

        // BALANS HESABLAMASI (İstifadəçinin bütün hesablarının cəmi)
        [HttpGet("balance/user/{userId}")]
        public async Task<ActionResult> GetUserTotalBalance(int userId)
        {
            if (GetCurrentUserId() != userId)
            {
                return StatusCode(403, new { message = "İcazə rədd edildi!" });
            }

            var totalIncome = await _context.Transactions
                                            .Where(t => t.userid == userId && t.type == "Income")
                                            .SumAsync(t => t.amount);

            var totalExpense = await _context.Transactions
                                            .Where(t => t.userid == userId && t.type == "Expense")
                                            .SumAsync(t => t.amount);

            var currentBalance = totalIncome - totalExpense;

            return Ok(new
            {
                UserId = userId,
                TotalIncome = totalIncome,
                TotalExpense = totalExpense,
                Balance = currentBalance
            });
        }

        // BALANS HESABLAMASI (Yalnız seçilmiş bir hesab üçün)
        [HttpGet("balance/account/{accountId}")]
        public async Task<ActionResult> GetAccountBalance(int accountId)
        {
            var accountExists = await _context.Accounts.AnyAsync(a => a.id == accountId && a.userid == GetCurrentUserId());
            if (!accountExists)
            {
                return StatusCode(403, new { message = "İcazə rədd edildi!" });
            }

            var totalIncome = await _context.Transactions
                                            .Where(t => t.accountid == accountId && t.type == "Income")
                                            .SumAsync(t => t.amount);

            var totalExpense = await _context.Transactions
                                            .Where(t => t.accountid == accountId && t.type == "Expense")
                                            .SumAsync(t => t.amount);

            var currentBalance = totalIncome - totalExpense;

            return Ok(new
            {
                AccountId = accountId,
                TotalIncome = totalIncome,
                TotalExpense = totalExpense,
                Balance = currentBalance
            });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, Transaction updatedTransaction)
        {
            if (id != updatedTransaction.id)
            {
                return BadRequest(new { message = "ID uyğunsuzluğu!" });
            }

            int currentUserId = GetCurrentUserId();
            var existingTransaction = await _context.Transactions.FindAsync(id);

            if (existingTransaction == null)
            {
                return NotFound(new { message = "Əməliyyat tapılmadı!" });
            }

            // Təhlükəsizlik Yoxlanışı: Bu məlumat doğurdanmı login olan istifadəçiyə aiddir?
            if (existingTransaction.userid != currentUserId)
            {
                return StatusCode(403, new { message = "İcazə rədd edildi: Bu məlumat sizə aid deyil!" });
            }

            // VALİDASİYA: Məbləğ yoxlanışı
            if (updatedTransaction.amount <= 0)
            {
                return BadRequest(new { message = "Məbləğ 0-dan böyük olmalıdır!" });
            }

            // VALİDASİYA: Tip yoxlanışı
            if (updatedTransaction.type != "Income" && updatedTransaction.type != "Expense")
            {
                return BadRequest(new { message = "Tip yalnız 'Income' və ya 'Expense' ola bilər!" });
            }

            // VALİDASİYA: Hesab yoxlanışı
            if (updatedTransaction.accountid != null && updatedTransaction.accountid > 0)
            {
                var accountExists = await _context.Accounts.AnyAsync(
                    a => a.id == updatedTransaction.accountid && a.userid == currentUserId);
                if (!accountExists)
                {
                    return StatusCode(403, new { message = "Seçdiyiniz hesab sizə aid deyil!" });
                }
            }

            // Gələn yeni məlumatları köhnəsinin üzərinə yazırıq
            if (updatedTransaction.date != default)
            {
                existingTransaction.date = updatedTransaction.date;
            }
            existingTransaction.amount = updatedTransaction.amount;
            existingTransaction.type = updatedTransaction.type;
            existingTransaction.description = updatedTransaction.description;
            existingTransaction.categoryid = updatedTransaction.categoryid;
            existingTransaction.accountid = updatedTransaction.accountid;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return StatusCode(500, new { message = "Bazada yeniləmə zamanı xəta baş verdi!" });
            }

            return Ok(new { message = "Uğurla yeniləndi", transaction = existingTransaction });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            var transaction = await _context.Transactions.FindAsync(id);
            if (transaction == null) return NotFound();

            // Təhlükəsizlik: Başqasının silməsinin qarşısını alırıq!
            if (transaction.userid != GetCurrentUserId())
            {
                return StatusCode(403, new { message = "Bu əməliyyatı silməyə icazəniz yoxdur!" });
            }

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Silindi" });
        }
    }
}