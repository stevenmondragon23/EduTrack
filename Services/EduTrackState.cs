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

    private int _nextTeacherId = 1;
    private int _nextSubjectId = 1;
    private int _nextStudentId = 1;
    private int _nextEnrollmentId = 1;
    private int _nextActivityId = 1;

    public List<TeacherItem> Teachers { get; } = new();
    public List<SubjectItem> Subjects { get; } = new();
    public List<StudentItem> Students { get; } = new();
    public List<EnrollmentItem> Enrollments { get; } = new();
    public List<ActivityItem> Activities { get; } = new();
    public List<GradeItem> Grades { get; } = new();

    public EduTrackState()
    {
        SeedDemoData();
    }

    private void SeedDemoData()
    {
        AddTeacher("Jane Doe", "jane@edutrack.edu", "Mathematics");
        AddSubject("MATH101", "Mathematics", 1);

        AddStudent("Alex Rivera", "alex@edutrack.edu", "Section A");
        AddStudent("Sam Taylor", "sam@edutrack.edu", "Section A");

        EnrollStudent(1, 1);
        EnrollStudent(2, 1);
    }

    // --- Teachers ---
    public void AddTeacher(string name, string email, string specialty)
    {
        Teachers.Add(new TeacherItem(_nextTeacherId++, name, email, specialty, true));
    }

    public void UpdateTeacher(int id, string name, string email, string specialty)
    {
        var idx = Teachers.FindIndex(t => t.Id == id);
        if (idx != -1)
            Teachers[idx] = Teachers[idx] with { Name = name, Email = email, Specialty = specialty };
    }

    public void DeleteTeacher(int id)
    {
        Teachers.RemoveAll(t => t.Id == id);
    }

    // --- Subjects ---
    public void AddSubject(string code, string name, int teacherId)
    {
        var teacher = Teachers.FirstOrDefault(t => t.Id == teacherId);
        var teacherLabel = teacher?.Name ?? "Unassigned";
        Subjects.Add(new SubjectItem(_nextSubjectId++, code, name, teacherId, teacherLabel));
    }

    public void UpdateSubject(int id, string code, string name, int teacherId)
    {
        var idx = Subjects.FindIndex(s => s.Id == id);
        if (idx == -1)
            return;

        var teacher = Teachers.FirstOrDefault(t => t.Id == teacherId);
        Subjects[idx] = Subjects[idx] with
        {
            Code = code,
            Name = name,
            TeacherId = teacherId,
            TeacherName = teacher?.Name ?? "Unassigned"
        };
    }

    public bool SetSubjectWeights(int subjectId, decimal homeworkWeight, decimal examWeight)
    {
        if (homeworkWeight < 0 || examWeight < 0 ||
            homeworkWeight > 100 || examWeight > 100 ||
            homeworkWeight + examWeight != 100m)
            return false;

        var index = Subjects.FindIndex(s => s.Id == subjectId);
        if (index < 0)
            return false;

        Subjects[index] = Subjects[index] with
        {
            HomeworkWeight = homeworkWeight,
            ExamWeight = examWeight
        };

        return true;
    }

    public void DeleteSubject(int id)
    {
        Subjects.RemoveAll(s => s.Id == id);
    }

    // --- Students ---
    public bool IsStudentEmailAvailable(string email, int? excludingStudentId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        return !Students.Any(student =>
            student.Id != excludingStudentId &&
            string.Equals(student.Email.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public void AddStudent(string name, string email, string section)
    {
        Students.Add(new StudentItem(_nextStudentId++, name, email, section, true));
    }

    public void UpdateStudent(int id, string name, string email, string section)
    {
        var idx = Students.FindIndex(s => s.Id == id);
        if (idx != -1)
            Students[idx] = Students[idx] with { Name = name, Email = email, Section = section };
    }

    public void DeleteStudent(int id)
    {
        Students.RemoveAll(s => s.Id == id);

    }

    // --- Enrollments ---
    public void EnrollStudent(int studentId, int subjectId)
    {
        if (Enrollments.Any(e => e.StudentId == studentId && e.SubjectId == subjectId))
            return;

        var student = Students.FirstOrDefault(s => s.Id == studentId);
        var subject = Subjects.FirstOrDefault(s => s.Id == subjectId);
        if (student is null || subject is null)
            return;

        Enrollments.Add(new EnrollmentItem(_nextEnrollmentId++, studentId, student.Name, subjectId, subject.Name));
    }

    public void RemoveEnrollment(int id)
    {
        Enrollments.RemoveAll(e => e.Id == id);
    }

    // --- Activities & Grades ---
    public ActivityItem AddActivity(int subjectId, string title, string area, decimal maxScore)
    {
        var activity = new ActivityItem(_nextActivityId++, subjectId, title, area, maxScore);
        Activities.Add(activity);
        return activity;
    }

    public void SubmitGrade(int activityId, int studentId, decimal score)
    {
        var existingIndex = Grades.FindIndex(g =>
            g.ActivityId == activityId && g.StudentId == studentId);

        if (existingIndex >= 0)
        {
            if (Grades[existingIndex].IsSubmitted)
                return;

            Grades[existingIndex] = new GradeItem(activityId, studentId, score, true);
            return;
        }

        Grades.Add(new GradeItem(activityId, studentId, score, true));
    }

    // --- Calculations ---
    // Returns null when no category has any submitted grades.
    // Within each category, grades are aggregated by earned points / possible points.
    // Category weights are then applied and renormalized across categories that have grades.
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

            if (categoryGrades.Count == 0)
                return;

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
