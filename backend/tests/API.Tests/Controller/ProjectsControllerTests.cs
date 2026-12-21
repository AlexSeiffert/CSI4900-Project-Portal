using API.Tests.Support;
using API.Controllers;
using API.DTOs;
using API.DTOs.Request;
using API.Exceptions;
using API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProjectStatus = API.Models.ProjectStatus;

namespace API.Tests.Controller;

public class ProjectsControllerTests
{
    private readonly Mock<IProjectService> _service = new();
    private readonly Mock<ISupervisorService> _supervisors = new();

    private ProjectsController CreateController()
    {
        return new(_service.Object, _supervisors.Object);
    }

    [Fact]
    public async Task CreateProject_AsAdmin_UsesSelectedSupervisor()
    {
        var supervisorId = Guid.NewGuid();
        _supervisors.Setup(service => service.GetSupervisorById(supervisorId, CancellationToken.None))
            .ReturnsAsync(new Supervisor { UserId = supervisorId });
        var project = new Project { Id = Guid.NewGuid(), SupervisorId = supervisorId };
        _service.Setup(service => service.CreateProject(
                It.Is<CreateProject>(request => request.SupervisorId == supervisorId), CancellationToken.None))
            .ReturnsAsync(project);
        var controller = CreateController().SignedInAs(Guid.NewGuid(), "admin");

        var result = await controller.CreateProject(new CreateProject { SupervisorId = supervisorId }, CancellationToken.None);

        Assert.Same(project, Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    }

    [Fact]
    public async Task CreateProject_AsAdminWithoutSupervisor_ReturnsValidationProblem()
    {
        var controller = CreateController().SignedInAs(Guid.NewGuid(), "admin");

        var result = await controller.CreateProject(new CreateProject(), CancellationToken.None);

        var problem = Assert.IsType<ValidationProblemDetails>(Assert.IsAssignableFrom<ObjectResult>(result.Result).Value);
        Assert.Contains("SupervisorId", problem.Errors.Keys);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetProjects_ReturnsOkWithProjects()
    {
        var projects = new List<Project> { new() { Id = Guid.NewGuid() } };

        _service.Setup(service => service.GetProjects(CancellationToken.None))
            .ReturnsAsync(projects);

        var controller = CreateController();

        var result = await controller.GetProjects(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(projects, ok.Value);
    }

    [Fact]
    public async Task GetProjectsBySupervisorId_ReturnsOkWithProjects()
    {
        var supervisorId = Guid.NewGuid();

        var projects = new List<Project> { new() { Id = Guid.NewGuid(), SupervisorId = supervisorId } };
        
        _service.Setup(service => service.GetProjectsBySupervisorId(supervisorId, CancellationToken.None))
            .ReturnsAsync(projects);

        var controller = CreateController();

        var result = await controller.GetProjectsBySupervisorId(supervisorId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(projects, ok.Value);
    }

    [Fact]
    public async Task GetProjectsByTopicId_ReturnsOkWithProjects()
    {
        var topicId = Guid.NewGuid();

        var projects = new List<Project> { new() { Id = Guid.NewGuid() } };

        _service.Setup(service => service.GetProjectsByTopicId(topicId, CancellationToken.None))
            .ReturnsAsync(projects);

        var controller = CreateController();

        var result = await controller.GetProjectsByTopicId(topicId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(projects, ok.Value);
    }

    [Fact]
    public async Task GetProjectsByStatus_ReturnsOkWithProjects()
    {
        var status = ProjectStatus.Available;

        var projects = new List<Project> { new() { Id = Guid.NewGuid(), Status = status } };

        _service.Setup(service => service.GetProjectsByStatus(status, CancellationToken.None))
            .ReturnsAsync(projects);

        var controller = CreateController();

        var result = await controller.GetProjectsByStatus(status, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(projects, ok.Value);
    }

    [Fact]
    public async Task GetProjectById_ReturnsProject()
    {
        var project = new Project { Id = Guid.NewGuid() };

        _service.Setup(service => service.GetProjectById(project.Id, CancellationToken.None))
            .ReturnsAsync(project);

        var controller = CreateController();

        var result = await controller.GetProjectById(project.Id, CancellationToken.None);

        Assert.Same(project, result.Value);
    }

    [Fact]
    public async Task CreateProject_ReturnsCreatedWithProject()
    {
        var supervisorId = Guid.NewGuid();
        var request = new CreateProject { SupervisorId = Guid.NewGuid() };

        var project = new Project { Id = Guid.NewGuid(), SupervisorId = supervisorId };

        _service.Setup(service => service.CreateProject(It.Is<CreateProject>(r => r.SupervisorId == supervisorId), CancellationToken.None))
            .ReturnsAsync(project);

        var controller = CreateController().SignedInAs(supervisorId);

        var result = await controller.CreateProject(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);

        Assert.Same(project, created.Value);
        Assert.Equal(nameof(ProjectsController.GetProjectById), created.ActionName);
        Assert.Equal(project.Id, created.RouteValues!["projectId"]);
    }

    [Fact]
    public async Task UpdateProject_ReturnsUpdatedProject()
    {
        var projectId = Guid.NewGuid();

        var request = new UpdateProject();

        var updated = new Project { Id = projectId };
        _service.Setup(service => service.UpdateProject(projectId, request, CancellationToken.None))
            .ReturnsAsync(updated);

        var controller = CreateController().SignedInAs(Guid.NewGuid(), "admin");

        var result = await controller.UpdateProject(projectId, request, CancellationToken.None);

        Assert.Same(updated, result.Value);
        _service.Verify(service => service.UpdateProject(projectId, request, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateProject_ByAnotherSupervisor_IsForbidden()
    {
        var projectId = Guid.NewGuid();
        _service.Setup(service => service.GetProjectById(projectId, CancellationToken.None))
            .ReturnsAsync(new Project { Id = projectId, SupervisorId = Guid.NewGuid() });
        var controller = CreateController().SignedInAs(Guid.NewGuid(), "supervisor");

        await Assert.ThrowsAsync<ServiceException>(() => controller.UpdateProject(projectId, new UpdateProject(), CancellationToken.None));

        _service.Verify(service => service.UpdateProject(It.IsAny<Guid>(), It.IsAny<UpdateProject>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteProject_ByAnotherSupervisor_IsForbidden()
    {
        var projectId = Guid.NewGuid();
        _service.Setup(service => service.GetProjectById(projectId, CancellationToken.None))
            .ReturnsAsync(new Project { Id = projectId, SupervisorId = Guid.NewGuid() });
        var controller = CreateController().SignedInAs(Guid.NewGuid(), "supervisor");

        await Assert.ThrowsAsync<ServiceException>(() => controller.DeleteProject(projectId, CancellationToken.None));

        _service.Verify(service => service.DeleteProject(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteProject_ByItsSupervisor_Succeeds()
    {
        var projectId = Guid.NewGuid();
        var supervisorId = Guid.NewGuid();
        _service.Setup(service => service.GetProjectById(projectId, CancellationToken.None))
            .ReturnsAsync(new Project { Id = projectId, SupervisorId = supervisorId });
        var controller = CreateController().SignedInAs(supervisorId, "supervisor");

        Assert.IsType<NoContentResult>(await controller.DeleteProject(projectId, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteProject_ReturnsNoContent()
    {
        var projectId = Guid.NewGuid();

        _service.Setup(service => service.DeleteProject(projectId, CancellationToken.None))
            .Returns(Task.CompletedTask);

        var controller = CreateController().SignedInAs(Guid.NewGuid(), "admin");

        var result = await controller.DeleteProject(projectId, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteProject(projectId, CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ArchiveAndUnarchiveAll_ReturnHowManyProjectsChanged(bool archive)
    {
        _service.Setup(service => service.SetArchivedForAll(archive, CancellationToken.None)).ReturnsAsync(7);
        var controller = CreateController().SignedInAs(Guid.NewGuid(), "admin");

        var result = archive ? await controller.ArchiveAll(CancellationToken.None) : await controller.UnarchiveAll(CancellationToken.None);

        Assert.Equal(7, result.Value!.Count);
    }
}
