using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Fnb;
using BookingTicket.Application.Features.Shared.Contracts;
using BookingTicket.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using ComboDetailEntity = BookingTicket.Infrastructure.Entities.Scaffolded.ComboDetail;
using ComboEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Combo;
using FoodItemEntity = BookingTicket.Infrastructure.Entities.Scaffolded.FoodItem;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class FnbRepository(ScaffoldedDbContext db) : IFnbRepository
{
    public async Task<IReadOnlyList<string>> ListCategoriesAsync(bool activeOnly, CancellationToken ct = default)
    {
        var query = db.FoodItems.AsNoTracking().AsQueryable();
        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .Select(x => x.Category)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FoodItemDto>> ListFoodsAsync(
        string? category,
        string? search,
        bool activeOnly,
        CancellationToken ct = default)
    {
        var query = db.FoodItems.AsNoTracking().AsQueryable();
        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim();
            query = query.Where(x => x.Category == normalizedCategory);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        var rows = await query.OrderBy(x => x.Name).ToListAsync(ct);
        return rows.Select(ToDto).ToArray();
    }

    public async Task<FoodItemDto?> GetFoodByIdAsync(int id, bool activeOnly, CancellationToken ct = default)
    {
        var query = db.FoodItems.AsNoTracking().Where(x => x.FoodItemId == id);
        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        var entity = await query.FirstOrDefaultAsync(ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<FoodItemDto> CreateFoodAsync(FoodItemRequest request, CancellationToken ct = default)
    {
        var entity = new FoodItemEntity
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            Price = request.Price,
            Category = request.Category.Trim(),
            IsActive = request.IsActive
        };

        db.FoodItems.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên món đã tồn tại.");
        }

        return ToDto(entity);
    }

    public async Task<FoodItemDto?> UpdateFoodAsync(int id, FoodItemRequest request, CancellationToken ct = default)
    {
        var entity = await db.FoodItems.FindAsync([id], ct);
        if (entity is null) return null;

        entity.Name = request.Name.Trim();
        entity.Description = request.Description;
        entity.ImageUrl = request.ImageUrl;
        entity.Price = request.Price;
        entity.Category = request.Category.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên món đã tồn tại.");
        }

        return ToDto(entity);
    }

    public async Task<bool?> ToggleFoodAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.FoodItems.FindAsync([id], ct);
        if (entity is null) return null;

        entity.IsActive = !entity.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return entity.IsActive;
    }

    public async Task<bool> DeleteFoodAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.FoodItems.FindAsync([id], ct);
        if (entity is null) return false;

        var hasBooking = await db.BookingFoods.AnyAsync(x => x.FoodItemId == id, ct);
        var hasCombo = await db.ComboDetails.AnyAsync(x => x.FoodItemId == id, ct);
        if (hasBooking || hasCombo)
        {
            throw new AppConflictException("Món đã có giao dịch/combo tham chiếu, hãy tắt bán thay vì xóa.");
        }

        db.FoodItems.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<ComboDto>> ListCombosAsync(
        string? search,
        bool activeOnly,
        CancellationToken ct = default)
    {
        var query = db.Combos
            .AsNoTracking()
            .Include(x => x.ComboDetails)
            .ThenInclude(x => x.FoodItem)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        var rows = await query.OrderBy(x => x.Name).ToListAsync(ct);
        return rows.Select(ToDto).ToArray();
    }

    public async Task<ComboDto?> GetComboByIdAsync(int id, bool activeOnly, CancellationToken ct = default)
    {
        var query = db.Combos
            .AsNoTracking()
            .Include(x => x.ComboDetails)
            .ThenInclude(x => x.FoodItem)
            .Where(x => x.ComboId == id);

        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        var entity = await query.FirstOrDefaultAsync(ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<ComboDto> CreateComboAsync(ComboRequest request, CancellationToken ct = default)
    {
        var entity = new ComboEntity
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            Price = request.Price,
            IsActive = request.IsActive
        };

        await ApplyComboItemsAsync(entity, request.Items, ct);
        db.Combos.Add(entity);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên combo đã tồn tại.");
        }

        return ToDto(entity);
    }

    public async Task<ComboDto?> UpdateComboAsync(int id, ComboRequest request, CancellationToken ct = default)
    {
        var entity = await db.Combos
            .Include(x => x.ComboDetails)
            .ThenInclude(x => x.FoodItem)
            .FirstOrDefaultAsync(x => x.ComboId == id, ct);

        if (entity is null) return null;

        entity.Name = request.Name.Trim();
        entity.Description = request.Description;
        entity.ImageUrl = request.ImageUrl;
        entity.Price = request.Price;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        if (request.Items is not null)
        {
            await ApplyComboItemsAsync(entity, request.Items, ct);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên combo đã tồn tại.");
        }

        return ToDto(entity);
    }

    public async Task<bool?> ToggleComboAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Combos.FindAsync([id], ct);
        if (entity is null) return null;

        entity.IsActive = !entity.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return entity.IsActive;
    }

    public async Task<bool> DeleteComboAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Combos.FindAsync([id], ct);
        if (entity is null) return false;

        if (await db.BookingCombos.AnyAsync(x => x.ComboId == id, ct))
        {
            throw new AppConflictException("Combo đã được đặt trong đơn hàng, hãy tắt bán thay vì xóa.");
        }

        db.Combos.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task ApplyComboItemsAsync(
        ComboEntity combo,
        IReadOnlyCollection<ComboItemRequest>? items,
        CancellationToken ct)
    {
        var values = items ?? Array.Empty<ComboItemRequest>();
        if (values.Any(x => x.Quantity <= 0) || values.Select(x => x.FoodItemId).Distinct().Count() != values.Count)
        {
            throw new AppValidationException("Mỗi món trong combo phải có số lượng > 0 và không được lặp.");
        }

        var ids = values.Select(x => x.FoodItemId).ToArray();
        var foods = ids.Length == 0
            ? new Dictionary<int, FoodItemEntity>()
            : await db.FoodItems.Where(x => ids.Contains(x.FoodItemId)).ToDictionaryAsync(x => x.FoodItemId, ct);

        if (foods.Count != ids.Length)
        {
            throw new AppValidationException("Có FoodItemId không tồn tại.");
        }

        foreach (var existing in combo.ComboDetails.ToList())
        {
            db.ComboDetails.Remove(existing);
        }

        foreach (var item in values)
        {
            combo.ComboDetails.Add(new ComboDetailEntity
            {
                ComboId = combo.ComboId,
                FoodItemId = item.FoodItemId,
                Quantity = item.Quantity,
                FoodItem = foods[item.FoodItemId]
            });
        }
    }

    private static FoodItemDto ToDto(FoodItemEntity entity) =>
        new(
            entity.FoodItemId,
            entity.Name,
            entity.Description,
            entity.ImageUrl,
            entity.Price,
            entity.Category,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);

    private static ComboDto ToDto(ComboEntity entity) =>
        new(
            entity.ComboId,
            entity.Name,
            entity.Description,
            entity.ImageUrl,
            entity.Price,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt,
            entity.ComboDetails
                .Select(d => new ComboItemDto(d.FoodItemId, d.FoodItem.Name, d.Quantity))
                .ToArray());
}
