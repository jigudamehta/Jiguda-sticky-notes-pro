using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace StickiesClone
{
    /// <summary>
    /// Uses the spell checker built into Windows 10/11 (no dictionary files
    /// or third-party packages ship with this app).
    /// </summary>
    public static class WindowsSpellCheck
    {
        public class Issue
        {
            public string Word = "";
            public int Start;
            public int Length;
            public List<string> Suggestions = new List<string>();
            public string Replacement = "";
        }

        public static List<Issue> Check(string text)
        {
            List<Issue> result = new List<Issue>();
            if (string.IsNullOrEmpty(text)) return result;

            object factory = null;
            ISpellCheckerFactory ifactory = null;
            ISpellChecker checker = null;
            IEnumSpellingError errors = null;
            ISpellingError error = null;
            IEnumString suggestions = null;
            try
            {
                factory = new SpellCheckerFactoryClass();
                ifactory = (ISpellCheckerFactory)factory;

                string language = CultureInfo.CurrentUICulture.Name;
                if (!Supported(ifactory, language)) language = "en-US";
                if (!Supported(ifactory, language)) return result;
                checker = ifactory.CreateSpellChecker(language);

                errors = checker.Check(text);
                while (true)
                {
                    if (error != null) { Marshal.ReleaseComObject(error); error = null; }
                    error = errors.Next();
                    if (error == null) break;

                    Issue issue = new Issue();
                    issue.Start = (int)error.StartIndex;
                    issue.Length = (int)error.Length;
                    if (issue.Start < 0 || issue.Length <= 0 || issue.Start + issue.Length > text.Length) continue;
                    issue.Word = text.Substring(issue.Start, issue.Length);
                    issue.Replacement = error.Replacement ?? "";

                    if (error.CorrectiveAction == CorrectiveAction.GetSuggestions)
                    {
                        if (suggestions != null) { Marshal.ReleaseComObject(suggestions); suggestions = null; }
                        suggestions = checker.Suggest(issue.Word);
                        for (int i = 0; i < 8; i++)
                        {
                            string word;
                            uint fetched;
                            suggestions.Next(1, out word, out fetched);
                            if (fetched == 0 || string.IsNullOrEmpty(word)) break;
                            issue.Suggestions.Add(word);
                        }
                        if (issue.Suggestions.Count > 0) issue.Replacement = issue.Suggestions[0];
                    }
                    result.Add(issue);
                    if (result.Count >= 200) break;
                }
            }
            catch (Exception ex)
            {
                Log.Write("Spell check unavailable: " + ex.Message);
            }
            finally
            {
                if (suggestions != null) try { Marshal.ReleaseComObject(suggestions); } catch { }
                if (error != null) try { Marshal.ReleaseComObject(error); } catch { }
                if (errors != null) try { Marshal.ReleaseComObject(errors); } catch { }
                if (checker != null) try { Marshal.ReleaseComObject(checker); } catch { }
                if (ifactory != null) try { Marshal.ReleaseComObject(ifactory); } catch { }
                if (factory != null) try { Marshal.ReleaseComObject(factory); } catch { }
            }
            return result;
        }

        public static void Ignore(string word)
        {
            object factory = null;
            ISpellCheckerFactory ifactory = null;
            ISpellChecker checker = null;
            try
            {
                factory = new SpellCheckerFactoryClass();
                ifactory = (ISpellCheckerFactory)factory;
                string language = CultureInfo.CurrentUICulture.Name;
                if (!Supported(ifactory, language)) language = "en-US";
                if (!Supported(ifactory, language)) return;
                checker = ifactory.CreateSpellChecker(language);
                checker.Ignore(word);
            }
            catch { }
            finally
            {
                if (checker != null) try { Marshal.ReleaseComObject(checker); } catch { }
                if (ifactory != null) try { Marshal.ReleaseComObject(ifactory); } catch { }
                if (factory != null) try { Marshal.ReleaseComObject(factory); } catch { }
            }
        }

        private static bool Supported(ISpellCheckerFactory factory, string language)
        {
            try { return factory.IsSupported(language) != 0; }
            catch { return false; }
        }

        private enum CorrectiveAction
        {
            None,
            GetSuggestions,
            Replace,
            Delete
        }

        [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISpellingError
        {
            uint StartIndex { get; }
            uint Length { get; }
            CorrectiveAction CorrectiveAction { get; }
            string Replacement { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
        }

        [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IEnumSpellingError
        {
            [return: MarshalAs(UnmanagedType.Interface)]
            ISpellingError Next();
        }

        [ComImport, Guid("00000101-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IEnumString
        {
            void Next([In] uint celt, [MarshalAs(UnmanagedType.LPWStr)] out string rgelt, out uint pceltFetched);
            void Skip([In] uint celt);
            void Reset();
            void Clone([MarshalAs(UnmanagedType.Interface)] out IEnumString ppenum);
        }

        [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISpellChecker
        {
            string languageTag { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
            [return: MarshalAs(UnmanagedType.Interface)]
            IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr), In] string text);
            [return: MarshalAs(UnmanagedType.Interface)]
            IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr), In] string word);
            void Add([MarshalAs(UnmanagedType.LPWStr), In] string word);
            void Ignore([MarshalAs(UnmanagedType.LPWStr), In] string word);
            void AutoCorrect([MarshalAs(UnmanagedType.LPWStr), In] string from, [MarshalAs(UnmanagedType.LPWStr), In] string to);
            byte GetOptionValue([MarshalAs(UnmanagedType.LPWStr), In] string optionId);
            IEnumString OptionIds { [return: MarshalAs(UnmanagedType.Interface)] get; }
            string Id { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
            string LocalizedName { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
            uint add_SpellCheckerChanged([MarshalAs(UnmanagedType.Interface), In] object handler);
            void remove_SpellCheckerChanged([In] uint eventCookie);
            [return: MarshalAs(UnmanagedType.Interface)]
            object GetOptionDescription([MarshalAs(UnmanagedType.LPWStr), In] string optionId);
            [return: MarshalAs(UnmanagedType.Interface)]
            IEnumSpellingError ComprehensiveCheck([MarshalAs(UnmanagedType.LPWStr), In] string text);
        }

        [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISpellCheckerFactory
        {
            IEnumString SupportedLanguages { [return: MarshalAs(UnmanagedType.Interface)] get; }
            int IsSupported([MarshalAs(UnmanagedType.LPWStr), In] string languageTag);
            [return: MarshalAs(UnmanagedType.Interface)]
            ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr), In] string languageTag);
        }

        [ComImport, Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")]
        private class SpellCheckerFactoryClass { }
    }
}
