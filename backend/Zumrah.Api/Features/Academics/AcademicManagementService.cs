
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Zumrah.Api.Data;
using Zumrah.Api.Models;
using Zumrah.Api.Models.Enums;
using Zumrah.Api.Features.Academics.DTOs;

namespace Zumrah.Api.Features.Academics;

public class AcademicManagementService
{
    private readonly ZumrahDbContext _db;

    public AcademicManagementService(ZumrahDbContext db)
    {
        _db = db;
    }

    public async Task<CreateCollegeResponse?> CreateCollegeAsync(
        string collegeName,
        Guid adminId)
    {
        collegeName = collegeName.Trim();

        if (string.IsNullOrWhiteSpace(collegeName) ||
            collegeName.Length > 200)
        {
            throw new ArgumentException("Invalid college name.");
        }

        bool exists = await _db.Colleges
            .AnyAsync(c => c.CollegeName == collegeName);

        if (exists)
        {
            return null;
        }

        var college = new College
        {
            UniversityId = _db.UniversityScope!.Value,
            CollegeId = Guid.NewGuid(),
            CollegeName = collegeName,
            CreatedByAdminId = adminId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Colleges.Add(college);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(college).State = EntityState.Detached;
            return null;
        }

        return new CreateCollegeResponse
        {
            CollegeId = college.CollegeId,
            CollegeName = college.CollegeName,
            CreatedAt = college.CreatedAt
        };
    }

    public async Task<(College? College, bool Duplicate)> UpdateCollegeAsync(
        Guid collegeId,
        string collegeName,
        Guid adminId)
    {
        collegeName = collegeName.Trim();

        if (string.IsNullOrWhiteSpace(collegeName) ||
            collegeName.Length > 200)
        {
            throw new ArgumentException("Invalid college name.");
        }

        var college = await _db.Colleges
            .FirstOrDefaultAsync(c => c.CollegeId == collegeId);

        if (college is null)
        {
            return (null, false);
        }

        bool exists = await _db.Colleges
            .AnyAsync(c =>
                c.CollegeId != collegeId &&
                c.CollegeName == collegeName);

        if (exists)
        {
            return (null, true);
        }

        college.CollegeName = collegeName;
        college.UpdatedByAdminId = adminId;
        college.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(college).State = EntityState.Detached;
            return (null, true);
        }

        return (college, false);
    }

    public async Task<(CreateMajorResponse? Major, bool CollegeNotFound, bool Duplicate)> CreateMajorAsync(
        Guid collegeId,
        string majorName,
        Guid adminId)
    {
        majorName = majorName.Trim();

        if (string.IsNullOrWhiteSpace(majorName) ||
            majorName.Length > 200)
        {
            throw new ArgumentException("Invalid major name.");
        }

        bool collegeExists = await _db.Colleges
            .AnyAsync(c => c.CollegeId == collegeId);

        if (!collegeExists)
        {
            return (null, true, false);
        }

        bool majorExists = await _db.Majors
            .AnyAsync(m =>
                m.CollegeId == collegeId &&
                m.MajorName == majorName);

        if (majorExists)
        {
            return (null, false, true);
        }

        var majorId = Guid.NewGuid();
        var chatRoomId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        var major = new Major
        {
            UniversityId = _db.UniversityScope!.Value,
            MajorId = majorId,
            CollegeId = collegeId,
            MajorName = majorName,
            CreatedByAdminId = adminId,
            CreatedAt = createdAt
        };

        var chatRoom = new ChatRoom
        {
            UniversityId = _db.UniversityScope!.Value,
            ChatRoomId = chatRoomId,
            RoomType = RoomType.MAJOR,
            MajorId = majorId,
            CourseId = null,
            IsActive = true,
            CreatedAt = createdAt
        };

        _db.Majors.Add(major);
        _db.ChatRooms.Add(chatRoom);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(major).State = EntityState.Detached;
            _db.Entry(chatRoom).State = EntityState.Detached;

            return (null, false, true);
        }

        return (new CreateMajorResponse
        {
            MajorId = majorId,
            CollegeId = collegeId,
            MajorName = majorName,
            ChatRoomId = chatRoomId,
            CreatedAt = createdAt
        }, false, false);
    }

    public async Task<(Major? Major, bool Duplicate)> UpdateMajorAsync(
        Guid majorId,
        string majorName,
        Guid adminId)
    {
        majorName = majorName.Trim();

        if (string.IsNullOrWhiteSpace(majorName) ||
            majorName.Length > 200)
        {
            throw new ArgumentException("Invalid major name.");
        }

        var major = await _db.Majors
            .FirstOrDefaultAsync(m => m.MajorId == majorId);

        if (major is null)
        {
            return (null, false);
        }

        bool exists = await _db.Majors
            .AnyAsync(m =>
                m.MajorId != majorId &&
                m.CollegeId == major.CollegeId &&
                m.MajorName == majorName);

        if (exists)
        {
            return (null, true);
        }

        major.MajorName = majorName;
        major.UpdatedByAdminId = adminId;
        major.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(major).State = EntityState.Detached;
            return (null, true);
        }

        return (major, false);
    }
    public async Task<GetAdminCoursesResponse> GetCoursesAsync()
    {
        var courses = await _db.Courses
            .AsNoTracking()
            .OrderBy(c => c.CourseCode)
            .Select(c => new AdminCourseItemResponse
            {
                CourseId = c.CourseId,
                CourseCode = c.CourseCode,
                CourseName = c.CourseName
            })
            .ToListAsync();

        return new GetAdminCoursesResponse
        {
            Courses = courses
        };
    }
    public async Task<CreateCourseResponse?> CreateCourseAsync(
    string courseCode,
    string courseName,
    Guid adminId)
    {
        courseCode = courseCode.Trim();
        courseName = courseName.Trim();

        if (string.IsNullOrWhiteSpace(courseCode) ||
            courseCode.Length > 30 ||
            string.IsNullOrWhiteSpace(courseName) ||
            courseName.Length > 200)
        {
            throw new ArgumentException("Invalid course data.");
        }

        bool exists = await _db.Courses
            .AnyAsync(c => c.CourseCode == courseCode);

        if (exists)
        {
            return null;
        }

        var courseId = Guid.NewGuid();
        var chatRoomId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        var course = new Course
        {
            UniversityId = _db.UniversityScope!.Value,
            CourseId = courseId,
            CourseCode = courseCode,
            CourseName = courseName,
            CreatedByAdminId = adminId,
            CreatedAt = createdAt
        };

        var chatRoom = new ChatRoom
        {
            UniversityId = _db.UniversityScope!.Value,
            ChatRoomId = chatRoomId,
            RoomType = RoomType.COURSE,
            CourseId = courseId,
            MajorId = null,
            IsActive = true,
            CreatedAt = createdAt
        };

        _db.Courses.Add(course);
        _db.ChatRooms.Add(chatRoom);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(course).State = EntityState.Detached;
            _db.Entry(chatRoom).State = EntityState.Detached;

            return null;
        }

        return new CreateCourseResponse
        {
            CourseId = courseId,
            CourseCode = courseCode,
            CourseName = courseName,
            ChatRoomId = chatRoomId,
            CreatedAt = createdAt
        };
    }

    public async Task<(Course? Course, bool Duplicate)> UpdateCourseAsync(
        Guid courseId,
        string courseCode,
        string courseName,
        Guid adminId)
    {
        courseCode = courseCode.Trim();
        courseName = courseName.Trim();

        if (string.IsNullOrWhiteSpace(courseCode) ||
            courseCode.Length > 30 ||
            string.IsNullOrWhiteSpace(courseName) ||
            courseName.Length > 200)
        {
            throw new ArgumentException("Invalid course data.");
        }

        var course = await _db.Courses
            .FirstOrDefaultAsync(c => c.CourseId == courseId);

        if (course is null)
        {
            return (null, false);
        }

        bool exists = await _db.Courses
            .AnyAsync(c =>
                c.CourseId != courseId &&
                c.CourseCode == courseCode);

        if (exists)
        {
            return (null, true);
        }

        course.CourseCode = courseCode;
        course.CourseName = courseName;
        course.UpdatedByAdminId = adminId;
        course.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(course).State = EntityState.Detached;
            return (null, true);
        }

        return (course, false);
    }


    public async Task<GetMajorCoursesResponse?> GetMajorCoursesAsync(Guid majorId)
    {
        bool majorExists = await _db.Majors
            .AnyAsync(m => m.MajorId == majorId);

        if (!majorExists)
        {
            return null;
        }

        var courses = await _db.MajorCourses
            .AsNoTracking()
            .Where(mc => mc.MajorId == majorId)
            .OrderBy(mc => mc.Course.CourseCode)
            .Select(mc => new AdminCourseItemResponse
            {
                CourseId = mc.Course.CourseId,
                CourseCode = mc.Course.CourseCode,
                CourseName = mc.Course.CourseName
            })
            .ToListAsync();

        return new GetMajorCoursesResponse
        {
            MajorId = majorId,
            Courses = courses
        };
    }

    public async Task<(
        AssignCourseToMajorResponse? Assignment,
        bool MajorNotFound,
        bool CourseNotFound,
        bool Duplicate)> AssignCourseToMajorAsync(
            Guid majorId,
            Guid courseId,
            Guid adminId)
    {
        bool majorExists = await _db.Majors
            .AnyAsync(m => m.MajorId == majorId);

        if (!majorExists)
        {
            return (null, true, false, false);
        }

        bool courseExists = await _db.Courses
            .AnyAsync(c => c.CourseId == courseId);

        if (!courseExists)
        {
            return (null, false, true, false);
        }

        bool assignmentExists = await _db.MajorCourses
            .AnyAsync(mc =>
                mc.MajorId == majorId &&
                mc.CourseId == courseId);

        if (assignmentExists)
        {
            return (null, false, false, true);
        }

        var assignment = new MajorCourse
        {
            UniversityId = _db.UniversityScope!.Value,
            MajorCourseId = Guid.NewGuid(),
            MajorId = majorId,
            CourseId = courseId,
            AddedByAdminId = adminId,
            AddedAt = DateTime.UtcNow
        };

        _db.MajorCourses.Add(assignment);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _db.Entry(assignment).State = EntityState.Detached;
            return (null, false, false, true);
        }

        return (new AssignCourseToMajorResponse
        {
            MajorCourseId = assignment.MajorCourseId,
            MajorId = assignment.MajorId,
            CourseId = assignment.CourseId,
            AddedAt = assignment.AddedAt
        }, false, false, false);
    }


    public async Task<(
    bool MajorNotFound,
    bool CourseNotFound,
    bool AssignmentNotFound)> UnassignCourseFromMajorAsync(
        Guid majorId,
        Guid courseId)
    {
        bool majorExists = await _db.Majors
            .AnyAsync(m => m.MajorId == majorId);

        if (!majorExists)
        {
            return (true, false, false);
        }

        bool courseExists = await _db.Courses
            .AnyAsync(c => c.CourseId == courseId);

        if (!courseExists)
        {
            return (false, true, false);
        }

        var assignment = await _db.MajorCourses
            .FirstOrDefaultAsync(mc =>
                mc.MajorId == majorId &&
                mc.CourseId == courseId);

        if (assignment is null)
        {
            return (false, false, true);
        }

        _db.MajorCourses.Remove(assignment);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.Entry(assignment).State = EntityState.Detached;

            return (false, false, true);
        }

        return (false, false, false);
    }


}
