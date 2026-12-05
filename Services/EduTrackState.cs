using EduTrack.Data;
using EduTrack.Models;
using Microsoft.EntityFrameworkCore;

namespace EduTrack.Services;

public class EduTrackState
{
    public record TeacherItem(int Id, string Name, string Email, string Specialty, bool Active);

    public record SubjectItem(
        int Id,
        string Code,
        string Name,
        int? TeacherId,
        string TeacherName,
        decimal HomeworkWeight = 50m,
        decimal ExamWeight = 50m);

    public record StudentItem(int Id, string Name, string Email, string Section, bool Active);

    public record EnrollmentItem(int Id, int StudentId, string StudentName, int SubjectId, string SubjectName);

    public record ActivityItem(int Id, int SubjectId, string Title, string Area, decimal MaxScore);

    public record GradeItem(int ActivityId, int StudentId, decimal Score, bool IsSubmitted);

    private readonly EduTrackDbContext _db;

    public List<TeacherItem> Teachers { get; } = new();
    public List<SubjectItem> Subjects { get; } = new();
    public List<StudentItem> Students { get; } = new();
    public List<EnrollmentItem> Enrollments { get; } = new();
    public List<ActivityItem> Activities { get; } = new();
    public List<GradeItem> Grades { get; } = new();

    public EduTrackState(EduTrackDbContext db)
    {
        _db = db;
        Reload();
    }

    private void Reload()
    {
        Teachers.Clear();
        Teachers.AddRange(_db.Teachers.AsNoTracking()
            .Select(t => new TeacherItem(t.Id, t.Name, t.Email, t.Specialty, t.Active))
            .ToList());

        Subjects.Clear();
        Subjects.AddRange(_db.Subjects.AsNoTracking()
            .Select(s => new SubjectItem(
                s.Id,
                s.Code,
                s.Name,
                s.TeacherId,
                s.Teacher == null ? "Unassigned" : s.Teacher.Name,
                s.HomeworkWeight,
                s.ExamWeight))
            .ToList());

        Students.Clear();
        Students.AddRange(_db.Students.AsNoTracking()
            .Select(s => new StudentItem(s.Id, s.Name, s.Email, s.Section, s.Active))
            .ToList());

        Enrollments.Clear();
        Enrollments.AddRange(_db.Enrollments.AsNoTracking()
            .Select(e => new EnrollmentItem(
                e.Id,
                e.StudentId,
                e.Student == null ? "" : e.Student.Name,
                e.SubjectId,
                e.Subject == null ? "" : e.Subject.Name))
            .ToList());

        Activities.Clear();
        Activities.AddRange(_db.Activities.AsNoTracking()
            .Select(a => new ActivityItem(a.Id, a.SubjectId, a.Title, a.Area, a.MaxScore))
            .ToList());

        Grades.Clear();
        Grades.AddRange(_db.Grades.AsNoTracking()
            .Select(g => new GradeItem(g.ActivityId, g.StudentId, g.Score, g.IsSubmitted))
            .ToList());
    }


    public void Refresh()
{
    Reload();
}


    // Teachers

    public void AddTeacher(string name, string email, string specialty)
    {
        _db.Teachers.Add(new AcademicTeacher
        {
            Name = name.Trim(),
            Email = email.Trim(),
            Specialty = specialty.Trim(),
            Active = true
        });

        _db.SaveChanges();
        Reload();
    }

    public void UpdateTeacher(int id, string name, string email, string specialty)
    {
        var teacher = _db.Teachers.Find(id);
        if (teacher is null)
            return;

        teacher.Name = name.Trim();
        teacher.Email = email.Trim();
        teacher.Specialty = specialty.Trim();

        _db.SaveChanges();
        Reload();
    }

    public void DeleteTeacher(int id)
    {
        var teacher = _db.Teachers.Find(id);
        if (teacher is null)
            return;

        _db.Teachers.Remove(teacher);
        _db.SaveChanges();
        Reload();
    }

    // Subjects

    public void AddSubject(string code, string name, int teacherId)
    {
        var teacher = teacherId > 0 ? _db.Teachers.Find(teacherId) : null;

        _db.Subjects.Add(new AcademicSubject
        {
            Code = code.Trim(),
            Name = name.Trim(),
            TeacherId = teacher?.Id,
            HomeworkWeight = 50m,
            ExamWeight = 50m
        });

        _db.SaveChanges();
        Reload();
    }

    public void UpdateSubject(int id, string code, string name, int teacherId)
    {
        var subject = _db.Subjects.Find(id);
        if (subject is null)
            return;

        var teacher = teacherId > 0 ? _db.Teachers.Find(teacherId) : null;

        subject.Code = code.Trim();
        subject.Name = name.Trim();
        subject.TeacherId = teacher?.Id;

        _db.SaveChanges();
        Reload();
    }

    public bool SetSubjectWeights(int subjectId, decimal homeworkWeight, decimal examWeight)
    {
        if (homeworkWeight < 0 || examWeight < 0 ||
            homeworkWeight > 100 || examWeight > 100 ||
            homeworkWeight + examWeight != 100m)
            return false;

        var subject = _db.Subjects.Find(subjectId);
        if (subject is null)
            return false;

        subject.HomeworkWeight = homeworkWeight;
        subject.ExamWeight = examWeight;

        _db.SaveChanges();
        Reload();

        return true;
    }

    public void DeleteSubject(int id)
    {
        var subject = _db.Subjects.Find(id);
        if (subject is null)
            return;

        _db.Subjects.Remove(subject);
        _db.SaveChanges();
        Reload();
    }

    // Students

    public bool IsStudentEmailAvailable(string email, int? excludingStudentId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var normalizedEmail = email.Trim().ToLower();

        return !_db.Students.AsNoTracking().Any(student =>
            student.Id != excludingStudentId &&
            student.Email.ToLower() == normalizedEmail);
    }

    public void AddStudent(string name, string email, string section)
    {
        _db.Students.Add(new AcademicStudent
        {
            Name = name.Trim(),
            Email = email.Trim(),
            Section = section.Trim(),
            Active = true
        });

        _db.SaveChanges();
        Reload();
    }

    public void UpdateStudent(int id, string name, string email, string section)
    {
        var student = _db.Students.Find(id);
        if (student is null)
            return;

        student.Name = name.Trim();
        student.Email = email.Trim();
        student.Section = section.Trim();

        _db.SaveChanges();
        Reload();
    }

    public void DeleteStudent(int id)
    {
        var student = _db.Students.Find(id);
        if (student is null)
            return;

        _db.Students.Remove(student);
        _db.SaveChanges();
        Reload();
    }

    // Enrollments

    public void EnrollStudent(int studentId, int subjectId)
    {
        var alreadyEnrolled = _db.Enrollments.Any(e =>
            e.StudentId == studentId && e.SubjectId == subjectId);

        if (alreadyEnrolled)
            return;

        var studentExists = _db.Students.Any(s => s.Id == studentId);
        var subjectExists = _db.Subjects.Any(s => s.Id == subjectId);

        if (!studentExists || !subjectExists)
            return;

        _db.Enrollments.Add(new AcademicEnrollment
        {
            StudentId = studentId,
            SubjectId = subjectId
        });

        _db.SaveChanges();
        Reload();
    }

    public void RemoveEnrollment(int id)
    {
        var enrollment = _db.Enrollments.Find(id);
        if (enrollment is null)
            return;

        _db.Enrollments.Remove(enrollment);
        _db.SaveChanges();
        Reload();
    }


    // Teacher authorization

    public int? GetTeacherIdForUser(string userId)
    {
        return _db.Teachers
            .Where(t => t.UserId == userId && t.Active)
            .Select(t => (int?)t.Id)
            .FirstOrDefault();
    }

    public List<SubjectItem> GetTeacherSubjects(string userId)
    {
        var teacherId = GetTeacherIdForUser(userId);

        if (teacherId is null)
            return new List<SubjectItem>();

        return Subjects
            .Where(s => s.TeacherId == teacherId)
            .ToList();
    }

    private bool IsSubjectAssignedToTeacher(int subjectId, string userId)
    {
        return _db.Subjects.Any(s =>
            s.Id == subjectId &&
            s.Teacher != null &&
            s.Teacher.UserId == userId &&
            s.Teacher.Active);
    }

    public bool SetSubjectWeightsForTeacher(
        string userId,
        int subjectId,
        decimal homeworkWeight,
        decimal examWeight)
    {
        if (!IsSubjectAssignedToTeacher(subjectId, userId))
            return false;

        return SetSubjectWeights(subjectId, homeworkWeight, examWeight);
    }

    public ActivityItem AddActivityForTeacher(
        string userId,
        int subjectId,
        string title,
        string area,
        decimal maxScore)
    {
        if (!IsSubjectAssignedToTeacher(subjectId, userId))
            throw new UnauthorizedAccessException(
                "You are not assigned to this subject.");

        return AddActivity(subjectId, title, area, maxScore);
    }

    public void SubmitGradeForTeacher(
        string userId,
        int activityId,
        int studentId,
        decimal score)
    {
        var activity = _db.Activities
            .AsNoTracking()
            .FirstOrDefault(a => a.Id == activityId);

        if (activity is null ||
            !IsSubjectAssignedToTeacher(activity.SubjectId, userId))
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to grade this subject.");
        }

        var isEnrolled = _db.Enrollments.Any(e =>
            e.SubjectId == activity.SubjectId &&
            e.StudentId == studentId);

        if (!isEnrolled)
            throw new InvalidOperationException(
                "The student is not enrolled in this subject.");

        SubmitGrade(activityId, studentId, score);
    }



    // Activities and grades

    public ActivityItem AddActivity(int subjectId, string title, string area, decimal maxScore)
    {
        if (!_db.Subjects.Any(s => s.Id == subjectId))
            throw new InvalidOperationException("The selected subject does not exist.");

        if (maxScore <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxScore), "Maximum score must be greater than zero.");

        var activity = new AcademicActivity
        {
            SubjectId = subjectId,
            Title = title.Trim(),
            Area = area.Trim(),
            MaxScore = maxScore
        };

        _db.Activities.Add(activity);
        _db.SaveChanges();
        Reload();

        return Activities.First(a => a.Id == activity.Id);
    }

    public void SubmitGrade(int activityId, int studentId, decimal score)
    {
        var activity = _db.Activities.Find(activityId);
        var studentExists = _db.Students.Any(s => s.Id == studentId);

        if (activity is null || !studentExists)
            return;

        if (score < 0 || score > activity.MaxScore)
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between zero and the activity maximum.");

        var existing = _db.Grades.Find(activityId, studentId);

        if (existing is not null)
        {
            if (existing.IsSubmitted)
                return;

            existing.Score = score;
            existing.IsSubmitted = true;
        }
        else
        {
            _db.Grades.Add(new AcademicGrade
            {
                ActivityId = activityId,
                StudentId = studentId,
                Score = score,
                IsSubmitted = true
            });
        }

        _db.SaveChanges();
        Reload();
    }

    // Calculations

    public decimal? GetStudentSubjectAverage(int studentId, int subjectId)
    {
        var subject = Subjects.FirstOrDefault(s => s.Id == subjectId);
        if (subject is null)
            return null;

        decimal weightedTotal = 0m;
        decimal appliedWeight = 0m;

        ApplyCategoryAverage("Homework", subject.HomeworkWeight);
        ApplyCategoryAverage("Exam", subject.ExamWeight);

        return appliedWeight == 0m
            ? null
            : Math.Round(weightedTotal / appliedWeight, 1);

        void ApplyCategoryAverage(string category, decimal weight)
        {
            if (weight <= 0m)
                return;

            var categoryActivities = Activities
                .Where(a => a.SubjectId == subjectId &&
                    string.Equals(a.Area, category, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(a => a.Id);

            if (categoryActivities.Count == 0)
                return;

            var categoryGrades = Grades
                .Where(g => g.StudentId == studentId &&
                    g.IsSubmitted &&
                    categoryActivities.ContainsKey(g.ActivityId))
                .GroupBy(g => g.ActivityId)
                .Select(group => group.Last())
                .ToList();

            decimal earnedPoints = 0m;
            decimal possiblePoints = 0m;

            foreach (var grade in categoryGrades)
            {
                var activity = categoryActivities[grade.ActivityId];

                if (activity.MaxScore <= 0m)
                    continue;

                earnedPoints += grade.Score;
                possiblePoints += activity.MaxScore;
            }

            if (possiblePoints <= 0m)
                return;

            var categoryAverage = earnedPoints / possiblePoints * 100m;
            weightedTotal += categoryAverage * weight;
            appliedWeight += weight;
        }
    }
}
