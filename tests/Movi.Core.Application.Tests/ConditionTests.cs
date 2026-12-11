using Movi.Core.Application.Conditions;

namespace Movi.Core.Application.Tests;

/// <summary>
/// The conditions build LINQ expression trees that EF Core turns into SQL.
/// These tests compile the expressions and run them over objects in memory.
/// </summary>
public class ConditionTests
{
    public sealed class Film
    {
        public string Title { get; init; } = "";
        public string Genre { get; init; } = "";
        public int Year { get; init; }
        public List<Show> Shows { get; init; } = [];
    }

    public sealed class Show
    {
        public string Hall { get; init; } = "";
    }

    private static readonly Film[] Films =
    [
        new() { Title = "Inception", Genre = "SciFi", Year = 2010, Shows = [new() { Hall = "A" }] },
        new() { Title = "Interstellar", Genre = "SciFi", Year = 2014, Shows = [new() { Hall = "B" }] },
        new() { Title = "Parasite", Genre = "Drama", Year = 2019, Shows = [] },
        new() { Title = "The Matrix", Genre = "Action", Year = 1999, Shows = [new() { Hall = "A" }, new() { Hall = "C" }] },
    ];

    private static string[] Titles(Movi.Core.Domain.Interfaces.ICondition<Film> condition) =>
        Films.Where(condition.ToExpression().Compile()).Select(f => f.Title).ToArray();

    [Fact]
    public void FieldCondition_matches_on_equality()
    {
        Assert.Equal(["Parasite"], Titles(new FieldCondition<Film>(nameof(Film.Genre), "Drama")));
    }

    [Fact]
    public void FieldCondition_works_for_value_types()
    {
        Assert.Equal(["The Matrix"], Titles(new FieldCondition<Film>(nameof(Film.Year), 1999)));
    }

    [Fact]
    public void ContainsCondition_is_case_sensitive_by_default()
    {
        Assert.Empty(Titles(new ContainsCondition<Film>(nameof(Film.Title), "inter")));
    }

    [Fact]
    public void ContainsCondition_can_ignore_case()
    {
        Assert.Equal(["Interstellar"], Titles(new ContainsCondition<Film>(nameof(Film.Title), "inter", caseInsensitive: true)));
    }

    [Fact]
    public void AnyContainsCondition_matches_any_of_the_values()
    {
        var condition = new AnyContainsCondition<Film>(nameof(Film.Title), ["matrix", "para"], caseInsensitive: true);

        Assert.Equal(["Parasite", "The Matrix"], Titles(condition));
    }

    [Fact]
    public void AndCondition_requires_every_condition()
    {
        var condition = new AndCondition<Film>(
            new FieldCondition<Film>(nameof(Film.Genre), "SciFi"),
            new ContainsCondition<Film>(nameof(Film.Title), "Inter"));

        Assert.Equal(["Interstellar"], Titles(condition));
    }

    [Fact]
    public void AndCondition_with_no_conditions_matches_everything()
    {
        Assert.Equal(Films.Length, Titles(new AndCondition<Film>()).Length);
    }

    [Fact]
    public void OrCondition_accepts_any_condition()
    {
        var condition = new OrCondition<Film>(
            new FieldCondition<Film>(nameof(Film.Genre), "Drama"),
            new FieldCondition<Film>(nameof(Film.Genre), "Action"));

        Assert.Equal(["Parasite", "The Matrix"], Titles(condition));
    }

    [Fact]
    public void OrCondition_with_no_conditions_matches_nothing()
    {
        Assert.Empty(Titles(new OrCondition<Film>()));
    }

    [Fact]
    public void InCondition_works_for_value_types()
    {
        var condition = new InCondition<Film>(nameof(Film.Year), [2010, 2019]);

        Assert.Equal(["Inception", "Parasite"], Titles(condition));
    }

    [Fact]
    public void InCondition_matches_values_in_the_list()
    {
        var condition = new InCondition<Film>(nameof(Film.Genre), ["Drama", "Action"]);

        Assert.Equal(["Parasite", "The Matrix"], Titles(condition));
    }

    [Fact]
    public void AnyCondition_checks_items_of_a_collection()
    {
        var condition = new AnyCondition<Film, Show>(nameof(Film.Shows), new FieldCondition<Show>(nameof(Show.Hall), "A"));

        Assert.Equal(["Inception", "The Matrix"], Titles(condition));
    }
}
