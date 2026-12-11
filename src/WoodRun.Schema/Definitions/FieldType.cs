using System.Diagnostics.CodeAnalysis;

namespace WoodRun.Schema.Definitions;

[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Member names mirror the schema type names of the configuration format.")]
public enum FieldType
{
    Unset,
    String,
    Number,
    Integer,
    Boolean,
    Array,
    Set,
    Map,
    Record,
    Foreign,
    Json,
    Any,
    Unknown,
}
