using System.ComponentModel.DataAnnotations;

namespace Contingent.Domain;

public sealed class StudentInput : IValidatableObject
{
    public StudentDetails Details { get; set; } = new();
    public ContactInfo ContactInfo { get; set; } = new();
    [MinLength(1, ErrorMessage = "Добавьте хотя бы один документ об образовании.")] public List<PreviousEducation> PreviousEducations { get; set; } = [new()];
    public Guid StudyGroupId { get; set; }
    [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")]
    public string OrderNumber { get; set; } = "";
    public DateOnly OrderDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StudyGroupId == Guid.Empty)
            yield return new("Выберите группу.", [nameof(StudyGroupId)]);
        if (PreviousEducations.Any(document => document is null))
            yield return new("Заполните сведения о каждом документе.", [nameof(PreviousEducations)]);
    }

    public IEnumerable<ValidationResult> ValidateEnrollmentOrder()
    {
        if (string.IsNullOrWhiteSpace(OrderNumber))
            yield return new("Укажите номер приказа.", [nameof(OrderNumber)]);
        if (OrderDate == default || OrderDate > Details.EnrollmentDate)
            yield return new("Дата приказа должна быть не позже даты зачисления.", [nameof(OrderDate)]);
    }

}

public sealed class MovementInput : IValidatableObject
{
    public MovementType Type { get; set; } = MovementType.Transfer;
    public Guid? TargetGroupId { get; set; }
    [Required(ErrorMessage = "Укажите номер приказа.")]
    [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")]
    public string OrderNumber { get; set; } = "";
    public DateOnly OrderDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly EffectiveDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [StringLength(500, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Reason { get; set; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Type) || Type == MovementType.Enrollment)
            yield return new("Выберите допустимый вид движения.", [nameof(Type)]);
        if (Type == MovementType.Transfer && (TargetGroupId is null || TargetGroupId == Guid.Empty))
            yield return new("Выберите новую группу.", [nameof(TargetGroupId)]);
        if (OrderDate == default || OrderDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new("Укажите дату приказа, которая не позже сегодняшнего дня.", [nameof(OrderDate)]);
        if (EffectiveDate == default || EffectiveDate < OrderDate || EffectiveDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new("Укажите дату вступления в силу от даты приказа до сегодняшнего дня.", [nameof(EffectiveDate)]);
    }

}

public sealed record RegistryFilter(string? Search, Guid? GroupId, Guid? ProgramId, StudentStatus? Status);
public sealed record StudentRow(Guid Id, string FullName, string RecordBookNumber, Guid StudyGroupId, StudentStatus Status);
public sealed record StudentCard(Guid Id, StudentDetails Details, ContactInfo ContactInfo,
    IReadOnlyList<PreviousEducation> PreviousEducations, Guid StudyGroupId, StudentStatus Status,
    IReadOnlyList<ContingentMovement> Movements);
public sealed record RegistryPage(IReadOnlyList<StudentRow> Students, IReadOnlyList<StudyGroup> Groups,
    IReadOnlyList<EducationalProgram> Programs);

public interface IStudentRepository
{
    Task<RegistryPage> ListAsync(RegistryFilter filter, CancellationToken ct);
    Task<StudentCard?> FindAsync(Guid id, CancellationToken ct);
    Task<StudentCard> AddAsync(StudentInput input, CancellationToken ct);
    Task<StudentCard?> UpdateAsync(Guid id, StudentInput input, CancellationToken ct);
    Task<StudentCard?> MoveAsync(Guid id, MovementInput input, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
