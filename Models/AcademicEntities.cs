namespace EduTrack.Models;

public class AcademicTeacher
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public bool Active { get; set; } = true;

    // Optional link to the Identity account.
    public string? UserId { get; set; }
}

public class AcademicSubject
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public int? TeacherId { get; set; }
    public AcademicTeacher? Teacher { get; set; }

    public decimal HomeworkWeight { get; set; } = 50m;
    public decimal ExamWeight { get; set; } = 50m;
}

public class AcademicStudent
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Section { get; set; } = string.Empty;
    public bool Active { get; set; } = true;

    // Optional link to the Identity account.
    public string? UserId { get; set; }
}

public class AcademicEnrollment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public AcademicStudent? Student { get; set; }

    public int SubjectId { get; set; }
    public AcademicSubject? Subject { get; set; }
}

public class AcademicActivity
{
    public int Id { get; set; }

    public int SubjectId { get; set; }
    public AcademicSubject? Subject { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public decimal MaxScore { get; set; }
}

public class AcademicGrade
{
    public int ActivityId { get; set; }
    public AcademicActivity? Activity { get; set; }

    public int StudentId { get; set; }
    public AcademicStudent? Student { get; set; }

    public decimal Score { get; set; }
    public bool IsSubmitted { get; set; }
}
