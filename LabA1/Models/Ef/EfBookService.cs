using Microsoft.EntityFrameworkCore;

namespace LabA1.Models.Ef;

public class EfBookService(AppDbContext context) : IBookService
{
    public async Task<PagedResult<Book>> GetPageAsync(int page, int pageSize, string? search = null, string sort = "title", string dir = "asc")
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<Book> q = context.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(b => b.Title.Contains(search) || b.Isbn.Contains(search));
        }

        var total = await q.CountAsync();

        bool desc = dir?.ToLower() == "desc";
        q = (sort?.ToLower(), desc) switch
        {
            ("price", false) => q.OrderBy(b => b.Price),
            ("price", true)  => q.OrderByDescending(b => b.Price),
            ("date", false)  => q.OrderBy(b => b.PublicationDate),
            ("date", true)   => q.OrderByDescending(b => b.PublicationDate),
            (_, true)        => q.OrderByDescending(b => b.Title),
            _                => q.OrderBy(b => b.Title)
        };

        var items = await q.Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .ToListAsync();

        return new PagedResult<Book>(items, page, pageSize, total);
    }

    public async Task<Book?> GetByIdAsync(int id)
    {
        return await context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<Book> AddAsync(Book book)
    {
        context.Books.Add(book);
        await context.SaveChangesAsync();
        return book;
    }

    public async Task<bool> UpdateAsync(Book book)
    {
        var existing = await context.Books.FindAsync(book.Id);
        if (existing is null) return false;

        existing.Title = book.Title;
        existing.Author = book.Author;
        existing.Isbn = book.Isbn;
        existing.PublicationDate = book.PublicationDate;
        existing.NumPages = book.NumPages;
        existing.Price = book.Price;

        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var book = await context.Books.FindAsync(id);
        if (book is null) return false;

        context.Books.Remove(book);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null)
    {
        return await context.Books.AnyAsync(b => b.Isbn == isbn && (!excludeId.HasValue || b.Id != excludeId.Value));
    }

    public async Task<List<Book>> GetAllAsync()
    {
        return await context.Books.AsNoTracking().ToListAsync();
    }
}