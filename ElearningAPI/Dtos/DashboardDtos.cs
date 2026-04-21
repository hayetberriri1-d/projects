namespace ElearningAPI.Dtos
{
    public class AdminDashboardDto
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalCourses { get; set; }
        public int ActiveCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public int TotalEvaluations { get; set; }
        public double AverageCompletionRate { get; set; }
        public double AverageScore { get; set; }
        public List<MonthlyStatDto> EnrollmentTrend { get; set; } = new();
        public List<TopCourseDto> TopCourses { get; set; } = new();
        public List<ActivityLogDto> RecentActivities { get; set; } = new();
    }
 
    public class StudentDashboardDto
    {
        public int EnrolledCourses { get; set; }
        public int CompletedCourses { get; set; }
        public int InProgressCourses { get; set; }
        public int TotalQuizzesAttempted { get; set; }
        public double AverageQuizScore { get; set; }
        public int TotalLessonsCompleted { get; set; }
        public int TotalStudyMinutes { get; set; }
        public int CurrentStreak { get; set; }
        public List<CourseProgressSummaryDto> CourseProgresses { get; set; } = new();
        public List<UpcomingDeadlineDto> UpcomingDeadlines { get; set; } = new();
        public List<ActivityLogDto> RecentActivities { get; set; } = new();
    }
 
    public class TeacherDashboardDto
    {
        public int TotalCourses { get; set; }
        public int PublishedCourses { get; set; }
        public int TotalStudents { get; set; }
        public int ActiveStudents { get; set; }
        public int TotalEvaluations { get; set; }
        public int PendingReviews { get; set; }
        public double AverageStudentScore { get; set; }
        public List<CourseEnrollmentStatDto> CourseStats { get; set; } = new();
        public List<ActivityLogDto> RecentActivities { get; set; } = new();
    }
 
    public class MonthlyStatDto
    {
        public string Month { get; set; } = string.Empty;
        public int Year { get; set; }
        public double Value { get; set; }
    }
 
    public class TopCourseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int EnrollmentCount { get; set; }
        public double CompletionRate { get; set; }
        public double AverageRating { get; set; }
    }
 
    public class CourseProgressSummaryDto
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public double ProgressPercent { get; set; }
        public DateTime? LastAccessedAt { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
    }
 
    public class UpcomingDeadlineDto
    {
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
    }
 
    public class CourseEnrollmentStatDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int TotalEnrollments { get; set; }
        public int ActiveStudents { get; set; }
        public double AverageProgress { get; set; }
        public double AverageScore { get; set; }
    }
}