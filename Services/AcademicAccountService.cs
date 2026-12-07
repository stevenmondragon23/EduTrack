
using EduTrack.Data;
using EduTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduTrack.Services;

public class AcademicAccountService
{
    private readonly EduTrackDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AcademicAccountService(
        EduTrackDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IdentityResult> CreateStudentAsync(
        string name,
        string email,
        string section,
        string password)
    {
        email = email.Trim();

        if (await AcademicEmailExistsAsync(email))
            return DuplicateEmailError();

        return await CreateAcademicAccountAsync(
            name, email, password, "Student",
            async user =>
            {
                _db.Students.Add(new AcademicStudent
                {
                    Name = name.Trim(),
                    Email = email,
                    Section = section.Trim(),
                    Active = true,
                    UserId = user.Id
                });

                await _db.SaveChangesAsync();
            });
    }

    public async Task<IdentityResult> CreateTeacherAsync(
        string name,
        string email,
        string specialty,
        string password)
    {
        email = email.Trim();

        if (await AcademicEmailExistsAsync(email))
            return DuplicateEmailError();

        return await CreateAcademicAccountAsync(
            name, email, password, "Teacher",
            async user =>
            {
                _db.Teachers.Add(new AcademicTeacher
                {
                    Name = name.Trim(),
                    Email = email,
                    Specialty = specialty.Trim(),
                    Active = true,
                    UserId = user.Id
                });

                await _db.SaveChangesAsync();
            });
    }

public async Task<IdentityResult> DeleteStudentAsync(int studentId)
{
    var student = await _db.Students
        .FirstOrDefaultAsync(s => s.Id == studentId);

    if (student is null)
        return NotFoundError("Student");

    await using var transaction =
        await _db.Database.BeginTransactionAsync();

    if (!string.IsNullOrWhiteSpace(student.UserId))
    {
        var user = await _userManager.FindByIdAsync(student.UserId);

        if (user is not null)
        {
            var result = await _userManager.DeleteAsync(user);

            if (!result.Succeeded)
                return result;
        }
    }

    // Enrollments and grades are cascade-deleted.
    // Subjects and activities remain.
    _db.Students.Remove(student);

    await _db.SaveChangesAsync();
    await transaction.CommitAsync();

    return IdentityResult.Success;
}

public async Task<IdentityResult> DeleteTeacherAsync(int teacherId)
{
    var teacher = await _db.Teachers
        .FirstOrDefaultAsync(t => t.Id == teacherId);

    if (teacher is null)
        return NotFoundError("Teacher");

    await using var transaction =
        await _db.Database.BeginTransactionAsync();

    if (!string.IsNullOrWhiteSpace(teacher.UserId))
    {
        var user = await _userManager.FindByIdAsync(teacher.UserId);

        if (user is not null)
        {
            var result = await _userManager.DeleteAsync(user);

            if (!result.Succeeded)
                return result;
        }
    }

    // Subject.TeacherId uses SetNull.
    // Subjects, activities and grades remain.
    _db.Teachers.Remove(teacher);

    await _db.SaveChangesAsync();
    await transaction.CommitAsync();

    return IdentityResult.Success;
}



    private async Task<IdentityResult> CreateAcademicAccountAsync(
        string name,
        string email,
        string password,
        string role,
        Func<ApplicationUser, Task> createAcademicRecord)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = name.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, password);

        if (!createResult.Succeeded)
            return createResult;

        var roleResult = await _userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
            return roleResult;

        await createAcademicRecord(user);

        await transaction.CommitAsync();

        return IdentityResult.Success;
    }

    private async Task<bool> AcademicEmailExistsAsync(string email)
    {
        var normalizedEmail = email.ToUpperInvariant();

        return await _db.Students.AnyAsync(s =>
                   s.Email.ToUpper() == normalizedEmail)
            || await _db.Teachers.AnyAsync(t =>
                   t.Email.ToUpper() == normalizedEmail)
            || await _userManager.FindByEmailAsync(email) is not null;
    }

    private static IdentityResult DuplicateEmailError()
    {
        return IdentityResult.Failed(new IdentityError
        {
            Code = "DuplicateAcademicEmail",
            Description = "This email is already registered in EduTrack."
        });
    }

        private static IdentityResult NotFoundError(string recordType)
    {
        return IdentityResult.Failed(new IdentityError
        {
            Code = $"{recordType}NotFound",
            Description = $"The selected {recordType.ToLowerInvariant()} could not be found."
        });
    }
}
