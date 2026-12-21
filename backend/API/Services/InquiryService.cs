using API.DTOs.Mapping;
using API.DTOs.Request;
using API.Exceptions;
using API.Models;
using API.Repositories.Interfaces;
using API.Services.Interfaces;
using API.Storage;

namespace API.Services;

// The checks here mirror the database rules so that the API gives
// clear errors, and so the in-memory development database behaves the same. With Postgres, row level
// security is still what actually enforces them.
public class InquiryService(IInquiryRepository repository, IProjectRepository projects, ISettingsRepository settings, IAttachmentStorage storage, ISupervisorRepository supervisors) : IInquiryService
{
    private readonly IInquiryRepository _repository = repository;
    private readonly IProjectRepository _projects = projects;
    private readonly ISettingsRepository _settings = settings;
    private readonly IAttachmentStorage _storage = storage;

    public async Task<IEnumerable<DTOs.Inquiry>> GetInquiries(CancellationToken cancellationToken = default)
    {
        var inquiries = await _repository.GetInquiries(cancellationToken);
        return inquiries.Select(inquiry => inquiry.ToDto()).ToList();
    }

    public async Task<IEnumerable<DTOs.Inquiry>> GetInquiriesByStudentId(Guid studentId, CancellationToken cancellationToken = default)
    {
        var inquiries = await _repository.GetInquiriesByStudentId(studentId, cancellationToken);
        return await MarkCommitted(inquiries.Select(inquiry => inquiry.ToDto()).ToList(), cancellationToken);
    }

    public async Task<IEnumerable<DTOs.Inquiry>> GetInquiriesBySupervisorId(Guid supervisorId, CancellationToken cancellationToken = default)
    {
        var inquiries = await _repository.GetInquiriesBySupervisorId(supervisorId, cancellationToken);
        return await MarkCommitted(inquiries.Select(inquiry => inquiry.ToDto()).ToList(), cancellationToken);
    }

    public async Task<IEnumerable<DTOs.Inquiry>> GetInquiriesByProjectId(Guid projectId, CancellationToken cancellationToken = default)
    {
        var inquiries = await _repository.GetInquiriesByProjectId(projectId, cancellationToken);
        return inquiries.Select(inquiry => inquiry.ToDto()).ToList();
    }

    public async Task<DTOs.Inquiry> GetInquiryById(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(GetInquiryById), cancellationToken);
        return await ToDetail(inquiry, caller, cancellationToken);
    }

    public async Task<DTOs.Inquiry> CreateInquiry(CreateInquiry request, CancellationToken cancellationToken = default)
    {
        if (request.RequestKey is not { } key || key == Guid.Empty)
        {
            throw ServiceException.Validation(nameof(CreateInquiry), "A request key is required.");
        }

        if (await _repository.FindByRequestKey(request.StudentId, key, cancellationToken) is { } existing)
        {
            return await ToDetail(existing, new Caller(request.StudentId), cancellationToken);
        }

        if (request.ProjectId.HasValue == request.SupervisorId.HasValue)
        {
            throw ServiceException.Validation(nameof(CreateInquiry), "Choose a project or a supervisor.");
        }

        Project? project = null;
        var supervisorId = request.SupervisorId;
        if (request.ProjectId is { } projectId)
        {
            project = await _projects.GetProjectForInquiry(projectId, cancellationToken)
                ?? throw ServiceException.Validation(nameof(CreateInquiry), "The project does not exist.");
            if (project.Status != ProjectStatus.Available)
            {
                throw ServiceException.Validation(nameof(CreateInquiry), "This project is not available.");
            }

            if ((await _projects.GetTakenProjectIds(cancellationToken)).Contains(projectId))
            {
                throw ServiceException.Validation(nameof(CreateInquiry), "A student has already accepted this project.");
            }
            supervisorId = project.SupervisorId;
        }
        var supervisor = project?.Supervisor ?? await supervisors.GetSupervisorForInquiry(supervisorId!.Value, cancellationToken)
            ?? throw ServiceException.Validation(nameof(CreateInquiry), "The supervisor does not exist.");
        if (!supervisor.AcceptingInquiries)
        {
            throw ServiceException.Validation(nameof(CreateInquiry), "This supervisor is not accepting inquiries.");
        }

        var memberIds = await ResolveMembers(request, cancellationToken);
        var message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim();

        var inquiry = new Inquiry
        {
            Id = Guid.NewGuid(),
            RequestKey = key,
            StudentId = request.StudentId,
            SupervisorId = supervisor.UserId,
            ProjectId = project?.Id,
            Message = message,
            Status = InquiryStatus.Draft,
            Members = memberIds.Select(id => new InquiryMember { StudentId = id }).ToList()
        };
        return await ToDetail(await _repository.CreateInquiry(inquiry, cancellationToken), new Caller(request.StudentId), cancellationToken);
    }

    private async Task<List<Guid>> ResolveMembers(CreateInquiry request, CancellationToken cancellationToken, IReadOnlyCollection<Guid>? existingMemberIds = null)
    {
        var maxMembers = (await _settings.GetSettings(cancellationToken)).MaxGroupSize;
        if (request.PartnerEmails is null || request.PartnerEmails.Count >= maxMembers)
        {
            throw ServiceException.Validation(nameof(CreateInquiry), $"A request can have at most {maxMembers} students.");
        }

        var ids = new List<Guid> { request.StudentId };
        foreach (var email in request.PartnerEmails)
        {
            if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email.Trim()))
            {
                throw ServiceException.Validation(nameof(CreateInquiry), "Enter a valid partner email.");
            }

            var id = await _repository.FindStudentIdByEmail(email.Trim(), cancellationToken)
                ?? throw ServiceException.Validation(nameof(CreateInquiry), "No student is registered with that email.");
            if (ids.Contains(id))
            {
                throw ServiceException.Validation(nameof(CreateInquiry), "Choose distinct partners other than yourself.");
            }

            ids.Add(id);
        }
        foreach (var id in ids.Where(id => existingMemberIds?.Contains(id) != true))
        {
            if (await _repository.IsCommitted(id, cancellationToken))
            {
                throw ServiceException.Validation(nameof(CreateInquiry), "A student in this group has already accepted a project.");
            }
        }

        return ids;
    }

    public async Task<DTOs.Inquiry> UpdateDraft(Guid inquiryId, CreateInquiry request, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(UpdateDraft), cancellationToken);
        if (caller.Id != inquiry.StudentId || inquiry.Status != InquiryStatus.Draft)
        {
            throw ServiceException.Forbidden(nameof(UpdateDraft), "Only the creator can edit an unsent request.");
        }

        if (request.ProjectId != inquiry.ProjectId || request.SupervisorId != (inquiry.ProjectId is null ? inquiry.SupervisorId : null))
        {
            throw ServiceException.Validation(nameof(UpdateDraft), "The request target cannot change.");
        }

        request.StudentId = caller.Id;
        var ids = await ResolveMembers(request, cancellationToken, inquiry.Members.Select(m => m.StudentId).ToList());
        await _repository.UpdateDraft(inquiry, request.Message?.Trim(), ids, cancellationToken);
        return await GetInquiryById(inquiryId, caller, cancellationToken);
    }

    public async Task<DTOs.Inquiry> AddMember(Guid inquiryId, AddInquiryMember request, Caller caller, CancellationToken cancellationToken = default)
    {
        const string operation = nameof(AddMember);
        var inquiry = await Require(inquiryId, caller, operation, cancellationToken);
        if (inquiry.StudentId != caller.Id && !caller.IsAdmin)
        {
            throw ServiceException.Forbidden(operation, "Only the student who created the request can add members.");
        }
        if (inquiry.Status != InquiryStatus.Draft)
        {
            throw ServiceException.Validation(operation, "Members can only be added while the request is a draft.");
        }
        var maxMembers = (await _settings.GetSettings(cancellationToken)).MaxGroupSize;
        if (inquiry.Members.Count >= maxMembers)
        {
            throw ServiceException.Validation(operation, $"A request can have at most {maxMembers} students.");
        }
        var studentId = await _repository.FindStudentIdByEmail(request.Email, cancellationToken)
            ?? throw ServiceException.Validation(operation, "No student is registered with that email.");
        if (inquiry.Members.Any(member => member.StudentId == studentId))
        {
            throw ServiceException.Validation(operation, "That student is already on this request.");
        }

        if (await _repository.IsCommitted(studentId, cancellationToken))
        {
            throw ServiceException.Validation(operation, "That student has already accepted a project.");
        }

        await _repository.AddMember(new InquiryMember { InquiryId = inquiryId, StudentId = studentId }, cancellationToken);
        return await GetInquiryById(inquiryId, caller, cancellationToken);
    }

    public async Task RemoveMember(Guid inquiryId, Guid studentId, Caller caller, CancellationToken cancellationToken = default)
    {
        const string operation = nameof(RemoveMember);
        var inquiry = await Require(inquiryId, caller, operation, cancellationToken);
        if (inquiry.Members.All(member => member.StudentId != studentId))
        {
            throw ServiceException.NotFound(operation, "That student is not on this request.");
        }
        if (studentId == inquiry.StudentId)
        {
            throw ServiceException.Validation(operation, "The student who created the request cannot be removed from it.");
        }
        var leaving = studentId == caller.Id && inquiry.Status is InquiryStatus.Draft or InquiryStatus.Sent;
        var removing = (inquiry.StudentId == caller.Id || caller.IsAdmin) && inquiry.Status == InquiryStatus.Draft;
        if (!leaving && !removing)
        {
            throw ServiceException.Forbidden(operation, "You cannot remove that student from this request.");
        }
        await _repository.RemoveMember(inquiryId, studentId, cancellationToken);
    }

    public async Task<DTOs.Inquiry> MarkSent(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(MarkSent), cancellationToken);
        if (!caller.IsAdmin && !inquiry.Members.Any(m => m.StudentId == caller.Id))
        {
            throw ServiceException.Forbidden(nameof(MarkSent), "Only a member can confirm sending.");
        }

        return await ToDetail(await _repository.MarkSent(inquiryId, caller.Id, cancellationToken), caller, cancellationToken);
    }

    public async Task<DTOs.Inquiry> Offer(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(Offer), cancellationToken);
        if (!caller.IsAdmin && inquiry.SupervisorId != caller.Id)
        {
            throw ServiceException.Forbidden(nameof(Offer), "Only the receiving supervisor can offer a match.");
        }

        if (inquiry.Status != InquiryStatus.Sent)
        {
            throw ServiceException.Validation(nameof(Offer), "Only a sent request can receive an offer.");
        }

        return await ToDetail(await _repository.Offer(inquiryId, cancellationToken), caller, cancellationToken);
    }

    public async Task<DTOs.Inquiry> Close(Guid inquiryId, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(Close), cancellationToken);
        var withdrawing = inquiry.StudentId == caller.Id && inquiry.SupervisorId != caller.Id && !caller.IsAdmin;
        if (!caller.IsAdmin && inquiry.SupervisorId != caller.Id && !withdrawing)
        {
            throw ServiceException.Forbidden(nameof(Close), "Only the receiving supervisor or the student who made the request can close it.");
        }

        if (inquiry.Status == InquiryStatus.Closed)
        {
            throw ServiceException.Validation(nameof(Close), "This request is already closed.");
        }

        if (withdrawing && (inquiry.Status is not (InquiryStatus.Sent or InquiryStatus.Offered) || inquiry.Members.Any(row => row.Response == InquiryResponse.Accepted)))
        {
            throw ServiceException.Validation(nameof(Close), "Only a sent or offered request with no accepted student can be withdrawn.");
        }

        inquiry.Status = InquiryStatus.Closed;
        await _repository.SaveInquiry(inquiry, cancellationToken);
        return await ToDetail(inquiry, caller, cancellationToken);
    }

    public async Task<DTOs.RespondResult> Respond(Guid inquiryId, bool accept, Caller caller, CancellationToken cancellationToken = default)
    {
        const string operation = nameof(Respond);
        var inquiry = await Require(inquiryId, caller, operation, cancellationToken);
        var member = inquiry.Members.SingleOrDefault(row => row.StudentId == caller.Id)
            ?? throw ServiceException.Forbidden(operation, "Only a member of the request can answer the offer.");
        if (inquiry.Status != InquiryStatus.Offered)
        {
            throw ServiceException.Validation(operation, "There is no open offer on this request.");
        }
        if (member.Response != InquiryResponse.Pending)
        {
            throw ServiceException.Validation(operation, "You have already answered this offer.");
        }

        var outcome = await _repository.Respond(inquiryId, caller.Id, accept, cancellationToken);
        return new DTOs.RespondResult(outcome.Status, outcome.DroppedInquiryIds);
    }

    public async Task<DTOs.SignedUrl> CreateDownloadUrl(Guid inquiryId, Guid attachmentId, Caller caller, CancellationToken cancellationToken = default)
    {
        var inquiry = await Require(inquiryId, caller, nameof(CreateDownloadUrl), cancellationToken);
        var attachment = inquiry.Attachments.SingleOrDefault(row => row.Id == attachmentId)
            ?? throw ServiceException.NotFound(nameof(CreateDownloadUrl), $"Attachment '{attachmentId}' was not found.");
        if (caller.IsAdmin || (attachment.StudentId != caller.Id && (inquiry.SupervisorId != caller.Id ||
            !InquiryRules.SharesDocuments(inquiry.Status) || !inquiry.Members.Any(m => m.StudentId == attachment.StudentId))))
        {
            throw ServiceException.NotFound(nameof(CreateDownloadUrl), "File not found.");
        }

        return new DTOs.SignedUrl(await _storage.CreateDownloadUrl(attachment.StoragePath, cancellationToken));
    }

    private async Task<Inquiry> Require(Guid inquiryId, Caller caller, string operation, CancellationToken cancellationToken)
    {
        var inquiry = await _repository.GetInquiryById(inquiryId, cancellationToken);
        if (inquiry == null || !CanSee(inquiry, caller))
        {
            throw ServiceException.NotFound(operation, $"Inquiry '{inquiryId}' was not found.");
        }
        return inquiry;
    }

    private static bool CanSee(Inquiry inquiry, Caller caller)
    {
        return caller.IsAdmin || (inquiry.SupervisorId == caller.Id && inquiry.Status != InquiryStatus.Draft) || inquiry.StudentId == caller.Id
            || inquiry.Members.Any(member => member.StudentId == caller.Id);
    }

    private async Task<DTOs.Inquiry> ToDetail(Inquiry inquiry, Caller caller, CancellationToken cancellationToken)
    {
        var dto = inquiry.ToDtoWithRelations();
        dto.Attachments = dto.Attachments?.Where(file => (!caller.IsAdmin && file.StudentId == caller.Id) ||
            (!caller.IsAdmin && inquiry.SupervisorId == caller.Id && InquiryRules.SharesDocuments(inquiry.Status) &&
             inquiry.Members.Any(m => m.StudentId == file.StudentId))).ToList();
        await MarkCommitted([dto], cancellationToken);
        var emails = await _repository.GetMemberEmails(inquiry.Id, cancellationToken);
        foreach (var member in dto.Members)
        {
            member.Email = emails.GetValueOrDefault(member.StudentId);
        }
        return dto;
    }

    private async Task<List<DTOs.Inquiry>> MarkCommitted(List<DTOs.Inquiry> inquiries, CancellationToken cancellationToken)
    {
        var open = inquiries.Where(i => i.Status is InquiryStatus.Draft or InquiryStatus.Sent).ToList();
        var pending = open.SelectMany(i => i.Members).Where(m => m.Response == InquiryResponse.Pending).Select(m => m.StudentId).Distinct().ToList();
        if (pending.Count == 0) return inquiries;
        var committed = (await _repository.GetCommittedStudentIds(pending, cancellationToken)).ToHashSet();
        foreach (var member in open.SelectMany(i => i.Members).Where(m => m.Response == InquiryResponse.Pending && committed.Contains(m.StudentId)))
            member.Response = InquiryResponse.Ineligible;
        return inquiries;
    }
}
