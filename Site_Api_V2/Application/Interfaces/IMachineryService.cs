using Microsoft.AspNetCore.Http;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Manages machinery catalog items, billing configuration, equipment types, and authorized photos.</summary>
public interface IMachineryService
{
    Task<PagedResult<MachineryListItemResponse>> GetMachineryAsync(
        int page,
        int pageSize,
        bool? isActive,
        int? typeId,
        BillingMode? billingMode,
        string? search,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryDetailResponse>> GetMachineryByIdAsync(
        int machineryId,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryDetailResponse>> CreateMachineryAsync(
        UpsertMachineryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryDetailResponse>> UpdateMachineryAsync(
        int machineryId,
        UpsertMachineryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteMachineryAsync(
        int machineryId,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryDetailResponse>> UploadPhotoAsync(
        int machineryId,
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task<Result<StoredFileStreamResult>> GetPhotoAsync(
        int machineryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineryTypeResponse>> GetTypesAsync(
        bool? isActive,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryTypeResponse>> CreateTypeAsync(
        UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryTypeResponse>> UpdateTypeAsync(
        int typeId,
        UpsertMachineryTypeRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteTypeAsync(
        int typeId,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryInProgressResponse>> GetInProgressSessionAsync(
        int machineryId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<MachineryOperatorOptionResponse>>> GetOperatorsAsync(
        int machineryId,
        int? siteId,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryLogItemResponse>> StartSessionAsync(
        int machineryId,
        string userId,
        string role,
        StartMachinerySessionRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryLogItemResponse>> EndSessionAsync(
        int sessionId,
        string userId,
        string role,
        EndMachinerySessionRequest request,
        IFormFile? photo,
        CancellationToken cancellationToken = default);

    Task<Result<MachineryLogItemResponse>> LogDayStatusAsync(
        int machineryId,
        string userId,
        string role,
        LogMachineryDayStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<StoredFileStreamResult>> GetLogPhotoAsync(
        int sessionId,
        string? kind,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResult<MachineryLogItemResponse>>> GetLogsAsync(
        int machineryId,
        string userId,
        string role,
        int page,
        int pageSize,
        int? siteId,
        MachineryLogStatus? status,
        string? fromDate,
        string? toDate,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<MachinerySettlementAdjustmentResponse>>> GetSettlementAdjustmentsAsync(
        int machineryId,
        int? year,
        int? month,
        CancellationToken cancellationToken = default);

    Task<Result<MachinerySettlementAdjustmentResponse>> CreateSettlementAdjustmentAsync(
        int machineryId,
        string userId,
        CreateMachinerySettlementAdjustmentRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteSettlementAdjustmentAsync(
        int machineryId,
        int adjustmentId,
        CancellationToken cancellationToken = default);
}
