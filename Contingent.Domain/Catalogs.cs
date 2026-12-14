using System.ComponentModel.DataAnnotations;

namespace Contingent.Domain;

public enum CatalogKind { Gender = 1, Citizenship, StudyForm, FinancingType, EducationLevel, Speciality = 7, DocumentType }

public sealed record CatalogOption(CatalogKind Kind, string Name);
public sealed record CatalogSnapshot(IReadOnlyList<CatalogOption> Options, IReadOnlyList<StudyGroup> Groups,
    IReadOnlyList<EducationalProgram> Programs);

public sealed class CatalogOptionInput
{
    [EnumDataType(typeof(CatalogKind), ErrorMessage = "Выберите справочник.")]
    public CatalogKind Kind { get; set; }
    [Required(ErrorMessage = "Введите название.")]
    [StringLength(250, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Name { get; set; } = "";

    public static int MaxLength(CatalogKind kind) => kind switch
    {
        CatalogKind.Gender or CatalogKind.StudyForm or CatalogKind.FinancingType => 50,
        CatalogKind.Speciality => 150,
        _ => 100
    };
}

public sealed class GroupInput
{
    [Required(ErrorMessage = "Введите название группы.")]
    [StringLength(50, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Name { get; set; } = "";
    public Guid EducationalProgramId { get; set; }
    [Range(1900, 2100, ErrorMessage = "Введите год набора от 1900 до 2100.")]
    public int AdmissionYear { get; set; } = DateTime.Today.Year;
    [Range(1, 10, ErrorMessage = "Введите курс от 1 до 10.")]
    public int Course { get; set; } = 1;
}

public sealed class ProgramInput
{
    [Required(ErrorMessage = "Введите код программы.")]
    [StringLength(30, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Code { get; set; } = "";
    [Required(ErrorMessage = "Введите название программы.")]
    [StringLength(250, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "Введите уровень программы.")]
    [StringLength(100, ErrorMessage = "Допустимо не более {1} символов.")]
    public string Level { get; set; } = "Бакалавриат";
    [Range(1, 10, ErrorMessage = "Введите срок обучения от 1 до 10 лет.")]
    public int DurationYears { get; set; } = 4;
}
