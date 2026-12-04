using Microsoft.EntityFrameworkCore;

using Whyland.Domain.Model.Authorization.Role.Errors;
using Whyland.Shared.Dtos.Authorization.Role;

namespace Whyland.Application.Features.Admin.Authorization.Roles.Trash;

/// <summary>Returns the soft-deleted roles.</summary>
public sealed record GetDeletedRolesQuery : IQuery<IReadOnlyList<RoleTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedRolesQuery"/>.</summary>
public sealed class GetDeletedRolesQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedRolesQueryHandler> logger)
    : IQueryHandler<GetDeletedRolesQuery, IReadOnlyList<RoleTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedRolesQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<RoleTrashItemDto>>> Handle(
        GetDeletedRolesQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.RoleQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<RoleTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the role trash failed.");
            return Result<IReadOnlyList<RoleTrashItemDto>>.Failure(RoleErrors.TrashListFailed());
        }
    }
}

/// <summary>Brings a trashed role back to the live list.</summary>
/// <param name="Id">The role to restore.</param>
public sealed record RestoreRoleCommand(RoleId Id) : ICommand;

/// <summary>Restores a role when its name is still free.</summary>
public sealed class RestoreRoleCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreRoleCommand>
{
    /// <summary>Handles <see cref="RestoreRoleCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreRoleCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.RoleCommandRepository;

        var role = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (role is null)
            return RoleErrors.NotFound(command.Id);

        if (await repository.IsNameTakenAsync(role.Name, command.Id, ct))
            return RoleErrors.RestoreNameTaken(role.Name);

        try
        {
            repository.Restore(role);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return RoleErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed role.</summary>
/// <param name="Id">The role to purge.</param>
public sealed record PurgeRoleCommand(RoleId Id) : ICommand;

/// <summary>Removes the role row for good.</summary>
public sealed class PurgeRoleCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeRoleCommand>
{
    /// <summary>Handles <see cref="PurgeRoleCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeRoleCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.RoleCommandRepository;

        var role = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (role is null)
            return RoleErrors.NotFound(command.Id);

        repository.Purge(role);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return RoleErrors.PurgeFailed();
        }
    }
}
