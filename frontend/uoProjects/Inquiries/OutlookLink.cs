using uoProjects.Models;

namespace uoProjects.Inquiries;

public static class OutlookLink
{
    public const string ComposeUrl = "https://outlook.office.com/mail/0/deeplink/compose";
    public const int MaxComposeUrlLength = 8000;
    public static string Contact(string email) => $"{ComposeUrl}?popout=1&to={Uri.EscapeDataString(email)}";
    public static string ReviewPath(Guid inquiryId) => $"supervisor-home/inquiries/{inquiryId}";
    public static string Subject(Inquiry inquiry) => $"Honours project request: {inquiry.Project?.Title ?? "General inquiry"}";
    public static string Cc(Inquiry inquiry, Guid senderId) => string.Join(",", (inquiry.Members ?? [])
        .Where(m => m.StudentId != senderId && !string.IsNullOrEmpty(m.Email)).Select(m => m.Email));
    public static string Body(Inquiry inquiry, string baseUri) =>
        $"{inquiry.Message}\n\nReview our request, résumés and transcripts here: {baseUri.TrimEnd('/')}/{ReviewPath(inquiry.Id)}".TrimStart();
    private static string Url(Inquiry inquiry, Guid senderId, string body) =>
        $"{ComposeUrl}?popout=1&to={Uri.EscapeDataString(inquiry.Supervisor?.ContactEmail ?? "")}&cc={Uri.EscapeDataString(Cc(inquiry, senderId))}" +
        $"&subject={Uri.EscapeDataString(Subject(inquiry))}&body={Uri.EscapeDataString(body)}";
    public static bool UsesShortBody(Inquiry inquiry, Guid senderId, string baseUri) =>
        Url(inquiry, senderId, Body(inquiry, baseUri)).Length > MaxComposeUrlLength;
    public static string Build(Inquiry inquiry, Guid senderId, string baseUri)
    {
        var url = Url(inquiry, senderId, Body(inquiry, baseUri));
        return url.Length <= MaxComposeUrlLength ? url : Url(inquiry, senderId,
            $"Please review our full request, résumés and transcripts here: {baseUri.TrimEnd('/')}/{ReviewPath(inquiry.Id)}");
    }
}
