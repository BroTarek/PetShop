using System.Linq.Expressions;

namespace PetShop.BackendV2.Domain.Interfaces.Specifications;

public interface ISpecifications<TEntity> where TEntity : class
{
    Expression<Func<TEntity, bool>>? Criteria { get; }
    List<Expression<Func<TEntity, object>>> Includes { get; }
    List<string> IncludeStrings { get; }
    List<OrderExpressionInfo<TEntity>> OrderExpressions { get; }
    int Take { get; }
    int Skip { get; }
    bool IsPagingEnabled { get; }
}

public class OrderExpressionInfo<TEntity>
{
    public required Expression<Func<TEntity, object>> Expression { get; init; }
    public bool IsDescending { get; init; }
}
