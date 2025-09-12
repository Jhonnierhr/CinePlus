using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CinePlus.Models;
using System.Linq;
using System.Threading.Tasks;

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

            ViewBag.Genres = await _context.Genres.ToListAsync();
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.HasPrevious = page > 1;
            ViewBag.HasNext = page < totalPages;

            return View(movies);
        }

        // GET: Movies/Grafica
        public async Task<IActionResult> Grafica()
        {
            // Obtener promedio de calificaciones por película
            var query = await _context.Movies
                .Include(m => m.Ratings)
                .OrderByDescending(m => m.Ratings.Any() ? m.Ratings.Average(r => (double)r.Score) : 0)
                .ToListAsync();

            var model = new GraficaViewModel
            {
                PeliculasNombres = query.Select(m => m.Title).ToList(),
                Promedios = query.Select(m => m.Ratings.Any() ? m.Ratings.Average(r => (double)r.Score) : 0).ToList()
            };

            return View(model);
        }

        // POST: Movies/RateMovie
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RateMovie(int movieId, int score)
        {
            if (!User.Identity.IsAuthenticated)
            {
                TempData["Error"] = "Debes iniciar sesión para calificar.";
                return RedirectToAction("Index");
            }

            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
            {
                TempData["Error"] = "No se pudo identificar el usuario.";
                return RedirectToAction("Index");
            }
            int userId = int.Parse(userIdClaim);

            var movie = await _context.Movies.Include(m => m.Ratings).FirstOrDefaultAsync(m => m.MovieId == movieId);
            if (movie == null)
            {
                TempData["Error"] = "Película no encontrada.";
                return RedirectToAction("Index");
            }

            var existingRating = movie.Ratings.FirstOrDefault(r => r.UserId == userId);
            if (existingRating != null)
            {
                existingRating.Score = score;
            }
            else
            {
                movie.Ratings.Add(new Rating
                {
                    MovieId = movieId,
                    UserId = userId,
                    Score = score,
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "¡Calificación guardada!";
            return RedirectToAction("Index");
        }

        // GET: Movies/Ranking
        public async Task<IActionResult> Ranking()
        {
            // Top 5 películas mejor calificadas (con al menos 1 calificación)
            var topMovies = await _context.Movies
                .Include(m => m.Genre)
                .Include(m => m.Ratings)
                .Where(m => m.Ratings.Any())
                .Select(m => new {
                    Movie = m,
                    AverageRating = m.Ratings.Average(r => (double)r.Score),
                    RatingCount = m.Ratings.Count()
                })
                .OrderByDescending(x => x.AverageRating)
                .ThenByDescending(x => x.RatingCount)
                .Take(5)
                .ToListAsync();

            return View(topMovies);
        }
    }
}
