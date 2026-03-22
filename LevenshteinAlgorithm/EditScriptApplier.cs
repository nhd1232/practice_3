using System;
using System.Collections.Generic;
using System.Text;

namespace LevenshteinAlgorithm;

public static class EditScriptApplier
{
    public static string Apply(string source, IEnumerable<EditOperation> operations)
    {
        source ??= string.Empty;
        var sb = new StringBuilder(source);

        foreach (var op in operations)
        {
            switch (op.Op)
            {
                case "replace":
                    if (op.Pos < 0 || op.Pos >= sb.Length) throw new ArgumentOutOfRangeException(nameof(op.Pos));
                    sb[op.Pos] = (op.To ?? throw new InvalidOperationException("replace требует To"))[0];
                    break;

                case "delete":
                    if (op.Pos < 0 || op.Pos >= sb.Length) throw new ArgumentOutOfRangeException(nameof(op.Pos));
                    sb.Remove(op.Pos, 1);
                    break;

                case "insert":
                    if (op.Pos < 0 || op.Pos > sb.Length) throw new ArgumentOutOfRangeException(nameof(op.Pos));
                    sb.Insert(op.Pos, (op.To ?? throw new InvalidOperationException("insert требует To"))[0]);
                    break;

                default:
                    throw new InvalidOperationException($"Неизвестная операция: {op.Op}");
            }
        }

        return sb.ToString();
    }
}
