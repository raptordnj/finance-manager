using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

[Authorize]
public class TransactionController(TransactionRepository repo, CategoryRepository catRepo) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task PopulateCategoryBags()
    {
        var all = await catRepo.GetAllAsync(UserId);
        ViewBag.IncomeCategories = all.Where(c => c.Type == "income").Select(c => c.Name).ToArray();
        ViewBag.ExpenseCategories = all.Where(c => c.Type == "expense").Select(c => c.Name).ToArray();
    }

    public async Task<IActionResult> Index(string? type, string? category, int? month, int? year)
    {
        await PopulateCategoryBags();
        ViewBag.FilterType = type;
        ViewBag.FilterCategory = category;
        ViewBag.FilterMonth = month;
        ViewBag.FilterYear = year ?? DateTime.Now.Year;
        ViewBag.CurrentYear = DateTime.Now.Year;

        var summary = await repo.GetSummaryAsync(UserId, month, year ?? DateTime.Now.Year);
        ViewBag.Transactions = await repo.GetAllAsync(UserId, type, category, month, year ?? DateTime.Now.Year);

        return View(summary);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateCategoryBags();
        return View(new Transaction { Date = DateOnly.FromDateTime(DateTime.Today), Type = "income" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Transaction t)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoryBags();
            return View(t);
        }
        t.UserId = UserId;
        await repo.CreateAsync(t);
        TempData["Success"] = "Transaction added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var t = await repo.GetByIdAsync(id, UserId);
        if (t == null) return NotFound();
        await PopulateCategoryBags();
        return View(t);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Transaction t)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoryBags();
            return View(t);
        }
        t.UserId = UserId;
        await repo.UpdateAsync(t);
        TempData["Success"] = "Transaction updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await repo.DeleteAsync(id, UserId);
        TempData["Success"] = "Transaction deleted.";
        return RedirectToAction(nameof(Index));
    }
}
