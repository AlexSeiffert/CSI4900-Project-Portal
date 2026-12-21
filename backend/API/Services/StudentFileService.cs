using API.DTOs.Request;
using API.Exceptions;
using API.Models;
using API.Models.Data;
using API.Storage;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

public class StudentFileService(ApplicationDbContext db, IAttachmentStorage storage)
{
    private static DTOs.StudentFile Dto(StudentFile file) => new(file.Id, file.StudentId, file.Kind, file.SizeBytes, file.CreatedAt);

    public async Task<List<DTOs.StudentFile>> ListOwn(Guid studentId, CancellationToken ct) =>
        (await db.StudentFiles.AsNoTracking().Where(f => f.StudentId == studentId).OrderBy(f => f.Kind).ToListAsync(ct)).Select(Dto).ToList();

    public async Task<DTOs.SignedUrl> Upload(Guid studentId, CreateUploadUrl request, CancellationToken ct)
    {
        if (request.Kind is not { } kind || !Enum.IsDefined(kind))
        {
            throw ServiceException.Validation(nameof(Upload), "Choose résumé or transcript.");
        }

        var path = $"{studentId}/profile/{kind.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}.pdf";
        return new(await storage.CreateUploadUrl(path, ct), path);
    }

    public async Task<DTOs.StudentFile> Register(Guid studentId, RegisterAttachment request, CancellationToken ct)
    {
        if (request.Kind is not { } kind || !Enum.IsDefined(kind) || request.MimeType != "application/pdf" ||
            request.SizeBytes is < 1 or > RegisterAttachment.MaxSizeBytes)
        {
            throw ServiceException.Validation(nameof(Register), "Choose a PDF of at most 2 MB.");
        }

        var prefix = $"{studentId}/profile/{kind.ToString().ToLowerInvariant()}-";
        if (!request.StoragePath.StartsWith(prefix, StringComparison.Ordinal) || !request.StoragePath.EndsWith(".pdf", StringComparison.Ordinal) ||
            !Guid.TryParseExact(request.StoragePath[prefix.Length..^4], "N", out _))
        {
            throw ServiceException.Validation(nameof(Register), "Use the path returned by the upload endpoint.");
        }

        if (db.Database.IsNpgsql())
        {
            var registered = await db.StudentFiles.FromSqlInterpolated(
                $"select * from public.register_student_file({request.StoragePath}, {kind}, {request.MimeType}, {request.SizeBytes})")
                .AsNoTracking().ToListAsync(ct);
            return Dto(registered.Single());
        }
        var file = await db.StudentFiles.SingleOrDefaultAsync(f => f.StudentId == studentId && f.Kind == kind, ct);
        if (file is null)
        {
            file = new StudentFile { Id = Guid.NewGuid(), StudentId = studentId, Kind = kind };
            db.StudentFiles.Add(file);
        }
        file.StoragePath = request.StoragePath;
        file.SizeBytes = request.SizeBytes;
        file.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Dto(file);
    }

    public async Task Remove(Guid studentId, AttachmentKind kind, CancellationToken ct)
    {
        var file = await db.StudentFiles.SingleOrDefaultAsync(f => f.StudentId == studentId && f.Kind == kind, ct);
        if (file is not null)
        {
            db.StudentFiles.Remove(file);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<DTOs.SignedUrl> OwnUrl(Guid studentId, Guid fileId, CancellationToken ct)
    {
        var file = await db.StudentFiles.AsNoTracking().SingleOrDefaultAsync(f => f.Id == fileId && f.StudentId == studentId, ct)
            ?? throw ServiceException.NotFound(nameof(OwnUrl), "File not found.");
        return new(await storage.CreateDownloadUrl(file.StoragePath, ct));
    }

    private async Task<Inquiry> RequireInquiry(Guid inquiryId, Caller caller, CancellationToken ct)
    {
        var inquiry = await db.Inquiries.AsNoTracking().Include(i => i.Members).SingleOrDefaultAsync(i => i.Id == inquiryId, ct);
        if (caller.IsAdmin || inquiry is null)
        {
            throw ServiceException.NotFound(nameof(RequireInquiry), "Request not found.");
        }

        var participating = caller.Id == inquiry.StudentId || inquiry.Members.Any(m => m.StudentId == caller.Id);
        var receiving = caller.Id == inquiry.SupervisorId && inquiry.Status != InquiryStatus.Draft;
        if (!participating && !receiving)
        {
            throw ServiceException.NotFound(nameof(RequireInquiry), "Request not found.");
        }

        return inquiry;
    }

    private static bool IsReceivingSupervisor(Inquiry inquiry, Caller caller) =>
        !caller.IsAdmin && inquiry.SupervisorId == caller.Id && InquiryRules.SharesDocuments(inquiry.Status);

    public async Task<List<DTOs.StudentFile>> ListForInquiry(Guid inquiryId, Caller caller, CancellationToken ct)
    {
        var inquiry = await RequireInquiry(inquiryId, caller, ct);
        var ids = inquiry.Members.Select(m => m.StudentId).ToList();
        var receiving = IsReceivingSupervisor(inquiry, caller);
        return (await db.StudentFiles.AsNoTracking().Where(f => ids.Contains(f.StudentId) && (receiving || f.StudentId == caller.Id))
            .OrderBy(f => f.StudentId).ThenBy(f => f.Kind).ToListAsync(ct)).Select(Dto).ToList();
    }

    public async Task<DTOs.SignedUrl> InquiryUrl(Guid inquiryId, Guid fileId, Caller caller, CancellationToken ct)
    {
        var inquiry = await RequireInquiry(inquiryId, caller, ct);
        var ids = inquiry.Members.Select(m => m.StudentId).ToList();
        var receiving = IsReceivingSupervisor(inquiry, caller);
        var file = await db.StudentFiles.AsNoTracking().SingleOrDefaultAsync(f => f.Id == fileId && ids.Contains(f.StudentId) &&
            (receiving || f.StudentId == caller.Id), ct) ?? throw ServiceException.NotFound(nameof(InquiryUrl), "File not found.");
        return new(await storage.CreateDownloadUrl(file.StoragePath, ct));
    }
}
