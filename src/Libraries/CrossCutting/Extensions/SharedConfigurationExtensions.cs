using Microsoft.Extensions.Configuration;

namespace CrossCutting.Extensions;

public static class SharedConfigurationExtensions
{
    public static IConfigurationBuilder AddSharedJson(this IConfigurationManager configuration, string rootPath)
    {
        var sharedSettingsPath = Path.GetFullPath(
            Path.Combine(
                rootPath,
                "../../../Shared/shared-appsettings.json"
            )
        );

        configuration
            .AddJsonFile(sharedSettingsPath, optional: false, reloadOnChange: true);

        return configuration;
    }
}
