namespace Insta360.AutoEdit.ModelCompat;

public sealed class Insta360ModelFormatException : IOException
{
    public Insta360ModelFormatException(string message)
        : base(message)
    {
    }
}
