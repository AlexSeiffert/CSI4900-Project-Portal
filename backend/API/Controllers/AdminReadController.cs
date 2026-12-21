using API.DTOs;
using API.DTOs.Request;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Provides administrator-only dashboard aggregates, record details, and paged tables.
/// </summary>
/// <param name="reads">The request-scoped service that executes catalogue and administrator read queries.</param>
[ApiController, Authorize(Policy = "Admin"), Route("api/v1/admin")]
public sealed class AdminReadController(PortalReadService reads) : ControllerBase
{
    /// <summary>
    /// Retrieves dashboard totals evaluated against a UTC time reference.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Aggregate student, inquiry, and project counts with their generation timestamp.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet("summary")]
    public Task<DashboardSummary> Summary(CancellationToken ct) => reads.Summary(ct);

    /// <summary>
    /// Retrieves inquiry outcomes and counts for the last eight weeks.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Outcome totals and weekly counts grouped by current inquiry status.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet("insights/inquiries")]
    public Task<InquiryInsight> InquiryInsights(CancellationToken ct) => reads.InquiryInsights(ct);

    /// <summary>
    /// Retrieves active-project status counts and the ten most popular projects.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Project status totals and ranked inquiry and bookmark counts.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet("insights/projects")]
    public Task<ProjectInsight> ProjectInsights(CancellationToken ct) => reads.ProjectInsights(ct);

    /// <summary>
    /// Retrieves supervisor inquiry loads and match-rate distributions.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The ten busiest supervisors and match-rate buckets for accepting supervisors.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet("insights/supervisors")]
    public Task<SupervisorInsight> SupervisorInsights(CancellationToken ct) => reads.SupervisorInsights(ct);

    /// <summary>
    /// Retrieves inquiry demand and outcomes for topics on non-archived projects.
    /// </summary>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Per-topic inquiry counts grouped by status.</returns>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    [HttpGet("insights/topics")]
    public Task<TopicInsight> TopicInsights(CancellationToken ct) => reads.TopicInsights(ct);

    /// <summary>
    /// Retrieves a filtered administrator page of student progress rows.
    /// </summary>
    /// <param name="q">The pagination, sort, search, and related-record scope selections.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Matching student rows, the filtered total, and overall progress-filter counts.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The requested student filter or sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("students")]
    public Task<ReadPage<StudentRow>> Students([FromQuery] ReadQuery q, CancellationToken ct) => reads.Students(q, ct);

    /// <summary>
    /// Retrieves a filtered administrator page of supervisor workload rows.
    /// </summary>
    /// <param name="q">The pagination, sort, search, and related-record scope selections.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Matching supervisor rows, the filtered total, and overall availability-filter counts.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The requested supervisor filter or sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("supervisors")]
    public Task<ReadPage<SupervisorRow>> Supervisors([FromQuery] ReadQuery q, CancellationToken ct) => reads.Supervisors(q, ct);

    /// <summary>
    /// Retrieves a scoped administrator page of inquiries with display names.
    /// </summary>
    /// <param name="q">The pagination, sort, search, and related-record scope selections.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Inquiry rows with names, project titles, and the filtered total.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The requested inquiry sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("inquiries")]
    public Task<ReadPage<AdminInquiryRow>> Inquiries([FromQuery] ReadQuery q, CancellationToken ct) => reads.InquiryPage(q, ct);

    /// <summary>
    /// Retrieves a scoped administrator page of projects with inquiry and bookmark counts.
    /// </summary>
    /// <param name="q">The pagination, sort, search, and related-record scope selections.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Matching project rows and the filtered total.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The requested project sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("projects")]
    public Task<ReadPage<AdminProjectRow>> Projects([FromQuery] ReadQuery q, CancellationToken ct) => reads.ProjectPage(q, false, ct);

    /// <summary>
    /// Retrieves an administrator page of the selected student's saved projects.
    /// </summary>
    /// <param name="q">The pagination, sort, search, and related-record scope selections.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>Saved project rows, inquiry indicators, and the filtered total.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The student ID is missing or the requested project sort is unsupported.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("saved-projects")]
    public Task<ReadPage<AdminProjectRow>> SavedProjects([FromQuery] ReadQuery q, CancellationToken ct) => reads.ProjectPage(q, true, ct);

    /// <summary>
    /// Retrieves one administrator record with its editable fields and summary statistics.
    /// </summary>
    /// <param name="kind">The record collection: students, supervisors, or projects.</param>
    /// <param name="id">The selected record ID.</param>
    /// <param name="ct">The token used to cancel the request.</param>
    /// <returns>The selected student, supervisor, or project with topics and aggregate counts.</returns>
    /// <exception cref="API.Exceptions.ServiceException">The record kind is unsupported or the selected record does not exist.</exception>
    /// <exception cref="System.OperationCanceledException">The request is cancelled.</exception>
    /// <response code="200">The requested result.</response>
    /// <response code="403">The caller does not have the role required for this operation.</response>
    /// <response code="400">The request does not satisfy the operation's validation rules.</response>
    [HttpGet("{kind}/{id:guid}")]
    public Task<AdminRecord> Record(string kind, Guid id, CancellationToken ct) => reads.Record(kind, id, ct);
}
