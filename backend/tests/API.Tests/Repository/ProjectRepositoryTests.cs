using API.Exceptions;
using API.Models;
using API.Repositories;
using API.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace API.Tests.Repository;

public class ProjectRepositoryTests
{
    [Theory]
    [InlineData(null, 2)]
    [InlineData(ProjectStatus.Available, 1)]
    [InlineData(ProjectStatus.Unavailable, 0)]
    public async Task GetPage_UsesOverallCountsForUnfilteredAndStatusOnlyTotals(ProjectStatus? status, int expected)
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var page = await repository.GetPage(new() { PageSize = 1, Status = status, Search = " " });

        Assert.Equal(expected, page.Total);
        Assert.Equal(Math.Min(expected, 1), page.Items.Count);
        Assert.Equal(2, page.StatusCounts.Values.Sum());
    }

    [Fact]
    public async Task GetTakenProjectIds_ReturnsProjectsWithAnAcceptedMember()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);
        Assert.Empty(await repository.GetTakenProjectIds());

        (await context.Db.InquiryMembers.SingleAsync(m => m.InquiryId == context.Inquiry.Id)).Response = InquiryResponse.Accepted;
        await context.Db.SaveChangesAsync();

        Assert.Equal([context.Project.Id], await repository.GetTakenProjectIds());
    }

    [Fact]
    public async Task GetPage_FiltersAndSortsBeforePaging()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        await new SavedProjectRepository(context.Db).SaveProject(context.Student.UserId, context.Project.Id);
        var repository = new ProjectRepository(context.Db);
        var query = new API.DTOs.Request.ProjectPageQuery { PageSize = 1, Sort = API.DTOs.Request.ProjectSort.Saves, Descending = true };

        var first = await repository.GetPage(query);
        query.Page = 2;
        var second = await repository.GetPage(query);
        query.Page = 1;
        query.Search = "ALEX";
        query.TopicId = context.OtherTopic.Id;
        query.Status = API.Models.ProjectStatus.Archived;
        var filtered = await repository.GetPage(query);

        var row = Assert.Single(first.Items);
        Assert.Equal(context.Project.Id, row.Project.Id);
        Assert.Equal(context.Topic.Id, Assert.Single(row.Project.Topics!).Id);
        Assert.Equal(1, row.InquiryCount);
        Assert.Equal(1, row.SaveCount);
        Assert.Equal(context.OtherProject.Id, Assert.Single(second.Items).Project.Id);
        Assert.Equal(context.OtherProject.Id, Assert.Single(filtered.Items).Project.Id);
        Assert.Equal(1, filtered.Total);
        Assert.Equal(2, filtered.StatusCounts.Values.Sum());
    }

    [Fact]
    public async Task GetProjects_ReturnsNewestFirstWithoutNavigationsOrTracking()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var result = await repository.GetProjects();

        Assert.Equal(new[] { context.Project.Id, context.OtherProject.Id }, result.Select(x => x.Id));
        Assert.Empty(result[0].Topics);
        Assert.Null(result[0].Supervisor);
        Assert.Empty(result[0].Inquiries);
        Assert.Empty(context.Db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task GetProjects_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.GetProjects(CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task GetProjectsBySupervisorId_ReturnsOnlyMatches()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var result = Assert.Single(await repository.GetProjectsBySupervisorId(context.Supervisor.UserId));

        Assert.Equal(context.Project.Id, result.Id);
        Assert.Empty(result.Topics);
    }

    [Fact]
    public async Task GetProjectsBySupervisorId_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.GetProjectsBySupervisorId(context.Supervisor.UserId, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task GetProjectsByTopicId_ReturnsOnlyMatches()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var result = Assert.Single(await repository.GetProjectsByTopicId(context.Topic.Id));

        Assert.Equal(context.Project.Id, result.Id);
        Assert.Empty(result.Topics);
    }

    [Fact]
    public async Task GetProjectsByTopicId_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.GetProjectsByTopicId(context.Topic.Id, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task GetProjectsByStatus_ReturnsOnlyMatches()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var result = Assert.Single(await repository.GetProjectsByStatus(ProjectStatus.Available));

        Assert.Equal(context.Project.Id, result.Id);
        Assert.Empty(result.Topics);
    }

    [Fact]
    public async Task GetProjectsByStatus_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.GetProjectsByStatus(ProjectStatus.Available, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task GetProjectById_LoadsTrackedProjectAndTopics()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var result = await repository.GetProjectById(context.Project.Id);

        Assert.NotNull(result);
        Assert.Equal(context.Project.Id, result.Id);
        Assert.Equal(context.Topic.Id, Assert.Single(result.Topics).Id);
        Assert.Equal(context.Supervisor.UserId, result.Supervisor.UserId);
        Assert.Equal(context.Inquiry.Id, Assert.Single(result.Inquiries).Id);
        Assert.Equal(EntityState.Unchanged, context.Db.Entry(result).State);
    }

    [Fact]
    public async Task GetProjectById_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.GetProjectById(context.Project.Id, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task CreateProject_PersistsProjectAndDistinctTopics()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);
        var project = new Project { Id = Guid.NewGuid(), SupervisorId = context.Supervisor.UserId, Title = "New", Description = "Research" };

        Assert.Same(project, await repository.CreateProject(project, [context.Topic.Id, context.Topic.Id]));
        Assert.Equal(context.Supervisor.UserId, project.Supervisor.UserId);
        context.Db.ChangeTracker.Clear();
        var persisted = await context.Db.Projects.Include(x => x.Topics).SingleAsync(x => x.Id == project.Id);
        Assert.Equal("New", persisted.Title);
        Assert.Equal(context.Topic.Id, Assert.Single(persisted.Topics).Id);
    }

    [Fact]
    public async Task CreateProject_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Topic>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.CreateProject(new Project { Id = Guid.NewGuid(), SupervisorId = context.Supervisor.UserId, Title = "New", Description = "Research" }, new[] { context.Topic.Id }, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Topic>(), Times.Once);
    }

    [Fact]
    public async Task CreateProject_WrapsSaveFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var original = new InvalidOperationException("Save failed");

        context.DbMock.Setup(db => db.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(original);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.CreateProject(new Project { Id = Guid.NewGuid(), SupervisorId = context.Supervisor.UserId, Title = "New", Description = "Research" }, new[] { context.Topic.Id }));

        Assert.Same(original, exception.InnerException);
        Assert.Equal(ErrorType.Unexpected, exception.Type);
        context.DbMock.Verify(db => db.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UpdateProject_PersistsChangesAndReplacesTopics()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);
        var project = (await repository.GetProjectById(context.Project.Id))!;
        project.Title = "Updated";

        Assert.Same(project, await repository.UpdateProject(project, [context.OtherTopic.Id]));
        context.Db.ChangeTracker.Clear();
        var persisted = (await repository.GetProjectById(project.Id))!;
        Assert.Equal("Updated", persisted.Title);
        Assert.Equal(context.OtherTopic.Id, Assert.Single(persisted.Topics).Id);
    }

    [Fact]
    public async Task UpdateProject_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Topic>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.UpdateProject(context.Project, new[] { context.Topic.Id }, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Topic>(), Times.Once);
    }

    [Fact]
    public async Task UpdateProject_WrapsSaveFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);
        var entity = (await repository.GetProjectById(context.Project.Id))!;
        entity.Title = "Updated";
        var original = new InvalidOperationException("Save failed");

        context.DbMock.Setup(db => db.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(original);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.UpdateProject(entity, new[] { context.Topic.Id }));

        Assert.Same(original, exception.InnerException);
        Assert.Equal(ErrorType.Unexpected, exception.Type);
        context.DbMock.Verify(db => db.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task DeleteProject_RemovesProjectSavesInquiriesAndCommitments()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);
        await new SavedProjectRepository(context.Db).SaveProject(context.Student.UserId, context.Project.Id);
        context.Db.StudentCommitments.Add(new StudentCommitment { StudentId = context.Student.UserId, InquiryId = context.Inquiry.Id });
        await context.Db.SaveChangesAsync();
        context.Db.ChangeTracker.Clear();
        Assert.True(await repository.DeleteProject(context.Project.Id));
        context.Db.ChangeTracker.Clear();
        Assert.Null(await context.Db.Projects.FindAsync(context.Project.Id));
        Assert.Empty(await context.Db.Inquiries.Where(x => x.Id == context.Inquiry.Id).ToListAsync());
        Assert.Empty(await context.Db.InquiryMembers.Where(x => x.InquiryId == context.Inquiry.Id).ToListAsync());
        Assert.Empty(await context.Db.StudentCommitments.ToListAsync());
        Assert.Empty(await new SavedProjectRepository(context.Db).GetSavedProjects(context.Student.UserId));
    }

    [Fact]
    public async Task DeleteProject_WrapsContextFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var original = new InvalidOperationException("Context failed");

        context.DbMock.Setup(db => db.Set<Project>())
            .Throws(original);

        var repository = new ProjectRepository(context.Db);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.DeleteProject(context.Project.Id, CancellationToken.None));

        Assert.Equal(ErrorType.Unexpected, exception.Type);
        Assert.Same(original, exception.InnerException);
        context.DbMock.Verify(db => db.Set<Project>(), Times.Once);
    }

    [Fact]
    public async Task DeleteProject_WrapsSaveFailure()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        var original = new InvalidOperationException("Save failed");

        context.DbMock.Setup(db => db.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(original);

        var exception = await Assert.ThrowsAsync<RepositoryException>(() => repository.DeleteProject(context.Project.Id));

        Assert.Same(original, exception.InnerException);
        Assert.Equal(ErrorType.Unexpected, exception.Type);
        context.DbMock.Verify(db => db.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SetArchivedForAll_ArchivesEveryOpenProjectAndRestoresThemAsAvailable()
    {
        await using var context = await RepositoryTestContext.CreateAsync();
        var repository = new ProjectRepository(context.Db);

        Assert.Equal(1, await repository.SetArchivedForAll(true));
        Assert.All(await repository.GetProjects(), project => Assert.Equal(ProjectStatus.Archived, project.Status));
        Assert.Equal(0, await repository.SetArchivedForAll(true));

        Assert.Equal(2, await repository.SetArchivedForAll(false));
        Assert.All(await repository.GetProjects(), project => Assert.Equal(ProjectStatus.Available, project.Status));
    }
}
