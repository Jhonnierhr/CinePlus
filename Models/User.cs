using System;
using System.Collections.Generic;

namespace CinePlus.Models;

public partial class User
{
    public int UserId { get; set; }

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual Administrator? Administrator { get; set; }

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
