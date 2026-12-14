using Contingent.Domain;
using Microsoft.EntityFrameworkCore;

namespace Contingent.Infrastructure;

public sealed class StudentRepository(RegistryDb db, RegistryCatalog catalog) : IStudentRepository
{
    private IQueryable<Student> Cards => db.Students
        .Include(s => s.Movements).ThenInclude(m => m.Order);

    public async Task<RegistryPage> ListAsync(RegistryFilter filter, CancellationToken ct)
    {
        var query = db.Students.AsNoTracking();
        var search = filter.Search?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(search))
            query = query.Where(s => s.SearchName.Contains(search) || s.SearchNumber.Contains(search));
        if (filter.GroupId is Guid groupId)
            query = query.Where(s => s.StudyGroupId == groupId);
        if (filter.ProgramId is Guid programId)
            query = query.Where(s => db.Groups.Any(g => g.Id == s.StudyGroupId && g.EducationalProgramId == programId));
        if (filter.Status is StudentStatus status)
            query = query.Where(s => s.Status == status);

        var rows = await query.OrderBy(s => s.SearchName).ThenBy(s => s.SearchNumber)
            .Select(s => new StudentRow(s.Id,
                (s.Details.LastName + " " + s.Details.FirstName + " " + s.Details.MiddleName).Trim(),
                s.Details.RecordBookNumber, s.StudyGroupId, s.Status)).ToListAsync(ct);
        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.Name).ToListAsync(ct);
        var programs = await db.Programs.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);
        return new RegistryPage(rows, groups, programs);
    }

    public async Task<StudentCard?> FindAsync(Guid id, CancellationToken ct)
    {
        var student = await Cards.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);
        return student is null ? null : ToCard(student);
    }

    public async Task<StudentCard> AddAsync(StudentInput input, CancellationToken ct)
    {
        await catalog.ValidateStudentAsync(input, ct);
        var group = await FindGroup(input.StudyGroupId, ct);
        var order = await GetOrder(input.OrderNumber, input.OrderDate, MovementType.Enrollment, ct);
        var student = Student.Enroll(input, group, order);
        db.Students.Add(student);
        await db.SaveChangesAsync(ct);
        return ToCard(student);
    }

    public async Task<StudentCard?> UpdateAsync(Guid id, StudentInput input, CancellationToken ct)
    {
        var student = await Cards.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
            return null;
        if (student.StudyGroupId != input.StudyGroupId)
            throw new DomainException("Группа меняется событием «Перевод».");
        await catalog.ValidateStudentAsync(input, ct);
        student.Edit(input);
        await db.SaveChangesAsync(ct);
        return ToCard(student);
    }

    public async Task<StudentCard?> MoveAsync(Guid id, MovementInput input, CancellationToken ct)
    {
        var student = await Cards.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
            return null;
        if (input.Type == MovementType.Transfer && input.TargetGroupId is null)
            throw new DomainException("Для перевода выберите новую группу.");
        var group = await FindGroup(input.Type == MovementType.Transfer ? input.TargetGroupId!.Value : student.StudyGroupId, ct);
        var order = await GetOrder(input.OrderNumber, input.OrderDate, input.Type, ct);
        student.Record(input, group, order);
        db.Entry(student.Movements[^1]).State = EntityState.Added;
        await db.SaveChangesAsync(ct);
        return ToCard(student);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var student = await db.Students.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
            return false;
        db.Students.Remove(student);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<StudyGroup> FindGroup(Guid id, CancellationToken ct) =>
        await db.Groups.FindAsync([id], ct) ?? throw new DomainException("Учебная группа не найдена.");

    private async Task<Order> GetOrder(string number, DateOnly date, MovementType type, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(number) || date == default)
            throw new DomainException("Введите номер и дату приказа.");
        number = number.Trim();
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Number == number && o.OrderDate == date, ct);
        if (order is not null)
            return order;
        order = new Order(Guid.NewGuid(), number, date, type, "");
        db.Orders.Add(order);
        return order;
    }

    private static StudentCard ToCard(Student s) =>
        new(s.Id, s.Details, s.ContactInfo, s.PreviousEducations, s.StudyGroupId, s.Status,
            s.Movements.OrderByDescending(m => m.Sequence).ToList());
}
