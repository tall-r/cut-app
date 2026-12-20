using System;
using System.Reflection;

namespace Cut.Data
{
    /// <summary>
    /// Сведения о версии приложения. Версия задаётся один раз в Directory.Build.props.
    /// </summary>
    public static class AppInfo
    {
        private static readonly string _version = ResolveVersion();

        public static string Version => _version;

        private static string ResolveVersion()
        {
            var assembly = typeof(AppInfo).Assembly;
            string informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(informational))
            {
                int plusIndex = informational.IndexOf('+');
                return plusIndex >= 0 ? informational.Substring(0, plusIndex) : informational;
            }

            var version = assembly.GetName().Version;
            return version != null
                ? $"{version.Major}.{version.Minor}.{version.Build}"
                : "unknown";
        }
    }
}
