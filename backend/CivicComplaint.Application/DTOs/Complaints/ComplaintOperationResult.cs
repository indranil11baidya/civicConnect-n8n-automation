namespace CivicComplaint.Application.DTOs.Complaints;

public enum ComplaintOperationOutcome
{
    Succeeded,
    NotFound,
    Forbidden,
    InvalidAssignee
}

public sealed record ComplaintOperationResult(
    ComplaintOperationOutcome Outcome,
    ComplaintDto? Complaint = null);

public enum ComplaintResourceOutcome
{
    Found,
    NotFound,
    Forbidden
}

public sealed record ComplaintResourceResult(
    ComplaintResourceOutcome Outcome,
    ComplaintDto? Complaint = null);
