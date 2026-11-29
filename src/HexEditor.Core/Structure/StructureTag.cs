using HexEditor.Core.Tagging;

#pragma warning disable CA1716 // the library is for C#, where Structure is no keyword
namespace HexEditor.Core.Structure;
#pragma warning restore CA1716

public record class StructureTag(string? Label = null) : ITag;