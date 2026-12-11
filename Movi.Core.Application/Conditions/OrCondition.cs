using System.Linq.Expressions;
using Movi.Core.Domain.Abstractions;
using Movi.Core.Domain.Interfaces;

namespace Movi.Core.Application.Conditions;

public class OrCondition<T>(params ICondition<T>[] conditions)
    : ACompositeCondition<T>(conditions)
{
    public override Expression<Func<T, bool>> ToExpression()
    {
        if (Conditions.Count == 0)
            return (x) => false;

        // Each condition has its own parameter; rebind them all to one, as AndCondition does.
        var parameter = Expression.Parameter(typeof(T), "x");

        var combinedExpressionBody = Conditions
            .Select(c => c.ToExpression())
            .Select(expr => new ReplaceParameterVisitor(expr.Parameters[0], parameter).Visit(expr.Body))
            .Aggregate(Expression.OrElse);

        return Expression.Lambda<Func<T, bool>>(combinedExpressionBody, parameter);
    }
}

