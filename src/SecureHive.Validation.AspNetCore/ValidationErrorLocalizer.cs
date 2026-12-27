using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using SecureHive.ErrorOr;

namespace SecureHive.Validation.AspNetCore;

internal sealed class ValidationErrorLocalizer(ResourceManager resourceManager)
{
    public static CultureInfo GetRequestCulture(IServiceProvider? serviceProvider)
    {
        var accessor = serviceProvider?.GetService(typeof(IHttpContextAccessor)) as IHttpContextAccessor;
        var header = accessor?.HttpContext?.Request.Headers.AcceptLanguage;

        if (header is null || !StringWithQualityHeaderValue.TryParseList(header.Value.OfType<string>().ToArray(), out var languages))
            return CultureInfo.InvariantCulture;

        foreach (var language in languages.OrderByDescending(static value => value.Quality ?? 1))
        {
            if (language.Quality == 0 || language.Value == "*")
                continue;

            try
            {
                return CultureInfo.GetCultureInfo(language.Value.ToString());
            }
            catch (CultureNotFoundException)
            {
                // Ignore invalid culture names supplied by the client.
            }
        }

        return CultureInfo.InvariantCulture;
    }

    public string GetDescription(Error error, CultureInfo culture)
    {
        var description = resourceManager.GetString(error.Code, culture);
        if (description is null)
        {
            if (error.Metadata?.GetValueOrDefault(ValidationMetadataKeys.DescriptionTemplate) is not string template)
                return error.Description;

            description = template;
        }

        if (error.Metadata is null)
            return description;

        foreach (var item in error.Metadata)
        {
            if (item.Key is ValidationMetadataKeys.DescriptionTemplate or ValidationMetadataKeys.DisplayNameResourceKey)
                continue;

            var value = item.Value;
            if (item.Key == ValidationMetadataKeys.DisplayName && error.Metadata.GetValueOrDefault(ValidationMetadataKeys.DisplayNameResourceKey) is string displayNameResourceKey)
                value = resourceManager.GetString(displayNameResourceKey, culture) ?? value;

            if (item.Key == ValidationMetadataKeys.Value && error.Metadata.TryGetValue(ValidationMetadataKeys.DataClassification, out var classification))
            {
                value = classification switch
                {
                    string text => text,
                    char character => new string(character, Convert.ToString(value, CultureInfo.InvariantCulture)?.Length ?? 0),
                    _ => value
                };
            }

            description = description.Replace($"{{{item.Key}}}", Convert.ToString(value, culture));
        }

        return description;
    }
}
