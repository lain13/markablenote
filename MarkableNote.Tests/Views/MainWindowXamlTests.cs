using System.Xml;
using System.Xml.Linq;

namespace MarkableNote.Tests.Views;

public sealed class MainWindowXamlTests
{
    [Fact]
    public void MainWindow_UsesMenuThreePaneShellAndReaderByDefault()
    {
        var filePath = Path.Combine(GetProjectDirectory(), "Views", "MainWindow.xaml");
        var document = XDocument.Load(filePath);
        var elements = document.Descendants().ToArray();

        Assert.Contains(elements, element => element.Name.LocalName == "Menu");

        var topLevelHeaders = elements
            .Where(element => element.Name.LocalName == "Menu")
            .Elements()
            .Where(element => element.Name.LocalName == "MenuItem")
            .Select(element => (string?)element.Attribute("Header") ?? string.Empty)
            .ToArray();
        Assert.Equal(["File", "Edit", "View", "Window", "Help"], topLevelHeaders);

        Assert.Contains(elements, element =>
            element.Name.LocalName == "ColumnDefinition" &&
            (string?)element.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) == "NavigationColumn");
        Assert.Contains(elements, element =>
            element.Name.LocalName == "ColumnDefinition" &&
            (string?)element.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) == "NoteListColumn");

        var preview = Assert.Single(
            elements,
            element => element.Name.LocalName == "MarkdownPreviewControl");
        Assert.Equal(
            "2",
            preview.Attributes().Single(attribute =>
                attribute.Name.LocalName == "Grid.Column").Value);
        Assert.Contains(elements, element =>
            element.Name.LocalName == "ColumnDefinition" &&
            ((string?)element.Attribute("Width"))?.Contains("Editor.ShowsPreview") == true);

        Assert.DoesNotContain("Editor Ready:", File.ReadAllText(filePath));
        Assert.DoesNotContain("Preview Ready:", File.ReadAllText(filePath));
    }

    [Fact]
    public void FirstRun_CollapsesNativeWebViewWorkspaceBehindWelcomeScreen()
    {
        var filePath = Path.Combine(GetProjectDirectory(), "Views", "MainWindow.xaml");
        var document = XDocument.Load(filePath);
        var xamlNamespace = XName.Get(
            "Name",
            "http://schemas.microsoft.com/winfx/2006/xaml");

        var workspace = Assert.Single(document.Descendants(), element =>
            (string?)element.Attribute(xamlNamespace) == "WorkspaceShell");

        Assert.Equal(
            "{Binding HasOpenWorkspace, Converter={StaticResource BoolToVisibilityConverter}}",
            (string?)workspace.Attribute("Visibility"));
        Assert.Contains(
            workspace.Descendants(),
            element => element.Name.LocalName == "MonacoEditorControl");
        Assert.Contains(
            workspace.Descendants(),
            element => element.Name.LocalName == "MarkdownPreviewControl");
    }

    [Fact]
    public void ExplicitButtonStyles_InheritSharedControlTemplate()
    {
        var filePath = Path.Combine(GetProjectDirectory(), "Resources", "Theme.xaml");
        var document = XDocument.Load(filePath);
        var xamlKey = XName.Get(
            "Key",
            "http://schemas.microsoft.com/winfx/2006/xaml");

        foreach (var styleName in new[] { "IconButton", "AccentButton" })
        {
            var style = Assert.Single(document.Descendants(), element =>
                element.Name.LocalName == "Style" &&
                (string?)element.Attribute(xamlKey) == styleName);

            Assert.Equal(
                "{StaticResource {x:Type Button}}",
                (string?)style.Attribute("BasedOn"));
        }
    }

    [Fact]
    public void ModalOverlays_CollapseNativeWebViewSurfaces()
    {
        var filePath = Path.Combine(GetProjectDirectory(), "Views", "MainWindow.xaml");
        var document = XDocument.Load(filePath);
        var xamlKey = XName.Get(
            "Key",
            "http://schemas.microsoft.com/winfx/2006/xaml");

        foreach (var styleName in new[]
                 {
                     "EditorWebSurfaceStyle",
                     "PreviewWebSurfaceStyle"
                 })
        {
            var style = Assert.Single(document.Descendants(), element =>
                element.Name.LocalName == "Style" &&
                (string?)element.Attribute(xamlKey) == styleName);
            var conditions = style.Descendants()
                .Where(element => element.Name.LocalName == "Condition")
                .Select(element => new
                {
                    Binding = (string?)element.Attribute("Binding"),
                    Value = (string?)element.Attribute("Value")
                })
                .ToArray();

            Assert.Contains(conditions, condition =>
                condition.Binding?.Contains("CommandPalette.IsOpen") == true &&
                condition.Value == "False");
            Assert.Contains(conditions, condition =>
                condition.Binding?.Contains("QuickOpen.IsOpen") == true &&
                condition.Value == "False");
        }
    }

    [Fact]
    public void ModeSelector_ShowsPersistentActiveEditorState()
    {
        var filePath = Path.Combine(GetProjectDirectory(), "Views", "MainWindow.xaml");
        var document = XDocument.Load(filePath);
        var xamlKey = XName.Get(
            "Key",
            "http://schemas.microsoft.com/winfx/2006/xaml");

        var expectedStyles = new Dictionary<string, string>
        {
            ["ReadModeButtonStyle"] = "Editor.IsReading",
            ["EditModeButtonStyle"] = "Editor.IsEditing",
            ["SplitModeButtonStyle"] = "Editor.IsSplit"
        };

        foreach (var (styleName, stateProperty) in expectedStyles)
        {
            var style = Assert.Single(document.Descendants(), element =>
                element.Name.LocalName == "Style" &&
                (string?)element.Attribute(xamlKey) == styleName);
            var activeTrigger = Assert.Single(style.Descendants(), element =>
                element.Name.LocalName == "DataTrigger" &&
                ((string?)element.Attribute("Binding"))?.Contains(stateProperty) == true &&
                (string?)element.Attribute("Value") == "True");
            var highlightedProperties = activeTrigger.Elements()
                .Where(element => element.Name.LocalName == "Setter")
                .Select(element => (string?)element.Attribute("Property"))
                .ToArray();

            Assert.Contains("Background", highlightedProperties);
            Assert.Contains("BorderBrush", highlightedProperties);
            Assert.Contains("FontWeight", highlightedProperties);
        }

        foreach (var modeName in new[] { "Read mode", "Edit mode", "Split mode" })
        {
            Assert.Contains(document.Descendants(), element =>
                element.Name.LocalName == "Button" &&
                element.Attributes().Any(attribute =>
                    attribute.Name.LocalName == "AutomationProperties.Name" &&
                    attribute.Value == modeName));
        }
    }

    [Fact]
    public void CollectionCountBindings_AreExplicitlyOneWay()
    {
        var projectDirectory = GetProjectDirectory();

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

    private static string GetProjectDirectory() => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory,
        "..",
        "..",
        "..",
        "..",
        "MarkableNote"));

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
