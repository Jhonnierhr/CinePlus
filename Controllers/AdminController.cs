using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CinePlus.Models;
using Microsoft.AspNetCore.Authorization;

namespace CinePlus.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        private readonly CinePlusContext _context;
        
        public AdminController(CinePlusContext context)
        {
            _context = context;
        }

        // Verificar si el usuario es administrador
        private async Task<bool> IsAdmin()
        {
            if (User.Identity?.IsAuthenticated != true) return false;
            
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return false;
            
            var userId = int.Parse(userIdClaim);
            return await _context.Administrators.AnyAsync(a => a.UserId == userId);
        }

        // GET: Admin
        public async Task<IActionResult> Index()
        {
            if (!await IsAdmin())
            {
                return RedirectToAction("Index", "Movies");
            }

            // Estadísticas del dashboard
            ViewBag.TotalMovies = await _context.Movies.CountAsync();
            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalGenres = await _context.Genres.CountAsync();
            ViewBag.TotalRatings = await _context.Ratings.CountAsync();
            
            return View();
        }

        #region CRUD PELÍCULAS
        
        // GET: Admin/Movies
        public async Task<IActionResult> Movies(int page = 1)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");
            
            const int pageSize = 10;
            
            var movies = await _context.Movies
                .Include(m => m.Genre)
                .OrderBy(m => m.Title)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalMovies = await _context.Movies.CountAsync();
            var totalPages = (int)Math.Ceiling(totalMovies / (double)pageSize);
            
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.HasPrevious = page > 1;
            ViewBag.HasNext = page < totalPages;
            
            return View(movies);
        }

        // GET: Admin/CreateMovie
        public async Task<IActionResult> CreateMovie()
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");
            
            ViewBag.Genres = await _context.Genres.ToListAsync();
            return View();
        }

        // POST: Admin/CreateMovie
        [HttpPost]
        public async Task<IActionResult> CreateMovie(Movie movie)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            // Remover validación del Genre (objeto completo) porque solo necesitamos GenreId
            ModelState.Remove("Genre");
            ModelState.Remove("Ratings");

            // Debug: Ver errores del ModelState
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                    .ToList();
                
                ViewBag.ValidationErrors = errors;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Si PosterUrl está vacío, asignar null o una URL por defecto
                    if (string.IsNullOrEmpty(movie.PosterUrl))
                    {
                        movie.PosterUrl = "/images/no-poster.svg";
                    }
                    
                    movie.CreatedAt = DateTime.Now;
                    _context.Movies.Add(movie);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Película creada exitosamente";
                    return RedirectToAction("Movies");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = $"Error al guardar: {ex.Message}";
                }
            }
            
            ViewBag.Genres = await _context.Genres.ToListAsync();
            return View(movie);
        }

        // GET: Admin/EditMovie/5
        public async Task<IActionResult> EditMovie(int id)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");
            
            var movie = await _context.Movies.FindAsync(id);
            if (movie == null) return NotFound();
            
            ViewBag.Genres = await _context.Genres.ToListAsync();
            return View(movie);
        }

        // POST: Admin/EditMovie/5
        [HttpPost]
        public async Task<IActionResult> EditMovie(int id, Movie movie)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            if (id != movie.MovieId) return NotFound();

            // Remover validación del Genre (objeto completo) porque solo necesitamos GenreId
            ModelState.Remove("Genre");
            ModelState.Remove("Ratings");

            if (ModelState.IsValid)
            {
                try
                {
                    // Si PosterUrl está vacío, asignar imagen por defecto
                    if (string.IsNullOrEmpty(movie.PosterUrl))
                    {
                        movie.PosterUrl = "/images/no-poster.svg";
                    }
                    
                    _context.Update(movie);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Película actualizada exitosamente";
                    return RedirectToAction("Movies");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Movies.AnyAsync(e => e.MovieId == id))
                        return NotFound();
                    throw;
                }
            }
            
            ViewBag.Genres = await _context.Genres.ToListAsync();
            return View(movie);
        }

        // POST: Admin/DeleteMovie/5
        [HttpPost]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                // Eliminar calificaciones asociadas primero
                var ratings = _context.Ratings.Where(r => r.MovieId == id);
                _context.Ratings.RemoveRange(ratings);
                
                _context.Movies.Remove(movie);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Película eliminada exitosamente";
            }
            
            return RedirectToAction("Movies");
        }

        #endregion

        #region CRUD GÉNEROS
        
        // GET: Admin/Genres
        public async Task<IActionResult> Genres()
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");
            
            var genres = await _context.Genres
                .Select(g => new
                {
                    g.GenreId,
                    g.Name,
                    MovieCount = g.Movies.Count()
                })
                .ToListAsync();
            
            return View(genres);
        }

        // POST: Admin/CreateGenre
        [HttpPost]
        public async Task<IActionResult> CreateGenre(string name)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            if (!string.IsNullOrEmpty(name))
            {
                var genre = new Genre { Name = name };
                _context.Genres.Add(genre);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Género creado exitosamente";
            }
            
            return RedirectToAction("Genres");
        }

        // POST: Admin/DeleteGenre/5
        [HttpPost]
        public async Task<IActionResult> DeleteGenre(int id)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            var genre = await _context.Genres.FindAsync(id);
            if (genre != null)
            {
                // Verificar si tiene películas asociadas
                var hasMovies = await _context.Movies.AnyAsync(m => m.GenreId == id);
                if (hasMovies)
                {
                    TempData["Error"] = "No se puede eliminar un género que tiene películas asociadas";
                }
                else
                {
                    _context.Genres.Remove(genre);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Género eliminado exitosamente";
                }
            }
            
            return RedirectToAction("Genres");
        }

        #endregion

        #region CRUD USUARIOS
        
        // GET: Admin/Users
        public async Task<IActionResult> Users(int page = 1)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");
            
            const int pageSize = 10;
            
            var users = await _context.Users
                .Select(u => new
                {
                    u.UserId,
                    u.Username,
                    u.Email,
                    u.CreatedAt,
                    IsAdmin = u.Administrator != null,
                    RatingsCount = u.Ratings.Count()
                })
                .OrderBy(u => u.Username)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalUsers = await _context.Users.CountAsync();
            var totalPages = (int)Math.Ceiling(totalUsers / (double)pageSize);
            
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.HasPrevious = page > 1;
            ViewBag.HasNext = page < totalPages;
            
            return View(users);
        }

        // POST: Admin/MakeAdmin/5
        [HttpPost]
        public async Task<IActionResult> MakeAdmin(int userId)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            var existsAdmin = await _context.Administrators.AnyAsync(a => a.UserId == userId);
            if (!existsAdmin)
            {
                var admin = new Administrator { UserId = userId };
                _context.Administrators.Add(admin);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Usuario promovido a administrador";
            }
            
            return RedirectToAction("Users");
        }

        // POST: Admin/RemoveAdmin/5
        [HttpPost]
        public async Task<IActionResult> RemoveAdmin(int userId)
        {
            if (!await IsAdmin()) return RedirectToAction("Index", "Movies");

            // No permitir que se quite a sí mismo
            var currentUserIdClaim = User.FindFirst("UserId")?.Value;
            if (!string.IsNullOrEmpty(currentUserIdClaim) && int.Parse(currentUserIdClaim) == userId)
            {
                TempData["Error"] = "No puedes quitarte los permisos de administrador a ti mismo";
                return RedirectToAction("Users");
            }

            var admin = await _context.Administrators.FirstOrDefaultAsync(a => a.UserId == userId);
            if (admin != null)
            {
                _context.Administrators.Remove(admin);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Permisos de administrador removidos";
            }
            
            return RedirectToAction("Users");
        }

        #endregion
    }
}