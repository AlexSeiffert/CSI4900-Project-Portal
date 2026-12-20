using API.Repositories;
using API.Tests.Support;

namespace API.Tests.Repository;

public class SettingsRepositoryTests
{
    [Fact]
    public async Task GetSettings_DefaultsToThreeWhenNothingIsStored()
    {
        await using var context = await RepositoryTestContext.CreateAsync();

        var settings = await new SettingsRepository(context.Db).GetSettings();

        Assert.Equal(3, settings.MaxGroupSize);
    }

    [Fact]
    public async Task UpdateSettings_PersistsTheGroupSizeAndUpdatesItAgain()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new SettingsRepository(context.Db);

        await repository.UpdateSettings(5);
        await repository.UpdateSettings(2);

        Assert.Equal(2, (await repository.GetSettings()).MaxGroupSize);
    }
}
