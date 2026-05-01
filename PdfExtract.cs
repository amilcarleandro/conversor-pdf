using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

class PdfExtract {
    static void Main(string[] args) {
        byte[] pdf = File.ReadAllBytes(args[0]);
        string raw = Encoding.Latin1.GetString(pdf);
        // Find all FlateDecode streams
        var objPattern = new Regex(@"<<[^>]*?/FlateDecode[^>]*?>>\s*stream\r?\n", RegexOptions.Singleline);
        var matches = objPattern.Matches(raw);
        Console.WriteLine("Compressed streams found: " + matches.Count);
        int idx = 0;
        foreach (Match m in matches) {
            int start = m.Index + m.Length;
            int end = raw.IndexOf("endstream", start);
            if (end < 0 || end - start > 500000) { idx++; continue; }
            byte[] compressed = Encoding.Latin1.GetBytes(raw.Substring(start, end - start));
            try {
                using var ms = new MemoryStream(compressed);
                using var deflate = new ZLibStream(ms, CompressionMode.Decompress);
                using var ms2 = new MemoryStream();
                deflate.CopyTo(ms2);
                string text = Encoding.Latin1.GetString(ms2.ToArray());
                // Extract text between parentheses (PDF string literals) or Tj/TJ operators
                var textParts = Regex.Matches(text, @"\(([^)\\]|\\[()\\nrtbf]|\\[0-7]{1,3})*\)");
                if (textParts.Count > 0) {
                    Console.WriteLine("--- Stream " + idx + " ---");
                    foreach (Match tp in textParts) {
                        string s = tp.Value.Trim('(',')');
                        if (s.Length > 1) Console.WriteLine(s);
                    }
                }
            } catch {}
            idx++;
        }
    }
}
