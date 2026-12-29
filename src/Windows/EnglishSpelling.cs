using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartClipboard.Windows
{
    // Windows spellcheck.h interfaces. Only spelling requests are implemented.
    // No dictionary updates. Never auto-apply changes to the source document.
    internal sealed class EnglishSpelling : IDisposable
    {
        [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFactory
        {
            void Languages(out IEnumString list);
            void Supports([MarshalAs(UnmanagedType.LPWStr)] string tag, out int ok);
            void Create([MarshalAs(UnmanagedType.LPWStr)] string tag, out IChecker checker);
        }
        [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IChecker
        {
            void Language(out IntPtr tag);
            void Check([MarshalAs(UnmanagedType.LPWStr)] string text, out IErrors errors);
            void Suggest([MarshalAs(UnmanagedType.LPWStr)] string word, out IEnumString words);
        }
        [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IErrors
        {
            [PreserveSig] int Next(out IError error);
        }
        [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IError
        {
            void Start(out uint index);
            void Length(out uint size);
            void Action(out int kind);
            void Replacement(out IntPtr word);
        }
        private IChecker checker;
        private static void Release(object value) { if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value); }
        internal EnglishSpelling()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                return;
            IFactory factory = null;
            try
            {
                factory = (IFactory)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")));
                foreach (string tag in new[] { "en-IN", "en-GB", "en-US" })
                {
                    factory.Supports(tag, out int ok);
                    if (ok == 0)
                        continue;
                    factory.Create(tag, out checker);
                    if (checker != null)
                        break;
                }
            }
            catch (Exception) { checker = null; }
            finally { Release(factory); }
        }
        public void Dispose() { Release(checker); checker = null; }
        private static readonly HashSet<string> Keep = new HashSet<string>(("git github docker linux apache azure nodejs npm google kubectl yaml json bash ubuntu jira gmail vscode outlook javascript nginx systemd devops cloudwatch aws whatsapp localhost login dev devs redis slack rhel postgres react mysql teams ssh http html java api ai english pdf vpn url zoom dns id wifi startup kubernetes ansible terraform ayush jaipur").Split(' '), StringComparer.OrdinalIgnoreCase);
        internal static bool CloseEnough(string word, string suggestion)
        {
            if (word.Length < 5 || word.Length > 24 || Keep.Contains(word) || !Regex.IsMatch(word, "^[a-z]+$") || !Regex.IsMatch(suggestion, "^[a-z]+$"))
                return false;
            if (Math.Abs(word.Length - suggestion.Length) > 1 || word[0] != suggestion[0] || word == suggestion)
                return false;
            int i = 0;
            while (i < word.Length && i < suggestion.Length && word[i] == suggestion[i])
                i++;
            if (word.Length != suggestion.Length)
                return word.Length > suggestion.Length ? word.Remove(i, 1) == suggestion : suggestion.Remove(i, 1) == word;
            return word.Substring(i + 1) == suggestion.Substring(i + 1) ||
                (i + 1 < word.Length && word[i] == suggestion[i + 1] && word[i + 1] == suggestion[i] && word.Substring(i + 2) == suggestion.Substring(i + 2));
        }
        internal string Check(string text)
        {
            if (checker == null || text.Length > 4000)
                return text;
            IErrors errors = null;
            try
            {
                checker.Check(text, out errors);
                var result = new StringBuilder();
                int cursor = 0;
                for (int n = 0; n < 64 && errors != null && errors.Next(out IError error) == 0 && error != null; n++)
                {
                    IEnumString words = null;
                    try
                    {
                        error.Start(out uint pos);
                        error.Length(out uint length);
                        int start = (int)pos, size = (int)length;
                        if (start < cursor || size < 5 || size > 24 || start > text.Length - size)
                            continue;
                        string word = text.Substring(start, size);
                        if (!Regex.IsMatch(word, "^[a-z]+$") || Keep.Contains(word))
                            continue;
                        checker.Suggest(word, out words);
                        string[] values = new string[1];
                        if (words == null || words.Next(1, values, IntPtr.Zero) != 0 || string.IsNullOrEmpty(values[0]) || !CloseEnough(word, values[0]))
                            continue;
                        result.Append(text, cursor, start - cursor).Append(values[0]);
                        cursor = start + size;
                    }
                    finally { Release(words); Release(error); }
                }
                return result.Append(text, cursor, text.Length - cursor).ToString();
            }
            catch (Exception) { return text; }
            finally { Release(errors); }
        }
    }
}
