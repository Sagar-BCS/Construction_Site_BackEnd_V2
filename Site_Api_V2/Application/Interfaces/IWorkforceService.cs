using Microsoft.AspNetCore.Http;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Manages users, workers, worker documents, trade subcategories, and contractors.</summary>
public interface IWorkforceService
{
    // Users
    Task<PagedResult<UserListItemResponse>> GetUsersAsync(
        string currentUserRole,
        int page,
        int pageSize,
        string? role,
        int? siteId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<Result<UserDetailResponse>> GetUserByIdAsync(
        string currentUserRole,
        string userId,
        CancellationToken cancellationToken = default);

    Task<Result<UserDetailResponse>> CreateUserAsync(
        string creatorUserId,
        string creatorRole,
        CreateUserRequest request,
        IFormFile? userPhoto,
        IFormFile? aadharPhoto,
        CancellationToken cancellationToken = default);

    Task<Result<UserDetailResponse>> UpdateUserAsync(
        string currentUserRole,
        string userId,
        UpdateUserRequest request,
        IFormFile? userPhoto,
        IFormFile? aadharPhoto,
        CancellationToken cancellationToken = default);

    Task<Result<StoredFileStreamResult>> GetUserPhotoAsync(
        string requesterId,
        string requesterRole,
        string targetUserId,
        string kind,
        CancellationToken cancellationToken = default);

    // Workers & Documents
    Task<Result<PagedResult<WorkerListItemResponse>>> GetWorkersAsync(
        string requesterId,
        string requesterRole,
        int page,
        int pageSize,
        int? siteId,
        int? subcategoryId,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default);

    Task<Result<WorkerDetailResponse>> GetWorkerByIdAsync(
        string requesterId,
        string requesterRole,
        int workerId,
        CancellationToken cancellationToken = default);

    Task<Result<WorkerDetailResponse>> CreateWorkerAsync(
        UpsertWorkerRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<WorkerDetailResponse>> UpdateWorkerAsync(
        int workerId,
        UpsertWorkerRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteWorkerAsync(int workerId, CancellationToken cancellationToken = default);

    Task<Result<WorkerDocumentResponse>> UploadWorkerDocumentAsync(
        int workerId,
        string documentType,
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<WorkerDocumentResponse>>> GetWorkerDocumentsAsync(
        string requesterId,
        string requesterRole,
        int workerId,
        CancellationToken cancellationToken = default);

    Task<Result<StoredFileStreamResult>> DownloadWorkerDocumentAsync(
        string requesterId,
        string requesterRole,
        int documentId,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteWorkerDocumentAsync(int documentId, CancellationToken cancellationToken = default);

    // Subcategories
    Task<IReadOnlyList<SubcategoryResponse>> GetSubcategoriesAsync(
        string? search,
        CancellationToken cancellationToken = default);

    Task<Result<FindOrCreateSubcategoryResult>> FindOrCreateSubcategoryAsync(
        string subcategoryName,
        CancellationToken cancellationToken = default);

    // Contractors
    Task<PagedResult<ContractorResponse>> GetContractorsAsync(
        int page,
        int pageSize,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default);

    Task<Result<ContractorResponse>> GetContractorByIdAsync(
        int contractorId,
        CancellationToken cancellationToken = default);

    Task<Result<ContractorResponse>> CreateContractorAsync(
        UpsertContractorRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ContractorResponse>> UpdateContractorAsync(
        int contractorId,
        UpsertContractorRequest request,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteContractorAsync(int contractorId, CancellationToken cancellationToken = default);
}
