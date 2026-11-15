using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TextEditor.Core.Models;
using TextEditor.Core.Repositories;

namespace TextEditor.Core.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly ISettingsRepository _repository;

    public SettingsService(ISettingsRepository repository) => _repository = repository;

    public async Task<UserSettings> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var stored = await _repository.GetAsync(userId, ct);
        if (stored is not null) return stored;

        return Defaults(userId);
    }

    public Task SaveAsync(UserSettings settings, CancellationToken ct = default)
        => _repository.UpsertAsync(settings, ct);

    private static UserSettings Defaults(Guid userId) => new(
        UserId: userId,
        Theme: "Light",
        DefaultFont: "Segoe UI",
        DefaultFontSize: 14,
        AutoSaveEnabled: true,
        AutoSaveMinutes: 5);
}