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


    [HttpGet("Book/Details/{id:int}")]
    public IActionResult Details(int id)
    {
        var book  = service.FindById(id);
        return book is null ? NotFound() : View(book);
    }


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


    public IActionResult Sum(int a, int b)
    {
        return Content($"{a} + {b} = {a + b}");
    }


    public IActionResult UserAgent()
    {
        string userAgent = Request.Headers.UserAgent.ToString();
        return Content($"Twój klient to: {userAgent}");
    }


    public IActionResult Health()
    {
        return Json(new { status = "ok", time = DateTime.Now });
    }

    public IActionResult Index()
    {
        return View(service.FindAll());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new BookFormViewModel());
    }
    [HttpGet]
    public IActionResult Delete(int id)
    {
        var book = service.FindById(id);
        return View(book);

    }

    [HttpPost]
    public IActionResult ConfirmDelete(BookDeleteViewModel vm)
    {
        service.Delete(vm.Id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Create(BookFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        service.Add(new Book()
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

    //
    // [HttpGet("Book/Details/{id:int}")]
    // public IActionResult Details(int id)
    // {
    //     ViewBag.Id = id;
    //     return View();
    // }


    public IActionResult ByYear(int year)
    {
        var filteredBooks = BookStoreMemory.Books.Where(b => b.PublicationDate?.Year == year).ToList();
        return View("Index", filteredBooks);
    }

    public IActionResult ByIsbn(string isbn)
    {
        //tymczasowe rozwiązanie
        var book = service.FindAll().FirstOrDefault(b => b.Isbn.Replace("-","") == isbn || b.Isbn == isbn);
        if (book == null) return NotFound();
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }
    [MeasureTime] 
    public IActionResult Archive(int year, int month)
    {
        var books = BookStoreMemory.Books.Where(b => b.PublicationDate?.Year == year).ToList();
        return View("Index", books);
    }
}