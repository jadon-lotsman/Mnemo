using Microsoft.EntityFrameworkCore;
using Mnemo.Entities;

namespace Mnemo.Shared.Extensions
{
    public static class QueriableExtension
    {
        public static IQueryable<T> TakeInRandomOrder<T>(this IQueryable<T> source, int? take = null)
        {
            var query = source;

            if (take.HasValue)
                return query
                    .OrderBy(e => EF.Functions.Random())
                    .Take(take.Value);

            return query
            .OrderBy(e => EF.Functions.Random());
        }
    }
}
