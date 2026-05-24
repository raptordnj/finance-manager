using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

[Authorize]
public class CategoryController(CategoryRepository repo) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var all = await repo.GetAllAsync(UserId);
        ViewBag.Income = all.Where(c => c.Type == "income");
        ViewBag.Expense = all.Where(c => c.Type == "expense");
        return View();
    }

    [HttpGet]
    public IActionResult Create() => View(new Category());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category c)
    {
        if (string.IsNullOrWhiteSpace(c.Name))
            ModelState.AddModelError("Name", "Name is required.");

        if (ModelState.IsValid && await repo.ExistsAsync(c.Name.Trim(), c.Type, UserId))
            ModelState.AddModelError("Name", $"A {c.Type} category named \"{c.Name.Trim()}\" already exists.");

        if (!ModelState.IsValid) return View(c);

        c.Name = c.Name.Trim();
        c.UserId = UserId;
        await repo.CreateAsync(c);
        TempData["Success"] = $"Category \"{c.Name}\" created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await repo.GetByIdAsync(id, UserId);
        if (c == null) return NotFound();
        return View(c);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Category c)
    {
        if (string.IsNullOrWhiteSpace(c.Name))
            ModelState.AddModelError("Name", "Name is required.");

        if (ModelState.IsValid && await repo.ExistsAsync(c.Name.Trim(), c.Type, UserId, c.Id))
            ModelState.AddModelError("Name", $"A {c.Type} category named \"{c.Name.Trim()}\" already exists.");

        if (!ModelState.IsValid) return View(c);

        c.Name = c.Name.Trim();
        c.UserId = UserId;
        await repo.UpdateAsync(c);
        TempData["Success"] = $"Category \"{c.Name}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await repo.GetByIdAsync(id, UserId);
        if (c == null) return NotFound();

        if (await repo.IsUsedByTransactionAsync(id, UserId))
        {
            TempData["Error"] = $"Cannot delete \"{c.Name}\" — it is used by existing transactions.";
            return RedirectToAction(nameof(Index));
        }

        await repo.DeleteAsync(id, UserId);
        TempData["Success"] = $"Category \"{c.Name}\" deleted.";
        return RedirectToAction(nameof(Index));
    }
}
