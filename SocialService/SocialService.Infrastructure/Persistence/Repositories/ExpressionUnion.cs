using System.Linq.Expressions;

namespace SocialService.Infrastructure.Persistence.Repositories;

internal static class ExpressionUnion
{
    public static Expression<Func<T, bool>> AnyOf<T>(params Expression<Func<T, bool>>[] predicates)
    {
        ParameterExpression parameter = Expression.Parameter(typeof(T), "item");
        Expression body = predicates
            .Select(predicate => new ParameterRebinder(predicate.Parameters[0], parameter).Visit(predicate.Body))
            .Aggregate(Expression.OrElse);

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    public static Expression<Func<T, bool>> AllOf<T>(params Expression<Func<T, bool>>[] predicates)
    {
        ParameterExpression parameter = Expression.Parameter(typeof(T), "item");
        Expression body = predicates
            .Select(predicate => new ParameterRebinder(predicate.Parameters[0], parameter).Visit(predicate.Body))
            .Aggregate(Expression.AndAlso);

        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    private sealed class ParameterRebinder(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}
