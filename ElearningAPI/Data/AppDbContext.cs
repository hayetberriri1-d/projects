using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<CourseModule> CourseModules { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<LessonProgress> LessonProgresses { get; set; }
        public DbSet<UserBehavior> UserBehaviors { get; set; }
        public DbSet<LearningPath> LearningPaths { get; set; }
        public DbSet<StudentLearningPath> StudentLearningPaths { get; set; }
        public DbSet<Evaluation> Evaluations { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<QuestionOption> QuestionOptions { get; set; }
        public DbSet<EvaluationResult> EvaluationResults { get; set; }
        public DbSet<StudentAnswer> StudentAnswers { get; set; }
        public DbSet<AppRole> AppRoles { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Purchase> Purchases { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USER
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email).IsUnique();

            // STUDENT <-> USER
            modelBuilder.Entity<Student>()
                .HasOne(s => s.User).WithOne(u => u.Student)
                .HasForeignKey<Student>(s => s.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // TEACHER <-> USER
            modelBuilder.Entity<Teacher>()
                .HasOne(t => t.User).WithOne(u => u.Teacher)
                .HasForeignKey<Teacher>(t => t.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // USER BEHAVIOR
            modelBuilder.Entity<UserBehavior>()
                .HasOne(ub => ub.Student).WithMany(s => s.UserBehaviors)
                .HasForeignKey(ub => ub.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<UserBehavior>()
                .Property(ub => ub.BehaviorType).HasConversion<int>();
            modelBuilder.Entity<UserBehavior>()
                .Property(ub => ub.CreatedAt)
                .HasColumnType("timestamp with time zone")
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            // COURSE -> TEACHER
            modelBuilder.Entity<Course>()
                .HasOne<Teacher>().WithMany()
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            // COURSE MODULE -> COURSE
            modelBuilder.Entity<CourseModule>()
                .HasOne(cm => cm.Course).WithMany()
                .HasForeignKey(cm => cm.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // LESSON -> MODULE
            modelBuilder.Entity<Lesson>()
                .HasOne(l => l.Module).WithMany(cm => cm.Lessons)
                .HasForeignKey(l => l.ModuleId)
                .OnDelete(DeleteBehavior.Cascade);

            // ENROLLMENT
            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Student).WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Course).WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Enrollment>()
                .HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();

            // LESSON PROGRESS
            modelBuilder.Entity<LessonProgress>()
                .HasOne<Student>().WithMany()
                .HasForeignKey(lp => lp.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<LessonProgress>()
                .HasOne(lp => lp.Lesson).WithMany(l => l.Progresses)
                .HasForeignKey(lp => lp.LessonId)
                .OnDelete(DeleteBehavior.Cascade);

            // EVALUATION -> COURSE
            modelBuilder.Entity<Evaluation>()
                .HasOne(ev => ev.Course).WithMany()
                .HasForeignKey(ev => ev.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // QUESTION -> EVALUATION
            modelBuilder.Entity<Question>()
                .HasOne(q => q.Evaluation).WithMany(ev => ev.Questions)
                .HasForeignKey(q => q.EvaluationId)
                .OnDelete(DeleteBehavior.Cascade);

            // QUESTION OPTION -> QUESTION
            modelBuilder.Entity<QuestionOption>()
                .HasOne<Question>().WithMany(q => q.Options)
                .HasForeignKey(o => o.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            // EVALUATION RESULT
            modelBuilder.Entity<EvaluationResult>()
                .HasOne(er => er.Student).WithMany()
                .HasForeignKey(er => er.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<EvaluationResult>()
                .HasOne(er => er.Evaluation).WithMany(ev => ev.Results)
                .HasForeignKey(er => er.EvaluationId)
                .OnDelete(DeleteBehavior.Cascade);

            // STUDENT ANSWER -> QUESTION
            modelBuilder.Entity<StudentAnswer>()
                .HasOne(sa => sa.Question).WithMany()
                .HasForeignKey(sa => sa.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
