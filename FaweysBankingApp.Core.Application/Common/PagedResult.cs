namespace FaweysBankingApp.Core.Application.Common
{
    public static class PaginationDefaults
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 20;
    }
    public class PagedResult<T>
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalRecords { get; set; }
        public int TotalPages => PageSize > 0
            ? (int)Math.Ceiling((double)TotalRecords / PageSize)
            : 0;

        public IReadOnlyList<T> Data { get; set; } = [];
    }
}