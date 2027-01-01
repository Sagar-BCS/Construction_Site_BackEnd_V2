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
}
