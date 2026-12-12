using Microsoft.EntityFrameworkCore;
using PetShop.BackendV2.Domain.Interfaces.Specifications;

namespace PetShop.BackendV2.Infrastructure.Specifications;

public static class SpecificationEvaluator
{
    public static IQueryable<TEntity> GetQuery<TEntity>(IQueryable<TEntity> input, ISpecifications<TEntity> spec)
        where TEntity : class
    {
        var query = input;

        if (spec.Criteria is not null)
            query = query.Where(spec.Criteria);

        query = spec.Includes.Aggregate(query, (current, include) => current.Include(include));
        query = spec.IncludeStrings.Aggregate(query, (current, include) => current.Include(include));

        IOrderedQueryable<TEntity>? ordered = null;
        foreach (var order in spec.OrderExpressions)
        {
            ordered = ordered is null
                ? (order.IsDescending ? query.OrderByDescending(order.Expression) : query.OrderBy(order.Expression))
                : (order.IsDescending ? ordered.ThenByDescending(order.Expression) : ordered.ThenBy(order.Expression));
        }
        if (ordered is not null)
            query = ordered;

        if (spec.IsPagingEnabled)
            query = query.Skip(spec.Skip).Take(spec.Take);

        return query;
    }
}
