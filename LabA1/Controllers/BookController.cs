using Microsoft.AspNetCore.Mvc;
using System.Text;
using LabA1.Filters;
using LabA1.Models;

namespace LabA1.Controllers;

[ServiceFilter(typeof(LogActionFilter))]
public class BookController(IBookService service) : Controller
{
    public IActionResult Hello() => Content("Witaj w BookStore!", "text/plain; charset=utf-8");

    public IActionResult Status(int code = 200) => StatusCode(code);

    public IActionResult Echo([FromQuery] string name = "nieznajomy", [FromQuery] int count = 1) =>
        Content(string.Join("\n", Enumerable.Repeat($"Cześć, {name}!", Math.Clamp(count, 1, 20))));

    public IActionResult Square(int id) => Content($"{id}^2 = {id * id}");

    [HttpPost]
    public IActionResult Import([FromBody] BookDto dto) =>
        Json(new { received = dto.Title, dto.Isbn, dto.Price });

    public IActionResult Inspect()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Method: {Request.Method}");
        sb.AppendLine($"Path:   {Request.Path}{Request.QueryString}");
        foreach (var h in Request.Headers) sb.AppendLine($"{h.Key}: {h.Value}");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }

    public IActionResult Sum(int a, int b) => Content($"{a} + {b} = {a + b}");

    public IActionResult UserAgent()
    {
        string userAgent = Request.Headers.UserAgent.ToString();
        return Content($"Twój klient to: {userAgent}");
    }

    public IActionResult Health() => Json(new { status = "ok", time = DateTime.Now });

    // --- CRUD Z BAZĄ DANYCH (LAB 4) ---

    public async Task<IActionResult> Index(int page = 1, int pageSize = 5, string? search = null, string sort = "title", string dir = "asc")
    {
        ViewBag.Search = search;
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;

        var result = await service.GetPageAsync(page, pageSize, search, sort, dir);
        return View(result);
    }

    [HttpGet("Book/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var book = await service.GetByIdAsync(id);
        return book is null ? NotFound() : View(book);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new BookFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookFormViewModel model)
    {
        if (await service.IsbnExistsAsync(model.Isbn))
        {
            ModelState.AddModelError(nameof(model.Isbn), "Książka o podanym numerze ISBN już istnieje.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await service.AddAsync(new Book
        {
            Title = model.Title,
            Author = model.Author,
            Price = model.Price,
            NumPages = model.NumPages,
            Isbn = model.Isbn,
            PublicationDate = model.PublicationDate,
        });

        TempData["Success"] = $"Dodano książkę „{model.Title}”.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();

        var vm = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Isbn = book.Isbn,
            PublicationDate = book.PublicationDate,
            NumPages = book.NumPages,
            Price = book.Price
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (await service.IsbnExistsAsync(model.Isbn, excludeId: id))
        {
            ModelState.AddModelError(nameof(model.Isbn), "Inna książka ma już ten sam numer ISBN.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var updated = await service.UpdateAsync(new Book
        {
            Id = model.Id,
            Title = model.Title,
            Author = model.Author,
            Isbn = model.Isbn,
            PublicationDate = model.PublicationDate,
            NumPages = model.NumPages,
            Price = model.Price
        });

        if (!updated) return NotFound();

        TempData["Success"] = $"Zaktualizowano książkę „{model.Title}”.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(book);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDelete(BookDeleteViewModel vm)
    {
        var deleted = await service.DeleteAsync(vm.Id);
        if (!deleted) return NotFound();

        TempData["Success"] = "Książka została usunięta.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ByYear(int year)
    {
        var all = await service.GetAllAsync();
        var filtered = all.Where(b => b.PublicationDate?.Year == year).ToList();
        var paged = new PagedResult<Book>(filtered, 1, Math.Max(1, filtered.Count), filtered.Count);
        return View("Index", paged);
    }

    public async Task<IActionResult> ByIsbn(string isbn)
    {
        var all = await service.GetAllAsync();
        var book = all.FirstOrDefault(b => b.Isbn.Replace("-", "") == isbn || b.Isbn == isbn);
        if (book == null) return NotFound();
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    [MeasureTime]
    public async Task<IActionResult> Archive(int year, int month)
    {
        var all = await service.GetAllAsync();
        var filtered = all.Where(b => b.PublicationDate?.Year == year).ToList();
        var paged = new PagedResult<Book>(filtered, 1, Math.Max(1, filtered.Count), filtered.Count);
        return View("Index", paged);
    }
}