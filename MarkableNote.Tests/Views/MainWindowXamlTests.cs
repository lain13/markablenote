using System.Xml;
using System.Xml.Linq;

namespace MarkableNote.Tests.Views;

public sealed class MainWindowXamlTests
{
    [Fact]
    public void CollectionCountBindings_AreExplicitlyOneWay()
    {
        var projectDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "MarkableNote"));

        var violations = Directory
            .EnumerateFiles(projectDirectory, "*.xaml", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file, projectDirectory))
            .SelectMany(file => FindCollectionCountBindingViolations(file))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "Collection Count bindings target read-only properties and must be " +
            "explicitly OneWay:" + Environment.NewLine +
            string.Join(Environment.NewLine, violations));
    }

    private static bool IsBuildOutput(string filePath, string projectDirectory)
    {
        var relativePath = Path.GetRelativePath(projectDirectory, filePath);
        var firstSegment = relativePath.Split(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar)[0];

        return firstSegment.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
               firstSegment.Equals("obj", StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> FindCollectionCountBindingViolations(
        string filePath)
    {
        var document = XDocument.Load(filePath, LoadOptions.SetLineInfo);

        foreach (var attribute in document.Descendants().Attributes())
        {
            var value = attribute.Value;

            if (!value.StartsWith("{Binding ", StringComparison.Ordinal) ||
                !value.Contains(".Count", StringComparison.Ordinal) ||
                value.Contains("Mode=OneWay", StringComparison.Ordinal))
            {
                continue;
            }

            var lineInfo = (IXmlLineInfo)attribute;
            yield return $"{Path.GetFileName(filePath)}:{lineInfo.LineNumber} " +
                         $"{attribute.Name.LocalName}=\"{value}\"";
        }
    }
}
