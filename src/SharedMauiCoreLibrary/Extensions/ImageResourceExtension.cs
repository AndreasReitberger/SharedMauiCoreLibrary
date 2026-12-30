using System.Reflection;
using System.Xml;

namespace AndreasReitberger.Shared.Core.Extensions
{
    // Source: https://docs.microsoft.com/en-us/dotnet/maui/user-interface/controls/image
    [ContentProperty("Source")]
    public class ImageResourceExtension : IMarkupExtension<ImageSource>
    {
        public string Source { set; get; } = string.Empty;

        public ImageSource ProvideValue(IServiceProvider serviceProvider)
        {
            if (string.IsNullOrEmpty(Source))
            {
                IXmlLineInfo lineInfo = (serviceProvider.GetService(typeof(IXmlLineInfoProvider)) is IXmlLineInfoProvider lineInfoProvider) ? lineInfoProvider.XmlLineInfo : new XmlLineInfo();
                throw new XamlParseException("ImageResourceExtension requires Source property to be set", lineInfo);
            }

            Assembly library = typeof(ImageResourceExtension).Assembly;
            Assembly?[] assemblies =
            [
                (serviceProvider?.GetService(typeof(IRootObjectProvider)) as IRootObjectProvider)?.RootObject?.GetType().Assembly,
                Application.Current?.GetType().Assembly,
                library,
            ];
            foreach (Assembly assembly in assemblies.OfType<Assembly>())
            {
                if (FindResource(assembly, Source) is string resource)
                    return ImageSource.FromResource(resource, assembly);
            }
            return ImageSource.FromResource($"{library.GetName().Name}.{Source}", library);
        }

        // The names start with the root namespace of the project, which can differ from the assembly name
        static string? FindResource(Assembly assembly, string source)
        {
            string[] names = assembly.GetManifestResourceNames();
            return names.FirstOrDefault(name => name == source)
                ?? names.FirstOrDefault(name => name == $"{assembly.GetName().Name}.{source}")
                ?? names.FirstOrDefault(name => name.EndsWith($".{source}", StringComparison.Ordinal));
        }

        object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider)
        {
            return (this as IMarkupExtension<ImageSource>).ProvideValue(serviceProvider);
        }
    }
}
