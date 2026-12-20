using System;
using System.Text.Json;
using Cut.Data;
using Microsoft.AspNetCore.Http;

namespace Cut.Web
{
    public static class SettingsCookie
    {
        public const string CookieName = "cut-settings";

        public static Settings Load(HttpContext context)
        {
            if (context != null && context.Request.Cookies.TryGetValue(CookieName, out string json) && !string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var settings = JsonSerializer.Deserialize<Settings>(json);
                    if (settings != null && settings.IsValid(out _))
                        return settings;
                }
                catch (JsonException)
                {
                    // Повреждённая cookie — используем настройки по умолчанию.
                }
            }

            return new Settings();
        }

        public static void Save(HttpContext context, Settings settings)
        {
            var options = new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true
            };
            context.Response.Cookies.Append(CookieName, JsonSerializer.Serialize(settings), options);
        }
    }
}
