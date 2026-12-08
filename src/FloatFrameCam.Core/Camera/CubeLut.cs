using System.Globalization;

namespace FloatFrameCam.Core.Camera;

public static class CubeLut
{
    public const int MaximumFileBytes = 24 * 1024 * 1024;

    public static ImportedLut Read(TextReader reader, string name, CancellationToken cancellationToken = default)
    {
        var min = new LutRgb(0, 0, 0);
        var max = new LutRgb(1, 1, 1);
        var hasMin = false;
        var hasMax = false;
        byte[]? data = null;
        var size = 0;
        var offset = 0;
        var lineNumber = 0;
        while (reader.ReadLine() is { } line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lineNumber++;
            var comment = line.IndexOf('#');
            var fields = (comment < 0 ? line : line[..comment])
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0)
                continue;

            switch (fields[0])
            {
                case "TITLE" when offset == 0:
                    break;
                case "LUT_1D_SIZE":
                case "LUT_1D_INPUT_RANGE":
                    throw new NotSupportedException("Only 3D .cube LUTs are supported.");
                case "LUT_3D_SIZE" when data is null &&
                    fields.Length == 2 && int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out size) &&
                    size is >= 2 and <= ImportedLut.MaximumSize:
                    data = new byte[size * size * size * 3];
                    break;
                case "DOMAIN_MIN" when offset == 0 && !hasMin:
                    min = ReadRgb(fields, 1);
                    hasMin = true;
                    break;
                case "DOMAIN_MAX" when offset == 0 && !hasMax:
                    max = ReadRgb(fields, 1);
                    hasMax = true;
                    break;
                case "LUT_3D_INPUT_RANGE" when offset == 0 && !hasMin && !hasMax && fields.Length == 3:
                    var low = ReadNumber(fields[1]);
                    var high = ReadNumber(fields[2]);
                    min = new(low, low, low);
                    max = new(high, high, high);
                    hasMin = hasMax = true;
                    break;
                default:
                    if (data is null || offset >= data.Length)
                        throw InvalidLine();
                    var rgb = ReadRgb(fields, 0);
                    data[offset++] = DisplayByte(rgb.R);
                    data[offset++] = DisplayByte(rgb.G);
                    data[offset++] = DisplayByte(rgb.B);
                    break;
            }
        }

        if (data is null || offset != data.Length || !min.HasRangeTo(max))
            throw new FormatException("The LUT has an incomplete table or an invalid input range.");
        name = string.IsNullOrWhiteSpace(name) ? "LUT" : name.Trim();
        return new(Guid.NewGuid(), name[..Math.Min(name.Length, ImportedLut.MaximumNameLength)], size, min, max, data);

        LutRgb ReadRgb(string[] values, int start)
        {
            if (values.Length != start + 3)
                throw InvalidLine();
            return new(ReadNumber(values[start]), ReadNumber(values[start + 1]), ReadNumber(values[start + 2]));
        }

        float ReadNumber(string field) =>
            float.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && float.IsFinite(value)
                ? value : throw InvalidLine();

        FormatException InvalidLine() => new($"Invalid .cube data at line {lineNumber}.");
    }

    private static byte DisplayByte(float value) => (byte)MathF.Round(Math.Clamp(value, 0, 1) * 255);
}
