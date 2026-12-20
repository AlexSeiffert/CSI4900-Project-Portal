using System.ComponentModel.DataAnnotations;
using System.Reflection;
using API.Controllers;
using API.DTOs;
using API.DTOs.Request;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Moq;

namespace API.Tests.Controller;

public class SettingsControllerTests
{
    private readonly Mock<ISettingsService> _service = new();

    [Fact]
    public async Task UpdateSettings_ReturnsTheSavedSettings()
    {
        var saved = new AppSettings { MaxGroupSize = 4 };
        _service.Setup(service => service.UpdateSettings(It.Is<UpdateAppSettings>(request => request.MaxGroupSize == 4), CancellationToken.None))
            .ReturnsAsync(saved);

        var result = await new SettingsController(_service.Object).UpdateSettings(new UpdateAppSettings { MaxGroupSize = 4 }, CancellationToken.None);

        Assert.Same(saved, result.Value);
    }

    [Fact]
    public void UpdateSettings_IsAdminOnly()
    {
        var attribute = typeof(SettingsController).GetMethod(nameof(SettingsController.UpdateSettings))!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Admin", attribute?.Policy);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void GroupSize_MustBeBetweenOneAndTen(int size, bool valid)
    {
        var request = new UpdateAppSettings { MaxGroupSize = size };

        Assert.Equal(valid, Validator.TryValidateObject(request, new ValidationContext(request), null, true));
    }
}
