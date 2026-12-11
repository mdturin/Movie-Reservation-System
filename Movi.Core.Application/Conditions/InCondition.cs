using System.Linq.Expressions;
using Movi.Core.Domain.Interfaces;

namespace Movi.Core.Application.Conditions;

public class InCondition<T>(string fieldName, IEnumerable<object> values)
    : ICondition<T>
{
    public string FieldName { get; } = fieldName;
    public IEnumerable<object> Values { get; } = values;

    public Expression<Func<T, bool>> ToExpression()
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var field = Expression.PropertyOrField(parameter, FieldName);

        // Enumerable.Contains<TField> needs an IEnumerable<TField>, so cast the values to the field's type.
        var typedValues = typeof(Enumerable)
            .GetMethod(nameof(Enumerable.Cast))!
            .MakeGenericMethod(field.Type)
            .Invoke(null, [Values]);
        var typedArray = typeof(Enumerable)
            .GetMethod(nameof(Enumerable.ToArray))!
            .MakeGenericMethod(field.Type)
            .Invoke(null, [typedValues]);

        var containsExpression = Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [field.Type],
            Expression.Constant(typedArray),
            field
        );

        return Expression.Lambda<Func<T, bool>>(containsExpression, parameter);
    }
}
