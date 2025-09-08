using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CinePlus.Models;
using Microsoft.AspNetCore.Authorization;

namespace CinePlus.Controllers
{
    public class MoviesController : Controller
    {
        private readonly CinePlusContext _context;
        
        public MoviesController(CinePlusContext context)
        {
            _context = context;
        }

        // GET: Movies
        public async Task<IActionResult> Index(int page = 1, string? searchTitle = null, int? genreId = null)
        {
            const int pageSize = 8;
            
            // Consulta base con Entity Framework
            var query = _context.Movies.Include(m => m.Genre).AsQueryable();
            
            // Filtro por título
            if (!string.IsNullOrEmpty(searchTitle))
            {
                query = query.Where(m => m.Title.Contains(searchTitle));
                ViewBag.SearchTitle = searchTitle;
            }
            
            // Filtro por género
            if (genreId.HasValue && genreId.Value > 0)
            {
                query = query.Where(m => m.GenreId == genreId.Value);
                ViewBag.SelectedGenreId = genreId.Value;
            }
            
            // Contar total para paginación
            var totalMovies = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalMovies / (double)pageSize);
            
            // Obtener películas de la página actual con sus ratings
            var movies = await query
                .Include(m => m.Ratings)
                .OrderBy(m => m.Title)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            
            // Pasar datos a la vista
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.HasPrevious = page > 1;
            ViewBag.HasNext = page < totalPages;
            ViewBag.Genres = await _context.Genres.ToListAsync();
            
            return View(movies);
        }

        // GET: Movies/Ranking (solo usuarios autenticados)
        [Authorize]
        public async Task<IActionResult> Ranking()
        {
            // Obtener top 5 películas con mejor promedio usando Entity Framework
            var topMovies = await _context.Movies
                .Include(m => m.Genre)
                .Include(m => m.Ratings)
                .Where(m => m.Ratings.Any()) // Solo películas con calificaciones
                .Select(m => new
                {
                    Movie = m,
                    AverageRating = m.Ratings.Average(r => r.Score),
                    RatingCount = m.Ratings.Count()
                })
                .OrderByDescending(x => x.AverageRating)
                .Take(5)
                .ToListAsync();

            return View(topMovies);
        }

        // POST: Movies/RateMovie
        [HttpPost]
        public async Task<IActionResult> RateMovie(int movieId, decimal score)
        {
            // Debug
            TempData["Success"] = $"Recibido: MovieId={movieId}, Score={score}";
            
            // Validar calificación
            if (score < 1 || score > 5)
            {
                TempData["Error"] = "La calificación debe estar entre 1 y 5";
                return RedirectToAction("Index");
            }

            // Obtener userId si está autenticado, sino null para usuarios anónimos
            int? userId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst("UserId")?.Value;
                if (!string.IsNullOrEmpty(userIdClaim))
                {
                    userId = int.Parse(userIdClaim);
                }
            }

            // Verificar si ya existe calificación del usuario
            var existingRating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.MovieId == movieId && r.UserId == userId);

            if (existingRating != null)
            {
                // Actualizar calificación existente
                existingRating.Score = score;
                existingRating.CreatedAt = DateTime.Now;
            }
            else
            {
                // Crear nueva calificación
                var rating = new Rating
                {
                    MovieId = movieId,
                    UserId = userId,
                    Score = score,
                    CreatedAt = DateTime.Now
                };
                _context.Ratings.Add(rating);
            }

            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Calificación guardada correctamente";
            return RedirectToAction("Index");
        }
    }
}