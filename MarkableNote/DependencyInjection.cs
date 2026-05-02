using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MarkableNote;

internal static class DependencyInjection
{
    internal static IServiceCollection AddMarkableNoteServices(
        this IServiceCollection services)
    {
        services.AddSingleton<INoteService, NoteService>();
        services.AddSingleton<ITagService, TagService>();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddSingleton<ISearchService, SearchService>();

        services.AddSingleton<EditorViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<NoteListViewModel>();
        services.AddTransient<TagTreeViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services;
    }
}
