namespace Contingent.Domain;

public sealed class Student
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public StudentDetails Details { get; private set; } = new();
    public ContactInfo ContactInfo { get; private set; } = new();
    public List<PreviousEducation> PreviousEducations { get; private set; } = [];
    public string SearchName { get; private set; } = "";
    public string SearchNumber { get; private set; } = "";
    public Guid Revision { get; private set; } = Guid.NewGuid();
    public Guid StudyGroupId { get; private set; }
    public StudentStatus Status { get; private set; }
    public List<ContingentMovement> Movements { get; private set; } = [];

    public static Student Enroll(StudentInput input, StudyGroup group, Order order)
    {
        var student = new Student();
        student.Edit(input);
        student.Record(new MovementInput { Type = MovementType.Enrollment, EffectiveDate = input.Details.EnrollmentDate },
            group, order);
        return student;
    }

    public void Edit(StudentInput input)
    {
        if (input.Details.BirthDate >= input.Details.EnrollmentDate || input.PreviousEducations.Count == 0)
            throw new DomainException("Проверьте даты и добавьте документ о предыдущем образовании.");
        if (Movements.Count > 0 && input.Details.EnrollmentDate != Details.EnrollmentDate)
            throw new DomainException("Дата зачисления закреплена в истории движения.");
        Details = input.Details;
        SearchName = $"{Details.LastName} {Details.FirstName} {Details.MiddleName}".Trim().ToUpperInvariant();
        SearchNumber = Details.RecordBookNumber.Trim().ToUpperInvariant();
        Revision = Guid.NewGuid();
        ContactInfo = input.ContactInfo;
        PreviousEducations.Clear();
        PreviousEducations.AddRange(input.PreviousEducations);
    }

    public void Record(MovementInput input, StudyGroup group, Order order)
    {
        if (order.OrderType != input.Type || order.OrderDate > input.EffectiveDate || input.EffectiveDate > DateOnly.FromDateTime(DateTime.Today) ||
            Movements.Any(m => m.EffectiveDate > input.EffectiveDate))
            throw new DomainException("Дата события должна быть в пределах от даты приказа и последнего события до текущей даты.");

        var next = (Status, input.Type) switch
        {
            (StudentStatus.None, MovementType.Enrollment) => StudentStatus.Active,
            (StudentStatus.Active, MovementType.Transfer) when group.Id != StudyGroupId => StudentStatus.Active,
            (StudentStatus.Active, MovementType.AcademicLeave) => StudentStatus.OnLeave,
            (StudentStatus.OnLeave or StudentStatus.Expelled, MovementType.Reinstatement) => StudentStatus.Active,
            (StudentStatus.Active or StudentStatus.OnLeave, MovementType.Expulsion) => StudentStatus.Expelled,
            (StudentStatus.Active, MovementType.Graduation) => StudentStatus.Graduated,
            _ => throw new DomainException("Операция недопустима для текущего статуса или выбрана прежняя группа.")
        };

        var fromGroupId = Movements.Count == 0 ? (Guid?)null : StudyGroupId;
        Movements.Add(new ContingentMovement(Guid.NewGuid(), Movements.Count + 1, input.Type,
            input.EffectiveDate, input.Reason, fromGroupId, group.Id, order.Id, order));
        StudyGroupId = group.Id;
        Status = next;
        Revision = Guid.NewGuid();
    }
}

public enum StudentStatus { None, Active, OnLeave, Expelled, Graduated }
public enum MovementType { Enrollment, Transfer, AcademicLeave, Reinstatement, Expulsion, Graduation }
public sealed class DomainException(string message) : Exception(message);
