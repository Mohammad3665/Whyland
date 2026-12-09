using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Handles <see cref="CreateTicketTopicCommand"/>.</summary>
public sealed class CreateTicketTopicCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<CreateTicketTopicCommandHandler> logger)
    : ICommandHandler<CreateTicketTopicCommand, TicketTopicId>
{
    /// <inheritdoc />
    public async Task<Result<TicketTopicId>> Handle(CreateTicketTopicCommand command, CancellationToken ct)
    {
        var department = await unitOfWork.TicketDepartmentCommandRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.DepartmentId);

        var trimmedTitle = command.Title.Trim();
        if (await unitOfWork.TicketTopicCommandRepository.ExistsByTitleAsync(command.DepartmentId, trimmedTitle, null, ct))
            return TicketTopicErrors.DuplicateTitle(trimmedTitle);

        var created = TicketTopic.Create(command.DepartmentId, command.Title, command.Priority, command.IsActive, command.DisplayOrder);
        if (created.IsFailure)
            return created.Error;

        var topic = created.Data!;

        try
        {
            await unitOfWork.TicketTopicCommandRepository.AddAsync(topic, ct);
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketTopicErrors.CreateFailed() : topic.Id;
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Creating support topic '{Title}' in department {DepartmentId} failed.", trimmedTitle, command.DepartmentId.Value);
            return TicketTopicErrors.CreateFailed();
        }
    }
}
