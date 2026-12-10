using System.Reflection;

[assembly: AssemblyTitle("Jiguda's Stickies")]
[assembly: AssemblyDescription("Jiguda's Stickies - sticky notes with backup and cloud sync")]
[assembly: AssemblyProduct("Jiguda's Stickies")]
[assembly: AssemblyCompany("Jiguda")]
[assembly: AssemblyCopyright("Copyright (c) Jiguda")]
[assembly: AssemblyVersion("1.7.0.1")]
[assembly: AssemblyFileVersion("1.7.0.1")]

namespace StickiesClone
{
    /// <summary>User-visible branding, kept in one place.</summary>
    public static class Brand
    {
        public const string Name = "Jiguda's Stickies";
        public const string ShortName = "Jiguda's Stickies";
        public const string DataFolderName = "JigudasStickies";
        public const string ExecutableName = "JigudasStickies.exe";
        public const string MutexName = "JigudasStickies.SingleInstance";
        public const string HomeVariable = "JIGUDAS_STICKIES_HOME";
        public const string LegacyHomeVariable = "STICKIESCLONE_HOME";
        public const string PortableMarker = "portable.txt";
    }
}
