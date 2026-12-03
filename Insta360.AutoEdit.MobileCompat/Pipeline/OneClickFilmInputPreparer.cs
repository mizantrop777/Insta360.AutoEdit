namespace Insta360.AutoEdit.MobileCompat.Pipeline;

public static class OneClickFilmInputPreparer
{
    public static IReadOnlyList<OneClickFilmInput> Prepare(IEnumerable<OneClickFilmInput> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var result = new List<OneClickFilmInput>();
        var baseNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (OneClickFilmInput input in inputs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(input.Path);
            string baseName = Path.GetFileNameWithoutExtension(input.Path);
            if (!baseNames.Add(baseName))
            {
                continue;
            }

            if (input.IsApeiCompatible && input.Duration.TotalMilliseconds < 4000.0)
            {
                throw new OneClickFilmInputException(
                    $"APEI-compatible material '{Path.GetFileName(input.Path)}' is shorter than 4 seconds.");
            }

            result.Add(input);
        }

        if (result.Count == 0)
        {
            throw new OneClickFilmInputException("No supported source material was selected.");
        }

        return result;
    }
}
