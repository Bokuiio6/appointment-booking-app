namespace Mawaeed.Web.Infrastructure;

/// <summary>أيقونات SVG خطية خفيفة بدل أي مكتبة أيقونات خارجية.</summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["calendar"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"16\" rx=\"3\"/><path d=\"M8 3v4M16 3v4M3 11h18\"/>",
        ["calendar-check"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"16\" rx=\"3\"/><path d=\"M8 3v4M16 3v4M3 11h18\"/><path d=\"m9 16 2 2 4-4\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M12 7v5l3 2\"/>",
        ["stethoscope"] = "<path d=\"M5 4v5a5 5 0 0 0 10 0V4\"/><path d=\"M10 14v2a4 4 0 0 0 8 0v-1\"/><circle cx=\"18\" cy=\"13\" r=\"2\"/><path d=\"M3 4h4M13 4h4\"/>",
        ["child"] = "<circle cx=\"12\" cy=\"7\" r=\"3.2\"/><path d=\"M6 21v-2a6 6 0 0 1 12 0v2\"/><path d=\"M9 12h6\"/>",
        ["activity"] = "<path d=\"M3 12h4l3-7 4 14 3-7h4\"/>",
        ["leaf"] = "<path d=\"M11 20A7 7 0 0 1 4 13V6a2 2 0 0 1 2-2h7a7 7 0 0 1 0 14h-2z\"/><path d=\"M4 20 20 4\"/>",
        ["repeat"] = "<path d=\"m17 2 4 4-4 4\"/><path d=\"M3 11V9a4 4 0 0 1 4-4h14\"/><path d=\"m7 22-4-4 4-4\"/><path d=\"M21 13v2a4 4 0 0 1-4 4H3\"/>",
        ["check"] = "<path d=\"m5 13 4 4L19 7\"/>",
        ["x"] = "<path d=\"M6 6l12 12M18 6 6 18\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20a6.5 6.5 0 0 1 13 0\"/><path d=\"M16 5.5a3.5 3.5 0 0 1 0 6.9\"/><path d=\"M17.5 20a6.6 6.6 0 0 0-2-4.7\"/>",
        ["dashboard"] = "<rect x=\"3\" y=\"3\" width=\"7\" height=\"9\" rx=\"2\"/><rect x=\"14\" y=\"3\" width=\"7\" height=\"5\" rx=\"2\"/><rect x=\"14\" y=\"11\" width=\"7\" height=\"10\" rx=\"2\"/><rect x=\"3\" y=\"15\" width=\"7\" height=\"6\" rx=\"2\"/>",
        ["list"] = "<path d=\"M8 6h13M8 12h13M8 18h13\"/><circle cx=\"3.5\" cy=\"6\" r=\"1\"/><circle cx=\"3.5\" cy=\"12\" r=\"1\"/><circle cx=\"3.5\" cy=\"18\" r=\"1\"/>",
        ["logout"] = "<path d=\"M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4\"/><path d=\"m16 17 5-5-5-5\"/><path d=\"M21 12H9\"/>",
        ["search"] = "<circle cx=\"11\" cy=\"11\" r=\"7\"/><path d=\"m20 20-3.6-3.6\"/>",
        ["phone"] = "<path d=\"M6 3h3l2 5-2.5 1.5a12 12 0 0 0 6 6L16 13l5 2v3a2 2 0 0 1-2.2 2A17 17 0 0 1 4 5.2 2 2 0 0 1 6 3z\"/>",
        ["shield"] = "<path d=\"M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z\"/>",
        ["arrow"] = "<path d=\"M19 12H5\"/><path d=\"m12 5-7 7 7 7\"/>",
        ["chevron"] = "<path d=\"m15 6-6 6 6 6\"/>",
        ["filter"] = "<path d=\"M3 5h18l-7 8v6l-4-2v-4z\"/>",
        ["spark"] = "<path d=\"M12 3v4M12 17v4M3 12h4M17 12h4M6 6l2.5 2.5M15.5 15.5 18 18M18 6l-2.5 2.5M8.5 15.5 6 18\"/>",
        ["chart"] = "<path d=\"M4 20V10M10 20V4M16 20v-7M22 20H2\"/>",
        ["user"] = "<circle cx=\"12\" cy=\"8\" r=\"4\"/><path d=\"M4 21a8 8 0 0 1 16 0\"/>",
        ["money"] = "<rect x=\"2\" y=\"6\" width=\"20\" height=\"12\" rx=\"3\"/><circle cx=\"12\" cy=\"12\" r=\"2.5\"/><path d=\"M6 12h.01M18 12h.01\"/>",
        ["pin"] = "<path d=\"M12 21s7-6.2 7-11a7 7 0 1 0-14 0c0 4.8 7 11 7 11z\"/><circle cx=\"12\" cy=\"10\" r=\"2.5\"/>",
        ["info"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M12 11v5M12 8h.01\"/>",
        ["alert"] = "<path d=\"M12 3 2.5 20h19z\"/><path d=\"M12 9v5M12 17h.01\"/>"
    };

    public static string Svg(string name, int size = 20)
    {
        var path = Paths.TryGetValue(name, out var value) ? value : Paths["info"];
        return $"<svg width=\"{size}\" height=\"{size}\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" " +
               $"stroke-width=\"1.7\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">{path}</svg>";
    }
}
