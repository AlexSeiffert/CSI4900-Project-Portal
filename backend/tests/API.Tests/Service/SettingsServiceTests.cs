using API.DTOs.Request;
using API.Models;
using API.Repositories.Interfaces;
using API.Services;
using Moq;

namespace API.Tests.Service;

public class SettingsServiceTests
{
    private readonly Mock<ISettingsRepository> _repository = new();

    [Fact]
    public async Task GetSettings_ReturnsTheStoredGroupSize()
    {
        _repository.Setup(repository => repository.GetSettings(CancellationToken.None)).ReturnsAsync(new AppSettings { MaxGroupSize = 5 });

        var result = await new SettingsService(_repository.Object).GetSettings(CancellationToken.None);

        Assert.Equal(5, result.MaxGroupSize);
    }

    [Fact]
    public async Task UpdateSettings_SavesAndReturnsTheNewGroupSize()
    {
        _repository.Setup(repository => repository.UpdateSettings(4, CancellationToken.None)).ReturnsAsync(new AppSettings { MaxGroupSize = 4 });

        var result = await new SettingsService(_repository.Object).UpdateSettings(new UpdateAppSettings { MaxGroupSize = 4 }, CancellationToken.None);

        Assert.Equal(4, result.MaxGroupSize);
    }
}
