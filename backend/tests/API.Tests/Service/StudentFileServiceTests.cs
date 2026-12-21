using API.DTOs.Request;
using API.Exceptions;
using API.Models;
using API.Models.Data;
using API.Services;
using API.Storage;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace API.Tests.Service;

public class StudentFileServiceTests
{
    private static ApplicationDbContext Database() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task ProfileReplacementAndRemovalAreReflectedInExistingRequests()
    {
        await using var db = Database();
        var owner = Guid.NewGuid();
        var supervisor = Guid.NewGuid();
        var inquiry = new Inquiry { Id = Guid.NewGuid(), StudentId = owner, SupervisorId = supervisor, Status = InquiryStatus.Sent,
            Members = [new InquiryMember { StudentId = owner }] };
        db.Inquiries.Add(inquiry);
        await db.SaveChangesAsync();
        var storage = new Mock<IAttachmentStorage>();
        storage.Setup(s => s.CreateDownloadUrl(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string path, CancellationToken _) => path);
        var service = new StudentFileService(db, storage.Object);
        var request = new RegisterAttachment { Kind = AttachmentKind.Resume, MimeType = "application/pdf", SizeBytes = 10,
            StoragePath = $"{owner}/profile/resume-{Guid.NewGuid():N}.pdf" };
        var file = await service.Register(owner, request, default);
        var firstPath = request.StoragePath;
        request.StoragePath = $"{owner}/profile/resume-{Guid.NewGuid():N}.pdf";
        var replacement = await service.Register(owner, request, default);
        Assert.Equal(file.Id, replacement.Id);
        Assert.Single(await service.ListForInquiry(inquiry.Id, new Caller(supervisor), default));
        Assert.Equal(request.StoragePath, (await service.InquiryUrl(inquiry.Id, file.Id, new Caller(supervisor), default)).Url);
        Assert.NotEqual(firstPath, request.StoragePath);
        await service.Remove(owner, AttachmentKind.Resume, default);
        Assert.Empty(await service.ListForInquiry(inquiry.Id, new Caller(supervisor), default));
        await Assert.ThrowsAsync<ServiceException>(() => service.InquiryUrl(inquiry.Id, file.Id, new Caller(supervisor), default));
    }

    [Fact]
    public async Task FilesArePrivateToOwnerAndReceivingSupervisor()
    {
        await using var db = Database();
        var owner = Guid.NewGuid();
        var partner = Guid.NewGuid();
        var supervisor = Guid.NewGuid();
        var file = new StudentFile { Id = Guid.NewGuid(), StudentId = owner, Kind = AttachmentKind.Resume, StoragePath = "private", SizeBytes = 10 };
        var inquiry = new Inquiry { Id = Guid.NewGuid(), StudentId = owner, SupervisorId = supervisor, Status = InquiryStatus.Draft,
            Members = [new InquiryMember { StudentId = owner }, new InquiryMember { StudentId = partner }] };
        db.StudentFiles.Add(file);
        db.Inquiries.Add(inquiry);
        await db.SaveChangesAsync();
        var storage = new Mock<IAttachmentStorage>();
        var service = new StudentFileService(db, storage.Object);
        Assert.Single(await service.ListForInquiry(inquiry.Id, new Caller(owner), default));
        foreach (var caller in new[] { new Caller(partner), new Caller(supervisor), new Caller(Guid.NewGuid(), true), new Caller(Guid.NewGuid()) })
        {
            if (caller.Id == partner)
            {
                Assert.Empty(await service.ListForInquiry(inquiry.Id, caller, default));
            }
            else
            {
                await Assert.ThrowsAsync<ServiceException>(() => service.ListForInquiry(inquiry.Id, caller, default));
            }

            await Assert.ThrowsAsync<ServiceException>(() => service.InquiryUrl(inquiry.Id, file.Id, caller, default));
        }
        inquiry.Status = InquiryStatus.Sent;
        await db.SaveChangesAsync();
        Assert.Single(await service.ListForInquiry(inquiry.Id, new Caller(supervisor), default));
        db.InquiryMembers.Remove(inquiry.Members.Single(m => m.StudentId == owner));
        await db.SaveChangesAsync();
        Assert.Empty(await service.ListForInquiry(inquiry.Id, new Caller(supervisor), default));
        await Assert.ThrowsAsync<ServiceException>(() => service.InquiryUrl(inquiry.Id, file.Id, new Caller(supervisor), default));
        storage.Verify(s => s.CreateDownloadUrl(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("text/plain", 10)]
    [InlineData("application/pdf", 0)]
    [InlineData("application/pdf", 2097153)]
    public async Task InvalidFilesCannotBeRegistered(string mimeType, int size)
    {
        await using var db = Database();
        var owner = Guid.NewGuid();
        var service = new StudentFileService(db, Mock.Of<IAttachmentStorage>());
        await Assert.ThrowsAsync<ServiceException>(() => service.Register(owner, new RegisterAttachment {
            Kind = AttachmentKind.Resume, MimeType = mimeType, SizeBytes = size, StoragePath = $"{owner}/profile/resume-{Guid.NewGuid():N}.pdf" }, default));
        Assert.Empty(db.StudentFiles);
    }

    [Fact]
    public async Task AnotherStudentsPathAndDownloadAreRejected()
    {
        await using var db = Database();
        var owner = Guid.NewGuid();
        var service = new StudentFileService(db, Mock.Of<IAttachmentStorage>());
        await Assert.ThrowsAsync<ServiceException>(() => service.Register(owner, new RegisterAttachment {
            Kind = AttachmentKind.Resume, SizeBytes = 10, StoragePath = $"{Guid.NewGuid()}/profile/resume-{Guid.NewGuid():N}.pdf" }, default));
        var file = new StudentFile { Id = Guid.NewGuid(), StudentId = owner };
        db.StudentFiles.Add(file);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ServiceException>(() => service.OwnUrl(Guid.NewGuid(), file.Id, default));
    }
    [Fact]
    public async Task ClosureRevokesSupervisorAccessButPreservesOwnerAccess()
    {
        await using var db = Database();
        var owner = Guid.NewGuid();
        var supervisor = Guid.NewGuid();
        var file = new StudentFile { Id = Guid.NewGuid(), StudentId = owner, Kind = AttachmentKind.Resume, StoragePath = "private", SizeBytes = 10 };
        var inquiry = new Inquiry { Id = Guid.NewGuid(), StudentId = owner, SupervisorId = supervisor, Status = InquiryStatus.Closed,
            Members = [new InquiryMember { StudentId = owner, Response = InquiryResponse.Accepted }] };
        db.AddRange(file, inquiry);
        await db.SaveChangesAsync();
        var storage = new Mock<IAttachmentStorage>();
        var service = new StudentFileService(db, storage.Object);
        Assert.Empty(await service.ListForInquiry(inquiry.Id, new Caller(supervisor), default));
        await Assert.ThrowsAsync<ServiceException>(() => service.InquiryUrl(inquiry.Id, file.Id, new Caller(supervisor), default));
        Assert.Single(await service.ListOwn(owner, default));
        storage.Verify(s => s.CreateDownloadUrl(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

}
