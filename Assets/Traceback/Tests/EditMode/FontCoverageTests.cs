using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class FontCoverageTests
    {
        private static string FontPath()
        {
            return Path.Combine(TestPaths.RepoRoot(), "Assets", "Traceback", "Fonts", "Vazirmatn-Regular.ttf");
        }

        [Test]
        public void EveryCatalogCharacterHasAGlyph()
        {
            HashSet<int> glyphs = ReadCmap(File.ReadAllBytes(FontPath()));
            Assert.Greater(glyphs.Count, 100, "cmap looks empty");

            JsonNode root = Json.Parse(File.ReadAllText(TestPaths.ContentFile("traceback_text.json")));
            var failures = new List<string>();
            foreach (string lang in new[] { "en", "fa" })
            {
                JsonNode map = root[lang];
                foreach (string key in map.Keys)
                {
                    string text = Regex.Replace(map[key].AsString(), @"\{\d+\}", "0");
                    if (lang == "fa")
                    {
                        text = PersianShaper.PrepareForRtlText(Digits.Localize(text, "fa"));
                    }

                    var reported = new HashSet<int>();
                    for (int i = 0; i < text.Length; i++)
                    {
                        int cp = text[i];
                        if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                        {
                            cp = char.ConvertToUtf32(text[i], text[i + 1]);
                            i++;
                        }

                        if (cp == '\n' || glyphs.Contains(cp) || !reported.Add(cp))
                        {
                            continue;
                        }

                        failures.Add(lang + "." + key + " missing U+" + cp.ToString("X4"));
                    }
                }
            }

            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        private static HashSet<int> ReadCmap(byte[] data)
        {
            int tableCount = U16(data, 4);
            int cmapOffset = -1;
            for (int i = 0; i < tableCount; i++)
            {
                int rec = 12 + i * 16;
                if (Encoding.ASCII.GetString(data, rec, 4) == "cmap")
                {
                    cmapOffset = (int)U32(data, rec + 8);
                    break;
                }
            }

            Assert.GreaterOrEqual(cmapOffset, 0, "font has no cmap table");

            var result = new HashSet<int>();
            int subtableCount = U16(data, cmapOffset + 2);
            for (int i = 0; i < subtableCount; i++)
            {
                int rec = cmapOffset + 4 + i * 8;
                int sub = cmapOffset + (int)U32(data, rec + 4);
                int format = U16(data, sub);
                if (format == 4)
                {
                    ReadFormat4(data, sub, result);
                }
                else if (format == 12)
                {
                    ReadFormat12(data, sub, result);
                }
            }

            return result;
        }

        private static void ReadFormat4(byte[] data, int sub, HashSet<int> result)
        {
            int segCount = U16(data, sub + 6) / 2;
            int endCodes = sub + 14;
            int startCodes = endCodes + segCount * 2 + 2;
            int idDeltas = startCodes + segCount * 2;
            int idRangeOffsets = idDeltas + segCount * 2;
            for (int s = 0; s < segCount; s++)
            {
                int end = U16(data, endCodes + s * 2);
                int start = U16(data, startCodes + s * 2);
                int delta = U16(data, idDeltas + s * 2);
                int rangeOffset = U16(data, idRangeOffsets + s * 2);
                for (int c = start; c <= end && c != 0xFFFF; c++)
                {
                    int glyph;
                    if (rangeOffset == 0)
                    {
                        glyph = (c + delta) & 0xFFFF;
                    }
                    else
                    {
                        int addr = idRangeOffsets + s * 2 + rangeOffset + (c - start) * 2;
                        glyph = addr + 1 < data.Length ? U16(data, addr) : 0;
                        if (glyph != 0)
                        {
                            glyph = (glyph + delta) & 0xFFFF;
                        }
                    }

                    if (glyph != 0)
                    {
                        result.Add(c);
                    }
                }
            }
        }

        private static void ReadFormat12(byte[] data, int sub, HashSet<int> result)
        {
            long groups = U32(data, sub + 12);
            for (long g = 0; g < groups; g++)
            {
                int rec = sub + 16 + (int)g * 12;
                long start = U32(data, rec);
                long end = U32(data, rec + 4);
                long startGlyph = U32(data, rec + 8);
                for (long c = start; c <= end; c++)
                {
                    if (startGlyph + (c - start) != 0)
                    {
                        result.Add((int)c);
                    }
                }
            }
        }

        private static int U16(byte[] d, int o)
        {
            return (d[o] << 8) | d[o + 1];
        }

        private static long U32(byte[] d, int o)
        {
            return ((long)d[o] << 24) | ((long)d[o + 1] << 16) | ((long)d[o + 2] << 8) | d[o + 3];
        }
    }
}
