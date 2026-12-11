using System.Text;

namespace Traceback.Core
{
    public static class Digits
    {
        public static string Localize(string text, string lang)
        {
            if (text == null)
            {
                return null;
            }

            if (lang != "fa")
            {
                return text;
            }

            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c >= '0' && c <= '9')
                {
                    sb.Append((char)('۰' + (c - '0')));
                }
                else if (c == '%')
                {
                    sb.Append('٪');
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }
    }
}
