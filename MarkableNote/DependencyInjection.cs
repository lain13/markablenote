using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.ViewModels;
using MarkableNote.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MarkableNote;

internal static class DependencyInjection
{
    internal static IServiceCollection AddMarkableNoteServices(
        this IServiceCollection services)
    {
        services.AddSingleton<IRecycleBinService, WindowsRecycleBinService>();
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<ITagService, TagService>();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddSingleton<ISearchService, SearchService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IWorkspaceService, WorkspaceService>();
        services.AddSingleton<IAttachmentService, AttachmentService>();
        services.AddSingleton<IImportExportService, ImportExportService>();
        services.AddSingleton<IUserPromptService, MessageBoxUserPromptService>();

        services.AddSingleton<EditorViewModel>();
        services.AddSingleton<NoteListViewModel>();
        services.AddSingleton<TagTreeViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<CommandPaletteViewModel>();
        services.AddSingleton<MainViewModel>();

        return services;
    }
}
