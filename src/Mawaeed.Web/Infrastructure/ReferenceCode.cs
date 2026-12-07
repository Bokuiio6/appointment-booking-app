using System.Security.Cryptography;

namespace Mawaeed.Web.Infrastructure;

public static class ReferenceCode
{
    // من غير حروف ممكن تتلخبط مع بعض (0/O, 1/I).
    private const string Alphabet = "23456789ACDEFGHJKLMNPQRTUVWXY";

    public static string New() => "MW-" + RandomNumberGenerator.GetString(Alphabet, 5);
}
