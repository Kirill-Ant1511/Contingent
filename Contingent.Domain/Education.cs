using System.ComponentModel.DataAnnotations;

namespace Contingent.Domain;

public sealed record EducationalProgram(Guid Id, string Code, string Name, string Level, int DurationYears);
public sealed record StudyGroup(Guid Id, string Name, int AdmissionYear, int Course, Guid EducationalProgramId);
public sealed record Order(Guid Id, string Number, DateOnly OrderDate, MovementType OrderType, string Comments);
public sealed record ContingentMovement(Guid Id, int Sequence, MovementType MovementType, DateOnly EffectiveDate,
    string Reason, Guid? FromGroupId, Guid ToGroupId, Guid OrderId, Order Order)
{
    private ContingentMovement() : this(Guid.Empty, 0, default, default, "", null, Guid.Empty, Guid.Empty, null!) { }
}

public sealed class StudentDetails : IValidatableObject
{
    [Required(ErrorMessage = "Укажите фамилию.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string LastName { get; set; } = "";
    [Required(ErrorMessage = "Укажите имя.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string FirstName { get; set; } = "";
    [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string MiddleName { get; set; } = "";
    public DateOnly BirthDate { get; set; } = new(2007, 1, 1);
    [Required(ErrorMessage = "Укажите пол.")] [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")] public string Gender { get; set; } = "";
    [Required(ErrorMessage = "Укажите гражданство.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string Citizenship { get; set; } = "";
    [Required(ErrorMessage = "Укажите номер билета.")] [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")] public string RecordBookNumber { get; set; } = "";
    public DateOnly EnrollmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Required(ErrorMessage = "Укажите форму обучения.")] [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")] public string StudyForm { get; set; } = "Очная";
    [Required(ErrorMessage = "Укажите основу обучения.")] [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")] public string FinancingType { get; set; } = "Бюджет";
    [StringLength(500, ErrorMessage = "Допустимо не более {1} символов.")] public string Comments { get; set; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate == default || BirthDate >= EnrollmentDate)
            yield return new("Дата рождения должна предшествовать дате зачисления.", [nameof(BirthDate)]);
        if (EnrollmentDate == default || EnrollmentDate > DateOnly.FromDateTime(DateTime.Today))
            yield return new("Укажите дату зачисления, которая не позже сегодняшнего дня.", [nameof(EnrollmentDate)]);
    }

}

public sealed class ContactInfo
{
    [StringLength(30, ErrorMessage = "Допустимо не более {1} символов.")]
    [RegularExpression(@"^(?=(?:[^0-9]*[0-9]){7,15}[^0-9]*$)\+?[0-9() .-]+$", ErrorMessage = "Введите телефон из 7–15 цифр. Можно использовать +, пробелы, скобки и дефисы.")]
    public string? Phone { get; set; }
    [StringLength(30, ErrorMessage = "Допустимо не более {1} символов.")]
    [RegularExpression(@"^(?=(?:[^0-9]*[0-9]){7,15}[^0-9]*$)\+?[0-9() .-]+$", ErrorMessage = "Введите телефон из 7–15 цифр. Можно использовать +, пробелы, скобки и дефисы.")]
    public string? AdditionalPhone { get; set; }
    [StringLength(254, ErrorMessage = "Допустимо не более {1} символов.")]
    [EmailAddress(ErrorMessage = "Введите корректный адрес электронной почты.")] public string? Email { get; set; }
    [StringLength(300, ErrorMessage = "Допустимо не более {1} символов.")] public string RegistrationAddress { get; set; } = "";
    [StringLength(300, ErrorMessage = "Допустимо не более {1} символов.")] public string ResidenceAddress { get; set; } = "";
    [StringLength(200, ErrorMessage = "Допустимо не более {1} символов.")] public string EmergencyContact { get; set; } = "";
}

public sealed class PreviousEducation : IValidatableObject
{
    [Required(ErrorMessage = "Укажите уровень образования.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string EducationLevel { get; set; } = "";
    [Required(ErrorMessage = "Укажите название учебного заведения.")] [StringLength(250, ErrorMessage = "Допустимо не более {1} символов.")] public string InstitutionName { get; set; } = "";
    [Range(1900, 2100, ErrorMessage = "Введите год окончания от 1900 до 2100.")] public int GraduationYear { get; set; } = DateTime.Today.Year;
    [StringLength(150, ErrorMessage = "Допустимо не более {1} символов.")] public string Speciality { get; set; } = "";
    [Required(ErrorMessage = "Укажите вид документа.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string DocumentType { get; set; } = "Аттестат";
    [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")] public string DocumentSeries { get; set; } = "";
    [Required(ErrorMessage = "Укажите номер документа.")] [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")] public string DocumentNumber { get; set; } = "";
    [Range(0.0, 5.0, ErrorMessage = "Средний балл должен быть от 0 до 5.")] public double AverageScore { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (GraduationYear > DateTime.Today.Year)
            yield return new("Год окончания не может быть в будущем.", [nameof(GraduationYear)]);
    }

}
