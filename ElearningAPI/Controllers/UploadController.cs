using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/upload")]
    [Authorize(Roles = "teacher,admin")]
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedVideoTypes =
        {
            "video/mp4",
            "video/webm",
            "video/ogg",
            "video/avi",
            "video/quicktime"
        };

        private static readonly string[] AllowedPdfTypes =
        {
            "application/pdf"
        };

        private static readonly string[] AllowedImageTypes =
        {
            "image/jpeg",
            "image/png",
            "image/jpg",
            "image/webp"
        };

        private const long MaxVideoSize = 500 * 1024 * 1024; // 500 MB
        private const long MaxPdfSize   = 50 * 1024 * 1024;  // 50 MB
        private const long MaxImageSize = 5 * 1024 * 1024;   // 5 MB

        public UploadController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpPost("video")]
        public async Task<IActionResult> UploadVideo(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Aucun fichier fourni." });

            if (!AllowedVideoTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Format vidéo non supporté. Utilisez mp4, webm, avi ou mov." });

            if (file.Length > MaxVideoSize)
                return BadRequest(new { message = "La vidéo ne doit pas dépasser 500 MB." });

            var result = await SaveFile(file, "videos");
            return Ok(result);
        }

        [HttpPost("pdf")]
        public async Task<IActionResult> UploadPdf(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Aucun fichier fourni." });

            if (!AllowedPdfTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Seuls les fichiers PDF sont acceptés." });

            if (file.Length > MaxPdfSize)
                return BadRequest(new { message = "Le PDF ne doit pas dépasser 50 MB." });

            var result = await SaveFile(file, "pdfs");
            return Ok(result);
        }

        [HttpPost("image")]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Aucun fichier fourni." });

            if (!AllowedImageTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Seules les images JPG, PNG ou WEBP sont acceptées." });

            if (file.Length > MaxImageSize)
                return BadRequest(new { message = "L'image ne doit pas dépasser 5 MB." });

            var result = await SaveFile(file, "images");
            return Ok(result);
        }

        [HttpDelete]
        public IActionResult DeleteFile([FromQuery] string fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl))
                return BadRequest(new { message = "URL du fichier manquante." });

            try
            {
                var baseUrl = GetBaseUrl();

                if (!fileUrl.StartsWith(baseUrl))
                    return BadRequest(new { message = "URL invalide." });

                var relativePath = fileUrl.Substring(baseUrl.Length).TrimStart('/');
                var fullPath = Path.Combine(_env.WebRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (!System.IO.File.Exists(fullPath))
                    return NotFound(new { message = "Fichier introuvable." });

                var uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");
                if (!fullPath.StartsWith(uploadsRoot))
                    return Forbid();

                System.IO.File.Delete(fullPath);
                return Ok(new { message = "Fichier supprimé." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Erreur lors de la suppression.",
                    detail = ex.Message
                });
            }
        }

        private async Task<object> SaveFile(IFormFile file, string subfolder)
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", subfolder);
            Directory.CreateDirectory(uploadsFolder);

            var extension = Path.GetExtension(file.FileName).ToLower();
            var uniqueName = $"{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadsFolder, uniqueName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var fileUrl = $"{GetBaseUrl()}/uploads/{subfolder}/{uniqueName}";

            return new
            {
                url = fileUrl,
                fileName = uniqueName,
                originalName = file.FileName,
                size = file.Length,
                contentType = file.ContentType
            };
        }

        private string GetBaseUrl()
        {
            var request = HttpContext.Request;
            return $"{request.Scheme}://{request.Host}";
        }
    }
}