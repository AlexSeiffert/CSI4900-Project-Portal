using API.DTOs.Mapping;
using API.DTOs.Request;
using API.Models;
using API.Models.Data;
using API.Repositories;
using API.Services;
using API.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace API.Tests.Service;

public class PortalReadServiceTests
{
    [Fact]
    public async Task CatalogueFiltersAndSortsBeforePaging()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var reads = new PortalReadService(fixture.Db);
        var first = await reads.Catalogue(new() { PageSize = 1 }, default);
        Assert.Equal(2, first.Total);
        Assert.Equal("Algorithms portal", Assert.Single(first.Items).Project.Title);
        var second = await reads.Catalogue(new() { Page = 2, PageSize = 1 }, default);
        Assert.Equal("Zoology portal", Assert.Single(second.Items).Project.Title);
        Assert.Equal(2, second.Topics.Count);
        var selected = await reads.Catalogue(new() { Search = "research", TopicIds = [fixture.Topic.Id], Status = ProjectStatus.Available }, default);
        Assert.Equal(fixture.Project.Id, Assert.Single(selected.Items).Project.Id);
        var bySupervisor = await reads.Catalogue(new() { Search = "Zoe", SupervisorId = fixture.Supervisor.UserId }, default);
        Assert.Equal(fixture.Project.Id, Assert.Single(bySupervisor.Items).Project.Id);
    }

    [Fact]
    public async Task CataloguePinsStudentBookmarksBeforePagingForEverySort()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        await new SavedProjectRepository(fixture.Db).SaveProject(fixture.Student.UserId, fixture.Project.Id);
        var reads = new PortalReadService(fixture.Db);
        foreach (var sort in new[] { "Project", "Supervisor", "Status" })
        {
            foreach (var descending in new[] { false, true })
            {
                var page = await reads.Catalogue(new() { PageSize = 1, Sort = sort, Descending = descending }, default, fixture.Student.UserId);
                var row = Assert.Single(page.Items);
                Assert.Equal(fixture.Project.Id, row.Project.Id);
                Assert.True(row.Saved);
            }
        }
        var otherStudent = await reads.Catalogue(new() { PageSize = 1 }, default, fixture.OtherStudent.UserId);
        Assert.False(Assert.Single(otherStudent.Items).Saved);
    }

    [Fact]
    public async Task CatalogueDistinguishesTakenFromAvailableWithoutChangingListingStatus()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var member = await fixture.Db.InquiryMembers.SingleAsync(m => m.InquiryId == fixture.Inquiry.Id);
        member.Response = InquiryResponse.Accepted;
        await fixture.Db.SaveChangesAsync();
        var reads = new PortalReadService(fixture.Db);
        var taken = await reads.Catalogue(new() { Status = ProjectStatus.Available, Taken = true }, default);
        var project = Assert.Single(taken.Items).Project;
        Assert.Equal(fixture.Project.Id, project.Id);
        Assert.Equal(ProjectStatus.Available, project.Status);
        Assert.True(project.Taken);
        var available = await reads.Catalogue(new() { Status = ProjectStatus.Available, Taken = false }, default);
        Assert.Empty(available.Items);
    }

    [Fact]
    public async Task StudentAndSupervisorPagesReturnGlobalCountsAndAggregates()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var inquiry = await fixture.Db.Inquiries.SingleAsync(i => i.Id == fixture.Inquiry.Id);
        inquiry.Status = InquiryStatus.Sent;
        await fixture.Db.SaveChangesAsync();
        var reads = new PortalReadService(fixture.Db);
        var students = await reads.Students(new() { Filter = "sent", PageSize = 1 }, default);
        Assert.Equal(2, students.Counts["all"]);
        Assert.Equal(fixture.Student.UserId, Assert.Single(students.Items).UserId);
        Assert.Equal(1, students.Items[0].InquiryCount);
        var supervisors = await reads.Supervisors(new() { Search = "zoe", PageSize = 1 }, default);
        Assert.Equal(2, supervisors.Counts["all"]);
        Assert.Equal(1, Assert.Single(supervisors.Items).ProjectCount);
        var summary = await reads.Summary(default);
        Assert.Equal(2, summary.Students);
        Assert.Equal(1, summary.Sent);
        Assert.Equal(1, summary.NotStarted);
        Assert.Equal(1, summary.OpenProjects);
    }

    [Fact]
    public async Task ClosedInquiryWithNoRemainingMembersRetainsCreatorHistory()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var inquiry = await fixture.Db.Inquiries.Include(i => i.Members).SingleAsync(i => i.Id == fixture.Inquiry.Id);
        fixture.Db.InquiryMembers.RemoveRange(inquiry.Members);
        inquiry.Status = InquiryStatus.Closed;
        await fixture.Db.SaveChangesAsync();
        var reads = new PortalReadService(fixture.Db);
        var students = await reads.Students(new() { Filter = "closed" }, default);
        Assert.Equal(fixture.Student.UserId, Assert.Single(students.Items).UserId);
        Assert.Equal(1, students.Items[0].InquiryCount);
        Assert.Single((await reads.InquiryPage(new() { StudentId = fixture.Student.UserId }, default)).Items);
    }

    [Fact]
    public async Task EmptyInsightsReturnZeroCountsWithoutThrowing()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var reads = new PortalReadService(db);
        Assert.Equal(0, (await reads.Summary(default)).Students);
        Assert.Equal(8, (await reads.InquiryInsights(default)).Weeks.Count);
        Assert.Empty((await reads.ProjectInsights(default)).Popular);
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 0 }, (await reads.SupervisorInsights(default)).MatchRateBuckets);
        Assert.Empty((await reads.TopicInsights(default)).Topics);
    }

    [Fact]
    public async Task NestedInquiryContractsIncludeMembershipsFromFreshContexts()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var student = await new StudentRepository(fixture.Db).GetStudentById(fixture.Student.UserId);
        Assert.Single(Assert.Single(student!.ToDtoWithRelations().Inquiries!).Members);
        fixture.Db.ChangeTracker.Clear();
        var supervisor = await new SupervisorRepository(fixture.Db).GetSupervisorById(fixture.Supervisor.UserId);
        Assert.Single(Assert.Single(supervisor!.ToDtoWithRelations().Inquiries!).Members);
        fixture.Db.ChangeTracker.Clear();
        var project = await new ProjectRepository(fixture.Db).GetProjectById(fixture.Project.Id);
        Assert.Single(Assert.Single(project!.ToDtoWithRelations().Inquiries!).Members);
    }

    [Fact]
    public async Task DetailReadsContainOnlyTheSelectedRecordAndPagedRelations()
    {
        await using var fixture = await RepositoryTestContext.CreateAsync();
        var reads = new PortalReadService(fixture.Db);
        var record = await reads.Record("students", fixture.Student.UserId, default);
        Assert.Equal(fixture.Student.UserId, record.Student!.UserId);
        Assert.Null(record.Supervisor);
        Assert.Null(record.Student.Inquiries);
        var inquiries = await reads.InquiryPage(new() { StudentId = fixture.Student.UserId }, default);
        Assert.Equal(fixture.Inquiry.Id, Assert.Single(inquiries.Items).Inquiry.Id);
        var projects = await reads.ProjectPage(new() { SupervisorId = fixture.Supervisor.UserId }, false, default);
        Assert.Equal(fixture.Project.Id, Assert.Single(projects.Items).Project.Id);
    }
}
