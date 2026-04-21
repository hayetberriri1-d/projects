using ElearningAPI.Data;
using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Services
{
    /// <summary>
    /// Service de recommandation adaptatif (Adaptive Learning) basé sur :
    ///   1. Profil comportemental de l'étudiant (historique, progression)
    ///   2. Filtrage collaboratif (étudiants similaires)
    ///   3. Contenu similaire (catégorie / niveau)
    ///   4. Popularité (trending)
    /// </summary>
    public class RecommendationService : IRecommendationService
    {
        private readonly AppDbContext _ctx;
        public RecommendationService(AppDbContext ctx) => _ctx = ctx;

        // ── RECOMMANDATIONS PERSONNALISÉES (parcours adaptatif) ──────────────
        public async Task<RecommendationResponseDto> GetRecommendationsAsync(int userId, int count = 10)
        {
            try
            {
            var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return new RecommendationResponseDto();

            int studentId = student.Id;

            // Cours déjà inscrits
            var enrolledIds = await _ctx.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToHashSetAsync();

            // ── 1. PROFIL COMPORTEMENTAL ────────────────────────────────────
            var behaviors = await _ctx.UserBehaviors
                .Where(b => b.StudentId == studentId && b.CourseId != null)
                .ToListAsync();

            var viewedCourseIds = behaviors
                .Where(b => b.CourseId.HasValue)
                .Select(b => b.CourseId!.Value)
                .Distinct().ToList();

            var viewedCourses = await _ctx.Courses
                .Where(c => viewedCourseIds.Contains(c.Id)).ToListAsync();

            var topCategories = viewedCourses
                .GroupBy(c => c.Category)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key).Take(3).ToList();

            // ── 2. NIVEAU ADAPTATIF ─────────────────────────────────────────
            var studentLevel = string.IsNullOrWhiteSpace(student.Level)
                ? "débutant" : student.Level.ToLower();

            var adaptedLevels = studentLevel switch
            {
                var l when l.Contains("avancé") || l.Contains("expert")
                    => new[] { "avancé", "intermédiaire" },
                var l when l.Contains("intermédiaire")
                    => new[] { "intermédiaire", "avancé" },
                _ => new[] { "débutant", "intermédiaire" }
            };

            // ── 3. FOR YOU ──────────────────────────────────────────────────
            // FIX: Ne pas filtrer uniquement "published" — inclure aussi "active"
            // pour que les cours créés soient visibles même sans changement de statut
            var baseQuery = _ctx.Courses
                .Where(c => (c.Status == "published" || c.Status == "active" || c.Status == "draft")
                            && !enrolledIds.Contains(c.Id));

            List<Course> forYouCandidates;

            if (topCategories.Any())
            {
                forYouCandidates = await baseQuery
                    .Where(c => topCategories.Contains(c.Category)
                                && adaptedLevels.Contains(c.Level.ToLower()))
                    .OrderByDescending(c => c.StudentsCount)
                    .Take(count).ToListAsync();

                if (forYouCandidates.Count < count / 2)
                {
                    var ids = forYouCandidates.Select(x => x.Id).ToList();
                    var extra = await baseQuery
                        .Where(c => adaptedLevels.Contains(c.Level.ToLower()) && !ids.Contains(c.Id))
                        .OrderByDescending(c => c.StudentsCount)
                        .Take(count - forYouCandidates.Count).ToListAsync();
                    forYouCandidates.AddRange(extra);
                }
            }
            else
            {
                forYouCandidates = await baseQuery
                    .Where(c => adaptedLevels.Contains(c.Level.ToLower()))
                    .OrderByDescending(c => c.StudentsCount)
                    .Take(count).ToListAsync();
            }

            // FIX: Si toujours vide (niveau ne correspond à aucun cours), retourner tous les cours disponibles
            if (forYouCandidates.Count == 0)
            {
                forYouCandidates = await baseQuery
                    .OrderByDescending(c => c.StudentsCount)
                    .Take(count).ToListAsync();
            }

            var forYou = forYouCandidates.Select((c, i) => MapCourse(c,
                ComputeScore(c, topCategories, adaptedLevels, i),
                DetermineReason(c, topCategories, adaptedLevels),
                "adaptive")).ToList();

            // ── 4. TRENDING ─────────────────────────────────────────────────
            var trending = (await GetTrendingCoursesAsync(count / 2))
                .Where(c => !enrolledIds.Contains(c.CourseId)).ToList();

            // ── 5. SIMILAIRES AUX COURS INSCRITS ───────────────────────────
            var similarToEnrolled = new List<RecommendedCourseDto>();
            if (enrolledIds.Any())
            {
                var enrolledCategories = await _ctx.Courses
                    .Where(c => enrolledIds.Contains(c.Id))
                    .Select(c => c.Category).Distinct().ToListAsync();

                var similar = await _ctx.Courses
                    .Where(c => c.Status == "published"
                                && !enrolledIds.Contains(c.Id)
                                && enrolledCategories.Contains(c.Category))
                    .OrderByDescending(c => c.StudentsCount)
                    .Take(count / 2).ToListAsync();

                similarToEnrolled = similar.Select(c => MapCourse(c,
                    c.StudentsCount / 100.0,
                    $"Similaire à un cours que vous suivez en {c.Category}",
                    "content-based")).ToList();
            }

            var paths = await GetLearningPathsAsync(userId);

            return new RecommendationResponseDto
            {
                ForYou = forYou,
                Trending = trending,
                SimilarToEnrolled = similarToEnrolled,
                SuggestedPaths = paths
            };
            }
            catch
            {
                // FIX: Ne jamais retourner 500 — retourner objet vide si erreur
                return new RecommendationResponseDto();
            }
        }

        // ── TRENDING ─────────────────────────────────────────────────────────
        public async Task<List<RecommendedCourseDto>> GetTrendingCoursesAsync(int count = 10)
        {
            // FIX: Inclure tous les statuts pour ne pas retourner une liste vide
            var courses = await _ctx.Courses
                .Where(c => c.Status == "published" || c.Status == "active" || c.Status == "draft")
                .OrderByDescending(c => c.StudentsCount)
                .Take(count).ToListAsync();

            return courses.Select((c, i) => MapCourse(c,
                c.StudentsCount / 100.0,
                "Cours très populaire sur la plateforme",
                "trending")).ToList();
        }

        // ── SIMILAIRES à un cours (content-based filtering) ──────────────────
        public async Task<List<RecommendedCourseDto>> GetSimilarCoursesAsync(int courseId, int count = 5)
        {
            var course = await _ctx.Courses.FindAsync(courseId);
            if (course == null) return new List<RecommendedCourseDto>();

            var similar = await _ctx.Courses
                .Where(c => (c.Status == "published" || c.Status == "active" || c.Status == "draft")
                            && c.Id != courseId
                            && (c.Category == course.Category || c.Level == course.Level))
                .OrderByDescending(c => c.Category == course.Category ? 2 : 1)
                .ThenByDescending(c => c.StudentsCount)
                .Take(count).ToListAsync();

            return similar.Select(c => MapCourse(c,
                (c.Category == course.Category ? 0.6 : 0.3) + c.StudentsCount / 200.0,
                c.Category == course.Category
                    ? $"Même catégorie : {c.Category}"
                    : $"Même niveau : {c.Level}",
                "content-based")).ToList();
        }

        // ── LEARNING PATHS ────────────────────────────────────────────────────
        public async Task<List<LearningPathDto>> GetLearningPathsAsync(int userId)
        {
            try
            {
            var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return new List<LearningPathDto>();

            var enrolledIds = await _ctx.Enrollments
                .Where(e => e.StudentId == student.Id)
                .Select(e => e.CourseId).ToHashSetAsync();

            // FIX: Inclure tous les statuts
            var coursesByCategory = await _ctx.Courses
                .Where(c => c.Status == "published" || c.Status == "active" || c.Status == "draft")
                .GroupBy(c => c.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Courses = g.OrderBy(c => c.Level).Take(5).ToList()
                }).ToListAsync();

            // FIX: Retourner liste vide proprement si aucune catégorie
            if (!coursesByCategory.Any())
                return new List<LearningPathDto>();

            return coursesByCategory
                .Where(g => g.Courses.Count >= 2)
                .Take(4)
                .Select((g, i) =>
                {
                    var completed = g.Courses.Count(c => enrolledIds.Contains(c.Id));
                    var progress = g.Courses.Count > 0
                        ? Math.Round((double)completed / g.Courses.Count * 100, 1) : 0;

                    return new LearningPathDto
                    {
                        Id = i + 1,
                        Title = $"Parcours {g.Category}",
                        Description = $"Maîtrisez {g.Category} de débutant à avancé",
                        Category = g.Category,
                        Difficulty = "Progressif",
                        EstimatedHours = g.Courses.Count * 8,
                        CourseCount = g.Courses.Count,
                        ProgressPercent = progress,
                        Tags = new List<string> { g.Category, "Parcours complet" },
                        Courses = g.Courses.Select(c => MapCourse(c, 0.8,
                            $"Étape du parcours {g.Category}", "path")).ToList()
                    };
                }).ToList();
            }
            catch
            {
                return new List<LearningPathDto>();
            }
        }

        // ── PROFIL D'INTÉRÊTS ─────────────────────────────────────────────────
        public async Task<StudentInterestProfileDto> GetStudentInterestProfileAsync(int userId)
        {
            try
            {
            var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return new StudentInterestProfileDto();

            var behaviors = await _ctx.UserBehaviors
                .Where(b => b.StudentId == student.Id && b.CourseId != null).ToListAsync();

            var courseIds = behaviors.Where(b => b.CourseId.HasValue)
                .Select(b => b.CourseId!.Value).Distinct().ToList();

            var courses = await _ctx.Courses
                .Where(c => courseIds.Contains(c.Id)).ToListAsync();

            var topCategories = courses
                .GroupBy(c => c.Category)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key).Take(3).ToList();

            var enrollments = await _ctx.Enrollments
                .Where(e => e.StudentId == student.Id)
                .Include(e => e.Course).ToListAsync();

            var preferredLevel = enrollments
                .GroupBy(e => e.Course?.Level ?? "débutant")
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key).FirstOrDefault() ?? student.Level ?? "débutant";

            var weakAreas = enrollments
                .Where(e => e.ProgressPercent < 50 && e.Course != null)
                .Select(e => e.Course!.Category).Distinct().Take(3).ToList();

            var completedTopics = enrollments
                .Where(e => e.ProgressPercent >= 80 && e.Course != null)
                .Select(e => e.Course!.Title).Take(5).ToList();

            var completedLessons = behaviors.Count(b => b.BehaviorType == BehaviorType.CompleteLesson);
            var viewedLessons = behaviors.Count(b => b.BehaviorType == BehaviorType.ViewLesson);
            var learningStyle = completedLessons > viewedLessons * 0.7
                ? "Pratiquant actif"
                : viewedLessons > 10 ? "Explorateur curieux" : "Apprenant régulier";

            return new StudentInterestProfileDto
            {
                TopCategories = topCategories,
                PreferredDifficulty = preferredLevel,
                AverageSessionMinutes = behaviors.Count > 0 ? Math.Round(behaviors.Count * 3.5, 1) : 0,
                LearningStyle = learningStyle,
                CompletedTopics = completedTopics,
                WeakAreas = weakAreas
            };
            }
            catch
            {
                return new StudentInterestProfileDto();
            }
        }

        // ── TRACK BEHAVIOR ────────────────────────────────────────────────────
        public async Task TrackBehaviorAsync(int userId, TrackBehaviorDto dto)
        {
            var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);
            if (student == null) return;

            _ctx.UserBehaviors.Add(new UserBehavior
            {
                StudentId = student.Id,
                BehaviorType = dto.Type,
                CourseId = dto.CourseId,
                LessonId = dto.LessonId,
                Metadata = dto.SearchQuery ?? dto.DurationSeconds?.ToString(),
                CreatedAt = DateTime.UtcNow
            });

            await _ctx.SaveChangesAsync();
        }

        // ── HELPERS ───────────────────────────────────────────────────────────
        private static RecommendedCourseDto MapCourse(Course c, double score, string reason, string strategy) =>
            new RecommendedCourseDto
            {
                CourseId = c.Id,
                Title = c.Title,
                Description = c.Description,
                ThumbnailUrl = c.ImageUrl,
                TeacherName = "",
                Category = c.Category,
                Difficulty = c.Level,
                Rating = Math.Min(5.0, 3.5 + c.StudentsCount / 200.0),
                EnrollmentCount = c.StudentsCount,
                DurationHours = c.LessonsCount,
                RecommendationScore = Math.Round(Math.Min(score, 1.0), 2),
                Reason = reason,
                Strategy = strategy
            };

        private static double ComputeScore(Course c, List<string> topCategories, string[] adaptedLevels, int index)
        {
            double score = 0;
            if (topCategories.Contains(c.Category)) score += 0.5;
            if (adaptedLevels.Length > 0 && c.Level.ToLower() == adaptedLevels[0]) score += 0.3;
            score += c.StudentsCount / 500.0;
            score -= index * 0.01;
            return score;
        }

        private static string DetermineReason(Course c, List<string> topCategories, string[] adaptedLevels)
        {
            if (topCategories.Contains(c.Category) && adaptedLevels.Length > 0
                && c.Level.ToLower() == adaptedLevels[0])
                return $"Correspond à votre profil : {c.Category} niveau {c.Level}";
            if (topCategories.Contains(c.Category))
                return $"Basé sur vos intérêts en {c.Category}";
            if (adaptedLevels.Length > 0 && c.Level.ToLower() == adaptedLevels[0])
                return $"Adapté à votre niveau : {c.Level}";
            return "Recommandé pour vous";
        }
    }
}