using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Interfaces;
using SchoolERP.Application.Interfaces.Repositories;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Domain.Entities;
using SchoolERP.Contracts.DTOs.Academics;

namespace SchoolERP.Application.Modules.Academics;

/// <summary>Academic sessions (the Node app's academics/academicYears.routes.js). Exactly one is current.</summary>
public sealed class AcademicYearService(IAcademicYearRepository years, IUnitOfWork unitOfWork) : IAcademicYearService
{
    private static void Check(DateOnly start, DateOnly end)
    {
        if (start != default && end != default && end <= start) throw HttpException.BadRequest("End date must be after the start date");
    }

    public async Task<List<AcademicYearResponse>> ListAsync(CancellationToken ct = default) =>
        (await years.ListByStartDescendingAsync(ct)).Select(year => new AcademicYearResponse(
            year.Id, year.Name, year.StartDate, year.EndDate, year.IsCurrent)).ToList();

    public async Task<int> CreateAsync(AcademicYearRequest request, CancellationToken ct = default)
    {
        var year = new AcademicYear();
        Apply(request, year);
        Check(year.StartDate, year.EndDate);
        years.Add(year);
        await unitOfWork.SaveChangesAsync(ct);
        return year.Id;
    }

    public async Task UpdateAsync(int id, AcademicYearRequest request, CancellationToken ct = default)
    {
        var year = await years.FindAsync(id, ct) ?? throw HttpException.NotFound("Academic year not found");
        Apply(request, year);
        Check(year.StartDate, year.EndDate);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Makes this year the current one and clears the flag on every other year.</summary>
    public Task SetCurrentAsync(int id, CancellationToken ct = default) => unitOfWork.InTransactionAsync(async () =>
    {
        var year = await years.FindAsync(id, ct) ?? throw HttpException.NotFound("Academic year not found");
        foreach (var other in await years.OtherCurrentYearsAsync(id, ct)) other.IsCurrent = false;
        year.IsCurrent = true;
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }, ct);

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var year = await years.FindAsync(id, ct) ?? throw HttpException.NotFound("Academic year not found");
        years.Remove(year);
        await unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>Copies the fields that came with a value; a field left out (or sent as null) keeps what the year has.</summary>
    private static void Apply(AcademicYearRequest request, AcademicYear year)
    {
        if (request.Name is not null) year.Name = request.Name;
        if (request.StartDate is { } start) year.StartDate = start;
        if (request.EndDate is { } end) year.EndDate = end;
    }
}
