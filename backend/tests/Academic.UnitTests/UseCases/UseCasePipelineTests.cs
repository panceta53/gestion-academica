using Academic.Application;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Results;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.UnitTests.UseCases;

[Trait("HU", "BE-BASE-01")]
public class UseCasePipelineTests
{
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddUseCases(typeof(UseCasePipelineTests).Assembly)
        .BuildServiceProvider(validateScopes: true);

    [Fact]
    public async Task Command_with_invalid_data_fails_with_the_errors_of_each_field()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<Echo, string>>();

        var result = await handler.HandleAsync(new Echo(string.Empty));

        result.IsSuccess.ShouldBeFalse();
        var error = result.Error.ShouldNotBeNull();
        error.Kind.ShouldBe(ErrorKind.Validation);
        error.Fields.ShouldHaveSingleItem().Key.ShouldBe("Text");
        error.Fields["Text"].ShouldBe(["Text is required."]);
    }

    [Fact]
    public async Task Command_with_valid_data_reaches_its_handler()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<Echo, string>>();

        var result = await handler.HandleAsync(new Echo("hello"));

        result.Value.ShouldBe("hello");
    }

    [Fact]
    public async Task Query_is_validated_too()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<Measure, int>>();

        var invalid = await handler.HandleAsync(new Measure(string.Empty));
        var valid = await handler.HandleAsync(new Measure("four"));

        invalid.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Validation);
        valid.Value.ShouldBe(4);
    }

    public sealed record Echo(string Text);

    public sealed record Measure(string Text);

    public sealed class EchoValidator : AbstractValidator<Echo>
    {
        public EchoValidator() => RuleFor(command => command.Text).NotEmpty().WithMessage("Text is required.");
    }

    public sealed class MeasureValidator : AbstractValidator<Measure>
    {
        public MeasureValidator() => RuleFor(query => query.Text).NotEmpty();
    }

    public sealed class EchoHandler : ICommandHandler<Echo, string>
    {
        public Task<Result<string>> HandleAsync(Echo command, CancellationToken cancellationToken = default) =>
            Task.FromResult<Result<string>>(command.Text);
    }

    public sealed class MeasureHandler : IQueryHandler<Measure, int>
    {
        public Task<Result<int>> HandleAsync(Measure query, CancellationToken cancellationToken = default) =>
            Task.FromResult<Result<int>>(query.Text.Length);
    }
}
