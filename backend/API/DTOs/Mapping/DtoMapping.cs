namespace API.DTOs.Mapping;

internal static class DtoMapping
{
    // ToDto maps only the object's own fields. ToDtoWithRelations also adds its relationships,
    // one level deep: those related objects come back plain, without their own lists. So an inquiry
    // includes its student, but not the student's other inquiries. Call that endpoint for those.
    // This keeps responses small, avoids loops, and never shows a half-loaded list as if it were complete.
    // Endpoints opt in to relationships with ToDtoWithRelations and a matching repository query.

    public static Topic ToDto(this Models.Topic x)
    {
        return new() { Id = x.Id, Name = x.Name };
    }

    public static Project ToDto(this Models.Project x)
    {
        return new()
        {
            Id = x.Id,
            SupervisorId = x.SupervisorId,
            Title = x.Title,
            Description = x.Description,
            ExternalUrl = x.ExternalUrl,
            Status = x.Status,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        };
    }

    public static Inquiry ToDto(this Models.Inquiry x)
    {
        return new()
        {
            Id = x.Id,
            StudentId = x.StudentId,
            SupervisorId = x.SupervisorId,
            ProjectId = x.ProjectId,
            Message = x.Message,
            SentAt = x.SentAt,
            SentByStudentId = x.SentByStudentId,
            Status = x.Status,
            Members = x.Members.Select(member => member.ToDto()).ToList(),
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        };
    }

    // Members are part of the inquiry itself, so every inquiry carries them; the name is added when loaded.
    public static InquiryMember ToDto(this Models.InquiryMember x)
    {
        return new()
        {
            StudentId = x.StudentId,
            Response = x.Response,
            DisplayName = x.Student?.DisplayName
        };
    }

    public static InquiryAttachment ToDto(this Models.InquiryAttachment x)
    {
        return new()
        {
            Id = x.Id,
            InquiryId = x.InquiryId,
            StudentId = x.StudentId,
            Kind = x.Kind,
            StoragePath = x.StoragePath,
            MimeType = x.MimeType,
            SizeBytes = x.SizeBytes,
            CreatedAt = x.CreatedAt
        };
    }

    public static Student ToDto(this Models.Student x)
    {
        return new()
        {
            UserId = x.UserId,
            DisplayName = x.DisplayName,
            UpdatedAt = x.UpdatedAt
        };
    }

    public static Supervisor ToDto(this Models.Supervisor x)
    {
        return new()
        {
            UserId = x.UserId,
            DisplayName = x.DisplayName,
            ContactEmail = x.ContactEmail,
            AboutMe = x.AboutMe,
            ExternalUrl = x.ExternalUrl,
            AcceptingInquiries = x.AcceptingInquiries,
            UpdatedAt = x.UpdatedAt
        };
    }

    public static Topic ToDtoWithRelations(this Models.Topic x)
    {
        var dto = x.ToDto();
        dto.Projects = x.Projects.Select(project => project.ToDto()).ToList();
        dto.Students = x.Students.Select(student => student.ToDto()).ToList();
        dto.Supervisors = x.Supervisors.Select(supervisor => supervisor.ToDto()).ToList();
        return dto;
    }

    public static Project ToDtoWithTopics(this Models.Project x)
    {
        var dto = x.ToDto();
        dto.Topics = x.Topics.Select(topic => topic.ToDto()).ToList();
        return dto;
    }

    public static Project ToDtoWithRelations(this Models.Project x)
    {
        var dto = x.ToDtoWithTopics();
        dto.Supervisor = x.Supervisor?.ToDto();
        dto.Inquiries = x.Inquiries.Select(inquiry => inquiry.ToDto()).ToList();
        return dto;
    }

    public static Inquiry ToDtoWithRelations(this Models.Inquiry x)
    {
        var dto = x.ToDto();
        dto.Student = x.Student?.ToDto();
        dto.Supervisor = x.Supervisor?.ToDto();
        dto.Project = x.Project?.ToDto();
        dto.Attachments = x.Attachments.OrderBy(attachment => attachment.CreatedAt)
            .Select(attachment => attachment.ToDto()).ToList();
        return dto;
    }

    public static Student ToDtoWithRelations(this Models.Student x)
    {
        var dto = x.ToDto();
        dto.TopicInterests = x.TopicInterests.Select(topic => topic.ToDto()).ToList();
        dto.Inquiries = x.Inquiries.Select(inquiry => inquiry.ToDto()).ToList();
        dto.SavedProjects = x.SavedProjects.Select(project => project.ToDto()).ToList();
        return dto;
    }

    public static Supervisor ToDtoWithRelations(this Models.Supervisor x)
    {
        var dto = x.ToDto();
        dto.TopicInterests = x.TopicInterests.Select(topic => topic.ToDto()).ToList();
        dto.Projects = x.Projects.Select(project => project.ToDto()).ToList();
        dto.Inquiries = x.Inquiries.Select(inquiry => inquiry.ToDto()).ToList();
        return dto;
    }
}
