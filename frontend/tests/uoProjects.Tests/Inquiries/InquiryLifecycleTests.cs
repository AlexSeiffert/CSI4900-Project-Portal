using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Moq;
using uoProjects.Inquiries;
using uoProjects.Services;
using uoProjects.Tests.Support;

namespace uoProjects.Tests.Inquiries;

public class InquiryLifecycleTests : ServiceTestBase
{
    [Fact]
    public async Task ParameterChangeClearsOldInquiryAndRejectsItsActions()
    {
        var handler = new DelayedHandler();
        using var http = new HttpClient(handler) { BaseAddress = new("https://api.example.test/") };
        var component = new SupervisorInquiry();
        Set(component, "Inquiries", new InquiriesService(http, Notifications));
        var first = Guid.NewGuid(); var second = Guid.NewGuid();
        Set(component, "InquiryId", first);
        var loadFirst = Invoke(component, "OnParametersSetAsync");
        handler.Complete(first);
        await loadFirst;
        Assert.Equal(first, Field<uoProjects.Models.Inquiry>(component, "inquiry")!.Id);
        Set(component, "InquiryId", second);
        var loadSecond = Invoke(component, "OnParametersSetAsync");
        Assert.Null(Field<uoProjects.Models.Inquiry>(component, "inquiry"));
        await Invoke(component, "OfferAsync");
        Assert.Equal(2, handler.Requests.Count);
        handler.Complete(second);
        await loadSecond;
        Assert.Equal(second, Field<uoProjects.Models.Inquiry>(component, "inquiry")!.Id);
        component.Dispose();
    }

    [Fact]
    public async Task OlderResponseCannotReplaceNewInquiry()
    {
        var handler = new DelayedHandler();
        using var http = new HttpClient(handler) { BaseAddress = new("https://api.example.test/") };
        var component = new SupervisorInquiry();
        Set(component, "Inquiries", new InquiriesService(http, Notifications));
        var first = Guid.NewGuid(); var second = Guid.NewGuid();
        Set(component, "InquiryId", first);
        var loadFirst = Invoke(component, "OnParametersSetAsync");
        Set(component, "InquiryId", second);
        var loadSecond = Invoke(component, "OnParametersSetAsync");
        handler.Complete(second);
        await loadSecond;
        handler.Complete(first);
        await loadFirst;
        Assert.Equal(second, Field<uoProjects.Models.Inquiry>(component, "inquiry")!.Id);
        component.Dispose();
    }

    [Fact]
    public async Task DisposalPreventsLateResponseFromUpdatingState()
    {
        var handler = new DelayedHandler();
        using var http = new HttpClient(handler) { BaseAddress = new("https://api.example.test/") };
        var component = new SupervisorInquiry();
        Set(component, "Inquiries", new InquiriesService(http, Notifications));
        var id = Guid.NewGuid();
        Set(component, "InquiryId", id);
        var load = Invoke(component, "OnParametersSetAsync");
        component.Dispose();
        handler.Complete(id);
        await load;
        Assert.Null(Field<uoProjects.Models.Inquiry>(component, "inquiry"));
    }

    [Fact]
    public async Task ComposerReinitializesWhenExistingRequestChanges()
    {
        RespondWith(new { maxGroupSize = 3 });
        var component = new RequestComposer();
        Set(component, "Settings", new SettingsService(Http, Notifications));
        var user = new uoProjects.Auth.SignedInUser(Guid.NewGuid(), "student@test.dev", "student", "Student", "local", DateTimeOffset.UtcNow.AddHours(1));
        var supervisor = new uoProjects.Models.Supervisor(Guid.NewGuid(), "Supervisor", "supervisor@test.dev", null, null, true, DateTime.UtcNow, []);
        var project = new uoProjects.Models.Project(Id: Guid.NewGuid(), SupervisorId: supervisor.UserId, Supervisor: supervisor);
        var first = new uoProjects.Models.Inquiry(Guid.NewGuid(), user.Id, supervisor.UserId, project.Id, "First draft",
            uoProjects.Models.InquiryStatus.Draft, DateTime.UtcNow, DateTime.UtcNow, [], supervisor, project);
        Set(component, "User", user);
        Set(component, "Existing", first);
        await Invoke(component, "OnParametersSetAsync");
        Assert.Equal("First draft", Field<string>(component, "message"));
        var second = first with { Id = Guid.NewGuid(), ProjectId = Guid.NewGuid(), Message = "Second draft" };
        second = second with { Project = project with { Id = second.ProjectId!.Value } };
        Set(component, "Existing", second);
        await Invoke(component, "OnParametersSetAsync");
        Assert.Equal(second.Id, Field<uoProjects.Models.Inquiry>(component, "saved")!.Id);
        Assert.Equal(second.ProjectId, Field<uoProjects.Models.Project>(component, "project")!.Id);
        Assert.Equal("Second draft", Field<string>(component, "message"));
        component.Dispose();
    }

    [Fact]
    public async Task ConfirmationCannotCloseAnotherInquiryAfterNavigation()
    {
        var dialogs = new Moq.Mock<MudBlazor.IDialogService>();
        var reference = new Moq.Mock<MudBlazor.IDialogReference>();
        var answer = new TaskCompletionSource<MudBlazor.DialogResult?>();
        reference.SetupGet(d => d.Result).Returns(answer.Task);
        dialogs.Setup(d => d.ShowAsync<uoProjects.Components.Shared.ConfirmationDialog>(Moq.It.IsAny<string>(), Moq.It.IsAny<MudBlazor.DialogParameters>()))
            .ReturnsAsync(reference.Object);
        var component = new SupervisorInquiry();
        var first = Guid.NewGuid();
        Set(component, "InquiryId", first);
        Set(component, "Dialogs", dialogs.Object);
        Set(component, "Inquiries", new InquiriesService(Http, Notifications));
        component.GetType().GetField("inquiry", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(component,
            new uoProjects.Models.Inquiry(first, Guid.NewGuid(), Guid.NewGuid(), null, null,
                uoProjects.Models.InquiryStatus.Sent, DateTime.UtcNow, DateTime.UtcNow));
        var closing = Invoke(component, "CloseAsync");
        Set(component, "InquiryId", Guid.NewGuid());
        answer.SetResult(MudBlazor.DialogResult.Ok(true));
        await closing;
        Assert.Equal(first, Field<uoProjects.Models.Inquiry>(component, "inquiry")!.Id);
        Snackbar.VerifyNoOtherCalls();
        component.Dispose();
    }

    private static void Set(object target, string name, object value) => target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(target, value);
    private static T? Field<T>(object target, string name) => (T?)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target);
    private static Task Invoke(object target, string name) => (Task)target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, null)!;
    private sealed class DelayedHandler : HttpMessageHandler
    {
        public Dictionary<Guid, TaskCompletionSource<HttpResponseMessage>> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var id = Guid.Parse(request.RequestUri!.Segments.Last());
            var pending = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            Requests.Add(id, pending);
            return pending.Task;
        }
        public void Complete(Guid id) => Requests[id].SetResult(new(HttpStatusCode.OK) { Content = JsonContent.Create(new { id, status = "sent", members = Array.Empty<object>() }) });
    }
}
