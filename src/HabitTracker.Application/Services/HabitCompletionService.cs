using HabitTracker.Application.Exceptions;
using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Completions;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

public sealed class HabitCompletionService
{
    private readonly IHabitRepository _habitRepository;
    private readonly IHabitCompletionRepository _completionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public HabitCompletionService(
        IHabitRepository habitRepository,
        IHabitCompletionRepository completionRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _habitRepository = habitRepository;
        _completionRepository = completionRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    // Returns null when goal/habit chain doesn't exist -> 404.
    public async Task<PagedResponse<CompletionResponse>?> GetAllAsync(
        int goalId, int habitId, CompletionQuery query, CancellationToken cancellationToken)
    {
        if (!await _habitRepository.ExistsAsync(_currentUser.UserId, goalId, habitId, cancellationToken))
        {
            return null;
        }

        var (completions, totalCount) = await _completionRepository.GetPageByHabitIdAsync(
            habitId, query.From, query.To, query.Page, query.PageSize, cancellationToken);

        return new PagedResponse<CompletionResponse>
        {
            Items = completions.Select(completion => ToResponse(completion)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CompletionResponse?> GetByIdAsync(
        int goalId, int habitId, int completionId, CancellationToken cancellationToken)
    {
        HabitCompletion? completion = await _completionRepository.GetByIdAsync(
            _currentUser.UserId, goalId, habitId, completionId, cancellationToken);
        if (completion is null)
        {
            return null;
        }

        return ToResponse(completion);
    }

    public async Task<CompletionResponse?> CreateAsync(
        int goalId, int habitId, CreateCompletionRequest request, CancellationToken cancellationToken)
    {
        if (!await _habitRepository.ExistsAsync(_currentUser.UserId, goalId, habitId, cancellationToken))
        {
            return null;
        }

        DateOnly date = request.Date!.Value;
        if (await _completionRepository.ExistsOnDateAsync(habitId, date, cancellationToken))
        {
            throw new ConflictException($"This habit is already completed on {date:yyyy-MM-dd}.");
        }

        HabitCompletion completion = new HabitCompletion(habitId, date, request.Note);

        await _completionRepository.AddAsync(completion, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(completion);
    }

    public async Task<CompletionResponse?> UpdateAsync(
        int goalId, int habitId, int completionId, UpdateCompletionRequest request, CancellationToken cancellationToken)
    {
        HabitCompletion? completion = await _completionRepository.GetByIdAsync(
            _currentUser.UserId, goalId, habitId, completionId, cancellationToken);
        if (completion is null)
        {
            return null;
        }

        DateOnly date = request.Date!.Value;
        if (date != completion.Date
            && await _completionRepository.ExistsOnDateAsync(habitId, date, cancellationToken))
        {
            throw new ConflictException($"This habit is already completed on {date:yyyy-MM-dd}.");
        }

        completion.ChangeDate(date);
        completion.ChangeNote(request.Note);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(completion);
    }

    public async Task<bool> DeleteAsync(int goalId, int habitId, int completionId, CancellationToken cancellationToken)
    {
        HabitCompletion? completion = await _completionRepository.GetByIdAsync(
            _currentUser.UserId, goalId, habitId, completionId, cancellationToken);
        if (completion is null)
        {
            return false;
        }

        _completionRepository.Remove(completion);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static CompletionResponse ToResponse(HabitCompletion completion)
    {
        return new CompletionResponse
        {
            Id = completion.Id,
            HabitId = completion.HabitId,
            Date = completion.Date,
            Note = completion.Note
        };
    }
}
