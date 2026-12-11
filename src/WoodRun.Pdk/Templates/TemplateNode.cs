namespace WoodRun.Pdk.Templates;

internal abstract record TemplateNode
{
    public abstract object? Evaluate(TemplateEnvironment environment);

    public sealed record Constant(object? Value) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) => Value;
    }

    public sealed record Variable(string Name) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) => environment.Lookup(Name);
    }

    public sealed record Index(TemplateNode Target, TemplateNode Key) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) =>
            Target.Evaluate(environment) is LuaTable table
                ? Key.Evaluate(environment) is { } key ? table.Index(key) : null
                : throw new InvalidOperationException("attempt to index a non-table value");
    }

    public sealed record Call(TemplateNode Function, IReadOnlyList<TemplateNode> Arguments) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) =>
            Function.Evaluate(environment) is Func<IReadOnlyList<object?>, object?> function
                ? function([.. Arguments.Select(argument => argument.Evaluate(environment))])
                : throw new InvalidOperationException("attempt to call a non-function value");
    }

    public sealed record Or(TemplateNode Left, TemplateNode Right) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) =>
            Left.Evaluate(environment) is var left && LuaValues.IsTruthy(left) ? left : Right.Evaluate(environment);
    }

    public sealed record And(TemplateNode Left, TemplateNode Right) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) =>
            Left.Evaluate(environment) is var left && !LuaValues.IsTruthy(left) ? left : Right.Evaluate(environment);
    }

    public sealed record Not(TemplateNode Operand) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) => !LuaValues.IsTruthy(Operand.Evaluate(environment));
    }

    public sealed record Compare(TemplateNode Left, TemplateNode Right, bool Negated) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) =>
            LuaValues.AreEqual(Left.Evaluate(environment), Right.Evaluate(environment)) != Negated;
    }

    public sealed record Concat(TemplateNode Left, TemplateNode Right) : TemplateNode
    {
        public override object? Evaluate(TemplateEnvironment environment) => Text(Left.Evaluate(environment)) + Text(Right.Evaluate(environment));

        private static string Text(object? value) => value is string or double
            ? LuaValues.ToText(value)
            : throw new InvalidOperationException("attempt to concatenate a " + LuaValues.TypeName(value) + " value");
    }
}
