namespace CRMPP.Application.Reports;

/// <summary>Refund totals and breakdown by reason over a date range.</summary>
public record RefundReportDto(
    DateOnly?                        FromDate,
    DateOnly?                        ToDate,
    decimal                          TotalRefunded,
    int                              RefundCount,
    decimal                          RefundedAsPctOfGross,
    IReadOnlyList<RefundByReasonDto> ByReason,
    DateTime                         GeneratedAt);

/// <summary>Refund count and total amount for a single refund reason.</summary>
public record RefundByReasonDto(string Reason, int Count, decimal TotalAmount);
