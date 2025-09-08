using System;
using System.Collections.Generic;

namespace CinePlus.Models;

public partial class Movie
{
    public int MovieId { get; set; }

    public string Title { get; set; } = null!;

    public string Synopsis { get; set; } = null!;

    public string Director { get; set; } = null!;

    public int GenreId { get; set; }

    public string? PosterUrl { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Genre Genre { get; set; } = null!;

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
