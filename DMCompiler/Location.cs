using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DMCompiler;

/// <remarks>
/// Packed into 8 bytes; every token, AST node, expression and annotated bytecode holds at least one of these.
/// </remarks>
public readonly struct Location {
    // From the highest bit: 20 bits of file ID, 22 bits of line, 21 bits of column, 1 bit for DMStandard.
    // This assumes that multi-million line/column files don't really happen in practice.
    // Line and column are stored as value + 1, so default(Location) has no file, line or column.
    private const int LineBits = 22, ColumnBits = 21;
    private const int LineMask = (1 << LineBits) - 1, ColumnMask = (1 << ColumnBits) - 1;

    // A file's ID is its index in this list. ID 0 is "no file".
    // Not thread-safe but we're not running multiple compilers simultaneously in one process anyway
    private static readonly List<string?> Files = new(8192) { null };

    /// <summary>
    /// For when DM location information can't be determined.
    /// </summary>
    public static readonly Location Unknown = new();

    /// <summary>
    /// For when internal OpenDream warnings/errors are raised or something internal needs to be passed a location.
    /// </summary>
    public static readonly Location Internal = new("<internal>", null, null);

    private readonly ulong _packed;

    /// <remarks>This adds the file to the list every time. Use <see cref="AddFile"/> to create many locations in one file.</remarks>
    public Location(string filePath, int? line, int? column, bool inDMStandard = false)
        : this(AddFile(filePath), line, column, inDMStandard) { }

    /// <param name="fileId">An ID given by <see cref="AddFile"/></param>
    [SuppressMessage("ReSharper", "InvalidXmlDocComment")]
    internal Location(int fileId, int? line, int? column, bool inDMStandard) {
        _packed = ((ulong)fileId << (LineBits + ColumnBits + 1)) |
                  ((ulong)(line + 1 ?? 0) << (ColumnBits + 1)) |
                  ((ulong)(column + 1 ?? 0) << 1) |
                  (inDMStandard ? 1UL : 0UL);
    }

    public string SourceFile => Files[(int)(_packed >> (LineBits + ColumnBits + 1))]!;
    public int? Line => ((int)(_packed >> (ColumnBits + 1)) & LineMask) is var line and not 0 ? line - 1 : null;
    public int? Column => ((int)(_packed >> 1) & ColumnMask) is var column and not 0 ? column - 1 : null;
    public bool InDMStandard => (_packed & 1) != 0;

    /// <returns>The file's ID, for creating locations with</returns>
    internal static int AddFile(string filePath) {
        Files.Add(filePath);
        return Files.Count - 1;
    }

    public override string ToString() {
        var builder = new StringBuilder(SourceFile);

        if (Line is not null) {
            builder.Append(":" + Line);

            if (Column is not null) {
                builder.Append(":" + Column);
            }
        }

        return builder.ToString();
    }
}
