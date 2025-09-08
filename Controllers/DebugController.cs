using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;

namespace CinePlus.Controllers
{
    public class DebugController : Controller
    {
        // GET: /Debug/HashPassword?password=tucontraseña
        public IActionResult HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Json(new { error = "Proporciona una contraseña en ?password=tucontraseña" });
            }

            string hash = GeneratePasswordHash(password);
            
            return Json(new { 
                password = password,
                hash = hash,
                sql = $"UPDATE Users SET password_hash = '{hash}' WHERE email = 'admin@cineplus.com'"
            });
        }

        private string GeneratePasswordHash(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "CinePlus_Salt"));
                return Convert.ToBase64String(hashedBytes);
            }
        }
    }
}