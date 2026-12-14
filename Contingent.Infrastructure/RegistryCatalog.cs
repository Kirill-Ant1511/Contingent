using Contingent.Domain;
using Microsoft.EntityFrameworkCore;

namespace Contingent.Infrastructure;

public sealed class RegistryCatalog(RegistryDb db)
{
    public async Task InitializeAsync()
    {
        // EnsureCreated does not extend an existing database.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "CatalogOptions" (
                "Kind" INTEGER NOT NULL,
                "Name" TEXT NOT NULL,
                PRIMARY KEY ("Kind", "Name")
            )
            """);

        var defaults = new Dictionary<CatalogKind, string[]>
        {
            [CatalogKind.Gender] = ["Женский", "Мужской"],
            [CatalogKind.Citizenship] = ["Россия", "РФ", "Беларусь", "Казахстан", "Армения", "Кыргызстан", "Таджикистан", "Узбекистан", "Без гражданства"],
            [CatalogKind.StudyForm] = ["Очная", "Очно-заочная", "Заочная"],
            [CatalogKind.FinancingType] = ["Бюджет", "Договор", "Целевое обучение"],
            [CatalogKind.EducationLevel] = ["Основное общее", "Среднее общее", "Среднее профессиональное", "Высшее"],
            [CatalogKind.DocumentType] = ["Аттестат", "Диплом СПО", "Диплом бакалавра", "Диплом специалиста", "Диплом магистра"],
            [CatalogKind.Speciality] = ["Информационные системы и технологии"]
        };

        // Preserve the original spelling of values already used in student records.
        var existing = await db.Students.AsNoTracking().Select(s => new
        {
            s.Details.Gender, s.Details.Citizenship, s.Details.StudyForm, s.Details.FinancingType,
            Education = s.PreviousEducations.Select(e => new { e.EducationLevel, e.Speciality, e.DocumentType })
        }).ToListAsync();
        var documents = existing.SelectMany(s => s.Education).ToList();
        var legacy = new Dictionary<CatalogKind, IEnumerable<string>>
        {
            [CatalogKind.Gender] = existing.Select(s => s.Gender),
            [CatalogKind.Citizenship] = existing.Select(s => s.Citizenship),
            [CatalogKind.StudyForm] = existing.Select(s => s.StudyForm),
            [CatalogKind.FinancingType] = existing.Select(s => s.FinancingType),
            [CatalogKind.EducationLevel] = documents.Select(e => e.EducationLevel),
            [CatalogKind.Speciality] = documents.Select(e => e.Speciality),
            [CatalogKind.DocumentType] = documents.Select(e => e.DocumentType)
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var (kind, names) in defaults)
            foreach (var name in names.Concat(legacy[kind]).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT OR IGNORE INTO CatalogOptions (Kind, Name) VALUES ({(int)kind}, {name})");
        await transaction.CommitAsync();
    }

    public async Task<CatalogSnapshot> ListAsync(CancellationToken ct)
    {
        var activeKinds = Enum.GetValues<CatalogKind>();
        var options = await db.CatalogOptions.AsNoTracking().Where(x => activeKinds.Contains(x.Kind))
            .OrderBy(x => x.Kind).ThenBy(x => x.Name).ToListAsync(ct);
        var groups = await db.Groups.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        var programs = await db.Programs.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        return new(options, groups, programs);
    }

    public async Task<CatalogOption> AddOptionAsync(CatalogOptionInput input, CancellationToken ct)
    {
        var name = input.Name.Trim();
        var limit = CatalogOptionInput.MaxLength(input.Kind);
        if (name.Length > limit)
            throw new DomainException($"В этом справочнике допустимо не более {limit} символов.");

        return await InsertAsync(db.CatalogOptions, new(input.Kind, name), async () =>
        {
            var names = await db.CatalogOptions.Where(x => x.Kind == input.Kind).Select(x => x.Name).ToListAsync(ct);
            return names.Contains(name, StringComparer.OrdinalIgnoreCase);
        }, "Такое значение уже есть в справочнике.", ct);
    }

    public async Task<StudyGroup> AddGroupAsync(GroupInput input, CancellationToken ct)
    {
        var program = await db.Programs.FindAsync([input.EducationalProgramId], ct);
        if (program is null)
            throw new DomainException("Выберите образовательную программу.");
        if (input.Course > program.DurationYears)
            throw new DomainException("Курс не может превышать срок обучения по программе.");
        var group = new StudyGroup(Guid.NewGuid(), input.Name.Trim(), input.AdmissionYear, input.Course, program.Id);
        return await InsertAsync(db.Groups, group, async () =>
        {
            var names = await db.Groups.Select(x => x.Name).ToListAsync(ct);
            return names.Contains(group.Name, StringComparer.OrdinalIgnoreCase);
        }, "Группа с таким названием уже существует.", ct);
    }

    public Task<EducationalProgram> AddProgramAsync(ProgramInput input, CancellationToken ct)
    {
        var program = new EducationalProgram(Guid.NewGuid(), input.Code.Trim(), input.Name.Trim(), input.Level.Trim(), input.DurationYears);
        return InsertAsync(db.Programs, program, async () =>
        {
            var candidates = await db.Programs.Select(x => new { x.Code, x.Name, x.Level }).ToListAsync(ct);
            return candidates.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x.Code, program.Code)
                && StringComparer.OrdinalIgnoreCase.Equals(x.Name, program.Name)
                && StringComparer.OrdinalIgnoreCase.Equals(x.Level, program.Level));
        }, "Программа с таким кодом, названием и уровнем уже существует.", ct);
    }

    public async Task ValidateStudentAsync(StudentInput student, CancellationToken ct)
    {
        var options = (await db.CatalogOptions.AsNoTracking().ToListAsync(ct)).ToHashSet();
        void Require(CatalogKind kind, string name, string message)
        {
            if (!options.Contains(new(kind, name)))
                throw new DomainException(message);
        }

        Require(CatalogKind.Gender, student.Details.Gender, "Выберите пол из справочника.");
        Require(CatalogKind.Citizenship, student.Details.Citizenship, "Выберите гражданство из справочника.");
        Require(CatalogKind.StudyForm, student.Details.StudyForm, "Выберите форму обучения из справочника.");
        Require(CatalogKind.FinancingType, student.Details.FinancingType, "Выберите основу обучения из справочника.");
        foreach (var document in student.PreviousEducations)
        {
            Require(CatalogKind.EducationLevel, document.EducationLevel, "Выберите уровень образования из справочника.");
            if (!string.IsNullOrWhiteSpace(document.Speciality))
                Require(CatalogKind.Speciality, document.Speciality, "Выберите специальность из справочника.");
            Require(CatalogKind.DocumentType, document.DocumentType, "Выберите вид документа из справочника.");
        }
    }

    private async Task<T> InsertAsync<T>(DbSet<T> table, T item, Func<Task<bool>> exists,
        string duplicateMessage, CancellationToken ct) where T : class
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await exists())
            throw new DomainException(duplicateMessage);

        table.Add(item);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return item;
    }
}
