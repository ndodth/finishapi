using PCF.API.Modules.GlobalDto.cs;

namespace PCF.API.Utils;

public static class PaginationHelper
{
    public static Pagination Paginate(int total, int page, int limit)
    {
        if (limit <= 0)
        {
            return new Pagination
            {
                Page = 1,
                Limit = total,
                TotalItems = total,
                TotalPages = 1,
                PageTotalItems = total,
                HasNext = false,
                HasPrevious = false
            };
        }
        if (page <= 0) page = 1;

        var totalPages = (int)Math.Ceiling((double)total / limit);

        return new Pagination
        {
            Page = page,
            Limit = limit,
            TotalItems = total,
            TotalPages = totalPages,
            PageTotalItems = total,
            HasNext = page < totalPages,
            HasPrevious = page > 1
        };
    }
}