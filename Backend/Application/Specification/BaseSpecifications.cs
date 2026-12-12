using System.Linq.Expressions;
using PetShop.BackendV2.Domain.Interfaces.Specifications;

namespace PetShop.BackendV2.Application.Specification;

public abstract class BaseSpecifications<TEntity> : ISpecifications<TEntity>
    where TEntity : class
{
    protected BaseSpecifications(Expression<Func<TEntity, bool>>? criteria = null)
    {
        Criteria = criteria;
    }

    #region Where
    public Expression<Func<TEntity, bool>>? Criteria { get; }
    #endregion

    #region Includes (Join)
    public List<Expression<Func<TEntity, object>>> Includes { get; } = [];
    public List<string> IncludeStrings { get; } = [];

    protected void AddInclude(Expression<Func<TEntity, object>> includeExpression)
        => Includes.Add(includeExpression);

    protected void AddInclude(string includeString)
        => IncludeStrings.Add(includeString);
    #endregion

    #region OrderBy
    public List<OrderExpressionInfo<TEntity>> OrderExpressions { get; } = [];

    protected void AddOrderBy(Expression<Func<TEntity, object>> orderByExpression)
        => OrderExpressions.Add(new OrderExpressionInfo<TEntity> { Expression = orderByExpression });

    protected void AddOrderByDesc(Expression<Func<TEntity, object>> orderByExpression)
        => OrderExpressions.Add(new OrderExpressionInfo<TEntity> { Expression = orderByExpression, IsDescending = true });
    #endregion

    #region Pagination
    public int Take { get; private set; }
    public int Skip { get; private set; }
    public bool IsPagingEnabled { get; private set; }

    protected void ApplyPagination(int pageSize, int pageIndex)
    {
        if (pageSize < 1) throw new ArgumentOutOfRangeException(nameof(pageSize));
        if (pageIndex < 1) throw new ArgumentOutOfRangeException(nameof(pageIndex));
        Skip = (pageIndex - 1) * pageSize;
        Take = pageSize;
        IsPagingEnabled = true;
    }
    #endregion
}
